using System;
using Game.Levels;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The win and lose screens: a title, a main button, a second row (the "new thing to knock over" bar on a win,
    /// spec §4.5; Retry on a loss) and round Home and Replay buttons under them, so neither screen is a dead end.
    /// The first tap on any button locks them all until the panel is shown again, so a double tap acts once.
    /// </summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        private const float NextIconTurn = -90f;

        [SerializeField] private Text title;
        [SerializeField] private Button primary;
        [SerializeField] private Text primaryLabel;
        [SerializeField] private Image trailingIcon;
        [SerializeField] private Sprite nextSprite;
        [SerializeField] private Sprite adSprite;
        [SerializeField] private Button secondary;
        [SerializeField] private Text secondaryLabel;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button replayButton;
        [SerializeField] private GameObject revealRoot;
        [SerializeField] private Text revealText;
        [SerializeField] private RectTransform revealFill;
        [SerializeField] private GameObject sunburst;
        [SerializeField] private StarsRow starsRow;
        [SerializeField] private Button doubleButton;
        [SerializeField] private Text doubleLabel;
        [Tooltip("The card, and the rows under the stars band; a loss has no stars, so the band is given back.")]
        [SerializeField] private RectTransform card;
        [SerializeField] private RectTransform[] rowsBelowStars = new RectTransform[0];
        [SerializeField] private float starsBandHeight;
        [Tooltip("The part of the stars band the double button uses; a win with no offer gives it back.")]
        [SerializeField] private float doubleBandHeight;

        private UiStrings strings;
        private bool isLocked;
        private bool isDoubleBusy;
        private bool isLoss;
        private float reclaimed;
        private bool hasLayout;
        private float labelRightWithIcon;
        private float homeXBesideReplay;

        public void Bind(UiStrings uiStrings, float fillSeconds)
        {
            strings = uiStrings;
            starsRow.Bind(uiStrings, fillSeconds);
        }

        /// <summary>A win: the title and the main button's label come from the app (a plain win or a room cleared); the
        /// stars row shows what the win earned.</summary>
        public void ShowWin(string winTitle, string nextLabel, Reveal reveal, WinResult stars, string nextName, Action onNext,
            Action onReplay, Action onHome)
        {
            CacheLayout();
            sunburst.SetActive(true);
            starsRow.gameObject.SetActive(true);
            isLoss = false;
            HideDoubleOffer();
            title.text = winTitle;
            SetButton(primary, primaryLabel, nextLabel, onNext);
            ShowTrailingIcon(nextSprite);
            SetButton(secondary, secondaryLabel, null, null);
            SetButton(replayButton, onReplay);
            SetButton(homeButton, onHome);
            HomeRect.anchoredPosition = new Vector2(homeXBesideReplay, HomeRect.anchoredPosition.y);
            revealRoot.SetActive(reveal.HasNext);
            if (reveal.HasNext)
            {
                revealText.text = string.Format(strings.revealFormat, nextName);
                revealFill.anchorMax = new Vector2(Mathf.Clamp01(reveal.Progress01), 1f);
            }
            Open();
            starsRow.Show(stars.Stars, stars.Added, stars.Balance);
        }

        /// <summary>A loss: "Watch for +3 shots" (when an ad is ready), Retry, and Home; Replay is
        /// hidden since Retry replays.</summary>
        public void ShowLose(bool offerContinue, Action onContinue, Action onRetry, Action onHome)
        {
            CacheLayout();
            sunburst.SetActive(false);
            starsRow.gameObject.SetActive(false);
            isLoss = true;
            HideDoubleOffer();
            title.text = strings.loseTitle;
            SetButton(primary, primaryLabel, offerContinue ? strings.continueAd : null, offerContinue ? onContinue : null);
            ShowTrailingIcon(offerContinue ? adSprite : null);
            SetButton(secondary, secondaryLabel, strings.retry, onRetry);
            SetButton(replayButton, null);
            SetButton(homeButton, onHome);
            HomeRect.anchoredPosition = new Vector2(0f, HomeRect.anchoredPosition.y);
            revealRoot.SetActive(false);
            Open();
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The phone's Back: the same as tapping Home.</summary>
        public void GoBack() => homeButton.onClick.Invoke();

        /// <summary>The "watch an ad to double these stars" button on a win. One tap at a time: it stays busy until the
        /// offer is shown again or hidden.</summary>
        public void ShowDoubleOffer(int added, Action onWatch)
        {
            isDoubleBusy = false;
            Reclaim(isLoss ? starsBandHeight : 0f);
            doubleLabel.text = string.Format(strings.doubleStarsFormat, added * 2);
            doubleButton.onClick.RemoveAllListeners();
            doubleButton.onClick.AddListener(() =>
            {
                if (isLocked || isDoubleBusy) return;
                isDoubleBusy = true;
                onWatch();
            });
            doubleButton.gameObject.SetActive(true);
        }

        public void HideDoubleOffer()
        {
            doubleButton.gameObject.SetActive(false);
            Reclaim(isLoss ? starsBandHeight : doubleBandHeight);
        }

        /// <summary>After the stars were doubled: the row shows the new total added and balance.</summary>
        public void ShowDoubled(int added, int balance) => starsRow.SetTotals(added, balance);

        /// <summary>
        /// Gives back the part of the stars band that is not in use: a loss shows no stars (the whole band), a win with no
        /// double offer shows no button (its part). The card's top comes down by the amount and the rows under it go up by
        /// the same, so they stay where they are. Idempotent: it moves by the difference from what is already given back.
        /// </summary>
        private void Reclaim(float target)
        {
            float delta = target - reclaimed;
            if (Mathf.Approximately(delta, 0f)) return;
            reclaimed = target;
            card.offsetMax += new Vector2(0f, -delta);
            foreach (var row in rowsBelowStars) row.anchoredPosition += new Vector2(0f, delta);
        }

        private RectTransform HomeRect => (RectTransform)homeButton.transform;

        /// <summary>As built: the label's right inset with the arrow showing, and Home's spot beside Replay.</summary>
        private void CacheLayout()
        {
            if (hasLayout) return;
            hasLayout = true;
            labelRightWithIcon = primaryLabel.rectTransform.offsetMax.x;
            homeXBesideReplay = HomeRect.anchoredPosition.x;
        }

        /// <summary>An icon after the main label (Next's arrow, the ad's bolt), with the label narrowed to leave it room;
        /// null hides it and centres the label. The pack's arrow points up, so only it is turned to point right.</summary>
        private void ShowTrailingIcon(Sprite icon)
        {
            bool on = icon != null;
            trailingIcon.gameObject.SetActive(on);
            if (on) trailingIcon.sprite = icon;
            trailingIcon.rectTransform.localEulerAngles = new Vector3(0f, 0f, icon == nextSprite ? NextIconTurn : 0f);
            var rect = primaryLabel.rectTransform;
            rect.offsetMax = new Vector2(on ? labelRightWithIcon : -rect.offsetMin.x, rect.offsetMax.y);
        }

        private void Open()
        {
            isLocked = false;
            gameObject.SetActive(true);
        }

        /// <summary>A null label hides the button.</summary>
        private void SetButton(Button button, Text label, string text, Action onClick)
        {
            SetButton(button, text != null ? onClick : null);
            if (text != null) label.text = text;
        }

        /// <summary>A null action hides the button.</summary>
        private void SetButton(Button button, Action onClick)
        {
            button.onClick.RemoveAllListeners();
            button.gameObject.SetActive(onClick != null);
            if (onClick == null) return;
            button.onClick.AddListener(() =>
            {
                if (isLocked) return;
                isLocked = true;
                onClick();
            });
        }
    }
}
