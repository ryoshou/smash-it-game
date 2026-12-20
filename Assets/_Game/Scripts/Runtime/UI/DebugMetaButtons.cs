using Game.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Playtest-only buttons on the hidden debug panel: wipe the save, take the test ads offline, jump to the next room,
    /// let this development build send to Firebase (from the next launch), report a test crash, add or reset stars, unlock the Closet and schedule a reminder in 10 s.
    /// </summary>
    public sealed class DebugMetaButtons : MonoBehaviour
    {
        [SerializeField] private AppController app;
        [SerializeField] private SimulatedAdService ads;
        [SerializeField] private Button resetSaveButton;
        [SerializeField] private Button adsOfflineButton;
        [SerializeField] private Text adsOfflineLabel;
        [SerializeField] private Button nextRoomButton;
        [SerializeField] private Button firebaseButton;
        [SerializeField] private Text firebaseLabel;
        [SerializeField] private Button testCrashButton;
        [SerializeField] private Button unlockSetsButton;
        [SerializeField] private Button playSetButton;
        [SerializeField] private Button addStarsButton;
        [SerializeField] private Button resetStarsButton;
        [SerializeField] private Button unlockClosetButton;
        [SerializeField] private Button testReminderButton;

        private void Awake()
        {
            resetSaveButton.onClick.AddListener(app.ResetSave);
            adsOfflineButton.onClick.AddListener(ToggleAdsOffline);
            nextRoomButton.onClick.AddListener(app.JumpToNextRoom);
            firebaseButton.onClick.AddListener(ToggleFirebase);
            testCrashButton.onClick.AddListener(app.TestCrash);
            unlockSetsButton.onClick.AddListener(app.UnlockBonusSets);
            playSetButton.onClick.AddListener(app.PlayFirstSet);
            addStarsButton.onClick.AddListener(app.DebugAddStars);
            resetStarsButton.onClick.AddListener(app.DebugResetStars);
            unlockClosetButton.onClick.AddListener(app.DebugUnlockCloset);
            testReminderButton.onClick.AddListener(app.DebugTestReminder);
            RefreshLabel();
        }

        private void ToggleFirebase()
        {
            FirebaseDevSwitch.Toggle();
            RefreshLabel();
        }

        private void ToggleAdsOffline()
        {
            ads.Offline = !ads.Offline;
            RefreshLabel();
        }

        private void RefreshLabel()
        {
            adsOfflineLabel.text = ads.Offline ? "Ads: offline" : "Ads: online";
            firebaseLabel.text = FirebaseDevSwitch.IsOn ? "Firebase: on*" : "Firebase: off*"; // * from the next launch
        }
    }
}
