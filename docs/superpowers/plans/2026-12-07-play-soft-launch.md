# Kitty Knockout Play Soft Launch Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ship Kitty Knockout v1.0.0 as a signed Android App Bundle on Google Play (soft launch), with live AdMob ads, Firebase crash/analytics, a rendered icon, store art and a hosted privacy policy, and no purchase.

**Architecture:** Player settings become code (`ReleaseSettings`) applied by `BuildScripts` before every build, as AdMob ids already are (`AdMobSetup`). Platform-specific ad ids are picked by pure `AdUnitIds` rules. Analytics events are built by a pure `Game.Meta.AnalyticsEvents` class and sent through `IAnalytics` (Firebase on device, log-only in the editor); `AppController` reports app facts, gameplay never references analytics.

**Tech Stack:** Unity 6000.6.0f1 (URP, IL2CPP), Google Mobile Ads Unity 11.7.0 (UMP + Preloading API), Firebase Unity SDK (Analytics + Crashlytics, latest, pinned), NUnit EditMode tests, GitHub Pages.

**Spec:** `docs/superpowers/specs/2026-12-04-play-soft-launch-design.md`

## Global Constraints

- Work on branch `feat/play-soft-launch`; conventional commits ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Player-visible name: **Kitty Knockout**; launcher label (`productName`) **"Kitty KO"**; Play title **"Kitty Knockout: Desk Smash"**. Package id stays `com.ryoshou.smashit`.
- Version `1.0.0`; Android version code starts at `1` and increments on every release build.
- Android: IL2CPP, ARMv7 + ARM64, AAB for release, min SDK 26, target SDK = highest installed and must be ≥ 35 (installed: 34, 36, 37), portrait.
- Android AdMob ids (live): App `ca-app-pub-2966863592908236~4993818017`, interstitial `ca-app-pub-2966863592908236/1054573009`, rewarded `ca-app-pub-2966863592908236/7146559825`.
- Google's Android test ids: App `ca-app-pub-3940256099942544~3347511713`, interstitial `ca-app-pub-3940256099942544/1033173712`, rewarded `ca-app-pub-3940256099942544/5224354917`.
- Development builds: Google test ads always; Firebase collection off unless the dev-panel "Firebase on" switch is set.
- No purchase UI in v1 (`AppConfig.purchasesEnabled = false`). No gameplay, ShotTuning, layout, camera or physics change.
- Never commit the keystore or its passwords; signing comes from env `SMASH_KEYSTORE_PATH`, `SMASH_KEYSTORE_PASS`, `SMASH_KEY_ALIAS`, `SMASH_KEY_PASS`.
- iOS development build (`tools/unity/build.sh ios`) must still succeed at the end.
- CLAUDE.md tool routing applies: C# edits then `tools/unity/compile.sh` + `unity command console --level error`; assets/scenes only via editor scripts or `eval_file`; packages via `unity command package_add`.

## Review Focus

- A release build on a machine with the old iOS-only AppConfig (Android ids empty) must refuse to build, not ship with no ads — test in Task 3 (`Problems_ReleaseAndroid_RequiresAndroidIds`).
- A release build with signing env vars missing or the keystore path not existing must refuse with a message naming the variable — test in Task 4 (`AndroidSigning_MissingVariable_IsNamed`).
- A player who declines or never finishes the consent form (offline first launch) must send no analytics until consent resolves; a later successful consent turns it on — test in Task 6 (`Gate_BeforeConsent_DoesNotCollect`, `Gate_AfterConsent_Collects`).
- A player who already owns remove-ads in their save (impossible in v1, possible after a later IAP) still sees no interstitials while the No Ads button stays hidden — test in Task 1 (`NoAdsButton_HiddenWhenPurchasesOff_EvenWithoutRemoveAds` plus existing `AdPacing` removeAds test stays green).
- An analytics event for the last level (200) and after wrap-around reports the global level number 1–200 and the right room — test in Task 6 (`LevelWin_Level200_ReportsRoom8`).

