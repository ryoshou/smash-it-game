using System.Collections;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Game.Tests.AppTestKit;

namespace Game.Tests
{
    /// <summary>
    /// The pack's card has a coloured band along its top with a dark line under it. A card's heading (an item's name, a
    /// level's number) is drawn wholly inside that band, never across the line.
    /// </summary>
    public sealed class CardHeadingPlayTests
    {
        // Rows of cardContainer_cream/yellow.png, from the top: the band's colour starts at 10 and its dark line at 84.
        private const float BandTopPixels = 10f;
        private const float BandLinePixels = 84f;

        [TearDown]
        public void TearDown() => ClearSave();

        [UnityTest]
        public IEnumerator Closet_ItemNamesSitInTheCardBand()
        {
            yield return Launch();
            ButtonNamed<HomeScreen>("Closet").onClick.Invoke();
            yield return null;
            AssertHeadingsInBand<ClosetPanel>("Name", 3);

            ButtonNamed<ClosetPanel>("Hats Tab").onClick.Invoke();
            yield return null;
            AssertHeadingsInBand<ClosetPanel>("Name", 6);
        }

        [UnityTest]
        public IEnumerator LevelPicker_NumbersSitInTheCardBand()
        {
            yield return Launch(299); // the last room: three-digit numbers, the widest
            ButtonNamed<HomeScreen>("Rooms").onClick.Invoke();
            yield return null;
            ButtonNamed<RoomMapPanel>("Room 12").onClick.Invoke();
            yield return null;
            AssertHeadingsInBand<LevelPickerPanel>("Number", 25);
        }

        private static void AssertHeadingsInBand<T>(string labelName, int expected) where T : Component
        {
            Canvas.ForceUpdateCanvases();
            int seen = 0;
            foreach (var label in Object.FindAnyObjectByType<T>().GetComponentsInChildren<Text>())
            {
                if (label.name != labelName) continue;
                seen++;
                var face = label.transform.parent.GetComponent<Image>();
                float cardTop = face.rectTransform.rect.yMax;
                var drawn = DrawnHeight(label);
                Assert.AreEqual(label.text.Length, label.cachedTextGenerator.characterCountVisible, $"'{label.text}' is cut");
                Assert.GreaterOrEqual(drawn.x, cardTop - BandLinePixels / face.pixelsPerUnitMultiplier, $"'{label.text}' crosses the line under the band");
                Assert.LessOrEqual(drawn.y, cardTop - BandTopPixels / face.pixelsPerUnitMultiplier, $"'{label.text}' crosses the card's top edge");
            }
            Assert.AreEqual(expected, seen, "headings on show");
        }

        /// <summary>The lowest (x) and highest (y) point of the label's glyphs, in its card's space.</summary>
        private static Vector2 DrawnHeight(Text label)
        {
            float low = float.MaxValue, high = float.MinValue;
            var card = label.transform.parent;
            foreach (var vertex in label.cachedTextGenerator.verts)
            {
                float y = card.InverseTransformPoint(label.transform.TransformPoint(vertex.position / label.pixelsPerUnit)).y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
            return new Vector2(low, high);
        }
    }
}
