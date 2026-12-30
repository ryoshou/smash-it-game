using System;
using Game.Core;
using Game.Juice;
using Game.Levels;
using Game.Meta;
using Game.Monetization;
using Game.Notifications;
using Game.UI;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// Owns the app around the round (spec §7, §8, §10): screen flow, the save, settings, the result panel, ads and
    /// Remove Ads. GameBootstrap owns the round itself and only reports how it ended.
    /// </summary>
    public sealed class AppController : MonoBehaviour
    {
        [SerializeField] private GameBootstrap bootstrap;
        [SerializeField] private AppConfig config;
        [SerializeField] private UiStrings strings;
        [SerializeField] private Hud hud;
        [SerializeField] private ResultPanel resultPanel;
        [SerializeField] private SplashScreen splash;
        [SerializeField] private HomeScreen home;
        [SerializeField] private PausePanel pause;
        [SerializeField] private RoomMapPanel roomMap;
        [SerializeField] private LevelPickerPanel levelPicker;
        [SerializeField] private ClosetPanel closetPanel;
        [SerializeField] private ScreenFade fade;
        [SerializeField] private CoachOverlay coach;
        [SerializeField] private SfxPlayer sfx;
        [SerializeField] private MusicPlayer music;
        [SerializeField] private StarTable starTable;
        [SerializeField] private CosmeticCatalog cosmetics;
        [Tooltip("An IAdService, used in the editor (snapshots, tests, the bot).")]
        [SerializeField] private MonoBehaviour editorAdService;
        [Tooltip("The real ads, on device; disabled in the editor so it never asks for consent or loads.")]
        [SerializeField] private AdMobAdService deviceAdService;
        [Tooltip("An IPurchaseService.")]
        [SerializeField] private MonoBehaviour purchaseService;
        [Tooltip("An IAnalytics that only logs, used in the editor.")]
        [SerializeField] private MonoBehaviour editorAnalytics;
        [Tooltip("Firebase, on device; disabled in the editor.")]
        [SerializeField] private FirebaseAnalyticsService deviceAnalytics;

        private IAdService ads;
        private IPurchaseService store;
        private IAnalytics analytics;
        private int shotsThisAttempt;
        private Profile profile;
        private SetPlay setPlay;
        private WinStars winStars;
        private ClosetFlow closet;
        private ReminderScheduler reminders;
        private readonly PickerReplay replay = new PickerReplay();
        private bool unlockAllSets;
        private AppFlow flow;
        private BackNavigation back;
        private AdPacing pacing;
        private float splashEndsAt;
        private Func<float> clock = () => Time.unscaledTime;
        private bool hasStoppedTime;
        private bool isWinPanelDue;
        private float winPanelAt;

        public AppScreen Screen => flow.Screen;

        /// <summary>Android's Back: one step back from what is on top. An ad or the permission dialog owns its own Back.</summary>
        public BackAction GoBack() =>
            IsAdShowing || reminders.IsPermissionPending ? BackAction.None : back.GoBack();

        /// <summary>Tests drive ad pacing time; the session (and the last-ad time) restarts at clock().</summary>
        public void SetClockForTest(Func<float> testClock)
        {
            clock = testClock;
            pacing = new AdPacing(config, clock());
        }

        /// <summary>Shows the worn cat and hat (the save's, read through the Closet rules). Call after any Closet change.</summary>
        public void ApplyWorn()
        {
            var cat = Closet.WornCat(profile.Data, cosmetics);
            var hat = Closet.WornHat(profile.Data, cosmetics);
            bootstrap.DressCat(cat.catSkin, hat?.hatPrefab);
        }

        /// <summary>
        /// Debug panel: wears the next cat of the catalog, owned or not (it is owned from then on in this debug save),
        /// keeps the worn hat, and returns the cat's skin name.
        /// </summary>
        public string DebugNextCat()
        {
            var cats = Array.FindAll(cosmetics.items, item => item != null && item.kind == CosmeticKind.Cat);
            int worn = Array.IndexOf(cats, Closet.WornCat(profile.Data, cosmetics));
            var next = cats[CatChoice.Next(Mathf.Max(worn, 0), cats.Length)];
            if (Array.IndexOf(profile.Data.owned, next.id) < 0)
            {
                Array.Resize(ref profile.Data.owned, profile.Data.owned.Length + 1);
                profile.Data.owned[profile.Data.owned.Length - 1] = next.id;
            }
            profile.WearItem(next);
            ApplyWorn();
            return next.catSkin;
        }

        /// <summary>Debug panel: +100 stars.</summary>
        public void DebugAddStars() => profile.AddStars(DebugStarGrant);

        /// <summary>Debug panel: zero the balance and every level's best.</summary>
        public void DebugResetStars() => profile.ResetStars();

        /// <summary>Debug panel: own every Closet item (free), then show the worn cat and hat.</summary>
        public void DebugUnlockCloset()
        {
            profile.OwnAll(Array.ConvertAll(cosmetics.items, item => item?.id));
            ApplyWorn();
        }

        /// <summary>Debug panel: one reminder in 10 s through the real service (log only in the editor).</summary>
        public void DebugTestReminder() => reminders.ScheduleTest(DebugReminderSeconds);

        private const int DebugStarGrant = 100;
        private const int DebugReminderSeconds = 10;

        /// <summary>Debug panel: wipe the save and go back to a fresh home screen.</summary>
        public void ResetSave()
        {
            closet.Dismiss();
            profile.ResetAll();
            ApplySettings();
            ApplyWorn();
            bootstrap.LoadLevel(profile.Data.levelIndex);
            flow.GoHome();
            if (flow.Screen == AppScreen.Home) ShowHome();
        }

        /// <summary>Debug panel: play the first level of the next room (wraps to level 1), saved as the current level.</summary>
        public void JumpToNextRoom()
        {
            int next = bootstrap.Levels.NextRoomStart(bootstrap.LevelIndex);
            profile.JumpTo(next);
            resultPanel.Hide();
            replay.Clear();
            bootstrap.LoadLevel(next);
        }

        private void Awake()
        {
            ads = PickAdService();
            analytics = PickAnalytics();
            store = purchaseService as IPurchaseService;
            if (ads == null) Debug.LogError($"{nameof(AppController)} has no {nameof(IAdService)} for this platform.", this);
            if (store == null) Debug.LogError($"{nameof(AppController)}.{nameof(purchaseService)} is not an {nameof(IPurchaseService)}.", this);
            if (analytics == null) Debug.LogError($"{nameof(AppController)} has no {nameof(IAnalytics)} for this platform.", this);
            if (ads != null) ads.ConsentResolved += OnConsentResolved;

            profile = new Profile(new PlayerPrefsSaveStore());
            setPlay = new SetPlay(bootstrap, profile);
            winStars = new WinStars(starTable, profile);
            closet = new ClosetFlow(profile, cosmetics, strings, closetPanel,
                (cat, hat) => bootstrap.DressCat(cat.catSkin, hat?.hatPrefab), Report, () => ShowHome());
            reminders = new ReminderScheduler(NotificationServices.Create(strings), profile, cosmetics, config, strings,
                () => DateTime.Now);
            flow = new AppFlow(!profile.Data.firstRunDone);
            pacing = new AdPacing(config, clock());
            flow.Changed += OnScreenChanged;
            back = new BackNavigation(flow, roomMap, levelPicker, pause, closetPanel, resultPanel);

            hud.Bind(strings, () => flow.Pause());
            resultPanel.Bind(strings, config.starFillSeconds);
            home.Bind(strings);
            pause.Bind(strings, SetSound, SetMusic, SetHaptics, OnResumeTapped, Restart, GoHomeTapped,
                StoreUi.ShowRestore(config.purchasesEnabled) ? Restore : (Action)null,
                string.IsNullOrEmpty(config.privacyPolicyUrl) ? null : OpenPrivacyPolicy, OpenPrivacyChoices, SetReminders);
            bootstrap.RoundFinished += OnRoundFinished;
            bootstrap.LevelLoaded += OnLevelLoaded;
            ApplySettings();
        }

        /// <summary>Start runs only on enabled components, so the disabled device service never starts in the editor.</summary>
        private IAdService PickAdService()
        {
            if (Application.isEditor || deviceAdService == null)
            {
                if (deviceAdService != null) deviceAdService.enabled = false;
                return editorAdService as IAdService;
            }
            if (editorAdService != null) editorAdService.enabled = false;
            return deviceAdService;
        }

        /// <summary>Like PickAdService: Firebase only runs on device.</summary>
        private IAnalytics PickAnalytics()
        {
            if (Application.isEditor || deviceAnalytics == null)
            {
                if (deviceAnalytics != null) deviceAnalytics.enabled = false;
                return editorAnalytics as IAnalytics;
            }
            if (editorAnalytics != null) editorAnalytics.enabled = false;
            return deviceAnalytics;
        }

        /// <summary>Debug panel: a test crash for Crashlytics (development builds with Firebase on).</summary>
        public void TestCrash() => analytics?.TestCrash();

        private void OnConsentResolved(bool canRequestAds) =>
            analytics?.SetCollection(AnalyticsGate.ShouldCollect(Debug.isDebugBuild, FirebaseDevSwitch.IsOn,
                isConsentResolved: true, canRequestAds));

        private void Report(AnalyticsEvent analyticsEvent) => analytics?.Log(analyticsEvent);

        private int LevelNumber => setPlay.IsActive ? setPlay.LevelNumber : bootstrap.Levels.NumberOf(bootstrap.LevelIndex);

        private int RoomNumber =>
            setPlay.IsActive ? setPlay.RoomNumber : RoomProgress.RoomNumberOf(bootstrap.Levels, bootstrap.LevelIndex);

        /// <summary>An attempt starts: from home, or by Next, Retry or Restart while playing.</summary>
        private void ReportLevelStart()
        {
            shotsThisAttempt = 0;
            Report(AnalyticsEvents.LevelStart(LevelNumber, RoomNumber, setPlay.AnalyticsSet));
        }

        private void Start()
        {
            int editorLevel = EditorStartLevel.Consume(-1);
            bootstrap.InputEnabled = false;
            hud.gameObject.SetActive(false);
            bootstrap.Events.Fired += OnFired; // Events exists once the bootstrap's Awake has run
            ApplyWorn();
            reminders.OnReturn(IsAdShowing);
            ReportReminderOpened();
            bootstrap.LoadLevel(editorLevel >= 0 ? editorLevel : profile.Data.levelIndex);
            splash.Show(strings.title);
            splashEndsAt = Time.unscaledTime + config.splashSeconds;
            if (editorLevel < 0) return;
            // The level editor's Preview: straight into play.
            flow.SplashDone();
            flow.Play();
        }

        private void OnDestroy()
        {
            if (bootstrap != null)
            {
                bootstrap.RoundFinished -= OnRoundFinished;
                bootstrap.LevelLoaded -= OnLevelLoaded;
                if (bootstrap.Events != null) bootstrap.Events.Fired -= OnFired;
            }
            if (ads != null) ads.ConsentResolved -= OnConsentResolved;
            back?.Dispose();
            Time.timeScale = 1f;
        }

        /// <summary>A level that appears from a screen flashes in; the first load happens under the splash, so it doesn't.</summary>
        private void OnLevelLoaded()
        {
            if (flow.Screen != AppScreen.Splash) fade.FlashIn(config.screenFadeSeconds);
            if (flow.Screen == AppScreen.Playing) ReportLevelStart();
            UpdateCoach();
        }

        /// <summary>The first-play guide shows while a brand-new player is on level 1 and hasn't fired yet (FirstPlayCoach).</summary>
        private void UpdateCoach()
        {
            if (flow.Screen == AppScreen.Playing && !setPlay.IsActive && FirstPlayCoach.IsDue(profile.Data, bootstrap.LevelIndex))
                coach.Show(strings.coachTitle, strings.coachHint);
            else
                coach.Hide();
        }

        /// <summary>The first shot is the guide's lesson learned: it goes, and never comes back.</summary>
        private void OnFired(Vector3 velocity)
        {
            shotsThisAttempt++;
            if (!profile.Data.coachDone)
            {
                profile.MarkCoachDone();
                Report(AnalyticsEvents.TutorialComplete());
            }
            coach.Hide();
        }

        private void Update()
        {
            reminders.Tick();
            if (back.WasPressed) GoBack();
            if (flow.Screen == AppScreen.Splash && Time.unscaledTime >= splashEndsAt) flow.SplashDone();
            // Held while paused; real time, so a test clock can't stall it.
            if (isWinPanelDue && flow.Screen == AppScreen.Playing && Time.unscaledTime >= winPanelAt) ShowWin();
            if (coach.IsShown) coach.SetHeld(bootstrap.IsHoldingPull);
        }

        private void OnApplicationPause(bool paused)
        {
            // The permission dialog pauses the app too: not the player leaving, so no pause panel over their win. Coming
            // back means the dialog is gone, answered or backed out of (which reports nothing): the wait is over.
            if (reminders.IsPermissionPending)
            {
                if (!paused) reminders.EndPermissionWait();
                return;
            }
            // A full-screen ad pauses the app too (iOS); that is not the player leaving, so no pause panel after it.
            if (paused && !IsAdShowing) flow.Pause();
            // The same pause plans the reminders; coming back drops them. Neither while an ad owns the pause.
            if (paused) reminders.OnLeave(IsAdShowing);
            else
            {
                reminders.OnReturn(IsAdShowing);
                ReportReminderOpened(); // tapping a reminder while the app is warm resumes it without a Start
            }
        }

        private void ReportReminderOpened()
        {
            if (reminders.ConsumeLaunchedFromReminder()) Report(AnalyticsEvents.ReminderOpened());
        }

        private void OnApplicationQuit() => reminders.OnLeave(IsAdShowing);

        private bool IsAdShowing => ads != null && ads.IsShowing;

        private void OnScreenChanged(AppScreen screen)
        {
            switch (screen)
            {
                case AppScreen.Consent:
                    // M4 plugs the consent SDK in here; M3 tracks nothing, so there is nothing to ask.
                    profile.MarkFirstRunDone();
                    flow.ConsentDone();
                    break;
                case AppScreen.Home:
                    bool fromSplash = splash.IsShown;
                    splash.Hide();
                    pause.Hide();
                    resultPanel.Hide();
                    roomMap.Hide();
                    levelPicker.Hide();
                    hud.gameObject.SetActive(false);
                    SetPlaying(false);
                    UpdateCoach();
                    ShowHome(); // the level was loaded at Start (or by ResetSave)
                    if (fromSplash) fade.FlashIn(config.screenFadeSeconds); // cream over cream: the splash melts into home
                    break;
                case AppScreen.Playing:
                    splash.Hide();
                    home.Hide();
                    roomMap.Hide();
                    levelPicker.Hide();
                    pause.Hide();
                    hud.gameObject.SetActive(true);
                    SetPlaying(true);
                    UpdateCoach();
                    break;
                case AppScreen.Paused:
                    hasStoppedTime = true;
                    Time.timeScale = 0f;
                    bootstrap.InputEnabled = false;
                    ShowPause(true);
                    UpdateCoach();
                    break;
            }
        }

        /// <summary>Only undoes the pause's time stop, so a test or the bot can fast-forward time.</summary>
        private void SetPlaying(bool playing)
        {
            if (hasStoppedTime) Time.timeScale = 1f;
            hasStoppedTime = false;
            bootstrap.InputEnabled = playing;
        }

        private void ShowHome()
        {
            int saved = profile.Data.levelIndex;
            home.Show(saved + 1, StoreUi.ShowNoAds(config.purchasesEnabled, profile.Data.removeAds),
                () =>
                {
                    replay.Clear();
                    PlayLevel(saved);
                }, BuyRemoveAds, () => ShowPause(false), ShowRoomMap, profile.Data.stars, OpenCloset);
        }

        /// <summary>The Closet over home's desk: the cat stays in view above it; closing puts the saved cat and hat back.</summary>
        private void OpenCloset()
        {
            home.Hide();
            closet.Open();
        }

        private void ShowRoomMap()
        {
            levelPicker.Hide();
            roomMap.Show(BonusMap.Entries(bootstrap.Levels, bootstrap.BonusSets, profile.Data, unlockAllSets), strings,
                ShowRoomPicker, OnSetCardTapped, roomMap.Hide);
        }

        /// <summary>A room card: that room's levels as a picker.</summary>
        private void ShowRoomPicker(RoomEntry room)
        {
            roomMap.Hide();
            levelPicker.Show(string.Format(strings.levelsTitleFormat, strings.RoomName(room.Number)),
                LevelPicker.RoomCells(bootstrap.Levels, room, profile.Data), strings, cell => PickRoomLevel(room, cell), ShowRoomMap);
        }

        private void PickRoomLevel(RoomEntry room, PickerCell cell)
        {
            replay.PickRoomLevel(room.Number, cell.Index, profile.Data.levelIndex, bootstrap.Levels.Count);
            PlayLevel(cell.Index);
        }

        /// <summary>A bonus card: an open set plays on from its first unbeaten level; a finished set opens its picker.</summary>
        private void OnSetCardTapped(BonusSet set)
        {
            if (BonusProgress.Cleared(profile.Data, set.id) < set.Count) PlaySet(set);
            else ShowSetPicker(set);
        }

        private void ShowSetPicker(BonusSet set)
        {
            roomMap.Hide();
            levelPicker.Show(strings.SetName(set.id), LevelPicker.SetCells(set, profile.Data), strings,
                cell => PickSetLevel(set, cell), ShowRoomMap);
        }

        private void PickSetLevel(BonusSet set, PickerCell cell)
        {
            replay.PickSetLevel(set, cell.Index, BonusProgress.Cleared(profile.Data, set.id));
            levelPicker.Hide();
            setPlay.PlayAt(set, cell.Index);
            flow.Play();
            ReportLevelStart();
        }

        /// <summary>After a replay's win: home's desk at the saved level, with the picker it came from open again.</summary>
        private void BackToPicker()
        {
            int roomNumber = replay.RoomNumber;
            var set = replay.Set;
            GoHomeTapped();
            if (set != null) ShowSetPicker(set);
            else ShowRoomPicker(RoomProgress.Rooms(bootstrap.Levels, profile.Data.levelIndex)[roomNumber - 1]);
        }

        private string NextLabel(string normal) => replay.IsActive ? strings.backToLevels : normal;

        /// <summary>Debug panel: every bonus set opens on the map for this session (nothing is saved).</summary>
        public void UnlockBonusSets() => unlockAllSets = true;

        /// <summary>From home: the level on the desk is usually the saved one; a room picked on the map loads its own.</summary>
        private void PlayLevel(int levelIndex)
        {
            roomMap.Hide();
            levelPicker.Hide();
            if (setPlay.IsActive || bootstrap.LevelIndex != levelIndex) bootstrap.LoadLevel(levelIndex);
            flow.Play();
            ReportLevelStart();
        }

        /// <summary>A bonus set from the room map (or the debug panel): its first unbeaten level.</summary>
        public void PlaySet(BonusSet set)
        {
            replay.Clear();
            roomMap.Hide();
            setPlay.Play(set);
            flow.Play();
            ReportLevelStart();
        }

        /// <summary>Debug panel: plays the first bonus set, if the scene has one.</summary>
        public void PlayFirstSet()
        {
            var sets = bootstrap.BonusSets;
            if (sets == null || sets.sets.Length == 0) return;
            PlaySet(sets.sets[0]);
        }

        /// <summary>Pause or result panel → Home: a fresh desk at the saved level, so home shows where Play continues.</summary>
        private void GoHomeTapped()
        {
            isWinPanelDue = false;
            replay.Clear();
            resultPanel.Hide();
            flow.GoHome(); // first, so the reload isn't reported as a level_start while the screen still says Playing
            bootstrap.LoadLevel(profile.Data.levelIndex);
        }

        private void OnResumeTapped()
        {
            if (!flow.Resume()) pause.Hide(); // settings opened from home
        }

        private void Restart()
        {
            isWinPanelDue = false;
            flow.Resume();
            resultPanel.Hide();
            bootstrap.Retry();
        }

        /// <summary>
        /// A win is saved at once, before any tap (spec §10), so a kill on the win panel keeps it. The panel waits
        /// winPanelDelaySeconds so the celebration plays over a clear desk.
        /// </summary>
        private void OnRoundFinished(RoundState state)
        {
            int shotsAllowed = shotsThisAttempt + bootstrap.Budget.Remaining;
            // Stars are saved before RecordWin, so a kill on the win panel keeps both.
            int stars = state == RoundState.Won ? winStars.Record(bootstrap.Level, bootstrap.Budget.Remaining).Stars : 0;
            Report(state == RoundState.Won
                ? AnalyticsEvents.LevelWin(LevelNumber, RoomNumber, shotsThisAttempt, shotsAllowed, stars, setPlay.AnalyticsSet)
                : AnalyticsEvents.LevelFail(LevelNumber, RoomNumber, shotsThisAttempt, shotsAllowed, setPlay.AnalyticsSet));
            if (state == RoundState.Won)
            {
                RecordWin();
                reminders.OnWin();
                pacing.LevelWon();
                isWinPanelDue = true;
                winPanelAt = Time.unscaledTime + config.winPanelDelaySeconds;
                return;
            }
            ShowLose();
        }

        /// <summary>
        /// A room's last level is a room-cleared moment: the title names the room and Next invites the player into the
        /// next one. After the last room there is none, so Next stays Next (and wraps to level 1, as before).
        /// </summary>
        /// <summary>A set win never touches the main levelIndex; a set's last level completes it.</summary>
        private void RecordWin()
        {
            if (!setPlay.IsActive)
            {
                profile.RecordWin(bootstrap.LevelIndex);
                return;
            }
            setPlay.RecordWin();
            if (setPlay.IsLastLevel && !replay.IsActive) Report(AnalyticsEvents.SetComplete(setPlay.Current.id));
        }

        private void ShowWin()
        {
            isWinPanelDue = false;
            if (setPlay.IsActive)
            {
                ShowSetWin();
                return;
            }
            int index = bootstrap.LevelIndex;
            var levels = bootstrap.Levels;
            // A replay unlocks nothing and doesn't celebrate the room again; its button goes back to the picker.
            var reveal = replay.IsActive ? Reveal.None : UnlockReveal.After(levels, index);
            bool lastInRoom = RoomProgress.IsLastInRoom(levels, index) && !replay.IsActive;
            int room = RoomProgress.RoomNumberOf(levels, index);
            bool hasNextRoom = levels.NextRoomStart(index) != 0;
            string title = lastInRoom ? string.Format(strings.roomClearedFormat, strings.RoomName(room)) : strings.winTitle;
            string next = lastInRoom && hasNextRoom ? string.Format(strings.enterRoomFormat, strings.RoomName(room + 1)) : NextLabel(strings.next);
            resultPanel.ShowWin(title, next, reveal, winStars.Last, strings.PropName(reveal.Next), OnNextTapped, Restart, GoHomeTapped);
            OfferDoubleStars();
        }

        /// <summary>No reveal bar in a set; its last level is the Set complete moment, back to the room map.</summary>
        private void ShowSetWin()
        {
            if (setPlay.IsLastLevel && !replay.IsActive)
                resultPanel.ShowWin(strings.setCompleteTitle, strings.backToMap, Reveal.None, winStars.Last, "", BackToMapTapped, Restart,
                    GoHomeTapped);
            else
                resultPanel.ShowWin(strings.winTitle, NextLabel(strings.next), Reveal.None, winStars.Last, "", OnNextTapped, Restart, GoHomeTapped);
            OfferDoubleStars();
        }

        /// <summary>The win panel's "watch an ad to double the stars" button, checked once when the panel opens (and again
        /// after an ad closed early). A double watched to the end counts as this win's ad: no interstitial after it.</summary>
        private void OfferDoubleStars()
        {
            if (ads == null || !DoubleStars.IsOffered(winStars.Last.Added, ads.RewardedReady, winStars.DoubleUsed))
            {
                resultPanel.HideDoubleOffer();
                return;
            }
            resultPanel.ShowDoubleOffer(winStars.Last.Added, OnDoubleTapped);
        }

        private void OnDoubleTapped()
        {
            Report(AnalyticsEvents.AdShown(AdFormat.Rewarded, LevelNumber, AdPlacement.Double));
            ads.ShowRewarded(watched =>
            {
                int added = watched ? winStars.ApplyDouble() : 0;
                if (added == 0)
                {
                    OfferDoubleStars();
                    return;
                }
                pacing.RewardedWatchedOnWin(clock());
                Report(AnalyticsEvents.DoubleStars(LevelNumber, added));
                resultPanel.HideDoubleOffer();
                resultPanel.ShowDoubled(added * 2, winStars.Last.Balance);
            });
        }

        private void BackToMapTapped()
        {
            GoHomeTapped();
            ShowRoomMap();
        }

        private void ShowLose() =>
            resultPanel.ShowLose(bootstrap.Budget.CanContinue && ads != null && ads.RewardedReady, OnContinueTapped, () =>
            {
                resultPanel.Hide();
                bootstrap.Retry();
            }, GoHomeTapped);

        /// <summary>Spec §8: an interstitial only here, after a win, when paced and loaded; otherwise straight on.</summary>
        private void OnNextTapped()
        {
            resultPanel.Hide();
            // A set paces ads by the player's main level, so a new player can't meet ads early through a set.
            // A replayed level is paced the same way (by the saved level), then goes back to its picker, not on.
            int wonLevelNumber = setPlay.IsActive || replay.IsActive ? profile.Data.levelIndex + 1 : bootstrap.LevelIndex + 1;
            Action proceed = replay.IsActive ? BackToPicker : bootstrap.Next;
            if (ads == null || !ads.InterstitialReady
                || !pacing.ShouldShowInterstitial(wonLevelNumber, clock(), profile.Data.removeAds))
            {
                proceed();
                return;
            }
            pacing.InterstitialShown(clock());
            Report(AnalyticsEvents.AdShown(AdFormat.Interstitial, LevelNumber, AdPlacement.Interstitial));
            ads.ShowInterstitial(proceed);
        }

        /// <summary>
        /// +3 shots only for a rewarded ad watched to the end; an early close, or an ad that went away since the panel
        /// opened, leaves the lose panel up (re-shown, so Retry works and +3 hides if no ad is ready).
        /// </summary>
        private void OnContinueTapped()
        {
            if (ads.RewardedReady) Report(AnalyticsEvents.AdShown(AdFormat.Rewarded, LevelNumber, AdPlacement.Continue));
            ads.ShowRewarded(watched =>
            {
                if (!watched)
                {
                    ShowLose();
                    return;
                }
                resultPanel.Hide();
                bootstrap.Continue();
                Report(AnalyticsEvents.ContinueUsed(LevelNumber));
            });
        }

        private void BuyRemoveAds() => store?.BuyRemoveAds(purchased =>
        {
            if (!purchased) return;
            profile.SetRemoveAds(true);
            home.SetRemoveAdsVisible(false);
        });

        private void Restore() => store?.RestoreRemoveAds(owned =>
        {
            if (owned)
            {
                profile.SetRemoveAds(true);
                home.SetRemoveAdsVisible(false);
            }
            pause.ShowMessage(owned ? strings.restored : strings.nothingToRestore);
        });

        private void ShowPause(bool inGame)
        {
            pause.Show(inGame, profile.Data, ads != null && ads.PrivacyOptionsRequired);
            pause.SetRemindersShown(reminders.SwitchShowsOn);
        }

        /// <summary>GDPR: the consent form again, from settings, whenever AdMob says the player may change it.</summary>
        private void OpenPrivacyChoices() => ads?.ShowPrivacyOptions(null);

        private void OpenPrivacyPolicy() => Application.OpenURL(config.privacyPolicyUrl);

        private void SetSound(bool on)
        {
            profile.SetSound(on);
            ApplySettings();
        }

        private void SetMusic(bool on)
        {
            profile.SetMusic(on);
            ApplySettings();
        }

        private void SetHaptics(bool on)
        {
            profile.SetHaptics(on);
            ApplySettings();
        }

        /// <summary>Switching on while the phone blocks notifications can't prompt: it says where to allow them.</summary>
        private void SetReminders(bool on)
        {
            if (on && reminders.IsBlocked)
            {
                pause.SetRemindersShown(false);
                pause.ShowMessage(strings.remindersDenied);
                return;
            }
            reminders.SetOn(on);
            pause.ShowMessage("");
        }

        private void ApplySettings()
        {
            sfx.Muted = !profile.Data.sound;
            music.Muted = !profile.Data.music;
            HapticsBridge.Enabled = profile.Data.haptics;
        }
    }
}
