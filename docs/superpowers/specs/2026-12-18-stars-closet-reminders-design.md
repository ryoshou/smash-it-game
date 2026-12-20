# Stars, the Closet and reminders: reasons to come back

Status: built (2026-12-21) on branch feat/stars-closet-reminders; approved 2026-12-20. Debug panel: +100 stars, Reset stars, Unlock Closet, Reminder 10 s. Ships in v1.0.0: the Play soft launch waits for it (owner
2026-12-20), so retention is measured with it.

## Intent and why

The game today brings players back only with "the next level" and the bonus sets on the room map. Nothing collects
across levels, and nothing reaches out to a player who has left. The soft launch will measure day-1 and day-7
retention (launch spec §10), so the owner wants three things in v1 that give players a reason to return
(owner 2026-12-18, options 1, 3 and 4 of the brainstorm):

1. **Stars per level** (1–3), from shots left when the level is won.
2. **A Closet** where players **buy** whole cats and accessories with the stars they have collected (owner:
   "bought by users via star collected"). Stars are a spendable balance.
3. **Reminder notifications**: local, on the phone, at most one a day.

The owner also wants these to **grow rewarded-ad revenue, not cut it** (owner 2026-12-18): the +3-shots continue must
stay worth watching, and a new "double your stars" rewarded ad sits on the win panel.

This reverses two earlier calls, by the owner, on 2026-12-18: the original design's non-goal "coins and a currency
economy, a shop" (stars are now a currency, the Closet a shop), and the bonus-sets non-goal "no stars or cosmetics" for
finishing a set (bonus levels now earn stars).

Success: a player wins level 12 with shots to spare, sees ★★★ fill in, taps "Watch: double", buys the calico cat in the
Closet a few levels later, puts the chef hat on it, and two days after their last session gets "Your cat has its eye on
that mug…" and comes back.

## Goals

### 1. Stars

1. **Rule (owner):** a win earns 1, 2 or 3 stars from the **shots left at the moment of the win**. Shots added by the
   +3 continue count like any other: run out, watch, win with 2 left → 3★ if that level's 3★ needs 2 left.
   A loss earns nothing.
2. **Per-level thresholds (owner picked approach A):** each level stores `threeStarShotsLeft` and `twoStarShotsLeft`;
   1★ is any win. They are set by an editor step from the playtest bot's report (`medianShotsOnWin` per level, already
   in `docs/playtest/*-report.json`). Constraints: `threeStarShotsLeft ≥ 1`, `twoStarShotsLeft < threeStarShotsLeft`,
   `twoStarShotsLeft ≥ 0`, and both ≤ `shots − 1`. Levels with 1 shot give 3★ for any win.
   [Claude's call] 1★ must stay reachable on every level with 3 or more shots, so a level never makes every win 2★+:
   for `shots ≥ 3`, `threeStarShotsLeft = clamp(shots − round(median), 2, shots − 1)` and
   `twoStarShotsLeft = threeStarShotsLeft / 2` (integer, so ≥ 1); levels with 2 shots use 1 / 0. The threshold test
   checks this. Its numbers (rounding, any offset) live in a config asset,
   not code. The builder may change the formula if the bot data shows a better fit; the aim is that a careful player
   gets 3★ on most normal levels and a hard level's 3★ feels earned. [Claude's call] The bot only sets the starting
   values (it aims with noise and never uses the continue); the owner plays a sample of levels per room on the phone
   at the stars checkpoint, and the config numbers are tuned from that and from soft-launch `level_win.stars` data.
   Note (owner was told): the continue arrives at 0 shots, so a continue win can reach 3★ only where
   `threeStarShotsLeft ≤ 2`.
3. **Kept in step with layouts:** each stored threshold carries the level's layout fingerprint (the same fingerprint
   the playtest report uses). An EditMode test fails when a level's fingerprint no longer matches, the same way
   `PlaytestReportTests` does today; the fix is re-running the bot, then the star step.
4. **Earning only the difference:** the save keeps each level's best stars. A win adds `max(0, new − best)` to the
   balance. Replaying a 3★ level adds nothing. This holds after the 300 → 1 wrap. Bonus-set levels earn stars the
   same way, kept apart per set.
