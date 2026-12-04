using Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// The UI's look: the Lilita One font, Vector UI Pack sprites from UiSprites in fixed colours (no per-room tint,
    /// owner 2026-12-04), and the pieces every screen shares (buttons, badges, the cream panel under a bow, row cards,
    /// bars, switches). Each piece is a root with a "Face" image (the pack sprite, 9-sliced) and its label or icon.
    /// </summary>
    public static class UiStyle
    {
        public const string FontPath = "Assets/_Game/Art/Fonts/LilitaOne-Regular.ttf";
        public const float IconSize = 120f;
        /// <summary>An icon button's root: room for the pack's round button, whose shadow sits under the circle.</summary>
        public static readonly Vector2 IconButtonSize = new Vector2(IconSize, IconSize + 8f);
        // Sprite pixels per UI pixel for each sliced piece: how big the outline, corners and baked lip draw.
        private const float ButtonUnits = 2f;
        private const float PanelUnits = 1.25f;
        private const float CardUnits = 1.4f;  // the band holds the room name (top ~48% of a 132 px card)
        private const float BarUnits = 4f;
        private const float TrackUnits = 2.5f;
        private const float RibbonSpriteHeight = 200f;
        private const float BarInset = 4f;  // the fill sits inside the bar's dark outline
        private const float LabelSide = 24f;
        private const float LabelTop = 6f;
        private const float LabelBottom = 14f;  // clear of the lip drawn under the face
        private const float TextStroke = 2f;
        private const float TitleStroke = 3f;
        private const float TitleDrop = 8f;
        private const float RibbonHeight = 104f;
        private const float LeadingIconWidth = 72f;
        private const float LeadingIconInset = 28f;  // clear of the rounded corner
        private const float RibbonOverhang = 0.04f;
        private static readonly Color TitleInk = CandyLook.Hex(0x5A2A00);

        public static readonly Color Ink = new Color(0.3f, 0.22f, 0.3f);
        public static readonly Color Paper = new Color(1f, 0.97f, 0.94f);
        public static readonly Color Coral = new Color(0.97f, 0.5f, 0.37f);
        public static readonly Color Cream = new Color(1f, 0.92f, 0.85f);
        /// <summary>The splash's cream, and the flash-in's.</summary>
        public static readonly Color Splash = new Color(0.98f, 0.89f, 0.84f);
        /// <summary>The one warm dim behind every modal panel; lighter under the result card so the confetti shows.</summary>
        public static readonly Color Dim = new Color(0.2f, 0.08f, 0.2f, 0.45f);
        public static readonly Color LightDim = new Color(0.2f, 0.08f, 0.2f, 0.3f);
        private static readonly Color DropShadow = new Color(0.2f, 0.12f, 0.15f, 0.3f);

        public static Font Font => AssetDatabase.LoadAssetAtPath<Font>(FontPath) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        public static Sprite Rounded => UiSprites.Rounded;
        public static Sprite Circle => UiSprites.Circle;

        /// <summary>A plain rounded card with a soft drop shadow (the debug panel).</summary>
        public static Image Panel(RectTransform rect, Color color)
        {
            var image = Fill(rect, color);
            var shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = DropShadow;
            shadow.effectDistance = new Vector2(0f, -16f);
            return image;
        }

        public static Image Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        /// <summary>
        /// A pack button in the look's colour with a white label; pressing nudges the face down. The root keeps the name
        /// and the Button, so callers and tests find it as before.
        /// </summary>
        public static (Button, Text) Candy(RectTransform root, CandyLook look, int fontSize)
        {
            var (face, image) = Face(root, UiSprites.ButtonFace(look.Pack), ButtonUnits);
            var label = PieceLabel(face, root.name, look, fontSize, Mathf.Min(24, fontSize));
            return (Pressable(root, face, image), label);
        }

        /// <summary>A plain text link in the blue's dark ink: the text itself is the tap target, no face.</summary>
        public static (Button, Text) TextLink(RectTransform root, string text, int fontSize)
        {
            var label = UiSceneParts.Label("Label", root, text, fontSize, TextAnchor.MiddleCenter);
            UiSceneParts.Place(label.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            label.color = CandyLook.Blue.Rim;
            label.raycastTarget = true;
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = label;
            button.transition = Selectable.Transition.None;
            return (button, label);
        }

        /// <summary>The pack's round button in the look's colour with an icon on it. Size the root IconButtonSize.</summary>
        public static Button IconButton(RectTransform root, CandyLook look, Sprite icon)
        {
            var face = UiSceneParts.Rect("Face", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = face.gameObject.AddComponent<Image>();
            image.sprite = UiSprites.CircleFace(look.Pack);
            image.preserveAspect = true;
            var glyph = UiSceneParts.Rect("Icon", face, new Vector2(0.24f, 0.26f), new Vector2(0.76f, 0.78f), Vector2.zero, Vector2.zero);
            var glyphImage = glyph.gameObject.AddComponent<Image>();
            glyphImage.sprite = icon;
            glyphImage.preserveAspect = true;
            glyphImage.raycastTarget = false;
            return Pressable(root, face, image);
        }

        /// <summary>A pack button that shows a value (level, shots left); not a button.</summary>
        public static Text Badge(RectTransform root, CandyLook look, int fontSize)
        {
            var (face, image) = Face(root, UiSprites.ButtonFace(look.Pack), ButtonUnits);
            image.raycastTarget = false;
            return PieceLabel(face, root.name, look, fontSize, 28);
        }

        /// <summary>The cream pack panel with the yellow bow across its top edge holding the title; returns the title.</summary>
        public static Text RibbonPanel(RectTransform panel, string ribbon)
        {
            var image = Sliced(panel.gameObject, UiSprites.PanelCream, PanelUnits);
            image.raycastTarget = true;

            var band = UiSceneParts.Rect("Ribbon", panel, new Vector2(-RibbonOverhang, 1f), new Vector2(1f + RibbonOverhang, 1f),
                new Vector2(0f, -RibbonHeight / 2f), new Vector2(0f, RibbonHeight / 2f));
            Sliced(band.gameObject, UiSprites.HeaderBow, RibbonSpriteHeight / RibbonHeight).raycastTarget = false;
            var title = PieceLabel(band, ribbon, CandyLook.Yellow, 64, 32);
            title.rectTransform.offsetMin = new Vector2(LeadingIconWidth, LabelBottom);
            title.rectTransform.offsetMax = new Vector2(-LeadingIconWidth, -LabelTop);
            title.text = ribbon;
            return title;
        }

        /// <summary>A cream pack row card (a list row is built on it); the image is the button's graphic.</summary>
        public static Image Card(RectTransform card) => Sliced(card.gameObject, UiSprites.CardCream, CardUnits);

        /// <summary>The pack's dark bar on `bar` with a yellow "Fill" child half full; set the fill's anchorMax.x to show progress.</summary>
        public static RectTransform Bar(RectTransform bar)
        {
            Sliced(bar.gameObject, UiSprites.BarBase, BarUnits).raycastTarget = false;
            var fill = UiSceneParts.Rect("Fill", bar, Vector2.zero, new Vector2(0.5f, 1f), Vector2.one * BarInset, -Vector2.one * BarInset);
            Sliced(fill.gameObject, UiSprites.BarFill, BarUnits).raycastTarget = false;
            return fill;
        }

        /// <summary>An icon centred in a badge's face, for a badge that shows a glyph instead of its label.</summary>
        public static Image BadgeIcon(Text label, Sprite icon)
        {
            var face = (RectTransform)label.transform.parent;
            var glyph = UiSceneParts.Rect("Icon", face, new Vector2(0.15f, 0.2f), new Vector2(0.85f, 0.85f), Vector2.zero, Vector2.zero);
            return Glyph(glyph, icon);
        }

        /// <summary>An icon at the left of a button's label; the label moves right to make room.</summary>
        public static void LeadingIcon(Text label, Sprite icon)
        {
            var face = (RectTransform)label.transform.parent;
            var glyph = UiSceneParts.Rect("Icon", face, new Vector2(0f, 0.2f), new Vector2(0f, 0.8f), Vector2.zero, Vector2.zero);
            glyph.sizeDelta = new Vector2(LeadingIconWidth, glyph.sizeDelta.y);
            glyph.anchoredPosition = new Vector2(LeadingIconInset + LeadingIconWidth / 2f, 0f);
            Glyph(glyph, icon);
            label.rectTransform.offsetMin += new Vector2(LeadingIconInset + LeadingIconWidth, 0f);
        }

        /// <summary>An icon at the right of a button's label; the label moves left to make room.</summary>
        public static Image TrailingIcon(Text label, Sprite icon)
        {
            var face = (RectTransform)label.transform.parent;
            var glyph = UiSceneParts.Rect("Icon", face, new Vector2(1f, 0.2f), new Vector2(1f, 0.8f), Vector2.zero, Vector2.zero);
            glyph.sizeDelta = new Vector2(LeadingIconWidth, glyph.sizeDelta.y);
            glyph.anchoredPosition = new Vector2(-(LeadingIconInset + LeadingIconWidth / 2f), 0f);
            label.rectTransform.offsetMax -= new Vector2(LeadingIconInset + LeadingIconWidth, 0f);
            return Glyph(glyph, icon);
        }

        private static Image Glyph(RectTransform glyph, Sprite icon)
        {
            var image = glyph.gameObject.AddComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static (RectTransform face, Image image) Face(RectTransform root, Sprite sprite, float units)
        {
            var face = UiSceneParts.Rect("Face", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return (face, Sliced(face.gameObject, sprite, units));
        }

        private static Image Sliced(GameObject target, Sprite sprite, float units)
        {
            var image = target.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = units;
            return image;
        }

        private static Text PieceLabel(RectTransform face, string text, CandyLook look, int fontSize, int minSize)
        {
            var label = UiSceneParts.Label("Label", face, text, fontSize, TextAnchor.MiddleCenter);
            UiSceneParts.Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(LabelSide, LabelBottom), new Vector2(-LabelSide, -LabelTop));
            // White text vanishes on the cream button, so cream pieces take dark ink with a light edge.
            bool isCream = look.Pack == PackColour.Cream;
            label.color = isCream ? Ink : Color.white;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minSize;
            label.resizeTextMaxSize = fontSize;
            label.raycastTarget = false;
            Outline(label, isCream ? look.Top : look.Rim, TextStroke);
            return label;
        }

        private static Button Pressable(RectTransform root, RectTransform face, Image faceImage)
        {
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = faceImage;
            var press = root.gameObject.AddComponent<ButtonPress>();
            PrototypeSceneBuilder.SetReference(press, "face", face);
            return button;
        }

        /// <summary>A switch on the right of a settings row: a green pack track (cream when off) with the white pack knob.</summary>
        public static Toggle Switch(RectTransform row)
        {
            var track = UiSceneParts.Rect("Track", row, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-170f, -42f), new Vector2(-10f, 42f));
            var trackImage = Sliced(track.gameObject, UiSprites.SwitchTrackOn, TrackUnits);
            var knob = UiSceneParts.Rect("Knob", track, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, -34f), new Vector2(-8f, 34f));
            var knobImage = knob.gameObject.AddComponent<Image>();
            knobImage.sprite = UiSprites.SwitchKnob;
            knobImage.preserveAspect = true;

            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = trackImage;
            toggle.transition = Selectable.Transition.None;
            toggle.isOn = true;
            var view = row.gameObject.AddComponent<SwitchView>();
            PrototypeSceneBuilder.SetReference(view, "toggle", toggle);
            PrototypeSceneBuilder.SetReference(view, "track", trackImage);
            PrototypeSceneBuilder.SetReference(view, "knob", knob);
            PrototypeSceneBuilder.SetReference(view, "onSprite", UiSprites.SwitchTrackOn);
            PrototypeSceneBuilder.SetReference(view, "offSprite", UiSprites.SwitchTrackOff);
            return toggle;
        }

        public static void Outline(Text text, Color color, float width)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(width, -width);
        }

        /// <summary>A yellow title with a brown stroke and a short drop, readable over the room.</summary>
        public static void Title(Text text)
        {
            text.color = CandyLook.Yellow.Top;
            Outline(text, TitleInk, TitleStroke);
            var drop = text.gameObject.AddComponent<Shadow>();
            drop.effectColor = TitleInk;
            drop.effectDistance = new Vector2(0f, -TitleDrop);
        }
    }
}
