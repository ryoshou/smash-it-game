using System.Collections;
using System.Collections.Generic;
using Game.Meta;
using NUnit.Framework;
using UnityEditor;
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

        [TestCase("12", true)]
        [TestCase("+4", true)]
        [TestCase("Worn", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void StarMark_ShowsOnlyBesideANumber(string text, bool expected) =>
            Assert.AreEqual(expected, Game.UI.StarMark.HasDigit(text));

        private const string StringsPath = "Assets/_Game/Config/UiStrings_en.asset";
        private const string FontPath = "Assets/_Game/Art/Fonts/LilitaOne-Regular.ttf";

        [Test]
        public void UiStrings_UsesOnlyGlyphsTheShippedFontsHave()
        {
            var strings = AssetDatabase.LoadAssetAtPath<UiStrings>(StringsPath);
            Assert.IsNotNull(strings, StringsPath);
            var font = new TtfGlyphs(System.IO.File.ReadAllBytes(FontPath));
            var missing = new SortedSet<string>();
            foreach (var field in typeof(UiStrings).GetFields())
                foreach (var text in StringsIn(field.GetValue(strings)))
                    foreach (char c in text)
                        if (!char.IsControl(c) && !font.Has(c)) missing.Add($"U+{(int)c:X4} '{c}' in {field.Name}");
            Assert.IsEmpty(missing, "the UI font has no glyph for these (phones would show blanks): " + string.Join("; ", missing));
        }

        private static IEnumerable<string> StringsIn(object value)
        {
            if (value is string text) yield return text;
            else if (value is IEnumerable list)
                foreach (var item in list)
                    if (item is string s) yield return s;
        }
    }
}