---

### Task 1: Purchases off

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/Meta/AppConfig.cs` (add field), `Assets/_Game/Scripts/Runtime/AppController.cs` (`Awake` pause bind, `ShowHome`), `Assets/_Game/Scripts/Runtime/UI/PausePanel.cs` (`Bind`)
- Create: `Assets/_Game/Scripts/Runtime/Meta/StoreUi.cs`
- Test: `Assets/Tests/EditMode/StoreUiTests.cs`, `Assets/Tests/EditMode/MetaAssetsTests.cs`

**Interfaces:**
- Produces: `AppConfig.purchasesEnabled` (bool, default `false`); `static class StoreUi { bool ShowNoAds(bool purchasesEnabled, bool ownsRemoveAds); bool ShowRestore(bool purchasesEnabled); }`; `PausePanel.Bind(...)` accepts `onRestore == null` → Restore hidden and Privacy takes the full links row.

- [ ] **Step 1: Create branch** `git checkout -b feat/play-soft-launch`
- [ ] **Step 2: Write failing tests** in `StoreUiTests`: `NoAdsButton_HiddenWhenPurchasesOff_EvenWithoutRemoveAds` (`ShowNoAds(false,false)` is false), `NoAdsButton_ShownWhenPurchasesOnAndNotOwned` (`ShowNoAds(true,false)` true), `NoAdsButton_HiddenWhenOwned` (`ShowNoAds(true,true)` false), `Restore_FollowsPurchasesSwitch` (`ShowRestore(false)` false, `ShowRestore(true)` true). In `MetaAssetsTests`: `AppConfig_PurchasesAreOffForV1` (loaded asset's `purchasesEnabled` is false).
- [ ] **Step 3: Run** `tools/unity/edit-tests.sh StoreUiTests` → FAIL (StoreUi not defined).
- [ ] **Step 4: Implement** `StoreUi`; add `purchasesEnabled` (Tooltip: "v1 ships without purchases: hides No Ads and Restore purchases.") under the "Simulated services" header; `ShowHome` passes `StoreUi.ShowNoAds(config.purchasesEnabled, profile.Data.removeAds)`; `Awake` passes `StoreUi.ShowRestore(config.purchasesEnabled) ? Restore : null`; `PausePanel.Bind` hides `restoreButton` when `onRestore` is null and stretches `privacyButton`'s rect to `anchorMin.x = 0` (mirror of today's Restore-alone rule).
- [ ] **Step 5: Run** `tools/unity/edit-tests.sh StoreUiTests` and `MetaAssetsTests` → PASS; compile + console clean.
- [ ] **Step 6: Visual check** `tools/unity/snapshot.sh /tmp/home.png --screen home` and `--screen pause`: no No Ads badge; no Restore link.
- [ ] **Step 7: Commit** `feat: purchases switch, off for v1`

### Task 2: Name: Kitty Knockout

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/Meta/UiStrings.cs:42,47` (consent text, `title`), `Assets/_Game/Config/UiStrings_en.asset` (through `MetaAssetBuilder`/`eval_file`), scene via `Smash/Rebuild`
- Create: `Assets/_Game/Scripts/Editor/ReleaseSettings.cs` (first part: identity)
- Test: `Assets/Tests/EditMode/MetaAssetsTests.cs`, `Assets/Tests/EditMode/ReleaseSettingsTests.cs`

**Interfaces:**
- Produces: `static class ReleaseSettings { const string ProductName = "Kitty KO"; const string GameTitle = "Kitty Knockout"; const string Version = "1.0.0"; static void Apply(); }` — later tasks add Android/splash settings to `Apply`.

