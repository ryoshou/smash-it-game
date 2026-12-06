using Game.Monetization;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Playtest-only buttons on the hidden debug panel: wipe the save, take the test ads offline, jump to the next room,
    /// let this development build send to Firebase (from the next launch), and report a test crash.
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

        private void Awake()
        {
            resetSaveButton.onClick.AddListener(app.ResetSave);
            adsOfflineButton.onClick.AddListener(ToggleAdsOffline);
            nextRoomButton.onClick.AddListener(app.JumpToNextRoom);
            firebaseButton.onClick.AddListener(ToggleFirebase);
            testCrashButton.onClick.AddListener(app.TestCrash);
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
