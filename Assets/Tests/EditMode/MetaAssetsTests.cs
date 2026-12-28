using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.Levels;
using Game.Meta;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class MetaAssetsTests
    {
        private const string StringsPath = "Assets/_Game/Config/UiStrings_en.asset";
        private const string AppConfigPath = "Assets/_Game/Config/AppConfig.asset";

        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private static UiStrings Strings() =>
            AssetDatabase.LoadAssetAtPath<UiStrings>(StringsPath) ?? throw new AssertionException($"missing {StringsPath}");

        [Test]
        public void Strings_TitleIsKittyKnockout() => Assert.AreEqual("Kitty Knockout", Strings().title);

        [Test]
        public void Strings_NoWorkingTitleLeft()
        {
            var strings = Strings();

            foreach (var field in typeof(UiStrings).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (field.GetValue(strings) is string text)
                    StringAssert.DoesNotContain("Smash It", text, field.Name);
        }

        /// <summary>Owner feedback (2026-12-10): the HUD shows the bare number under a "Shots" tab.</summary>
        [Test]
        public void Strings_ShotsAreANumberUnderAShotsTitle()
        {
            Assert.AreEqual("{0}", Strings().shotsFormat);
            Assert.AreEqual("Shots", Strings().shotsTitle);
        }

        /// <summary>A button that plays an ad says so in words: the pack has no video icon, only a bolt.</summary>
        [Test]
        public void Strings_AdButtonsSayWatch()
        {
            StringAssert.StartsWith("Watch ", Strings().continueAd);
            StringAssert.StartsWith("Watch ", Strings().doubleStarsFormat);
        }

        [Test]
        public void Strings_ContinueAdPromisesTheShotsItGives()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<ShotTuning>("Assets/_Game/Config/ShotTuning.asset");

            StringAssert.Contains($"+{tuning.continueShots} shots", Strings().continueAd);
        }

        [Test]
        public void AppConfig_PurchasesAreOffForV1()
        {
            var config = AssetDatabase.LoadAssetAtPath<AppConfig>(AppConfigPath);

            Assert.IsNotNull(config, AppConfigPath);
            Assert.IsFalse(config.purchasesEnabled);
        }

        /// <summary>Play requires a privacy policy; settings links to the page on GitHub Pages (spec §5.6).</summary>
        [Test]
        public void AppConfig_HasPrivacyPolicyUrl()
        {
            var config = AssetDatabase.LoadAssetAtPath<AppConfig>(AppConfigPath);

            Assert.AreEqual("https://ryoshou.github.io/smash-it-game/privacy/", config.privacyPolicyUrl);
        }

        [Test]
        public void UiStrings_HasANameForEveryPropKind()
        {
            var strings = Strings();

            Assert.AreEqual(Enum.GetValues(typeof(PropKind)).Length, strings.propNames.Length);
            foreach (PropKind kind in Enum.GetValues(typeof(PropKind)))
                Assert.IsFalse(string.IsNullOrWhiteSpace(strings.propNames[(int)kind]), kind.ToString());
        }

        /// <summary>Rooms 9–12 spec §2: the shipped strings name all twelve rooms.</summary>
        [Test]
        public void UiStrings_NamesAllTwelveRooms()
        {
            var strings = Strings();

            CollectionAssert.AreEqual(new[]
            {
                "Home Office", "Kitchen", "Café", "Library", "Gaming Den", "Garden", "Game Night", "Haunted Hall",
                "Diner", "Bakery", "Toy Room", "Farmers' Market",
            }, strings.roomNames);
        }

        [Test]
        public void UiStrings_PropName_MissingEntry_FallsBackToKindName()
        {
            var strings = ScriptableObject.CreateInstance<UiStrings>();
            created.Add(strings);
            strings.propNames = new[] { "Keycap" };

            Assert.AreEqual("Keycap", strings.PropName(PropKind.Keycap1u));
            Assert.AreEqual("Mug", strings.PropName(PropKind.Mug));
        }

        [Test]
        public void UiStrings_FormatsHaveTheirPlaceholders()
        {
            var twoValues = new[]
            {
                nameof(UiStrings.roomLevelsFormat), nameof(UiStrings.roomProgressFormat), nameof(UiStrings.setLevelFormat),
                nameof(UiStrings.roomStarsFormat), nameof(UiStrings.buyConfirmFormat),
                nameof(UiStrings.reminderNearItemFormat),
            };
            var strings = Strings();
            int formats = 0;
            foreach (var field in typeof(UiStrings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!field.Name.EndsWith("Format")) continue;
                formats++;
                string format = (string)field.GetValue(strings);
                StringAssert.Contains("{0}", format, field.Name);
                if (System.Array.IndexOf(twoValues, field.Name) < 0)
                {
                    Assert.DoesNotThrow(() => string.Format(format, "x"), field.Name);
                    continue;
                }
                StringAssert.Contains("{1}", format, field.Name);
                Assert.DoesNotThrow(() => string.Format(format, "x", "y"), field.Name);
            }
            Assert.AreEqual(19, formats,
                "shots, level ×3, reveal, test purchase, room levels/progress, room cleared, enter room, set level, bonus locked, stars added/balance, double stars, room stars, levels title, buy confirm, reminder near item");
        }

        [Test]
        public void AppConfig_DefaultsMatchSpecAdRules()
        {
            var config = AssetDatabase.LoadAssetAtPath<AppConfig>(AppConfigPath);

            Assert.IsNotNull(config, AppConfigPath);
            Assert.AreEqual(6, config.firstInterstitialLevel);
            Assert.AreEqual(2, config.minLevelsBetweenInterstitials);
            Assert.AreEqual(90f, config.minSecondsBetweenInterstitials);
            Assert.AreEqual("$3.99", config.simulatedPrice);
        }

        [Test]
        public void Hud_HardLevel_UsesHardFormat()
        {
            var go = new GameObject("HUD");
            created.Add(go);
            var shots = new GameObject("Shots").AddComponent<Text>();
            var level = new GameObject("Level").AddComponent<Text>();
            created.Add(shots.gameObject);
            created.Add(level.gameObject);
            var hud = go.AddComponent<Hud>();
            var so = new SerializedObject(hud);
            so.FindProperty("shotsText").objectReferenceValue = shots;
            so.FindProperty("levelText").objectReferenceValue = level;
            so.ApplyModifiedPropertiesWithoutUndo();
            var strings = ScriptableObject.CreateInstance<UiStrings>();
            created.Add(strings);
            strings.levelHardFormat = "L{0}!";

            hud.Bind(strings, null);
            hud.SetLevel(5, Difficulty.Hard);
            hud.SetShots(4);

            Assert.AreEqual("L5!", level.text);
            Assert.AreEqual("4", shots.text);
        }
    }
}
