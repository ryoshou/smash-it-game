using Game.Editor;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>The pieces every screen is built from: Vector UI Pack sprites in fixed colours, labels that shrink to fit.</summary>
    public sealed class UiStyleTests
    {
        private GameObject canvas;
        private RectTransform root;

        [SetUp]
        public void SetUp()
        {
            canvas = new GameObject("Canvas", typeof(Canvas));
            root = new GameObject("Play", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas.transform, false);
            root.sizeDelta = new Vector2(400f, UiStyle.IconSize);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(canvas);

        [Test]
        public void Candy_IsThePacksButtonInItsColour()
        {
            var (_, label) = UiStyle.Candy(root, CandyLook.Green, 64);

            var face = root.Find("Face").GetComponent<Image>();
            Assert.AreSame(UiSprites.ButtonFace(PackColour.Green), face.sprite);
            Assert.AreEqual(Image.Type.Sliced, face.type);
            Assert.AreEqual(Color.white, face.color, "the pack's own colour, untinted");
            Assert.IsNull(face.transform.Find("Rim"));
            Assert.IsNull(face.GetComponent<Shadow>());
            Assert.IsTrue(label.resizeTextForBestFit);
            Assert.LessOrEqual(label.resizeTextMinSize, 24);
            Assert.AreEqual(Color.white, label.color);
            Assert.IsNotNull(label.GetComponent<Outline>());
        }

        [Test]
        public void Orange_UsesTheYellowButton() => Assert.AreEqual(PackColour.Yellow, CandyLook.Orange.Pack);

        /// <summary>The room tag is 80 px tall: scaled borders must leave the face's middle, or the corners squash.</summary>
        [Test]
        public void Candy_BordersFitASmallButton()
        {
            root.sizeDelta = new Vector2(300f, 80f);

            UiStyle.Candy(root, CandyLook.Blue, 40);

            var face = root.Find("Face").GetComponent<Image>();
            float scaled = (face.sprite.border.y + face.sprite.border.w) / face.pixelsPerUnitMultiplier;
            Assert.Less(scaled, 80f);
        }

        [Test]
        public void Candy_PressSinksAndShrinks_ThenReleasesOnDragOff()
        {
            UiStyle.Candy(root, CandyLook.Blue, 64);
            var press = root.GetComponent<ButtonPress>();
            var face = (RectTransform)root.Find("Face");
            var rest = face.anchoredPosition;

            press.OnPointerDown(null);
            Assert.Less(face.anchoredPosition.y, rest.y);
            Assert.Less(face.localScale.x, 1f);

            press.OnPointerExit(null);  // OnDisable takes the same Release path; EditMode never calls it
            Assert.AreEqual(rest, face.anchoredPosition);
            Assert.AreEqual(Vector3.one, face.localScale);
        }

        [Test]
        public void IconButton_ShowsIconNotText()
        {
            var button = UiStyle.IconButton(root, CandyLook.Yellow, UiSprites.IconGear);

            Assert.IsNotNull(button);
            Assert.IsEmpty(root.GetComponentsInChildren<Text>(true));
            Assert.IsTrue(System.Array.Exists(root.GetComponentsInChildren<Image>(true), i => i.sprite == UiSprites.IconGear));
            Assert.AreSame(UiSprites.CircleFace(PackColour.Yellow), root.Find("Face").GetComponent<Image>().sprite);
            Assert.IsNotNull(root.GetComponent<ButtonPress>());
        }

        [Test]
        public void IconButton_FaceKeepsTheCirclesShape()
        {
            root.sizeDelta = UiStyle.IconButtonSize;

            UiStyle.IconButton(root, CandyLook.Yellow, UiSprites.IconGear);

            Assert.IsTrue(root.Find("Face").GetComponent<Image>().preserveAspect);
        }

        /// <summary>The arrow after "Next" stays inside the button's rounded end.</summary>
        [Test]
        public void TrailingIcon_SitsInsideTheButton()
        {
            root.sizeDelta = new Vector2(432f, 112f);
            var (_, label) = UiStyle.Candy(root, CandyLook.Green, 56);

            UiStyle.TrailingIcon(label, UiSprites.IconNext);

            var face = root.Find("Face").GetComponent<Image>();
            var icon = (RectTransform)face.transform.Find("Icon");
            float corner = face.sprite.border.z / face.pixelsPerUnitMultiplier;
            Assert.LessOrEqual(icon.localPosition.x + icon.rect.xMax, face.rectTransform.rect.xMax - corner);
            Assert.Less(label.rectTransform.offsetMax.x, -24f, "the label makes room on the right");
        }

        /// <summary>Privacy policy and Ad choices are plain text links at the pause panel's foot.</summary>
        [Test]
        public void TextLink_HasNoFace()
        {
            var (button, label) = UiStyle.TextLink(root, "Privacy policy", 34);

            Assert.IsNull(root.Find("Face"));
            Assert.AreEqual("Privacy policy", label.text);
            Assert.IsNotNull(button);
            Assert.IsTrue(label.raycastTarget, "the text is the tap target");
        }

        [Test]
        public void BadgeIcon_SitsInsideTheFace()
        {
            var label = UiStyle.Badge(root, CandyLook.Green, 44);

            var icon = UiStyle.BadgeIcon(label, UiSprites.IconLock);

            Assert.AreSame(label.transform.parent, icon.transform.parent);
            Assert.AreEqual("Icon", icon.name);
            Assert.IsFalse(icon.raycastTarget);
        }

        [Test]
        public void Badge_IsAFixedColourPackButton_NotAButton()
        {
            var label = UiStyle.Badge(root, CandyLook.Purple, 54);

            Assert.AreSame(UiSprites.ButtonFace(PackColour.Purple), root.Find("Face").GetComponent<Image>().sprite);
            Assert.AreEqual(Color.white, label.color);
            Assert.IsTrue(label.resizeTextForBestFit);
            Assert.AreEqual(28, label.resizeTextMinSize);
            Assert.IsNull(root.GetComponent<Button>(), "a badge is not a button");
        }

        /// <summary>White text vanishes on the cream pack button (the room tag on home): cream pieces take dark ink.</summary>
        [Test]
        public void Badge_Cream_UsesDarkInk()
        {
            var label = UiStyle.Badge(root, CandyLook.Cream, 40);

            Assert.AreEqual(UiStyle.Ink, label.color);
        }

        /// <summary>The room name sits inside the row card's top band, not across the line under it.</summary>
        [Test]
        public void Card_BandHoldsTheTopHalf()
        {
            var face = UiStyle.Card(root);

            float band = face.sprite.border.w / face.pixelsPerUnitMultiplier;
            Assert.GreaterOrEqual(band / 132f, 0.47f, "a 132 px room card's band reaches below its name (top 48%)");
        }

        /// <summary>Every popup is the pack's notebook: squared paper (tiled, so cells stay square) under the spiral strip.</summary>
        [Test]
        public void Notebook_IsTiledPaperUnderTheSpiralStrip()
        {
            var title = UiStyle.Notebook(root, "Paused");

            var paper = root.GetComponent<Image>();
            Assert.AreSame(UiSprites.NotebookPaper, paper.sprite);
            Assert.AreEqual(Image.Type.Tiled, paper.type, "cells stay square");
            Assert.AreEqual("Paused", title.text);
            Assert.AreEqual("Strip", title.transform.parent.name);
            Assert.AreSame(UiSprites.NotebookStrip, title.transform.parent.GetComponent<Image>().sprite);
            Assert.IsFalse(title.transform.parent.GetComponent<Image>().raycastTarget);
        }

        [Test]
        public void Card_IsTheCreamRowCard() => Assert.AreSame(UiSprites.CardCream, UiStyle.Card(root).sprite);

        [Test]
        public void Bar_IsThePacksBarWithAYellowFill()
        {
            var fill = UiStyle.Bar(root);

            Assert.AreSame(UiSprites.BarBase, root.GetComponent<Image>().sprite);
            Assert.AreSame(UiSprites.BarFill, fill.GetComponent<Image>().sprite);
            Assert.AreEqual("Fill", fill.name);
        }

        [Test]
        public void Switch_TrackIsAPackButton_KnobIsThePacksCircle()
        {
            UiStyle.Switch(root);

            Assert.AreSame(UiSprites.SwitchTrackOn, root.Find("Track").GetComponent<Image>().sprite);
            Assert.AreSame(UiSprites.SwitchKnob, root.Find("Track/Knob").GetComponent<Image>().sprite);
        }
    }
}
