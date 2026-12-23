using System;
using System.Collections.Generic;
using Game.Domain;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>아직 서버에 저장하지 못한 판. 게임을 껐다 켜도 남는다.</summary>
    public sealed class PendingRuns
    {
        [Serializable]
        public sealed class Run
        {
            public string accountId;
            public string runId;
            public string folderId;
            public double seconds;
            public int destroyedFiles;
            public long reward;
        }

        [Serializable]
        private sealed class RunList
        {
            public List<Run> runs = new List<Run>();
        }

        private readonly string _prefsKey;
        private readonly RunList _list;

        public PendingRuns(string prefsKey = "pending_runs")
        {
            _prefsKey = prefsKey;
            _list = JsonUtility.FromJson<RunList>(PlayerPrefs.GetString(prefsKey, "{}"));
        }

        /// <returns>이 계정의 가장 오래된 판. 없으면 null.</returns>
        public Run First(string accountId) => _list.runs.Find(run => run.accountId == accountId);

        public void Add(string accountId, Guid runId, RunResult result)
        {
            var id = runId.ToString();
            if (_list.runs.Exists(run => run.runId == id)) return;

            _list.runs.Add(new Run
            {
                accountId = accountId,
                runId = id,
                folderId = result.FolderId,
                seconds = result.Seconds,
                destroyedFiles = result.DestroyedFiles,
                reward = result.Reward
            });
            Save();
        }

        public void Remove(Run run)
        {
            _list.runs.Remove(run);
            Save();
        }

        private void Save()
        {
            PlayerPrefs.SetString(_prefsKey, JsonUtility.ToJson(_list));
            PlayerPrefs.Save(); // WebGL은 불러야 브라우저 저장소에 쓴다
        }
    }
}