- [ ] **Step 1: Write failing tests**: `Strings_TitleIsKittyKnockout` (asset `title == "Kitty Knockout"`), `Strings_NoWorkingTitleLeft` (no public string field of the asset contains "Smash It"), `ReleaseSettings_ApplySetsIdentity` (after `Apply()`: `PlayerSettings.productName == "Kitty KO"`, `bundleVersion == "1.0.0"`).
- [ ] **Step 2: Run** `tools/unity/edit-tests.sh MetaAssetsTests` → FAIL.
- [ ] **Step 3: Implement**: `UiStrings` defaults ("Kitty Knockout"; consent text "…keep Kitty Knockout free."); make the existing asset match through the builder (never YAML); `ReleaseSettings.Apply()` sets productName and bundleVersion; `BuildScripts.Build` calls `ReleaseSettings.Apply()` first. Run `tools/unity/run-method.sh Game.Editor.PrototypeSceneBuilder.Rebuild`.
- [ ] **Step 4: Run tests** → PASS; `grep -rn "Smash It" Assets/_Game` returns only comments/test names.
- [ ] **Step 5: Visual check** `snapshot.sh /tmp/splash.png --screen home` shows "Kitty Knockout".
- [ ] **Step 6: Commit** `feat: the game is Kitty Knockout`

### Task 3: AdMob on Android

**Files:**
- Modify: `Assets/_Game/Scripts/Runtime/Monetization/AdUnitIds.cs`, `Assets/_Game/Scripts/Runtime/Meta/AppConfig.cs`, `Assets/_Game/Config/AppConfig.asset` (via `eval_file`), `Assets/_Game/Scripts/Editor/AdMobSetup.cs`, `Assets/_Game/Scripts/Runtime/Monetization/AdMobAdService.cs:127-128`
- Test: `Assets/Tests/EditMode/AdRulesTests.cs`

**Interfaces:**
- Produces: `enum AdPlatform { Ios, Android }`; `AdUnitIds.TestInterstitialAndroid`, `TestRewardedAndroid`, `TestAppIdAndroid` (values in Global Constraints); `AdUnitIds.Current` (`Android` under `UNITY_ANDROID`, else `Ios`); `AppConfig.androidAdMobAppId`, `androidInterstitialAdUnit`, `androidRewardedAdUnit`; `AdMobSetup.Apply(bool isRelease, AdPlatform platform)`; `AdMobSetup.Problems(AppConfig, bool isRelease, AdPlatform)` made `internal static` (tests via `InternalsVisibleTo` or public).

