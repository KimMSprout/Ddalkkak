using Game.Application;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class AccountIdTests
    {
        [TestCase("abcd", true)]
        [TestCase("player0123456789", true)]
        [TestCase("abc", false)]
        [TestCase("player01234567890", false)]
        [TestCase("Player", false)]
        [TestCase("a.b_c", false)]
        [TestCase("한글아이디", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void IsValid_FollowsIdRule(string id, bool expected)
        {
            Assert.That(AccountId.IsValid(id), Is.EqualTo(expected));
        }
    }
}
