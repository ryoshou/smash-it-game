using System.Collections;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The win panel's stars: three stars that fill in one by one (every starFillSeconds, unscaled so slow-mo never
    /// stalls it), what the win added to the balance, and the balance. A fill time of 0 shows them all at once.
    /// </summary>
    public sealed class StarsRow : MonoBehaviour
    {
        [SerializeField] private Image[] stars = new Image[0];
        [SerializeField] private Text addedText;
        [SerializeField] private Text balanceText;
        [SerializeField] private Color filledColor = new Color(1f, 0.8f, 0.2f, 1f);
        [SerializeField] private Color emptyColor = new Color(0.35f, 0.25f, 0.2f, 0.35f);

        private UiStrings strings;
        private float fillSeconds;
        private Coroutine filling;

        public void Bind(UiStrings uiStrings, float starFillSeconds)
        {
            strings = uiStrings;
            fillSeconds = starFillSeconds;
        }

        /// <summary>Shows the earned stars (1–3) filling in, then what they added and the balance.</summary>
        public void Show(int earned, int added, int balance)
        {
            if (filling != null) StopCoroutine(filling);
            foreach (var star in stars) star.color = emptyColor;
            addedText.text = added > 0 ? string.Format(strings.starsAddedFormat, added) : "";
            balanceText.text = string.Format(strings.starBalanceFormat, balance);
            if (fillSeconds <= 0f) FillTo(earned);
            else filling = StartCoroutine(Fill(earned));
        }

        /// <summary>The win's added stars and the balance changed after the filling (doubled): text only.</summary>
        public void SetTotals(int added, int balance)
        {
            addedText.text = added > 0 ? string.Format(strings.starsAddedFormat, added) : "";
            balanceText.text = string.Format(strings.starBalanceFormat, balance);
        }

        private IEnumerator Fill(int earned)
        {
            for (int i = 0; i < earned && i < stars.Length; i++)
            {
                yield return new WaitForSecondsRealtime(fillSeconds);
                stars[i].color = filledColor;
            }
            filling = null;
        }

        private void FillTo(int earned)
        {
            for (int i = 0; i < earned && i < stars.Length; i++) stars[i].color = filledColor;
        }

        private void OnDisable() => filling = null;
    }
}