- [ ] **Step 1: Write failing tests**: `AndroidTestIds_AreWellFormed` (the three test ids pass `IsUnitId`/`IsAppId`), `Problems_ReleaseAndroid_RequiresAndroidIds` (config with iOS ids only → 3 problems naming `android…` fields), `Problems_ReleaseAndroid_IgnoresMissingIosIds` (Android ids set, iOS empty → none), `Problems_ReleaseIos_Unchanged` (today's iOS behaviour), `Problems_Development_AllowsEmpty`.
- [ ] **Step 2: Run** `tools/unity/edit-tests.sh AdRulesTests` → FAIL.
- [ ] **Step 3: Implement**: AppConfig "AdMob (Android)" header with the three fields; set the live Android ids in the asset; `AdMobSetup` writes `adMobAndroidAppId` (Android test App ID when empty) for Android builds, iOS App ID + tracking text for iOS; `AdMobAdService.Start` picks the Android or iOS live/test pair by `AdUnitIds.Current`; `SetiOSAppPauseOnBackground` stays (no-op on Android).
- [ ] **Step 4: Run** tests → PASS; compile + console clean.
- [ ] **Step 5: Commit** `feat: AdMob ids for Android`

### Task 4: Android release settings and build scripts

**Files:**
- Modify: `Assets/_Game/Scripts/Editor/ReleaseSettings.cs`, `Assets/_Game/Scripts/Editor/BuildScripts.cs`, `tools/unity/build.sh`, `CLAUDE.md`, `.gitignore`
- Create: `Assets/_Game/Scripts/Editor/AndroidSigning.cs`
- Delete: `Assets/InitTestScene4cbb5da5-f4f1-4939-9949-660d6cb93f88.unity`, `Assets/InitTestScenec335e76d-9d0c-4541-b0dc-bc5cccbe78b9.unity` (+ `.meta`)
- Test: `Assets/Tests/EditMode/ReleaseSettingsTests.cs`, `Assets/Tests/EditMode/AndroidSigningTests.cs`

**Interfaces:**
- Consumes: `ReleaseSettings.Apply()` (Task 2), `AdMobSetup.Apply(bool, AdPlatform)` (Task 3).
- Produces: `AndroidSigning.Problems(Func<string,string> env, Func<string,bool> fileExists) : List<string>`; `AndroidSigning.Apply(Func<string,string> env)` sets `PlayerSettings.Android.useCustomKeystore/keystoreName/keystorePass/keyaliasName/keyaliasPass`; `ReleaseSettings.NextVersionCode(int current) : int` (current + 1, min 1); `ReleaseSettings.TargetSdk(IEnumerable<int> installedLevels) : int` (highest; throws below 35); `BuildScripts.BuildAndroid()` → `Builds/Android/smashit-dev.apk`; `BuildScripts.BuildAndroidRelease()` → `Builds/Android/smashit-<version>-<code>.aab`.

- [ ] **Step 1: Write failing tests**: `AndroidSigning_AllSet_NoProblems`; `AndroidSigning_MissingVariable_IsNamed` (each of the four names appears when unset); `AndroidSigning_KeystoreFileMissing_IsReported`; `NextVersionCode_Increments` (1→2, 0→1); `TargetSdk_PicksHighest` ({34,36,37}→37); `TargetSdk_Below35_Throws` ({33,34}); `Apply_SetsAndroidRules` (IL2CPP, ARMv7|ARM64, min 26, portrait, Unity splash off).
- [ ] **Step 2: Run** `tools/unity/edit-tests.sh AndroidSigningTests` → FAIL.
- [ ] **Step 3: Implement**: `ReleaseSettings.Apply()` adds Android IL2CPP, `AndroidArchitecture.ARMv7 | ARM64`, min SDK 26, target from installed `SDK/platforms/android-*` folders (read from `AndroidExternalToolsSettings.sdkRootPath`), `defaultInterfaceOrientation = Portrait`, `PlayerSettings.SplashScreen.show = false`, Android 12+ splash background = the game's cream (if 6000.6 exposes it; otherwise note in commit). `BuildScripts`: Android dev = `Development`, APK, debug signing, `AdMobSetup.Apply(false, Android)`; release = AAB (`EditorUserBuildSettings.buildAppBundle = true`), refuses on `AndroidSigning.Problems`, sets `AndroidBundleVersionCode = NextVersionCode(...)` before building, `AdMobSetup.Apply(true, Android)`, refuses without `Assets/google-services.json` once Task 6 lands (add the check there). iOS builds call `AdMobSetup.Apply(x, Ios)`. `build.sh`: `android` and `android-release` cases (target `Android`, output `Builds/Android`). `.gitignore`: `*.keystore`, `*.jks`. Delete the two stray scenes. CLAUDE.md: goal → this soft launch, "Android first (Play); iOS later", new build commands.
- [ ] **Step 4: Run** tests → PASS.
- [ ] **Step 5: Build** `tools/unity/build.sh android` → `Builds/Android/smashit-dev.apk` exists; `tools/unity/build.sh ios` still succeeds.
- [ ] **Step 6: Commit** `feat: Android builds and release settings as code`

### Task 5: Emulator check (ads + consent)

**Files:** none (verification); notes in the commit/PR.

- [ ] **Step 1:** Create an arm64 Pixel emulator (API 36, Google Play image) with Android Studio's `avdmanager`/`emulator`; boot it.
- [ ] **Step 2:** `adb install -r Builds/Android/smashit-dev.apk`; launch; `adb logcat -s Unity` shows `[Ads]` lines, no exceptions.
- [ ] **Step 3:** Play levels 1–7 (debug panel jump allowed): test interstitial after a win at level ≥ 6 ("Test Ad" label), rewarded +3 on a fail grants shots, Privacy policy link absent until Task 9.
- [ ] **Step 4:** EEA consent: rebuild dev with UMP debug geography EEA (temporary `ConsentDebugSettings` behind `Debug.isDebugBuild` + the emulator's hashed device id from logcat; remove after) → consent form shows; "Privacy choices" appears in settings. Revert the debug geography.
- [ ] **Step 5:** Screenshot each step to `/tmp/emu-*.png` for the owner. No commit unless a fix was needed (`fix: …`).

### Task 6: Firebase Analytics + Crashlytics

**Files:**
- Move: `google-services.json` → `Assets/google-services.json`
- Create: `Assets/_Game/Scripts/Runtime/Meta/AnalyticsEvents.cs`, `Assets/_Game/Scripts/Runtime/Meta/AnalyticsGate.cs`, `Assets/_Game/Scripts/Runtime/Monetization/IAnalytics.cs`, `Assets/_Game/Scripts/Runtime/Monetization/FirebaseAnalyticsService.cs`, `Assets/_Game/Scripts/Runtime/Monetization/LogAnalyticsService.cs`
- Modify: `IAdService` (+ `SimulatedAdService`, `AdMobAdService`), `AppController.cs`, `Editor/MonetizationSceneParts.cs`, `UI/DebugTuningPanel.cs`, `Editor/BuildScripts.cs` (google-services check), `docs/asset-licenses.md` not needed (code SDK), `Game.Runtime.asmdef` (Firebase refs)
- Test: `Assets/Tests/EditMode/AnalyticsEventsTests.cs`, `Assets/Tests/EditMode/AnalyticsGateTests.cs`

**Interfaces:**
- Produces:
  - `readonly struct AnalyticsEvent { string Name; IReadOnlyList<(string key, long value)> Ints; IReadOnlyList<(string key, string value)> Strings; }`
  - `static class AnalyticsEvents { AnalyticsEvent LevelStart(int levelNumber, int room); LevelWin(int levelNumber, int room, int shotsUsed, int shotsAllowed); LevelFail(same); ContinueUsed(int levelNumber); AdShown(string format /* "interstitial"|"rewarded" */, int levelNumber); TutorialComplete(); }` — names `level_start`, `level_win`, `level_fail`, `continue_used`, `ad_shown`, `tutorial_complete`; params `level`, `room`, `shots_used`, `shots_allowed`, `format`.
  - `static class AnalyticsGate { bool ShouldCollect(bool isDevelopmentBuild, bool isDevSwitchOn, bool isConsentResolved, bool canRequestAds); bool ShouldReportCrashes(bool isDevelopmentBuild, bool isDevSwitchOn); }`
  - `interface IAnalytics { void Log(AnalyticsEvent e); void SetCollection(bool enabled); void TestCrash(); }`
  - `IAdService.ConsentResolved : event Action<bool /*canRequestAds*/>` (Simulated raises `true` in `Start`).
  - Dev switch key `PlayerPrefs "smash.dev.firebase"`.

- [ ] **Step 1: Install** the Firebase Unity SDK (Analytics + Crashlytics, one pinned version) with `unity command package_add` (Google's registry or tarballs in `Packages/`, builder's call); wait for domain reload; ensure only one External Dependency Manager remains; Android resolver succeeds. Move `google-services.json` into `Assets/`.
- [ ] **Step 2: Write failing tests**: `LevelStart_HasLevelAndRoom`; `LevelWin_Level200_ReportsRoom8` (level 200, room 8 → params `level=200`, `room=8`); `LevelFail_ReportsShots`; `AdShown_UsesFormatName`; `EventNames_AreFirebaseSafe` (each name matches `^[a-z][a-z0-9_]{0,39}$`); `Gate_BeforeConsent_DoesNotCollect`; `Gate_AfterConsent_Collects` (release, resolved, can request → true); `Gate_ConsentDenied_DoesNotCollect`; `Gate_DevBuild_OnlyWithSwitch`; `Crashes_ReleaseAlways_DevOnlyWithSwitch`.
- [ ] **Step 3: Run** `tools/unity/edit-tests.sh AnalyticsEventsTests` → FAIL.
- [ ] **Step 4: Implement**: `FirebaseAnalyticsService` runs `FirebaseApp.CheckAndFixDependenciesAsync()` → on main thread sets Crashlytics collection by `ShouldReportCrashes`, analytics collection off until `SetCollection(true)`, queues nothing before init (events before init are dropped); `LogAnalyticsService` logs `[Analytics] name {params}` in the editor. `AdMobAdService` raises `ConsentResolved(CanRequestAds())` when the consent flow finishes (success or form error) and again when the privacy options form closes. `AppController` (picks device vs editor analytics like `PickAdService`) logs: `level_start` on level load when play starts, `level_win`/`level_fail` in `OnRoundFinished` (shots from `bootstrap.Budget`), `continue_used` after a watched rewarded, `ad_shown` when an interstitial/rewarded is shown, `tutorial_complete` in `OnFired` when `coachDone` flips; on `ConsentResolved` calls `SetCollection(AnalyticsGate.ShouldCollect(...))`. `DebugTuningPanel`: "Firebase on/off" (writes the dev key, applies at next launch) and "Test crash" (`IAnalytics.TestCrash` → Crashlytics test exception). Scene wiring through `MonetizationSceneParts` + Rebuild. `BuildScripts.BuildAndroidRelease` refuses without `Assets/google-services.json`.
- [ ] **Step 5: Run** all EditMode tests (`tools/unity/edit-tests.sh`) → PASS; compile + console clean.
- [ ] **Step 6: Emulator check**: dev APK, "Firebase on", `adb shell setprop debug.firebase.analytics.app com.ryoshou.smashit`, play level 1 → events in Firebase DebugView; "Test crash" → crash in Crashlytics within minutes (relaunch app to upload). Tell the owner which console pages to look at.
- [ ] **Step 7: Commit** `feat: Firebase crash reports and play events`

### Task 7: App icon and feature graphic

**Files:**
- Create: `Assets/_Game/Scripts/Editor/AppIconBuilder.cs`, outputs in `Assets/_Game/Art/Generated/Icon/` (`icon-1024.png`, `adaptive-fg-432.png`, `adaptive-bg-432.png`, `play-icon-512.png`), `docs/store/feature-graphic.png`
- Modify: `docs/asset-licenses.md` (rows for the generated icon files), `ReleaseSettings.cs` (sets icons)

**Interfaces:**
- Produces: `AppIconBuilder.Render()` (menu `Smash/Render App Icon`, runnable via `tools/unity/run-method.sh Game.Editor.AppIconBuilder.Render`); `ReleaseSettings.Apply()` sets Android adaptive (2 layers), round and legacy icons and the iOS icon from `icon-1024.png`.

- [ ] **Step 1:** Implement `Render()`: temporary preview scene with the cat (upper body, slingshot drawn), the pink ball and 2–3 keycaps mid-flight, Home Office accent background with the candy look; render the foreground on transparent with the subject inside the central 66 % (adaptive safe zone), the background layer separately, and the composed square master; 512 Play icon from the master; feature graphic 1024×500 with the same scene widened and the "Kitty Knockout" wordmark in the game font.
- [ ] **Step 2:** Run it; `ArtCheck` passes on import; view the PNGs (Read tool) and iterate until readable at 48 px (downscale check).
- [ ] **Step 3: Owner gate:** show `icon-1024.png`, a 48 px preview and `feature-graphic.png`; wait for OK before Step 4.
- [ ] **Step 4:** `ReleaseSettings.Apply()` sets the icons; test `Apply_SetsAppIcons` (Android adaptive icon kind has 2 non-null layers; iOS marketing icon non-null) → PASS.
- [ ] **Step 5: Commit** `feat: Kitty Knockout app icon and feature graphic`

### Task 8: Store screenshots, listing text, Play Console checklist

**Files:**
- Create: `docs/store/screenshots/01-…png` … `06-…png` (1080×1920), `docs/store/play-listing.md`, `docs/store/play-console-checklist.md`

- [ ] **Step 1:** Render 6 screenshots with `tools/unity/snapshot.sh docs/store/screenshots/NN-name.png <level> --size 1080x1920` (+ `--break`, `--screen win`, `--screen rooms`): one per room look, a mid-smash, a win and the room map; view each.
- [ ] **Step 2:** `play-listing.md`: title "Kitty Knockout: Desk Smash" (≤ 30), short description (≤ 80), full description (≤ 4000; 200 levels, 8 rooms, one-finger slingshot, relaxing, free with ads), category Casual, contact email placeholder `<owner email>`, privacy URL from Task 9.
- [ ] **Step 3:** `play-console-checklist.md`: Data safety (collected: device or other IDs, app interactions, crash logs, diagnostics; shared with Google for advertising/analytics; encrypted in transit; no deletion request since no account), Ads: yes, content rating questionnaire answers (cartoon slapstick, no violence to people), target audience 13–15, 16–17, 18+ (not under 13), countries: Philippines, Canada, Australia, New Zealand (owner may change), release path internal → closed (≥ 12 testers, 14 days) → production, upload key and Play App Signing.
- [ ] **Step 4: Commit** `docs: Play listing, screenshots and console checklist`

### Task 9: Privacy policy on GitHub Pages

**Needs from the owner:** contact email; OK to turn on Pages for `ryoshou/smash-it-game`.

**Files:**
- Create: `docs/privacy/index.md`, `docs/_config.yml` (Jekyll `exclude: [superpowers, playtest, licenses, store, asset-licenses.md]`)
- Modify: `Assets/_Game/Config/AppConfig.asset` `privacyPolicyUrl` (via `eval_file`), `docs/store/play-listing.md`

- [ ] **Step 1:** Write the policy per spec §5.6 (Kitty Knockout; local-only progress; AdMob, Firebase Analytics, Crashlytics with links to Google's policies; Privacy choices; children: not directed at under-13s; contact email; effective date 2026-12-…).
- [ ] **Step 2:** With the owner's OK: `gh api -X POST repos/ryoshou/smash-it-game/pages -f "source[branch]=main" -f "source[path]=/docs"` after the branch is merged (Pages serves `main`); `curl -sI https://ryoshou.github.io/smash-it-game/privacy/` → 200.
- [ ] **Step 3:** Set `privacyPolicyUrl = "https://ryoshou.github.io/smash-it-game/privacy/"`; test `AppConfig_HasPrivacyPolicyUrl` (starts with `https://`) in `MetaAssetsTests` → PASS; pause snapshot shows the Privacy policy link.
- [ ] **Step 4: Commit** `feat: privacy policy page and link`

### Task 10: Signed release bundle and internal test

**Needs from the owner:** run keytool, back up keystore + passwords; Play Console verified.

- [ ] **Step 1:** Give the owner: `mkdir -p ~/.android-keys && keytool -genkeypair -v -keystore ~/.android-keys/smashit-upload.keystore -alias smashit-upload -keyalg RSA -keysize 2048 -validity 10000` and the four `export SMASH_…` lines for their shell profile.
- [ ] **Step 2:** `tools/unity/build.sh android-release` → `Builds/Android/smashit-1.0.0-1.aab`; `jarsigner -verify` reports the upload certificate; `bundletool` (if present) validates.
- [ ] **Step 3:** Run all EditMode + PlayMode tests (`tools/unity/batch-tests.sh editmode`, `playmode`) → PASS; `tools/unity/build.sh ios` → succeeds.
- [ ] **Step 4: Commit** `chore: version code 1 for the first Play upload`; merge to main after the owner's OK; push.
- [ ] **Step 5: Owner:** create the app in Play Console, enrol in Play App Signing, upload the AAB to Internal testing, fill the checklist, then closed test.
