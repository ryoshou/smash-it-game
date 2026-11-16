using Game.Editor;
using Game.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>The candy pieces every screen is built from: thin rims, a short lip, labels that shrink to fit.</summary>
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
        public void Candy_HasFaceRimLipAndBestFitLabel()
        {
            var (_, label) = UiStyle.Candy(root, CandyLook.Green, 64);

            var face = root.Find("Face").GetComponent<Image>();
            Assert.AreSame(UiSprites.CandyFace, face.sprite);
            Assert.AreEqual(CandyLook.Green.Top, face.color);
            var rim = face.transform.Find("Rim").GetComponent<Image>();
            Assert.AreSame(UiSprites.CandyRim, rim.sprite);
            Assert.AreEqual(CandyLook.Green.Rim, rim.color);
            Assert.AreEqual(-UiStyle.CandyLip, face.GetComponent<Shadow>().effectDistance.y);
            Assert.AreEqual(8f, UiStyle.CandyLip);
            Assert.IsTrue(label.resizeTextForBestFit);
            Assert.LessOrEqual(label.resizeTextMinSize, 24);
            Assert.AreEqual(Color.white, label.color);
            Assert.AreEqual(2f, label.GetComponent<Outline>().effectDistance.x);
        }

        [Test]
        public void Candy_PressSinksTheFace()
        {
            UiStyle.Candy(root, CandyLook.Blue, 64);

            var press = new SerializedObject(root.GetComponent<ButtonPress>());
            Assert.AreSame(root.Find("Face"), press.FindProperty("face").objectReferenceValue);
            Assert.AreSame(root.Find("Face").GetComponent<Shadow>(), press.FindProperty("lip").objectReferenceValue);
        }

        [Test]
        public void IconButton_ShowsIconNotText()
        {
            var button = UiStyle.IconButton(root, CandyLook.Yellow, UiSprites.IconGear);

            Assert.IsNotNull(button);
            Assert.IsEmpty(root.GetComponentsInChildren<Text>(true));
            Assert.IsTrue(System.Array.Exists(root.GetComponentsInChildren<Image>(true), i => i.sprite == UiSprites.IconGear));
            Assert.IsNotNull(root.GetComponent<ButtonPress>());
        }

        /// <summary>The face sits above the lip, so the root is a lip taller than wide and the face is a true circle.</summary>
        [Test]
        public void IconButton_FaceIsRound()
        {
            root.sizeDelta = UiStyle.IconButtonSize;

            UiStyle.IconButton(root, CandyLook.Yellow, UiSprites.IconGear);

            var face = ((RectTransform)root.Find("Face")).rect;
            Assert.AreEqual(face.width, face.height, 0.01f);
        }

        /// <summary>A pack icon fills its box, so the box itself must clear the button's rounded corner.</summary>
        [Test]
        public void LeadingIcon_SitsInsideTheButton()
        {
            root.sizeDelta = new Vector2(432f, 112f);
            var (_, label) = UiStyle.Candy(root, CandyLook.Blue, 56);

            UiStyle.LeadingIcon(label, UiSprites.IconMap);

            var face = (RectTransform)root.Find("Face");
            var icon = (RectTransform)face.Find("Icon");
            Assert.GreaterOrEqual(icon.localPosition.x + icon.rect.xMin, face.rect.xMin + UiSprites.CornerRadius / 2f);
        }

        /// <summary>Room identity: one accent retints a badge's face, rim, lip and text stroke at runtime.</summary>
        [Test]
        public void Badge_SetAccent_TintsFaceRimLipAndStroke()
        {
            var label = UiStyle.Badge(root, CandyLook.Purple, 54);
            var accent = new Color(0.2f, 0.7f, 0.65f);

            UiStyle.ColorsOf(label).SetAccent(accent);

            var face = (RectTransform)label.transform.parent;
            Assert.AreEqual(accent, face.GetComponent<Image>().color);
            Assert.AreEqual(CandyShade.Rim(accent), face.Find("Rim").GetComponent<Image>().color);
            Assert.AreEqual(CandyShade.Rim(accent), face.GetComponent<Shadow>().effectColor);
            Assert.AreEqual(CandyShade.Rim(accent), label.GetComponent<Outline>().effectColor);
        }

        [Test]
        public void Badge_SetInk_ColoursTheTextNotTheFace()
        {
            var label = UiStyle.Badge(root, CandyLook.Cream, 40);
            var ink = new Color(0.9f, 0.4f, 0.5f);

            UiStyle.ColorsOf(label).SetInk(ink);

            var face = (RectTransform)label.transform.parent;
            Assert.AreEqual(CandyLook.Cream.Top, face.GetComponent<Image>().color);
            Assert.AreEqual(ink, label.color);
            Assert.AreEqual(CandyShade.Rim(ink), label.GetComponent<Outline>().effectColor);
        }

        /// <summary>The arrow after "Next" clears the button's rounded corner on the right.</summary>
        [Test]
        public void TrailingIcon_SitsInsideTheButton()
        {
            root.sizeDelta = new Vector2(432f, 112f);
            var (_, label) = UiStyle.Candy(root, CandyLook.Green, 56);

            UiStyle.TrailingIcon(label, UiSprites.IconNext);

            var face = (RectTransform)root.Find("Face");
            var icon = (RectTransform)face.Find("Icon");
            Assert.LessOrEqual(icon.localPosition.x + icon.rect.xMax, face.rect.xMax - UiSprites.CornerRadius / 2f);
            Assert.Less(label.rectTransform.offsetMax.x, -24f, "the label makes room on the right");
        }

        /// <summary>Restore purchases and Privacy policy are plain text links at the pause panel's foot, not candy.</summary>
        [Test]
        public void TextLink_HasNoFace()
        {
            var (button, label) = UiStyle.TextLink(root, "Restore purchases", 34);

            Assert.IsNull(root.Find("Face"));
            Assert.AreEqual("Restore purchases", label.text);
            Assert.AreEqual(CandyLook.Blue.Rim, label.color);
            Assert.IsNotNull(button);
            Assert.IsTrue(label.raycastTarget, "the text is the tap target");
        }

        /// <summary>A white icon inside a badge's face (the lock on a locked room's status badge).</summary>
        [Test]
        public void BadgeIcon_SitsInsideTheFace()
        {
            var label = UiStyle.Badge(root, CandyLook.Green, 44);

            var icon = UiStyle.BadgeIcon(label, UiSprites.IconLock);

            Assert.AreSame(label.transform.parent, icon.transform.parent);
            Assert.AreEqual("Icon", icon.name);
            Assert.AreEqual(Color.white, icon.color);
            Assert.IsFalse(icon.raycastTarget);
        }

        [Test]
        public void Badge_HasWhiteBestFitLabel()
        {
            var label = UiStyle.Badge(root, CandyLook.Purple, 54);

            Assert.AreEqual(Color.white, label.color);
            Assert.IsTrue(label.resizeTextForBestFit);
            Assert.AreEqual(28, label.resizeTextMinSize);
            Assert.IsNull(root.GetComponent<Button>(), "a badge is not a button");
        }

        [Test]
        public void RibbonPanel_ReturnsTheRibbonsTitle()
        {
            var title = UiStyle.RibbonPanel(root, "Paused");

            Assert.AreEqual("Paused", title.text);
            Assert.AreEqual("Ribbon", title.transform.parent.name);
            Assert.AreEqual(CandyLook.Cream.Top, root.GetComponent<Image>().color);
        }
    }
}
