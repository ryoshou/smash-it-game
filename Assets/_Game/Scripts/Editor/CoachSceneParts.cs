using Game.Core;
using Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Game.Editor.UiSceneParts;

namespace Game.Editor
{
    /// <summary>
    /// The first-play guide on the main canvas: a dim with a spotlight hole and a pulsing ring over the pouch, a finger
    /// and a ghost of the real yarn ball with a trail drawn like the in-game aim line (white dots thinning toward where
    /// the ball goes), and a notebook card up top. Nothing on it takes a tap.
    /// </summary>
    public static class CoachSceneParts
    {
        private static readonly Color DimColor = new Color(0.2f, 0.08f, 0.2f, 0.58f);
        private static readonly Color RingColor = new Color(1f, 0.95f, 0.6f);
        private static readonly Color TrailColor = Color.white;  // the aim line's dots (SlingshotSceneParts PreviewDot)
        private static readonly Color FingerShadow = new Color(0.2f, 0.08f, 0.2f, 0.55f);
        private const float SpotlightSize = 360f;
        private const float DimReach = 4000f;     // the side panels run well past any screen edge
        private const float RingSize = 230f;
        private const float FingerSize = 240f;
        private static readonly Vector2 FingerTip = new Vector2(0.2f, 0.82f);  // the pointer glyph's fingertip, as a pivot
        private static readonly Vector2 ShadowOffset = new Vector2(6f, -8f);
        private const float BallSize = 84f;
        private const float TrailDotSize = 34f;    // the first dot; later ones thin like the aim line
        public const int TrailDots = 7;
        private const float CardWidth = 860f;
        private const float CardHeight = 280f;
        private const float CardCentreY = 0.76f;  // above the desk, well clear of the slingshot and the demo arc
        private const float HintInset = 40f;

        public static CoachOverlay Build(Transform canvas, Transform pouch, Camera camera)
        {
            var root = Rect("Coach", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var spotlight = BuildDim(root);
            var ring = Centred("Ring", root, RingSize, RingSize);
            var ringImage = Paint(ring, UiSprites.Ring, RingColor);

            var trail = new RectTransform[TrailDots];
            for (int i = 0; i < TrailDots; i++)
            {
                float size = TrailDotSize * TrajectoryMath.DotScale(i, TrailDots, SlingshotSceneParts.DotTipScale);
                Paint(trail[i] = Centred($"Trail {i}", root, size, size), UiSprites.Circle, TrailColor);
            }
            var ball = Centred("Ghost Ball", root, BallSize, BallSize);
            Paint(ball, AssetDatabase.LoadAssetAtPath<Sprite>(YarnBallSprite.Path), Color.white);
            var ballGroup = ball.gameObject.AddComponent<CanvasGroup>();

            var finger = Centred("Finger", root, FingerSize, FingerSize);
            finger.pivot = FingerTip;
            var shadow = Rect("Shadow", finger, Vector2.zero, Vector2.one, ShadowOffset, ShadowOffset);
            Paint(shadow, UiSprites.IconPointer, FingerShadow);
            Paint(Rect("Hand", finger, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), UiSprites.IconPointer, Color.white);
            var fingerGroup = finger.gameObject.AddComponent<CanvasGroup>();

            var (title, hint) = BuildCard(root);
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;

            var coach = root.gameObject.AddComponent<CoachOverlay>();
            PrototypeSceneBuilder.SetReference(coach, "pouch", pouch);
            PrototypeSceneBuilder.SetReference(coach, "cam", camera);
            PrototypeSceneBuilder.SetReference(coach, "group", group);
            PrototypeSceneBuilder.SetReference(coach, "spotlight", spotlight);
            PrototypeSceneBuilder.SetReference(coach, "ring", ring);
            PrototypeSceneBuilder.SetReference(coach, "ringImage", ringImage);
            PrototypeSceneBuilder.SetReference(coach, "finger", finger);
            PrototypeSceneBuilder.SetReference(coach, "fingerGroup", fingerGroup);
            PrototypeSceneBuilder.SetReference(coach, "ball", ball);
            PrototypeSceneBuilder.SetReference(coach, "ballGroup", ballGroup);
            PrototypeSceneBuilder.SetReference(coach, "title", title);
            PrototypeSceneBuilder.SetReference(coach, "hint", hint);
            SetArray(coach, "trail", trail);
            root.gameObject.SetActive(false);
            return coach;
        }

        /// <summary>The spotlight hole, with four plain panels running from its edges past the screen's.</summary>
        private static RectTransform BuildDim(RectTransform root)
        {
            var spot = Centred("Spotlight", root, SpotlightSize, SpotlightSize);
            Paint(spot, UiSprites.Spotlight, DimColor);
            Paint(Rect("Top", spot, new Vector2(0f, 1f), Vector2.one, new Vector2(-DimReach, 0f), new Vector2(DimReach, DimReach)), null, DimColor);
            Paint(Rect("Bottom", spot, Vector2.zero, new Vector2(1f, 0f), new Vector2(-DimReach, -DimReach), new Vector2(DimReach, 0f)), null, DimColor);
            Paint(Rect("Left", spot, Vector2.zero, new Vector2(0f, 1f), new Vector2(-DimReach, 0f), Vector2.zero), null, DimColor);
            Paint(Rect("Right", spot, new Vector2(1f, 0f), Vector2.one, Vector2.zero, new Vector2(DimReach, 0f)), null, DimColor);
            return spot;
        }

        private static (Text title, Text hint) BuildCard(RectTransform root)
        {
            var anchor = new Vector2(0.5f, CardCentreY);
            var card = Rect("Card", root, anchor, anchor, new Vector2(-CardWidth / 2f, -CardHeight / 2f), new Vector2(CardWidth / 2f, CardHeight / 2f));
            var title = UiStyle.Notebook(card, "Pull back, let go!");
            var hint = Label("Hint", card, "", 44, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, Vector2.zero, Vector2.one, new Vector2(HintInset, HintInset / 2f), new Vector2(-HintInset, -UiStyle.StripReach));
            return (title, hint);
        }

        private static Image Paint(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = sprite != null;
            return image;
        }
    }
}