5. **Shown on:**
   - the **win panel**: three stars fill in one by one (empty outlines for the ones not earned), above the existing
     buttons, with the stars this win added ("+2★") and the new balance;
   - the **room map**: each room card shows "★ 41/75", each bonus card "★ 12/30";
   - the **home screen**: the star balance beside the Closet button.
   - a **level picker** (owner 2026-12-20): tapping a room the player has finished (or reached) on the room map opens
     that room's levels as a grid, each with its best stars (empty outlines if not yet won); levels past the player's
     saved level are locked. Tapping a level plays it. Playing an earlier level never moves the saved main level back,
     and a win there goes back to the picker rather than on to the next level. Bonus sets get the same picker once
     finished. Built by an editor script in UiStyle, with its own snapshot screen (`--screen levels`).
6. **Double your stars (owner):** when a win adds at least 1 star, the win panel offers "Watch: ★+2 → ★+4", a
   rewarded ad that doubles the stars **this win added** (not the level's total, not the balance). Once per win.
   Watching it **counts as that win's ad**: no interstitial follows that win, and interstitial pacing resets as if one
   had been shown. Declining leaves the interstitial rules unchanged. Hidden when no rewarded ad is ready (checked
   when the panel opens, never per frame) and when the win added 0 stars.

### 2. The Closet

1. **Entry:** a Closet button on the home screen, with the star balance. [Claude's call] It opens a notebook-style
   panel over the lower part of the screen; the **live cat in the scene stays visible above it**, and tapping an item
   puts it on that cat at once, owned or not, as a try-on. Closing the Closet puts back what is worn.
2. **Two tabs: Cats and Hats.** Each item card shows the item, its price, and one state: price (can't afford: price
   greyed), "Buy" (can afford), "Wear", or "Worn". Buying asks once ("Buy Calico for 60★?"), takes the stars, and wears
   the item.
3. **Wearing:** one cat and at most one accessory at a time (an accessory can be taken off). Both are saved and shown
   in every level and on home.
4. **Cats in v1 (owner):** orange is free and worn by default. Calico and happy-coat, both already built, are the
   first two cats on sale. This settles the open "which default cat" question: orange, the others are bought. New
   whole cats come after the soft launch, each as its own Meshy job.
5. **Accessories in v1:** about six, all worn on top of the head. [Claude's call] One per early room/set, e.g. party hat (Birthday Bash), chef hat (Kitchen), beret (Café), straw hat (Garden), wizard
   hat (Library), crown (Gaming Den). The exact list is the builder's call within "sits on the top of the head".
   Glasses, collars and anything round the face or neck are out of v1 (they would need a second spot per cat).
6. **One size fits every cat (owner):** every accessory is made at **one standard size that fits the smallest cat's
   head** and is worn on every cat **as is**: no per-cat scale, offset or refit, ever. [Claude's call] Each cat has
   one **hat spot**: a point on the top of its head, under its head bone (the head is rigid, so it never wobbles),
   added by the cat's editor builder, not by hand. A new hat needs no per-cat work; a new cat needs only its hat spot.
   On bigger cats a hat looks a little small; that's accepted.
7. **Prices** live in a config asset with the item list (id, kind, price, prefab/skin, display name in UiStrings).
   [Claude's call] starting prices, to be tuned from soft-launch data: hats 30–60★, Calico 80★, Happy-coat 140★, rising
   in list order. The aim: a player who mostly gets 2★, and doubles about a third of wins, can buy something new about
   once per room (~25 levels).
8. **Accessory art:** Meshy-made, like the bonus props (prompts, task ids and credits in `tools/blender/meshy/`), with a
   licence row each. The owner approved spending Meshy credits on **six hats** (2026-12-20), retries included; log the
   credits used, and ask before going far past the Birthday Bash spend (~290). They are props on the cat, not physics props: no colliders, no breaking.

### 3. Reminders

1. **Local notifications only**, scheduled on the phone. No server, no Firebase Cloud Messaging. Uses Unity's mobile
   notifications package (`com.unity.mobile.notifications`); the owner approved adding it by picking this option
   (2026-12-18). Add it with `unity command package_add`.
2. **Schedule:** whenever the app goes to the background or quits, every pending reminder is cancelled and up to three
   are scheduled: about 24 h, 3 days and 7 days after now. After the 7-day one, nothing more until the player comes
   back. Opening the app cancels all pending reminders. At most one fires per day. [Claude's call] Quiet hours: a
   reminder that would land between 22:00 and 09:00 local time moves to 10:00.
3. **Text** (in UiStrings, picked at schedule time):
   - if the player is within reach of a Closet item they don't own: "You're 12★ from the Chef hat!";
   - otherwise one of a few cat lines ("Your cat has its eye on that mug…").
   The tap opens the app normally (home screen); no deep link.
4. **Permission:** Android 13+ needs the notification permission. It is asked **after the player's first win**, not at
   launch, and only once. Declined → no reminders, no second ask (the Pause switch can't re-prompt; it says to allow
   them in system settings if they were refused).
5. **Pause settings** gain a "Reminders" switch (on by default once allowed). Off cancels everything pending.
6. **iOS:** the code builds and runs on iOS but schedules nothing and asks for nothing until the iOS release.

### 4. Shared

1. **Save v3** adds: star balance; best stars per main level (keyed by level id) and per bonus-set level; owned item
   ids; worn cat id; worn accessory id (or none); reminders on/off; notification permission asked. A v2 save loads as
   0★, nothing owned, orange worn, no accessory. Bad or tampered data is trimmed like the bonus arrays are today.
2. **Analytics** (through the existing gate): `level_win` gains `stars`; new `double_stars` (level, stars added),
   `closet_buy` (item, price, balance after), `closet_wear` (item), `reminder_opened` if the package reports the launch
   came from a notification. `ad_shown` gains a placement (`continue` / `double` / `interstitial`).
3. **Debug panel:** add 100★, reset stars, unlock all Closet items, fire a test reminder in 10 s. The current
   cat-switch button keeps working (it now changes the worn cat).
4. **Tools:** `snapshot.sh --screen closet` and `--screen levels`, the win screen shows stars, `--hat <id>` puts an accessory on the snapshot
   cat. The playtest bot is unchanged; a new editor step `Smash/…` (and a `run-method` entry) writes the thresholds.

## Non-goals (v1)

- Buying stars with money; purchases stay off (`purchasesEnabled`).
- New whole cats (after the soft launch).
- Accessories off the top of the head (glasses, collars, scarves); more than one accessory at once.
- Server push, deep links, daily rewards, streaks, leaderboards, lives, boosters.
- Changing any approved feel: ShotTuning defaults, shot counts per level, layouts, camera, pouch, ball. Stars read
  shots; they never change them.

## Anti-goals

- Stars that feel random: two levels that look alike giving 3★ to everyone and to no one.
- Pushy ads: the double button is optional and replaces the interstitial for that win. No forced ad is added.
- Reminders that nag: more than one a day, at night, or after the player turned them off.
- Re-fitting work: any accessory that needs per-cat adjustment breaks the owner's one-size rule.
- Losing anything a player bought or earned on update (save migration must keep every v2 save working).

## Constraints

- Pure rules in `Core/` / `Meta/` with EditMode tests first (≥ 80% coverage of `Game.Core`, `Game.Levels`); MonoBehaviours
  only show and route. Every number in a config asset, every player-visible word in UiStrings.
- No allocations in `Update`; the rewarded-ad ready check only when a panel opens.
- UI follows UiStyle (dobo_ui pack, notebook popups, CandyLook colours); built by editor scripts, not by hand.
- Notification package and its Android manifest/permission settings are the only ProjectSettings/package changes.
- iOS builds must keep working.
- Release builds keep refusing without AdMob ids; the double button uses the existing rewarded unit.

## Approaches considered

How each level's star thresholds are set:

- **A. Stored per level, set from the playtest bot (picked by the owner, 2026-12-18).** Stars track how hard each
  layout really is, so stars come in at a steady rate and shop prices hold. Cost: one more step after any layout
  change, guarded by a fingerprint test.
- **B. One rule for all levels** (e.g. 3★ with half the shots left). Nothing to keep in step, but ignores layout: some
  levels give 3★ to everyone, others to no one, and prices drift.

How the ad continue interacts with stars (owner's decision, 2026-12-18):

- Considered: cap a continue win at 1★ (cut ad appeal; rejected by the owner), let it reach 2★ (muddies stars, no new
  ad slot). **Picked:** continue shots count as shots left, so a continue can still earn full stars, plus a separate
  double-stars rewarded ad on the win panel.

Already one sensible way: prices and items in a config asset; hat spots added by the cat builder; local notifications
(server push needs a backend for nothing gained).

## Left to the builder

- Where the thresholds are stored (fields on `LevelDef`, or a separate star table asset keyed by level id with the
  fingerprint) and the exact formula, within goal 1.2.
- Exact Closet and level-picker layout, card art and the try-on interaction, within UiStyle.
- The six accessories and their Meshy prompts, within "top of the head, one standard size".
- Reminder wording beyond the two kinds in 3.3.
- Starting prices, within the aim in 2.7.
