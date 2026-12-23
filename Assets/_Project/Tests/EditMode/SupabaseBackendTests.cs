using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;
using Game.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class SupabaseBackendTests
    {
        private const string PendingKey = "test_pending_runs";
        private const string CacheKey = "test_master_data";
        private const string Offline = null;

        /// <summary>정해 둔 응답을 차례로 돌려주고, 받은 요청을 기록한다.</summary>
        private sealed class FakeHttp : ISupabaseHttp
        {
            private readonly Queue<SupabaseResponse> _responses = new Queue<SupabaseResponse>();
            public readonly List<(string Path, string Json, string Token)> Requests = new List<(string, string, string)>();

            public FakeHttp Reply(long status, string body)
            {
                _responses.Enqueue(new SupabaseResponse(body == Offline ? 0 : status, body));
                return this;
            }

            public UniTask<SupabaseResponse> SendAsync(string path, string json, string accessToken, CancellationToken ct)
            {
                Requests.Add((path, json, accessToken));
                return UniTask.FromResult(_responses.Dequeue());
            }
        }

        private static readonly RunResult Result = new RunResult("desktop", 70, 10, 1, 60);

        private FakeHttp _http;
        private SupabaseClient _client;
        private SupabaseProgressBackend _backend;

        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.DeleteKey(CacheKey);
            _http = new FakeHttp();
            _client = new SupabaseClient(_http);
            _backend = new SupabaseProgressBackend(_client, new PendingRuns(PendingKey));
            SignIn("player");
        }

        [TearDown]
        public void TearDown() => SetUp();

        [Test]
        public void SignIn_SendsFakeEmailAndMapsErrors()
        {
            var auth = new SupabaseAuthBackend(_client);
            _http.Reply(200, Session("t2"));
            Assert.That(Wait(auth.SignInAsync("other", "pass12", default)), Is.EqualTo(AuthStatus.Success));
            Assert.That(_http.Requests.Last().Json, Does.Contain("other@users.ddalkkak.invalid"));

            _http.Reply(400, "{\"error_code\":\"invalid_credentials\"}");
            Assert.That(Wait(auth.SignInAsync("other", "nope12", default)), Is.EqualTo(AuthStatus.WrongCredentials));
            _http.Reply(422, "{\"error_code\":\"user_already_exists\"}");
            Assert.That(Wait(auth.SignUpAsync("other", "nope12", default)), Is.EqualTo(AuthStatus.IdTaken));

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("HTTP 0"));
            _http.Reply(0, Offline);
            Assert.That(Wait(auth.SignInAsync("other", "pass12", default)), Is.EqualTo(AuthStatus.NetworkError));
        }

        [Test]
        public void ExpiredToken_IsRefreshedAndRequestIsSentAgain()
        {
            _http.Reply(401, "{}").Reply(200, Session("new")).Reply(200, Profile(5));

            Assert.That(Wait(_backend.LoadAsync(default)).Progress.Storage, Is.EqualTo(5));
            Assert.That(_http.Requests.Last().Token, Is.EqualTo("new"));
        }

        [Test]
        public void FinishRun_Offline_IsKeptAfterRestartAndSentWithSameIdBeforeNextRequest()
        {
            var runId = Guid.NewGuid();
            _http.Reply(0, Offline);
            Assert.That(Wait(_backend.FinishRunAsync(runId, Result, default)), Is.Null);
            Assert.That(_backend.HasUnsavedRuns, Is.True);

            _backend = new SupabaseProgressBackend(_client, new PendingRuns(PendingKey));
            Assert.That(_backend.HasUnsavedRuns, Is.True);
            _http.Reply(200, Profile(70)).Reply(200, Profile(60));
            Assert.That(Wait(_backend.BuySkillAsync("click_damage_1", default)).Progress.Storage, Is.EqualTo(60));

            Assert.That(_backend.HasUnsavedRuns, Is.False);
            var sent = _http.Requests.Skip(_http.Requests.Count - 2).ToArray();
            Assert.That(sent[0].Path, Does.StartWith("/rest/v1/rpc/finish_run"));
            Assert.That(sent[0].Json, Does.Contain(runId.ToString()));
            Assert.That(sent[1].Path, Does.StartWith("/rest/v1/rpc/buy_skill"));
        }

        [Test]
        public void FinishRun_Rejected_IsDropped()
        {
            _http.Reply(400, "{\"message\":\"reward is too large\"}");
            Assert.That(Wait(_backend.FinishRunAsync(Guid.NewGuid(), Result, default)), Is.Null);
            Assert.That(_backend.HasUnsavedRuns, Is.False);
        }

        [Test]
        public void PendingRun_IsNotSentForAnotherAccount()
        {
            _http.Reply(0, Offline);
            Wait(_backend.FinishRunAsync(Guid.NewGuid(), Result, default));

            SignIn("other");
            Assert.That(_backend.HasUnsavedRuns, Is.False);
            SignIn("player");
            Assert.That(_backend.HasUnsavedRuns, Is.True);
        }

        [Test]
        public void MasterData_IsDownloadedOnlyWhenVersionChanges()
        {
            var tables = TestData.LoadTables();
            tables.programs[0].cost = 777;
            var body = "{\"version\":3,\"data\":" + JsonUtility.ToJson(tables) + "}";

            _http.Reply(200, "{\"version\":3}").Reply(200, body);
            Assert.That(LoadMasterData().Program("unzipper").cost, Is.EqualTo(777));
            _http.Reply(200, "{\"version\":3}");
            Assert.That(LoadMasterData().Program("unzipper").cost, Is.EqualTo(777));
            _http.Reply(0, Offline);
            Assert.That(LoadMasterData().Program("unzipper").cost, Is.EqualTo(777));
        }

        [Test]
        public void MasterData_BrokenOrOffline_FallsBackToDefault()
        {
            _http.Reply(0, Offline);
            Assert.That(LoadMasterData().Program("unzipper").cost, Is.EqualTo(150));

            var tables = TestData.LoadTables();
            tables.augments[0].stat = "Typo";
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Typo"));
            _http.Reply(200, "{\"version\":4}").Reply(200, "{\"version\":4,\"data\":" + JsonUtility.ToJson(tables) + "}");
            Assert.That(LoadMasterData().Program("unzipper").cost, Is.EqualTo(150));
        }

        private MasterData LoadMasterData() => Wait(new SupabaseMasterDataSource(_client, CacheKey).LoadAsync(default));

        private void SignIn(string id)
        {
            _http.Reply(200, Session("token"));
            Wait(new SupabaseAuthBackend(_client).SignInAsync(id, "pass12", default));
        }

        private static string Session(string token) => $"{{\"access_token\":\"{token}\",\"refresh_token\":\"r\"}}";

        private static string Profile(long storage) =>
            $"{{\"storage\":{storage},\"skills\":[],\"programs\":[],\"bestReward\":0}}";

        private static T Wait<T>(UniTask<T> task) => task.GetAwaiter().GetResult();
    }
}
