using Game.Editor;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    /// <summary>Player settings are code (Play soft-launch spec §5.0, §5.2): every build applies them first.</summary>
    public sealed class ReleaseSettingsTests
    {
        [Test]
        public void ReleaseSettings_ApplySetsIdentity()
        {
            ReleaseSettings.Apply();

            Assert.AreEqual("Kitty KO", PlayerSettings.productName);
            Assert.AreEqual("1.0.0", PlayerSettings.bundleVersion);
        }
    }
}
