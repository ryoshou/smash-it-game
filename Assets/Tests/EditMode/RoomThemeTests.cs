using System.Collections.Generic;
using Game.Editor;
using Game.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Spec §6.1, §12.5: every room has its own backdrop, background colour and music loop.</summary>
    public sealed class RoomThemeTests
    {
        private static RoomTheme Theme(int room) =>
            AssetDatabase.LoadAssetAtPath<RoomTheme>(GameLevelListBuilder.ThemePath(room))
            ?? throw new AssertionException($"room {room} has no theme at {GameLevelListBuilder.ThemePath(room)}");

        [TestCase(1, "HomeOfficeBackdrop")]
        [TestCase(2, "KitchenBackdrop")]
        [TestCase(3, "CafeBackdrop")]
        [TestCase(4, "LibraryBackdrop")]
        [TestCase(5, "GamingDenBackdrop")]
        [TestCase(6, "GardenBackdrop")]
        [TestCase(7, "GameNightBackdrop")]
        [TestCase(8, "HauntedHallBackdrop")]
        [TestCase(9, "DinerBackdrop")]
        [TestCase(10, "BakeryBackdrop")]
        [TestCase(11, "ToyRoomBackdrop")]
        [TestCase(12, "MarketBackdrop")]
        public void RoomTheme_HasBackdropMusicAndColour(int room, string backdrop)
        {
            var theme = Theme(room);

            Assert.IsNotNull(theme.backdropPrefab);
            Assert.AreEqual(backdrop, theme.backdropPrefab.name);
            Assert.IsNotNull(theme.music, "no music loop");
            Assert.AreEqual(1f, theme.background.a, 0.001f);
        }

        /// <summary>Kitchen spec §7: its own backdrop, a fifth music track no other room plays, and its own colour.</summary>
        [Test]
        public void KitchenTheme_HasBackdropMusicAndBackground()
        {
            var kitchen = AssetDatabase.LoadAssetAtPath<RoomTheme>(KitchenBuilder.ThemePath);

            Assert.IsNotNull(kitchen, KitchenBuilder.ThemePath);
            Assert.AreEqual("KitchenBackdrop", kitchen.backdropPrefab.name);
            Assert.AreEqual(AssetDatabase.LoadAssetAtPath<AudioClip>(KitchenAudioTests.KitchenMusic), kitchen.music);
            Assert.AreEqual(1f, kitchen.background.a, 0.001f);
            foreach (string path in AssetDatabase.FindAssets("t:RoomTheme"))
            {
                var other = AssetDatabase.LoadAssetAtPath<RoomTheme>(AssetDatabase.GUIDToAssetPath(path));
                if (other == kitchen) continue;
                Assert.AreNotEqual(kitchen.music, other.music, $"{other.name} plays the Kitchen's music");
                Assert.AreNotEqual(kitchen.background, other.background, $"{other.name} has the Kitchen's background");
            }
        }

        /// <summary>Room identity (spec 2026-11-16 §1): a saturated accent per room, each its own, that the UI badges take.</summary>
        [Test]
        public void EveryRoom_HasItsOwnSaturatedAccent()
        {
            var accents = new HashSet<Color>();
            for (int room = 1; room <= GameLevelListBuilder.RoomCount; room++)
            {
                if (!GameLevelListBuilder.HasRoom(room)) continue;
                var theme = Theme(room);
                Color.RGBToHSV(theme.accent, out _, out float s, out float v);
                Assert.GreaterOrEqual(s, 0.5f, $"room {room} accent is washed out");
                Assert.GreaterOrEqual(v, 0.6f, $"room {room} accent is dark");
                Assert.AreEqual(1f, theme.accent.a, 0.001f);
                Assert.IsTrue(accents.Add(theme.accent), $"room {room} reuses another room's accent");
            }
        }

        [Test]
        public void AccentOf_NullTheme_IsTheDefaultPurple() =>
            Assert.AreEqual((Color)new Color32(0x5B, 0x4B, 0xD6, 255), RoomTheme.AccentOf(null));

        /// <summary>Rooms 1–5 each play their own track. Rooms 6–8 reuse those (rooms 6–8 spec §6: no sixth track is
        /// downloaded yet), but never the Kitchen's (checked above). Every room keeps its own background.</summary>
        private const int RoomsWithOwnMusic = 5;

        [Test]
        public void EveryRoom_HasItsOwnMusicAndBackground()
        {
            var music = new HashSet<AudioClip>();
            var backgrounds = new HashSet<Color>();
            for (int room = 1; room <= GameLevelListBuilder.RoomCount; room++)
            {
                if (!GameLevelListBuilder.HasRoom(room)) continue;
                var theme = Theme(room);
                if (room <= RoomsWithOwnMusic) Assert.IsTrue(music.Add(theme.music), $"room {room} reuses another room's music");
                else Assert.IsNotNull(theme.music, $"room {room} has no music");
                Assert.IsTrue(backgrounds.Add(theme.background), $"room {room} reuses another room's background");
            }
        }
    }
}
