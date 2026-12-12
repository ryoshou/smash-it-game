using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class CatReactionRuleTests
    {
        [Test]
        public void Won_IsDance() =>
            Assert.AreEqual(CatReaction.Dance, CatReactionRule.For(0, RoundState.Won));

        [Test]
        public void WonWithClears_IsDance() =>
            Assert.AreEqual(CatReaction.Dance, CatReactionRule.For(3, RoundState.Won));

        [Test]
        public void Miss_IsAnnoyed() =>
            Assert.AreEqual(CatReaction.Annoyed, CatReactionRule.For(0, RoundState.Playing));

        [Test]
        public void Cleared_DuringPlay_IsCelebrate() =>
            Assert.AreEqual(CatReaction.Celebrate, CatReactionRule.For(2, RoundState.Playing));

        [Test]
        public void Lost_IsAnnoyed() =>
            Assert.AreEqual(CatReaction.Annoyed, CatReactionRule.For(0, RoundState.Lost));
    }
}
