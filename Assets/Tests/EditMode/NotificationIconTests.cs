using System;
using Game.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The reminder icon: white where the app icon differs from its flat background, clear elsewhere.</summary>
    public sealed class NotificationIconTests
    {
        private static Color32[] Flat(int side, Color32 color)
        {
            var pixels = new Color32[side * side];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            return pixels;
        }

        [Test]
        public void Silhouette_FlatBackground_IsFullyClear()
        {
            var source = Flat(8, new Color32(230, 90, 120, 255));

            var icon = NotificationIcon.Silhouette(source, 8, 0, 0, 8, 4);

            Assert.IsTrue(Array.TrueForAll(icon, p => p.a == 0));
        }

        [Test]
        public void Silhouette_DifferentPixels_AreWhiteAndSolid()
        {
            var source = Flat(8, new Color32(230, 90, 120, 255));
            for (int y = 0; y < 8; y++)
                for (int x = 1; x < 4; x++) source[y * 8 + x] = new Color32(240, 150, 40, 255);

            var icon = NotificationIcon.Silhouette(source, 8, 0, 0, 8, 8);

            Assert.AreEqual(new Color32(255, 255, 255, 255), icon[0 * 8 + 1], "the coloured block is the shape");
            Assert.AreEqual(0, icon[0 * 8 + 6].a, "the rest is background");
        }

        [Test]
        public void Silhouette_CropOutsideSource_Throws()
        {
            var source = Flat(8, new Color32(0, 0, 0, 255));

            Assert.Throws<ArgumentException>(() => NotificationIcon.Silhouette(source, 8, 4, 0, 8, 4));
        }

        [Test]
        public void Silhouette_NoPixels_Throws()
        {
            Assert.Throws<ArgumentException>(() => NotificationIcon.Silhouette(new Color32[0], 8, 0, 0, 8, 4));
        }
    }
}
