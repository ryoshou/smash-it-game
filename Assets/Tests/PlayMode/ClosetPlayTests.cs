using System.Collections;
using System.Linq;
using Game.Juice;
using Game.Meta;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Game.Tests.AppTestKit;

namespace Game.Tests
{
    /// <summary>The Closet screen against the real Game scene and a real save: try on, buy, wear, close.</summary>
    public sealed class ClosetPlayTests
    {
        private const int Balance = 100;
        private const int CalicoPrice = 80;
        private const int CalicoItem = 2;  // the second cat on the Cats tab
        private const int CrownItem = 6;  // the sixth hat on the Hats tab
        private const int OrangeItem = 1;  // the worn cat of a new save
        private const float ReadableContrast = 4.5f;  // WCAG AA for text
        // A greyed-out button as drawn: the green face, half see-through, over the cream card (sampled from a snapshot).
        private static readonly Color GreyedFace = new Color(0.81f, 0.79f, 0.57f);
        private const string Calico = "Cat_Calico";
        private const string Crown = "Crown";

        [SetUp]
        public void SetUp() => ClearSave();

        [TearDown]
        public void TearDown() => ClearSave();

        private static IEnumerator LaunchWith(int stars)
        {
            ClearSave();
            if (stars > 0) new Profile(new PlayerPrefsSaveStore()).AddStars(stars);
            yield return Launch();
        }

        private static void Tap(string button) => ButtonNamed<ClosetPanel>(button).onClick.Invoke();

        private static IEnumerator OpenCloset()
        {
            ButtonNamed<HomeScreen>("Closet").onClick.Invoke();
            yield return null;
            Assert.IsTrue(IsShown<ClosetPanel>(), "the Closet did not open");
        }

        private static bool ShowsHat(string hatName) =>
            Object.FindAnyObjectByType<CatRoster>().GetComponentsInChildren<Transform>(false)
                .Any(t => t.name.StartsWith(hatName));

        [UnityTest]
        public IEnumerator Closet_BuyThenClose_KeepsPurchaseAndWear()
        {
            yield return LaunchWith(Balance);
            yield return OpenCloset();

            Tap($"Item {CalicoItem} Action");
            yield return null;
            Tap("Confirm Yes");
            yield return null;
            Tap("Close");
            yield return null;

            var saved = Saved;
            CollectionAssert.Contains(saved.owned, Calico);
            Assert.AreEqual(Calico, saved.wornCat);
            Assert.AreEqual(Balance - CalicoPrice, saved.stars);
            Assert.AreEqual(Calico, Object.FindAnyObjectByType<CatRoster>().CurrentName);
            Assert.IsTrue(IsShown<HomeScreen>(), "closing the Closet should show home again");
        }

        [UnityTest]
        public IEnumerator Closet_TryOnThenClose_RestoresWorn()
        {
            yield return LaunchWith(Balance);
            yield return OpenCloset();

            Tap("Hats Tab");
            Tap($"Item {CrownItem}");
            yield return null;
            Assert.IsTrue(ShowsHat(Crown), "tapping an unowned hat should try it on the cat");
            Tap("Close");
            yield return null;

            Assert.IsFalse(ShowsHat(Crown), "closing without buying should take the hat off again");
            Assert.AreEqual("", Saved.wornHat);
            Assert.AreEqual(Balance, Saved.stars);
        }

        [UnityTest]
        public IEnumerator Closet_BuyConfirmTappedTwice_SpendsOnce()
        {
            yield return LaunchWith(Balance);
            yield return OpenCloset();

            Tap($"Item {CalicoItem} Action");
            yield return null;
            Tap("Confirm Yes");
            Tap("Confirm Yes");
            yield return null;

            Assert.AreEqual(Balance - CalicoPrice, Saved.stars);
        }

        [UnityTest]
        public IEnumerator Closet_CancelBuy_KeepsStarsAndOwnership()
        {
            yield return LaunchWith(Balance);
            yield return OpenCloset();

            Tap($"Item {CalicoItem} Action");
            yield return null;
            Tap("Confirm No");
            yield return null;

            Assert.AreEqual(Balance, Saved.stars);
            CollectionAssert.DoesNotContain(Saved.owned, Calico);
        }

        [UnityTest]
        public IEnumerator Closet_UnaffordableItem_ButtonDisabledButStillTriesOn()
        {
            yield return LaunchWith(0);
            yield return OpenCloset();

            Assert.IsFalse(ButtonNamed<ClosetPanel>($"Item {CalicoItem} Action").interactable);
            Tap($"Item {CalicoItem}");
            yield return null;

            Assert.AreEqual(Calico, Object.FindAnyObjectByType<CatRoster>().CurrentName, "an unowned cat can still be tried on");
        }

        [UnityTest]
        public IEnumerator Closet_GreyedButtons_StayReadable()
        {
            yield return LaunchWith(0);
            yield return OpenCloset();

            Assert.GreaterOrEqual(ContrastOnGreyedFace(ActionLabel(CalicoItem)), ReadableContrast,
                "the price of a cat the player is still saving for");
            Assert.GreaterOrEqual(ContrastOnGreyedFace(ActionLabel(OrangeItem)), ReadableContrast, "Worn");
        }

        [UnityTest]
        public IEnumerator Closet_PriceBecomesAffordable_LooksLikeAnyOtherButton()
        {
            yield return LaunchWith(0);
            yield return OpenCloset();
            var label = ActionLabel(CalicoItem);
            var normal = ButtonNamed<ClosetPanel>("Close").GetComponentInChildren<Text>(true);
            Assert.AreNotEqual(normal.color, label.color, "a greyed price should not be drawn in the live buttons' white");

            Object.FindAnyObjectByType<ClosetPanel>().Refresh(new SaveData { stars = Balance });
            yield return null;

            Assert.AreEqual(normal.color, label.color);
            Assert.IsTrue(label.GetComponent<Outline>().enabled, "white text needs its outline back");
        }

        [UnityTest]
        public IEnumerator Closet_BuyQuestion_BreaksBeforeThePrice()
        {
            yield return LaunchWith(Balance);
            yield return OpenCloset();

            Tap($"Item {CalicoItem} Action");
            yield return null;

            Assert.IsTrue(ShowsText<ClosetPanel>($"Buy Calico Cat\nfor {CalicoPrice} stars?"));
        }

        private static Text ActionLabel(int item) =>
            ButtonNamed<ClosetPanel>($"Item {item} Action").GetComponentInChildren<Text>(true);

        private static float ContrastOnGreyedFace(Text label)
        {
            float alpha = label.color.a * label.canvasRenderer.GetAlpha();
            float text = Luminance(Color.Lerp(GreyedFace, label.color, alpha));
            float face = Luminance(GreyedFace);
            return (Mathf.Max(text, face) + 0.05f) / (Mathf.Min(text, face) + 0.05f);
        }

        private static float Luminance(Color color)
        {
            var linear = color.linear;
            return 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
        }

        [UnityTest]
        public IEnumerator Closet_TakeOff_RemovesWornHatForGood()
        {
            yield return LaunchWith(Balance);
            yield return OpenCloset();
            Tap("Hats Tab");
            Tap("Item 1 Action"); // the Party hat, 30★
            yield return null;
            Tap("Confirm Yes");
            yield return null;
            Assert.AreEqual("PartyHat", Saved.wornHat);

            Tap("Take Off");
            yield return null;

            Assert.AreEqual("", Saved.wornHat);
            Assert.IsFalse(ShowsHat("PartyHat"));
        }
    }
}
