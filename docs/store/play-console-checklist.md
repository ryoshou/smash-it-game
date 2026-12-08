# Kitty Knockout: Play Console checklist (owner)

Answers below match what v1.0.0 ships: Google Mobile Ads (AdMob + UMP consent), Firebase Analytics, Firebase
Crashlytics, no purchases, no accounts, progress saved only on the phone. Change them if the app changes.

## 1. Create the app
- App name: **Kitty Knockout: Desk Smash** · Default language: English (United States)
- App or game: **Game** · Free or paid: **Free**
- Accept the declarations (Developer Program Policies, US export laws).

## 2. Signing
- Use **Play App Signing** (Google holds the app signing key).
- Upload key: `~/.android-keys/smashit-upload.keystore` (made with the plan's keytool command). Back up the file and
  both passwords; losing them means asking Google support for an upload-key reset.

## 3. App content
| Section | Answer |
|---|---|
| Privacy policy | https://ryoshou.github.io/smash-it-game/privacy/ |
| App access | All functionality available without special access |
| Ads | **Yes, my app contains ads** |
| Content rating (IARC questionnaire) | Category: Game. No violence against people or animals (objects are knocked off a desk), no blood, no sexual content, no profanity, no drugs, no gambling, no user interaction or sharing, no location sharing, no digital purchases. Expect Everyone / PEGI 3 |
| Target audience | **13–15, 16–17, 18 and over** only (not under 13, so the app stays out of the Families programme; spec §2) |
| Appeals to children? | Answer honestly: the art is cartoonish; state it is designed for a general audience |
| News app | No |
| Government app | No |
| Financial features | None |
| Health | None |
| Data safety | See §4 |
| Advertising ID | **Yes**, used for advertising and analytics (the AD_ID permission comes from the ads SDK) |

## 4. Data safety
- Does the app collect or share user data? **Yes**
- Is all data encrypted in transit? **Yes**
- Can users request deletion? **No** (no accounts; data is tied to device identifiers). Players can reset the
  advertising ID in Android settings and change ad consent with *Privacy choices* in the game's settings.

| Data type | Collected | Shared | Purpose | Optional? |
|---|---|---|---|---|
| Device or other IDs (advertising ID, app instance ID) | Yes | Yes (Google) | Advertising or marketing, Analytics, Fraud prevention | No |
| App interactions (levels played, ads viewed) | Yes | No | Analytics | No |
| Crash logs | Yes | No | App functionality (stability) | No |
| Diagnostics (device model, OS, performance) | Yes | No | App functionality, Analytics | No |
| Approximate location (from IP, by the ads SDK) | Yes | Yes (Google) | Advertising or marketing | No |

Processing is "ephemeral: no" for all. Google's own guidance for AdMob and Firebase is linked from the privacy policy.

## 5. Store listing
Text and graphics: `docs/store/play-listing.md`, `docs/store/feature-graphic.png`, `docs/store/play-icon-512.png`,
`docs/store/screenshots/`. Contact email: trantien308@gmail.com (public on the listing).

## 6. Countries (soft launch)
Philippines, Canada, Australia, New Zealand (English listing; no EU/UK, so the consent form isn't on the day-one path).
Change in *Production → Countries/regions* and for each testing track.
Before adding any EEA/UK/Swiss country: play events must follow the player's consent choice (TCF purpose 1 →
`FirebaseAnalytics.SetConsent`). v1 starts them once the consent step finishes, whatever the choice, which is only
right where no form is shown.

## 7. Release path
1. **Internal testing**: upload `Builds/Android/smashit-1.0.0-<code>.aab`, add yourself, install from the Play link.
2. **Closed testing**: new personal accounts need **at least 12 testers opted in for 14 days in a row** before
   production access. Add testers by email list or Google Group; share the opt-in link.
3. **Apply for production** after the 14 days, then **Production** release in the countries above.
Every upload needs a new version code: `tools/unity/build.sh android-release` uses the current one and moves it on;
commit `ProjectSettings/ProjectSettings.asset` after each release build.

## 8. Before the first release (AdMob / Firebase)
- AdMob → Privacy & messaging: a **European regulations (GDPR) message for the Android app**, published. Without it
  the consent check fails in **every** country: no ads and no play events. **Blocker:** after publishing it, rerun the
  emulator ads/consent check (plan Task 5) and see a test ad before promoting the internal-test build.
- AdMob → Apps → Kitty Knockout (Android): link it to the Play listing once it is live.
- Google Cloud console → APIs & Services → Credentials: restrict the Android API key in `google-services.json` to
  package `com.ryoshou.smashit` + the Play app-signing SHA-1 (the key is public in the repo and inside the app).
- `app-ads.txt` is a follow-up (needs a site at a domain root); ads serve without it.
