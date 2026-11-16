using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// A cream cover that is opaque on the frame a screen or level appears and fades out over a few tenths of a
    /// second, so a cut reads as a transition. Never a raycast target; disables itself once clear. Unscaled time.
    /// </summary>
    public sealed class ScreenFade : MonoBehaviour
    {
        [SerializeField] private Image cover;

        private float seconds;
        private float elapsed;

        public bool IsFading => gameObject.activeSelf;

        /// <summary>Opaque now, clear after `fadeSeconds`. Outside play mode (snapshots) it does nothing.</summary>
        public void FlashIn(float fadeSeconds)
        {
            if (!Application.isPlaying) return;
            seconds = fadeSeconds;
            elapsed = 0f;
            SetAlpha(Alpha(0f, seconds));
            gameObject.SetActive(true);
        }

        /// <summary>The cover's alpha `elapsed` seconds into a fade of `seconds`; a zero-length fade is already clear.</summary>
        public static float Alpha(float elapsed, float seconds) => seconds <= 0f ? 0f : 1f - Mathf.Clamp01(elapsed / seconds);

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            float alpha = Alpha(elapsed, seconds);
            SetAlpha(alpha);
            if (alpha <= 0f) gameObject.SetActive(false);
        }

        private void SetAlpha(float alpha)
        {
            var color = cover.color;
            color.a = alpha;
            cover.color = color;
        }
    }
}
