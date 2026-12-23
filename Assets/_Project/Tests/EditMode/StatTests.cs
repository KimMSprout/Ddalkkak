using Game.Domain;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class StatTests
    {
        [Test]
        public void Value_WithoutModifiers_IsBaseValue()
        {
            Assert.That(new Stat(2).Value, Is.EqualTo(2));
        }

        [Test]
        public void Value_AppliesAddThenPercentThenMultiply()
        {
            // (2 + 3) × (1 + 0.2 + 0.3) × 2 = 15
            var stat = new Stat(2).Multiply(2).AddPercent(0.2).Add(3).AddPercent(0.3);

            Assert.That(stat.Value, Is.EqualTo(15).Within(1e-9));
        }
    }
}
