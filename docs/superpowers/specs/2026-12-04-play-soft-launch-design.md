# Kitty Knockout: Google Play soft launch (v1.0.0): design

Date: 2026-12-04 · Owner: Ryoshou · Status: draft for owner approval.

Decisions marked **[Owner]** came from the owner in conversation on 2026-12-04; everything else is **[Claude's call]**
and can be overridden. Builds on the game spec (`2026-10-26-cat-desk-smash-design.md`); this document overrides its
§8 (purchase), §9 (launch bar) and §10 (name/icon) where they differ, and reverses CLAUDE.md's "iOS builds only".

## 1. Intent

Get Smash It into real players' hands quickly to learn whether people like it **[Owner]**. It is a soft launch on
**Google Play only**, in a few English-speaking, non-EU countries such as the Philippines, Canada, Australia and New
Zealand **[Owner]** (English listing, no translation; the EEA consent form is still built and tested, not day-one
critical), because the owner has a Play developer account and no Apple one
yet **[Owner]**. iOS follows later from the same code. Success = the app is live in the chosen countries, ads earn,
and the owner can see crashes and where players stop playing. Feedback decides what comes next (IAP, final cat, iOS).

## 2. Goals, non-goals, anti-goals

**Goals**
- A signed Android App Bundle (AAB) that Google Play accepts, built by one command.
- Live AdMob ads on Android (interstitial + rewarded), with the UMP consent form, same pacing as iOS.
- Firebase Crashlytics (crash reports) and Analytics (play funnel events) **[Owner]**.
- A real app icon rendered from the game **[Owner: option A]**, the Play icon, feature graphic and screenshots.
- A hosted privacy policy, linked from settings and the Play listing **[Owner: GitHub Pages, option A]**.
- No "Made with Unity" logo; version 1.0.0.

**Non-goals**
- **No purchase in v1 [Owner].** Remove Ads comes back only if feedback is positive.
- No iOS store release (iOS dev builds must keep working; nothing iOS-specific is removed).
- No new levels, rooms, cat, ball or music. The blockout cat ships **[Owner]**. Rooms 6–8 keep reused music.
- No gameplay or feel changes: ShotTuning, layouts, camera, physics stay frozen (CLAUDE.md).

**Anti-goals** (failure even if it "works")
- The test purchase dialog, or Google's test ads, reaching a player.
- Live ads served to a development build, or tapped on the owner's own phone/emulator (invalid traffic).
- Analytics or personalised ads before the consent form has run for EEA/UK users.
- The upload keystore or its passwords committed to the (public) repo, or lost (no backup).
- A weeks-long polish detour: anything not listed here waits for feedback.

## 3. Constraints and facts

- Unity 6000.6.0f1. The editor has **no Android Build Support installed** (only iOS/Mac): the owner adds it in Unity
  Hub (with OpenJDK + Android SDK & NDK) before any Android work.
- The owner has **no Android phone** (BuildScripts comment). Device checks run on the Android Emulator (Android Studio,
  arm64 image on Apple Silicon) and on closed-test phones.
- New personal Play accounts must run a **closed test with ≥ 12 testers for 14 days** before production. The release
  path is therefore: internal test → closed test (testers in the launch countries) → production in those countries.
- Play requires a recent target API level (target the newest installed SDK; must be ≥ 35), 64-bit, AAB, Play App
  Signing. Min SDK stays 26.
- The repo is public: no secrets in git. AdMob ids and `google-services.json` are shipped inside the app anyway, so
  they may be committed; the keystore and passwords may not.
- Packages: Firebase Unity SDK (Analytics, Crashlytics) is approved **[Owner]**. No IAP package.
- AdMob is iOS-only today: `AdUnitIds` has iOS test ids, `AppConfig` iOS live ids, `AdMobSetup` writes only the iOS
  App ID, `AdMobAdService` picks iOS ids.

## 4. Approaches (owner picked A, A, A)

1. **Removing the purchase.** A: a `purchasesEnabled` switch in AppConfig, off for v1, hides No Ads and Restore
   Purchases; code stays for later. B: delete the purchase code. **Picked A [Owner]**: cheap to bring back.
2. **Icon.** A: render it in Unity from the real cat, slingshot and keycaps on a candy background, by an editor script.
   B: a flat 2D icon from UI shapes. **Picked A [Owner]**: matches the game, re-renderable when the final cat lands.
3. **Privacy policy hosting.** A: GitHub Pages from this public repo. B: a hand-made Google Sites page. **Picked A
   [Owner]**: free, versioned with the code.

## 5. Design

### 5.0 Name
- The game is **Kitty Knockout [Owner]** (replaces the working title "Smash It" everywhere players see it: in-game
  text, privacy policy, listing, store art).
- Play title **"Kitty Knockout: Desk Smash"**; launcher label (`productName`) **"Kitty KO"** so it isn't cut off
  under the icon **[Claude's call]**.
- The package id stays `com.ryoshou.smashit`: players never see it, and it can't change after the first upload.
  Repo, folders and code names stay as they are.

### 5.1 Purchases off
- `AppConfig.purchasesEnabled = false`. When false: Home never shows No Ads; the pause panel hides Restore Purchases
  (Privacy policy takes the links row alone, mirroring today's "Restore alone" layout); no purchase service is used.
- Applies in editor and device alike, so what the owner sees in the editor is what ships.
- `Profile` keeps its remove-ads flag untouched (nobody can have it in v1).

### 5.2 Android builds
- `build.sh android` → development APK (`Builds/Android/smashit-dev.apk`), Google test ads, debug-signed, for the
  emulator. `build.sh android-release` → signed AAB (`Builds/Android/smashit-<version>-<code>.aab`), live ads.
- IL2CPP, ARMv7 + ARM64 (cheap phones are common in soft-launch markets), target API = highest installed (refuse
  < 35), min SDK 26, portrait only.
- **Upload keystore**: created once with `keytool` (the plan includes the exact command), kept outside the repo at
  `~/.android-keys/smashit-upload.keystore`; path, alias and passwords come from environment variables
  (`SMASH_KEYSTORE_PATH`, `SMASH_KEYSTORE_PASS`, `SMASH_KEY_ALIAS`, `SMASH_KEY_PASS`). The release build refuses
  without them. The owner backs the keystore up (password manager / cloud). Play App Signing holds the real app key.
- **Version**: `bundleVersion` 1.0.0. `AndroidBundleVersionCode` starts at 1; every release build increments it and
  the change is committed, so each upload has a unique code.
- Release build also refuses without the Android AdMob ids (as iOS does today) and without `google-services.json`.
- iOS builds keep working unchanged.

### 5.3 AdMob on Android
- AppConfig gains `androidAdMobAppId`, `androidInterstitialAdUnit`, `androidRewardedAdUnit` (owner creates the Android
  app and two units in AdMob, like iOS).
- `AdUnitIds` gains Google's Android test ids; picking test vs live stays by `Debug.isDebugBuild`, and the platform
  picks the iOS or Android pair.
- `AdMobSetup` writes the Android App ID into the plugin settings before Android builds.
- UMP consent runs as on iOS (EEA/UK form, Privacy choices link). No ATT on Android. The `AD_ID` permission the
  plugin adds stays (needed for ads; declared in Data safety).
- `app-ads.txt` is **out of v1** **[Claude's call]**: it must sit at a domain root, which this repo's Pages site
  (`ryoshou.github.io/smash-it-game/`) is not. Ads serve without it. Owner follow-up after launch: a `ryoshou.github.io`
  repo or a custom domain. Until then the Play "developer website" is the privacy policy URL.

### 5.4 Firebase (Crashlytics + Analytics)
- Firebase Unity SDK, Analytics + Crashlytics only, one pinned version, Android configured from
  `google-services.json` (owner downloads it from the Firebase console; committed). iOS config waits for iOS release.
- **Events** (spec §9 list, minus purchase): `level_start`, `level_win`, `level_fail` (level number, room, shots
  used, shots allowed), `continue_used` (rewarded +3 shots taken), `ad_shown` (interstitial / rewarded), and
  `tutorial_complete` (first shot through the first-play guide). Retention and sessions come free from Analytics.
- Events are built by a pure, tested `Game.Meta` class from game/app facts; an `IAnalytics` boundary has a Firebase
  implementation on device and a log-only one in the editor. Juice-style: gameplay never references analytics.
- **Consent**: analytics collection starts off; after the UMP flow ends, Consent Mode is set from the UMP result
  (EEA user who declines → analytics/ad storage denied). Crashlytics collects crash reports for everyone (no ad id).
- Collection is off in development builds so testing doesn't pollute soft-launch data, **except** when switched on
  from the dev-only tuning panel ("Firebase on"), which is how the emulator check reaches DebugView and Crashlytics.
  One Firebase project for both. **[Claude's call]**

### 5.5 Icon and store art
- Editor script `Smash/Render App Icon` builds a temporary scene: the cat (upper body) with the slingshot drawn, the
  pink ball, 2–3 keycaps flying off, on the Home Office accent colour with the candy look. It writes:
  1024 master, Android adaptive foreground (subject inside the 66 % safe zone) + background layers, legacy square
  and round icons, and the 512×512 Play icon, to `Assets/_Game/Art/Generated/Icon/`, and sets the Player icons.
  iOS icon set from the same master. Row in `docs/asset-licenses.md`.
- The owner approves the icon from a PNG before anything else uses it.
- Feature graphic (1024×500) and 4–6 phone screenshots (1080×1920-class) rendered with `snapshot.sh` from levels the
  owner likes; stored in `docs/store/`. Draft Play listing text (title, short + full description) in
  `docs/store/play-listing.md` for the owner to edit.

### 5.6 Privacy policy
- One page: no accounts, progress saved only on the phone; AdMob (advertising id, device/IP info, ad interactions;
  consent form in EEA/UK), Firebase Analytics (app instance id, play events), Crashlytics (crash traces, device model);
  links to Google's policies; how to change consent (Privacy choices in settings); contact email; date.
- Hosted with GitHub Pages from this repo; its URL goes into `AppConfig.privacyPolicyUrl` (which already shows the
  Privacy policy link in settings when set) and the Play listing. Turning Pages on is an outward-facing change: done
  with the owner's OK.

### 5.7 Splash, cleanup, docs
- Unity splash logo off; Android 12+ system splash uses the icon on the game's cream colour; the existing in-game
  splash stays.
- Delete the two stray `Assets/InitTestScene*.unity` files.
- CLAUDE.md: goal → this soft launch; Android first; build commands.
- `docs/store/play-console-checklist.md` for the owner: Data safety answers matching AdMob + Firebase, ads
  declaration (yes), content rating questionnaire, target audience **13+ only** so the app stays out of the Families
  programme (spec §2 store compliance), countries, internal → closed (12 testers / 14 days) → production.

## 6. Testing and verification
- EditMode TDD: platform id picking and validation in `AdUnitIds`/`AdMobSetup` problems, analytics event building,
  purchases-off flags for home and pause, version-code bump, keystore/env validation (pure parts).
- Existing suites stay green; iOS dev build still builds.
- Android dev APK installed on the emulator: launch → consent form (EEA via UMP debug geography) → play levels 1–7
  → interstitial after a win at level ≥ 6 → rewarded +3 on a fail → with "Firebase on" in the tuning panel and adb
  debug mode, events visible in Firebase DebugView and a forced test crash visible in Crashlytics.
- Release AAB builds, is signed with the upload key, and is accepted by an internal-test upload (owner).

## 7. Owner prerequisites (blocking, in order)
1. Install Android Build Support (+ OpenJDK, SDK & NDK) for 6000.6.0f1 in Unity Hub; install Android Studio for the
   emulator.
2. AdMob: add the Android app (package `com.ryoshou.smashit`), create an interstitial and a rewarded unit; send the
   three ids.
3. Firebase: create a project, add the Android app `com.ryoshou.smashit`, download `google-services.json`.
4. Play Console: create the app; give a contact email for the listing and privacy policy.
5. Run the keytool command from the plan; back up the keystore and passwords.

## 8. Left to the builder
How the Firebase SDK is added (registry vs tarball), the analytics parameter names beyond those listed, icon
composition details within §5.5, exact privacy wording, Pages source (`/docs` vs a `gh-pages` branch), screenshot
level choices (owner may override), and the order of work around the owner prerequisites.
