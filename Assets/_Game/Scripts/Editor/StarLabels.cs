using Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Puts the drawn star (UiSprites.IconStar) beside a number label. The UI font has no star glyph, so the star is an
    /// icon in a row with the text, not a character in it; StarMark hides it while the text has no number.
    /// </summary>
    internal static class StarLabels
    {
        private static readonly Color StarGold = new Color(1f, 0.8f, 0.2f, 1f);
        private const float OutlineDistance = 2f;
        private const float Gap = 6f;

        /// <summary>
        /// Wraps `label` in a row that takes its place. `isTight` keeps the star hugging the text (centred or at the
        /// label's side); otherwise the text fills the row and the star stays at the far end.
        /// </summary>
        public static void Beside(Text label, bool starFirst, float starSize, bool isTight)
        {
            var rect = label.rectTransform;
            var parent = rect.parent;
            var row = UiSceneParts.Rect($"{label.name} Row", parent, rect.anchorMin, rect.anchorMax, rect.offsetMin, rect.offsetMax);
            row.SetSiblingIndex(rect.GetSiblingIndex());
            rect.SetParent(row, false);
            UiSceneParts.Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = SideOf(label.alignment);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.spacing = Gap;

            var star = UiSceneParts.Rect("Star", row, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = star.gameObject.AddComponent<Image>();
            image.sprite = UiSprites.IconStar;
            image.color = StarGold;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var outline = star.gameObject.AddComponent<Outline>();
            outline.effectColor = UiStyle.Ink;
            outline.effectDistance = new Vector2(OutlineDistance, -OutlineDistance);
            var size = star.gameObject.AddComponent<LayoutElement>();
            size.preferredWidth = starSize;
            size.preferredHeight = starSize;
            if (!isTight) label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            if (starFirst) star.SetSiblingIndex(0);

            var mark = label.gameObject.AddComponent<StarMark>();
            var so = new SerializedObject(mark);
            so.FindProperty("text").objectReferenceValue = label;
            so.FindProperty("star").objectReferenceValue = star.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextAnchor SideOf(TextAnchor alignment)
        {
            switch (alignment)
            {
                case TextAnchor.UpperLeft: case TextAnchor.MiddleLeft: case TextAnchor.LowerLeft: return TextAnchor.MiddleLeft;
                case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: return TextAnchor.MiddleRight;
                default: return TextAnchor.MiddleCenter;
            }
        }
    }
}
