using Game.Meta;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class UiStringsTests
    {
        [Test]
        public void SetName_Birthday() =>
            Assert.AreEqual("Birthday Bash", ScriptableObject.CreateInstance<UiStrings>().SetName("birthday"));

        [Test]
        public void SetName_Unknown_FallsBackToId() =>
            Assert.AreEqual("lab", ScriptableObject.CreateInstance<UiStrings>().SetName("lab"));

        [Test]
        public void SetLevelFormat_NamesSetAndNumber()
        {
            var strings = ScriptableObject.CreateInstance<UiStrings>();
            Assert.AreEqual("Birthday Bash 3", string.Format(strings.setLevelFormat, strings.SetName("birthday"), 3));
        }
    }
}
