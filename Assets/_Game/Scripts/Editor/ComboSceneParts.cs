using Game.Juice;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>The chain combo's "×N" labels (honest-stacks spec §4): a small pool on the main canvas, hidden until a chain.</summary>
    internal static class ComboSceneParts
    {
        private const int Labels = 4;
        private const int FontSize = 76;
        private static readonly Vector2 LabelSize = new Vector2(320f, 120f);

        public static ComboFeedback Build(GameObject juiceObject, Transform canvas, Camera camera)
        {
            var combo = juiceObject.AddComponent<ComboFeedback>();
            var root = UiSceneParts.Rect("Combo", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var labels = new Text[Labels];
            for (int i = 0; i < Labels; i++)
            {
                var label = UiSceneParts.Label($"Chain {i}", root, "×2", FontSize, TextAnchor.MiddleCenter);
                label.fontStyle = FontStyle.Bold;
                label.color = UiStyle.Coral;
                label.rectTransform.sizeDelta = LabelSize;
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = UiStyle.Paper;
                outline.effectDistance = new Vector2(4f, -4f);
                label.gameObject.SetActive(false);
                labels[i] = label;
            }
            UiSceneParts.SetArray(combo, "labels", labels);
            PrototypeSceneBuilder.SetReference(combo, "cam", camera);
            return combo;
        }
    }
}
