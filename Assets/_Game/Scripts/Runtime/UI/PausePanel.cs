using System;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Pause and settings (spec §7): sound, music and vibration toggles, resume, restart, home, and restore purchases and
    /// the privacy policy as text links at the foot. Opened from home it is plain settings: no restart or home, Resume
    /// reads Close, and the panel is shorter.
    /// </summary>
    public sealed class PausePanel : MonoBehaviour
    {
        /// <summary>Panel heights in reference px, sized to the rows each mode shows.</summary>
        public const float InGameHeight = 1150f;
        public const float SettingsHeight = 880f;
        /// <summary>Added when the Privacy choices link shows (a second links row): Apple's 44 pt tap height.</summary>
        public const float PrivacyChoicesHeight = 110f;

        [SerializeField] private RectTransform panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private Text soundLabel;
        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Text musicLabel;
        [SerializeField] private Toggle hapticsToggle;
        [SerializeField] private Text hapticsLabel;
        [SerializeField] private Toggle remindersToggle;
        [SerializeField] private Text remindersLabel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Text resumeLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Text restartLabel;
        [SerializeField] private Button homeButton;
        [SerializeField] private Text homeLabel;
        [SerializeField] private Button restoreButton;
        [SerializeField] private Text restoreLabel;
        [SerializeField] private Button privacyButton;
        [SerializeField] private Text privacyLabel;
        [SerializeField] private Button privacyChoicesButton;
        [SerializeField] private Text privacyChoicesLabel;
        [SerializeField] private Text messageText;

        private UiStrings strings;

        /// <summary>A null onRestore hides Restore (purchases off); a null onPrivacy hides the privacy button (no policy URL yet).</summary>
        public void Bind(UiStrings uiStrings, Action<bool> onSound, Action<bool> onMusic, Action<bool> onHaptics,
            Action onResume, Action onRestart, Action onHome, Action onRestore, Action onPrivacy, Action onPrivacyChoices,
            Action<bool> onReminders)
        {
            strings = uiStrings;
            soundLabel.text = strings.sound;
            musicLabel.text = strings.music;
            hapticsLabel.text = strings.haptics;
            remindersLabel.text = strings.reminders;
            restartLabel.text = strings.restart;
            homeLabel.text = strings.home;
            restoreLabel.text = strings.restore;
            privacyLabel.text = strings.privacy;
            privacyChoicesLabel.text = strings.privacyChoices;
            Listen(privacyChoicesButton, onPrivacyChoices);
            Listen(soundToggle, onSound);
            Listen(musicToggle, onMusic);
            Listen(hapticsToggle, onHaptics);
            Listen(remindersToggle, onReminders);
            Listen(resumeButton, onResume);
            Listen(restartButton, onRestart);
            Listen(homeButton, onHome);
            restoreButton.gameObject.SetActive(onRestore != null);
            if (onRestore != null) Listen(restoreButton, onRestore);
            privacyButton.gameObject.SetActive(onPrivacy != null);
            if (onPrivacy != null) Listen(privacyButton, onPrivacy);
            // Built as the two halves of the links row; a link shown alone takes the whole row so it sits centred.
            var restoreRow = (RectTransform)restoreButton.transform;
            restoreRow.anchorMax = new Vector2(onPrivacy != null ? 0.5f : 1f, restoreRow.anchorMax.y);
            var privacyRow = (RectTransform)privacyButton.transform;
            privacyRow.anchorMin = new Vector2(onRestore != null ? 0.5f : 0f, privacyRow.anchorMin.y);
        }

        /// <summary>showPrivacyChoices: the ad SDK says this player may change their consent (GDPR regions).</summary>
        public void Show(bool inGame, SaveData settings, bool showPrivacyChoices)
        {
            titleText.text = inGame ? strings.paused : strings.settings;
            resumeLabel.text = inGame ? strings.resume : strings.close;
            restartButton.gameObject.SetActive(inGame);
            homeButton.gameObject.SetActive(inGame);
            privacyChoicesButton.gameObject.SetActive(showPrivacyChoices);
            float height = (inGame ? InGameHeight : SettingsHeight) + (showPrivacyChoices ? PrivacyChoicesHeight : 0f);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, height);
            soundToggle.SetIsOnWithoutNotify(settings.sound);
            musicToggle.SetIsOnWithoutNotify(settings.music);
            hapticsToggle.SetIsOnWithoutNotify(settings.haptics);
            remindersToggle.SetIsOnWithoutNotify(settings.reminders);
            messageText.text = "";
            gameObject.SetActive(true);
        }

        /// <summary>What the Reminders switch shows, overriding the saved choice (off while the phone blocks notifications).</summary>
        public void SetRemindersShown(bool on) => remindersToggle.SetIsOnWithoutNotify(on);

        public void ShowMessage(string message) => messageText.text = message;

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The phone's Back: the same as tapping Resume (Close, in settings).</summary>
        public void GoBack() => resumeButton.onClick.Invoke();

        private static void Listen(Button button, Action onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick());
        }

        private static void Listen(Toggle toggle, Action<bool> onChange)
        {
            toggle.onValueChanged.RemoveAllListeners();
            toggle.onValueChanged.AddListener(on => onChange(on));
        }
    }
}
