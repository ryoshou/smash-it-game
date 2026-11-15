using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The shipped tuning: a wide power range, so a short pull lobs and a long pull smashes (owner, 2026-11-14).</summary>
    public sealed class ShotTuningAssetTests
    {
        private const string Path = "Assets/_Game/Config/ShotTuning.asset";

        [Test]
        public void SpeedRange_IsWide()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<ShotTuning>(Path);

            Assert.AreEqual(3f, tuning.minSpeed);
            Assert.AreEqual(11f, tuning.maxSpeed);
        }

        [Test]
        public void Defaults_MatchTheAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ShotTuning>(Path);
            var fresh = ScriptableObject.CreateInstance<ShotTuning>();

            Assert.AreEqual(asset.minSpeed, fresh.minSpeed);
            Assert.AreEqual(asset.maxSpeed, fresh.maxSpeed);
            Object.DestroyImmediate(fresh);
        }
    }
}
