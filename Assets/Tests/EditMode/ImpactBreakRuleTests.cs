using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Honest-stacks spec §2: breakable props break on any hit hard enough for their material.</summary>
    public sealed class ImpactBreakRuleTests
    {
        private const float MinSpeed = 0.4f;

        private static ShotTuning Asset() =>
            AssetDatabase.LoadAssetAtPath<ShotTuning>("Assets/_Game/Config/ShotTuning.asset");

        [Test]
        public void ImpactBreaks_AtTheBreakSpeed() =>
            Assert.IsTrue(BreakRule.ImpactBreaks(BreakMode.Shatter, false, 3f, 3f, MinSpeed));

        [Test]
        public void ImpactBreaks_NotBelowIt() =>
            Assert.IsFalse(BreakRule.ImpactBreaks(BreakMode.Shatter, false, 2.9f, 3f, MinSpeed));

        [Test]
        public void ImpactBreaks_NeverBelowMinSpeed_EvenIfBreakSpeedIsLower() =>
            Assert.IsFalse(BreakRule.ImpactBreaks(BreakMode.Splash, false, 0.3f, 0.1f, MinSpeed));

        [TestCase(BreakMode.None)]
        [TestCase(BreakMode.Burst)]
        public void ImpactBreaks_NeverForNoneOrBurst(BreakMode mode) =>
            Assert.IsFalse(BreakRule.ImpactBreaks(mode, false, 20f, 1f, MinSpeed));

        [Test]
        public void ImpactBreaks_NotWhenAlreadyBroken() =>
            Assert.IsFalse(BreakRule.ImpactBreaks(BreakMode.Pop, true, 20f, 1f, MinSpeed));

        [TestCase(PropMaterial.Paper)]
        [TestCase(PropMaterial.Toy)]
        [TestCase(PropMaterial.Wood)]
        [TestCase(PropMaterial.Metal)]
        public void BreakSpeed_IsInfinite_ForPaperToyWoodMetal(PropMaterial material)
        {
            var tuning = ScriptableObject.CreateInstance<ShotTuning>();
            Assert.IsTrue(float.IsPositiveInfinity(tuning.BreakSpeed(material)));
        }

        [Test]
        public void BallHits_CountAtTheirWeight_PropHitsInFull()
        {
            Assert.AreEqual(3.5f, BreakRule.EffectiveSpeed(10f, Hitter.Ball, ballHitWeight: 0.35f), 1e-4f);
            Assert.AreEqual(10f, BreakRule.EffectiveSpeed(10f, Hitter.Prop, ballHitWeight: 0.35f), 1e-4f);
        }

        /// <summary>A shard weighs next to nothing: however fast it flies, it never breaks the prop it hits.</summary>
        [Test]
        public void DebrisHits_NeverCount() =>
            Assert.AreEqual(0f, BreakRule.EffectiveSpeed(10f, Hitter.Debris, ballHitWeight: 0.35f));

        [TestCase(PropMaterial.Glass, true)]
        [TestCase(PropMaterial.SoftFood, true)]
        [TestCase(PropMaterial.Ceramic, false)]
        [TestCase(PropMaterial.FirmFood, false)]
        public void FullPowerBall_BreaksGlassAndSoftFood_NotCeramicOrFirmFood(PropMaterial material, bool breaks)
        {
            var t = Asset();
            float speed = BreakRule.EffectiveSpeed(t.maxSpeed, Hitter.Ball, t.ballHitWeight);
            Assert.AreEqual(breaks, BreakRule.ImpactBreaks(BreakMode.Shatter, false, speed, t.BreakSpeed(material), t.propImpactMinSpeed));
        }

        [Test]
        public void TomatoDroppedHalfAMetre_Breaks()
        {
            var t = Asset();
            float speed = Mathf.Sqrt(2f * 9.81f * 0.5f);
            Assert.IsTrue(BreakRule.ImpactBreaks(BreakMode.Splash, false, speed, t.BreakSpeed(PropMaterial.SoftFood), t.propImpactMinSpeed));
        }
    }
}
