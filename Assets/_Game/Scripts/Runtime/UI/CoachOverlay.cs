using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The first-play guide: the room dims around the slingshot, a ring pulses on the pouch, and a finger pulls a ghost
    /// ball back and lets go; the ball arcs the other way onto the desk (CoachTimeline), under a "Pull back, let go!" card.
    /// Nothing on it takes a tap. It fades out while the player holds a pull and back in if they let go without firing.
    /// </summary>
    public sealed class CoachOverlay : MonoBehaviour
    {
        [SerializeField] private Transform pouch;
        [SerializeField] private Camera cam;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform spotlight;
        [SerializeField] private RectTransform ring;
        [SerializeField] private Image ringImage;
        [SerializeField] private RectTransform finger;
        [SerializeField] private CanvasGroup fingerGroup;
        [SerializeField] private RectTransform ball;
        [SerializeField] private CanvasGroup ballGroup;
        [SerializeField] private RectTransform[] trail;
        [SerializeField] private Text title;
        [SerializeField] private Text hint;
        [Tooltip("The demo pull, in screen heights: down and a little left, so the ball flies up and to the right.")]
        [SerializeField] private Vector2 demoPull = new Vector2(-0.07f, -0.19f);
        [Tooltip("Where the ghost ball lands, in screen heights from the pouch.")]
        [SerializeField] private Vector2 landing = new Vector2(0.06f, 0.3f);
        [Tooltip("How high the arc bows above the straight line, in screen heights.")]
        [SerializeField] private float arcHeight = 0.12f;
        [SerializeField] private float ballEndScale = 0.5f;
        [SerializeField] private float ringPulseSeconds = 1.2f;
        [SerializeField] private float ringPulseScale = 0.35f;
        [SerializeField] private float fadeSeconds = 0.2f;

        private float shownAt;
        private bool isHeld;

        public bool IsShown => gameObject.activeSelf;

        public void Show(string titleText, string hintText)
        {
            title.text = titleText;
            hint.text = hintText;
            if (IsShown) return;
            shownAt = Time.unscaledTime;
            isHeld = false;
            group.alpha = 0f;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>True while the player holds a pull: the guide steps aside so they see their own shot.</summary>
        public void SetHeld(bool held) => isHeld = held;

        private void Update()
        {
            float step = fadeSeconds > 0f ? Time.unscaledDeltaTime / fadeSeconds : 1f;
            group.alpha = Mathf.MoveTowards(group.alpha, isHeld ? 0f : 1f, step);
            Pose(Time.unscaledTime - shownAt);
        }

        /// <summary>
        /// Places everything for `t` seconds into the guide (the snapshot tool freezes it mid-demo). Positions are worked
        /// in screen heights from the bottom-left and set as anchors, so they hold at any canvas size.
        /// </summary>
        public void Pose(float t)
        {
            if (pouch == null || cam == null) return;
            float aspect = cam.aspect;
            Vector2 viewport = cam.WorldToViewportPoint(pouch.position);
            var origin = new Vector2(viewport.x * aspect, viewport.y);

            Place(spotlight, origin, aspect);
            Place(ring, origin, aspect);
            float beat = Mathf.Repeat(t, ringPulseSeconds) / ringPulseSeconds;
            ring.localScale = Vector3.one * (1f + ringPulseScale * beat);
            var ringColor = ringImage.color;
            ringColor.a = 1f - beat;
            ringImage.color = ringColor;

            var pose = CoachTimeline.At(t);
            Place(finger, origin + demoPull * pose.Pull01, aspect);
            finger.localScale = Vector3.one * pose.FingerScale;
            fingerGroup.alpha = pose.FingerAlpha;

            // Pulled back under the finger, then let go: it flies from there, the other way, onto the desk.
            Vector2 from = origin + demoPull;
            Vector2 to = origin + landing;
            Place(ball, pose.Flight01 > 0f ? CoachTimeline.Arc(from, to, arcHeight, pose.Flight01) : origin + demoPull * pose.Pull01, aspect);
            ball.localScale = Vector3.one * Mathf.Lerp(1f, ballEndScale, pose.Flight01);
            ballGroup.alpha = pose.BallAlpha;
            PlaceTrail(from, to, aspect, pose);
        }

        /// <summary>Dots along the arc behind the ball, each showing once the ball has passed it.</summary>
        private void PlaceTrail(Vector2 from, Vector2 to, float aspect, CoachPose pose)
        {
            for (int i = 0; i < trail.Length; i++)
            {
                float s = (i + 1f) / (trail.Length + 1f);
                Place(trail[i], CoachTimeline.Arc(from, to, arcHeight, s), aspect);
                trail[i].localScale = Vector3.one * Mathf.Lerp(1f, ballEndScale, s);
                bool passed = pose.BallAlpha > 0f && pose.Flight01 >= s;
                trail[i].gameObject.SetActive(passed);
            }
        }

        /// <summary>Pins a rect's pivot to a point given in screen heights from the bottom-left.</summary>
        private static void Place(RectTransform rect, Vector2 point, float aspect)
        {
            var anchor = new Vector2(point.x / aspect, point.y);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero;
        }
    }
}
