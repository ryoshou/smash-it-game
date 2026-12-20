using Game.Juice;
using Game.Levels;
using Game.Meta;
using Game.Monetization;
using Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Splash, home, room map and pause/settings screens on the main canvas, the AppController, and the debug meta buttons.
    /// </summary>
    internal static class MetaSceneParts
    {
        private const float TitleInset = 48f;  // the tilted title clears the screen edges
        private const int TitleMinFontSize = 80;  // "Kitty Knockout" on the narrowest phone still reads as a title
        // The room map, in reference px: a scrolling card list right under the notebook strip, Back under it; the panel
        // fits an iPad's ~1662-tall canvas (rooms 9–12 spec §7: twelve cards don't fit, so the list scrolls).
        private const float RoomPanelWidth = 870f;  // fits a tall iPhone's ~979-wide canvas
        private const float RoomPanelTop = 112f;  // clear of the notebook strip
        private const float RoomCardHeight = 132f;
        private const float RoomListHeight = 1140f;  // about eight cards in view; panel 1458 tall
        private const float RoomCardGap = 12f;
        private const float RoomPanelFoot = 36f;
        private const float RoomCardInset = 48f;
        private const float RoomBackGap = 30f;
        private const float RoomBackHeight = 120f;
        private const float RoomBackWidth = 480f;
        // Pause / settings, in reference px from the panel's top (links and message from its bottom); PausePanel sets the height.
        private const float PauseWidth = 860f;
        private const float PauseInset = 80f;
        private const float PauseToggleTop = 90f;
        private const float PauseToggleHeight = 100f;
        private const float PauseResumeTop = 520f;
        private const float PauseResumeHeight = 130f;
        private const float PauseRestartTop = 674f;
        private const float PauseHomeTop = 804f;
        private const float PauseButtonHeight = 110f;
        private const float PauseLinksBottom = 115f;
        private const float PauseLinksHeight = 110f;  // Apple's 44 pt minimum tap height
        private const float PauseMessageBottom = 15f;
        private const float PauseMessageHeight = 100f;
        private const float HomeGap = 24f;
        // The level's ribbon over Play's top edge (owner, 2026-12-10; level instead of the room's name 2026-12-14): it dips RibbonOverlap into the button.
        private const float PlayTop = 0.51f;
        private const float RibbonWidth = 560f;
        private const float RibbonHeight = 110f;
        private const float RibbonOverlap = 28f;
        private const int RibbonTextSize = 52;
        private const float NoAdsWidth = 300f;
        private const float NoAdsHeight = 96f;
        private const float ClosetButtonWidth = 420f;
        private const float ClosetButtonHeight = 110f;
        private const float TitleTilt = 4f;
        private const int RoomCards = 12;
        // Bonus sets spec, goal 3: slots for bonus cards after the room cards ("Bonus 1"…); RoomMapPanel puts each
        // right below the room it follows. Three covers Birthday Bash and job 2's two sets.
        private const int BonusCards = 3;
        private const int MapCards = RoomCards + BonusCards;
        // The level picker: a room's levels fit its 25 cells (rooms 1–12 spec), a bonus set's ten use the first ten.
        private const int PickerCells = 25;
        private const float PickerColumnGap = 14f;
        private const int PickerNumberSize = 56;
        private const float PickerStarsInset = 0.08f;  // of the cell's width, each side of the three stars
        private const float PickerStarOutline = 2f;
        private const float BonusRibbonWidth = 220f;
        private const float BonusRibbonHeight = 64f;
        private const float BonusRibbonOverlap = 22f;  // the ribbon sits over the card's top edge
        private const int BonusRibbonTextSize = 30;

        public static AppController Build(UiSceneParts.Parts ui, MonetizationSceneParts.Parts money, GameBootstrap bootstrap,
            SfxPlayer sfx, MusicPlayer music, AppConfig config, UiStrings strings)
        {
            var home = BuildHome(ui.Safe);
            var roomMap = BuildRoomMap(ui.Canvas);
            var levelPicker = BuildLevelPicker(ui.Canvas);
            var closet = ClosetSceneParts.Build(ui.Safe);
            var pause = BuildPause(ui.Canvas);
            var splash = BuildSplash(ui.Canvas);
            var fade = BuildFade(ui.Canvas); // last, so it covers every screen

            var app = bootstrap.gameObject.AddComponent<AppController>();
            PrototypeSceneBuilder.SetReference(app, "bootstrap", bootstrap);
            PrototypeSceneBuilder.SetReference(app, "config", config);
            PrototypeSceneBuilder.SetReference(app, "strings", strings);
            PrototypeSceneBuilder.SetReference(app, "hud", ui.Hud);
            PrototypeSceneBuilder.SetReference(app, "resultPanel", ui.Result);
            PrototypeSceneBuilder.SetReference(app, "splash", splash);
            PrototypeSceneBuilder.SetReference(app, "home", home);
            PrototypeSceneBuilder.SetReference(app, "pause", pause);
            PrototypeSceneBuilder.SetReference(app, "roomMap", roomMap);
            PrototypeSceneBuilder.SetReference(app, "levelPicker", levelPicker);
            PrototypeSceneBuilder.SetReference(app, "closetPanel", closet);
            PrototypeSceneBuilder.SetReference(app, "fade", fade);
            PrototypeSceneBuilder.SetReference(app, "sfx", sfx);
            PrototypeSceneBuilder.SetReference(app, "music", music);
            PrototypeSceneBuilder.SetReference(app, "starTable",
                AssetDatabase.LoadAssetAtPath<StarTable>(StarTableBuilder.TablePath));
            PrototypeSceneBuilder.SetReference(app, "cosmetics",
                AssetDatabase.LoadAssetAtPath<CosmeticCatalog>(MetaAssetBuilder.CosmeticCatalogPath));
            PrototypeSceneBuilder.SetReference(app, "editorAdService", money.Ads);
            PrototypeSceneBuilder.SetReference(app, "deviceAdService", money.DeviceAds);
            PrototypeSceneBuilder.SetReference(app, "purchaseService", money.Store);
            PrototypeSceneBuilder.SetReference(app, "editorAnalytics", money.EditorAnalytics);
            PrototypeSceneBuilder.SetReference(app, "deviceAnalytics", money.DeviceAnalytics);
            return app;
        }

        /// <summary>Playtest buttons under the hidden tuning panel, shown and hidden with it.</summary>
        public static void BuildDebugButtons(Transform debugPanel, AppController app, SimulatedAdService ads)
        {
            var (reset, _) = UiSceneParts.Button("Reset save", debugPanel, new Vector2(0f, -0.16f), new Vector2(0.48f, -0.03f), 40);
            var (offline, offlineLabel) = UiSceneParts.Button("Ads offline", debugPanel, new Vector2(0.52f, -0.16f), new Vector2(1f, -0.03f), 40);
            var (nextRoom, _) = UiSceneParts.Button("Next room", debugPanel, new Vector2(0f, -0.30f), new Vector2(0.48f, -0.17f), 40);
            var (firebase, firebaseLabel) = UiSceneParts.Button("Firebase", debugPanel, new Vector2(0.52f, -0.30f),
                new Vector2(1f, -0.17f), 40);
            var (crash, _) = UiSceneParts.Button("Test crash", debugPanel, new Vector2(0f, -0.44f), new Vector2(0.48f, -0.31f), 40);
            var (unlockSets, _) = UiSceneParts.Button("Unlock sets", debugPanel, new Vector2(0.52f, -0.44f), new Vector2(1f, -0.31f), 40);
            var (playSet, _) = UiSceneParts.Button("Play set", debugPanel, new Vector2(0f, -0.58f), new Vector2(0.48f, -0.45f), 40);
            var (addStars, _) = UiSceneParts.Button("+100 stars", debugPanel, new Vector2(0.52f, -0.58f), new Vector2(1f, -0.45f), 40);
            var (resetStars, _) = UiSceneParts.Button("Reset stars", debugPanel, new Vector2(0f, -0.72f), new Vector2(0.48f, -0.59f), 40);
            var (unlockCloset, _) = UiSceneParts.Button("Unlock Closet", debugPanel, new Vector2(0.52f, -0.72f), new Vector2(1f, -0.59f), 40);
            var (testReminder, _) = UiSceneParts.Button("Reminder 10 s", debugPanel, new Vector2(0f, -0.86f), new Vector2(0.48f, -0.73f), 40);
            PrototypeSceneBuilder.SetReference(debugPanel.GetComponentInParent<DebugTuningPanel>(), "app", app);
            var component = debugPanel.gameObject.AddComponent<DebugMetaButtons>();
            PrototypeSceneBuilder.SetReference(component, "app", app);
            PrototypeSceneBuilder.SetReference(component, "ads", ads);
            PrototypeSceneBuilder.SetReference(component, "resetSaveButton", reset);
            PrototypeSceneBuilder.SetReference(component, "adsOfflineButton", offline);
            PrototypeSceneBuilder.SetReference(component, "adsOfflineLabel", offlineLabel);
            PrototypeSceneBuilder.SetReference(component, "nextRoomButton", nextRoom);
            PrototypeSceneBuilder.SetReference(component, "firebaseButton", firebase);
            PrototypeSceneBuilder.SetReference(component, "firebaseLabel", firebaseLabel);
            PrototypeSceneBuilder.SetReference(component, "testCrashButton", crash);
            PrototypeSceneBuilder.SetReference(component, "unlockSetsButton", unlockSets);
            PrototypeSceneBuilder.SetReference(component, "playSetButton", playSet);
            PrototypeSceneBuilder.SetReference(component, "addStarsButton", addStars);
            PrototypeSceneBuilder.SetReference(component, "resetStarsButton", resetStars);
            PrototypeSceneBuilder.SetReference(component, "unlockClosetButton", unlockCloset);
            PrototypeSceneBuilder.SetReference(component, "testReminderButton", testReminder);
        }

        /// <summary>The flash-in cover: full screen, the splash's cream, no raycast, off until AppController flashes it.</summary>
        private static ScreenFade BuildFade(Transform canvas)
        {
            var root = UiSceneParts.Rect("Fade", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cover = root.gameObject.AddComponent<Image>();
            cover.color = UiStyle.Splash;
            cover.raycastTarget = false;
            var fade = root.gameObject.AddComponent<ScreenFade>();
            PrototypeSceneBuilder.SetReference(fade, "cover", cover);
            root.gameObject.SetActive(false);
            return fade;
        }

        /// <summary>"Kitty Knockout" is wider than the screen at 170: shrink to fit, two lines if that is larger.</summary>
        private static void FitTitle(Text title)
        {
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = TitleMinFontSize;
            title.resizeTextMaxSize = title.fontSize;
        }

        private static SplashScreen BuildSplash(Transform canvas)
        {
            var root = UiSceneParts.Rect("Splash", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.gameObject.AddComponent<Image>().color = UiStyle.Splash;
            var title = UiSceneParts.Label("Title", root, "Kitty Knockout", 170, TextAnchor.MiddleCenter);
            UiSceneParts.Place(title.rectTransform, new Vector2(0f, 0.45f), new Vector2(1f, 0.6f), Vector2.zero, Vector2.zero);
            UiStyle.Title(title);
            FitTitle(title);
            var component = root.gameObject.AddComponent<SplashScreen>();
            PrototypeSceneBuilder.SetReference(component, "titleText", title);
            return component;
        }

        /// <summary>
        /// No backdrop: the desk and the cat show through. The owner's layout (2026-11-12, level on a ribbon over Play 2026-12-14): the
        /// settings gear top right with No Ads under it, the title, Play and Rooms (centred under it) on the floor
        /// between the desk and the slingshot, where the thumb is, so the cat and the slingshot stay in view.
        /// </summary>
        private static HomeScreen BuildHome(Transform safe)
        {
            // Inset from the safe area so the corner buttons clear the screen's rounded corners.
            var root = UiSceneParts.Rect("Home", safe, Vector2.zero, Vector2.one, new Vector2(12f, 12f), new Vector2(-12f, -16f));
            var topRight = Vector2.one;
            var settings = UiStyle.IconButton(UiSceneParts.Rect("Settings", root, topRight, topRight,
                -UiStyle.IconButtonSize, Vector2.zero), CandyLook.Yellow, UiSprites.IconGear);
            float noAdsTop = -UiStyle.IconButtonSize.y - HomeGap;
            var (removeAds, removeAdsLabel) = UiStyle.Candy(UiSceneParts.Rect("Remove Ads", root, topRight, topRight,
                new Vector2(-NoAdsWidth, noAdsTop - NoAdsHeight), new Vector2(0f, noAdsTop)), CandyLook.Red, 40);

            var title = UiSceneParts.Label("Title", root, "Kitty Knockout", 170, TextAnchor.MiddleCenter);
            UiSceneParts.Place(title.rectTransform, new Vector2(0f, 0.74f), new Vector2(1f, 0.88f), new Vector2(TitleInset, 0f),
                new Vector2(-TitleInset, 0f));
            title.rectTransform.localEulerAngles = new Vector3(0f, 0f, TitleTilt);
            UiStyle.Title(title);
            FitTitle(title);
            var subtitle = UiSceneParts.Label("Subtitle", root, "", 72, TextAnchor.MiddleCenter);
            UiSceneParts.Place(subtitle.rectTransform, new Vector2(0f, 0.7f), new Vector2(1f, 0.75f), Vector2.zero, Vector2.zero);
            subtitle.rectTransform.localEulerAngles = new Vector3(0f, 0f, TitleTilt);
            UiStyle.Title(subtitle);
            subtitle.color = Color.white;

            var (play, playLabel) = UiSceneParts.Button("Play", root, new Vector2(0.14f, 0.43f), new Vector2(0.86f, PlayTop), 84);
            var (rooms, roomsLabel) = UiSceneParts.Button("Rooms", root, new Vector2(0.3f, 0.355f), new Vector2(0.7f, 0.415f), 56,
                CandyLook.Blue);
            // Top left, level with the gear: the floor under Rooms is the slingshot's, and nothing may cover it.
            var topLeft = new Vector2(0f, 1f);
            var (closet, closetLabel) = UiStyle.Candy(UiSceneParts.Rect("Closet", root, topLeft, topLeft,
                new Vector2(0f, -ClosetButtonHeight), new Vector2(ClosetButtonWidth, 0f)), CandyLook.Purple, 44);
            StarLabels.Beside(closetLabel, starFirst: false, 44f, isTight: true);
            // Built after Play, so it draws over the button's top edge.
            var playTop = new Vector2(0.5f, PlayTop);
            var ribbon = UiSceneParts.Rect("Level Ribbon", root, playTop, playTop,
                new Vector2(-RibbonWidth / 2f, -RibbonOverlap), new Vector2(RibbonWidth / 2f, RibbonHeight - RibbonOverlap));
            var level = UiStyle.Tab(ribbon, UiSprites.Ribbon, RibbonHeight, RibbonTextSize);

            var component = root.gameObject.AddComponent<HomeScreen>();
            PrototypeSceneBuilder.SetReference(component, "titleText", title);
            PrototypeSceneBuilder.SetReference(component, "subtitleText", subtitle);
            PrototypeSceneBuilder.SetReference(component, "levelText", level);
            PrototypeSceneBuilder.SetReference(component, "playLabel", playLabel);
            PrototypeSceneBuilder.SetReference(component, "playButton", play);
            PrototypeSceneBuilder.SetReference(component, "removeAdsButton", removeAds);
            PrototypeSceneBuilder.SetReference(component, "removeAdsLabel", removeAdsLabel);
            PrototypeSceneBuilder.SetReference(component, "settingsButton", settings);
            PrototypeSceneBuilder.SetReference(component, "roomsButton", rooms);
            PrototypeSceneBuilder.SetReference(component, "roomsLabel", roomsLabel);
            PrototypeSceneBuilder.SetReference(component, "closetButton", closet);
            PrototypeSceneBuilder.SetReference(component, "closetLabel", closetLabel);
            root.gameObject.SetActive(false);
            return component;
        }

        private static PausePanel BuildPause(Transform canvas)
        {
            var dim = UiSceneParts.Rect("Pause", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = UiStyle.Dim; // blocks taps on the game below
            var panel = UiSceneParts.Centred("Panel", dim, PauseWidth, PausePanel.InGameHeight);
            var title = UiStyle.Notebook(panel, "Paused");
            var pop = dim.gameObject.AddComponent<PopIn>();
            PrototypeSceneBuilder.SetReference(pop, "target", panel);

            var (sound, soundLabel) = Toggle("Sound", panel, PauseToggleTop);
            var (music, musicLabel) = Toggle("Music", panel, PauseToggleTop + PauseToggleHeight);
            var (haptics, hapticsLabel) = Toggle("Vibration", panel, PauseToggleTop + 2f * PauseToggleHeight);
            var (reminders, remindersLabel) = Toggle("Reminders", panel, PauseToggleTop + 3f * PauseToggleHeight);
            var (resume, resumeLabel) = UiStyle.Candy(UiSceneParts.Row("Resume", panel, PauseResumeTop, PauseResumeHeight, PauseInset),
                CandyLook.Green, 64);
            var (restart, restartLabel) = UiStyle.Candy(UiSceneParts.Row("Restart", panel, PauseRestartTop, PauseButtonHeight, PauseInset),
                CandyLook.Blue, 56);
            var (home, homeLabel) = UiStyle.Candy(UiSceneParts.Row("Home", panel, PauseHomeTop, PauseButtonHeight, PauseInset),
                CandyLook.Blue, 56);
            // Rarely used, so text links side by side at the foot; the panel's height follows the rows above.
            var links = UiSceneParts.BottomRow("Links", panel, PauseLinksBottom, PauseLinksHeight, PauseInset);
            var (restore, restoreLabel) = UiStyle.TextLink(UiSceneParts.Rect("Restore", links, Vector2.zero, new Vector2(0.5f, 1f),
                Vector2.zero, Vector2.zero), "Restore purchases", 34);
            var (privacy, privacyLabel) = UiStyle.TextLink(UiSceneParts.Rect("Privacy", links, new Vector2(0.5f, 0f), Vector2.one,
                Vector2.zero, Vector2.zero), "Privacy policy", 34);
            // Shown only where AdMob asks for it (GDPR), as a second links row above the first; PausePanel adds its height.
            var choicesRow = UiSceneParts.BottomRow("Privacy Choices", panel, PauseLinksBottom + PauseLinksHeight,
                PauseLinksHeight, PauseInset);
            var (choices, choicesLabel) = UiStyle.TextLink(UiSceneParts.Rect("Link", choicesRow, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero), "Privacy choices", 34);
            var message = UiSceneParts.Label("Message", panel, "", 36, TextAnchor.MiddleCenter);
            UiSceneParts.Place(message.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, PauseMessageBottom),
                new Vector2(0f, PauseMessageBottom + PauseMessageHeight));

            var component = dim.gameObject.AddComponent<PausePanel>();
            PrototypeSceneBuilder.SetReference(component, "panel", panel);
            PrototypeSceneBuilder.SetReference(component, "titleText", title);
            PrototypeSceneBuilder.SetReference(component, "soundToggle", sound);
            PrototypeSceneBuilder.SetReference(component, "soundLabel", soundLabel);
            PrototypeSceneBuilder.SetReference(component, "musicToggle", music);
            PrototypeSceneBuilder.SetReference(component, "musicLabel", musicLabel);
            PrototypeSceneBuilder.SetReference(component, "hapticsToggle", haptics);
            PrototypeSceneBuilder.SetReference(component, "hapticsLabel", hapticsLabel);
            PrototypeSceneBuilder.SetReference(component, "remindersToggle", reminders);
            PrototypeSceneBuilder.SetReference(component, "remindersLabel", remindersLabel);
            PrototypeSceneBuilder.SetReference(component, "resumeButton", resume);
            PrototypeSceneBuilder.SetReference(component, "resumeLabel", resumeLabel);
            PrototypeSceneBuilder.SetReference(component, "restartButton", restart);
            PrototypeSceneBuilder.SetReference(component, "restartLabel", restartLabel);
            PrototypeSceneBuilder.SetReference(component, "homeButton", home);
            PrototypeSceneBuilder.SetReference(component, "homeLabel", homeLabel);
            PrototypeSceneBuilder.SetReference(component, "restoreButton", restore);
            PrototypeSceneBuilder.SetReference(component, "restoreLabel", restoreLabel);
            PrototypeSceneBuilder.SetReference(component, "privacyButton", privacy);
            PrototypeSceneBuilder.SetReference(component, "privacyLabel", privacyLabel);
            PrototypeSceneBuilder.SetReference(component, "privacyChoicesButton", choices);
            PrototypeSceneBuilder.SetReference(component, "privacyChoicesLabel", choicesLabel);
            PrototypeSceneBuilder.SetReference(component, "messageText", message);
            dim.gameObject.SetActive(false);
            return component;
        }

        /// <summary>
        /// A dimmed card list: one card per room (name, levels, progress bar, a Play/Replay badge or a lock) and Back. The
        /// current room's card and each badge's state swap pack sprites at runtime (RoomMapPanel).
        /// </summary>
        private static RoomMapPanel BuildRoomMap(Transform canvas)
        {
            var dim = UiSceneParts.Rect("Room Map", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = UiStyle.Dim; // blocks taps on the game below
            float backTop = RoomPanelTop + RoomListHeight + RoomBackGap;
            var panel = UiSceneParts.Centred("Panel", dim, RoomPanelWidth, backTop + RoomBackHeight + RoomPanelFoot);
            var title = UiStyle.Notebook(panel, "Rooms");
            var pop = dim.gameObject.AddComponent<PopIn>();
            PrototypeSceneBuilder.SetReference(pop, "target", panel);
            var (scroll, list) = RoomList(panel);
            var cards = new Button[MapCards];
            var cardFaces = new Image[MapCards];
            var names = new Text[MapCards];
            var details = new Text[MapCards];
            var statuses = new Text[MapCards];
            var statusFaces = new Image[MapCards];
            var starTexts = new Text[MapCards];
            var locks = new GameObject[MapCards];
            var fills = new RectTransform[MapCards];
            var groups = new CanvasGroup[MapCards];
            var ribbons = new GameObject[MapCards];
            var ribbonTexts = new Text[MapCards];
            for (int i = 0; i < MapCards; i++)
            {
                string cardName = i < RoomCards ? $"Room {i + 1}" : $"Bonus {i - RoomCards + 1}";
                var card = UiSceneParts.Row(cardName, list, 0f, RoomCardHeight, 0f);
                card.gameObject.AddComponent<LayoutElement>().preferredHeight = RoomCardHeight;
                var face = cardFaces[i] = UiStyle.Card(card);
                groups[i] = card.gameObject.AddComponent<CanvasGroup>();
                cards[i] = card.gameObject.AddComponent<Button>();
                cards[i].targetGraphic = face;

                names[i] = UiSceneParts.Label("Name", card, "Room", 46, TextAnchor.MiddleLeft);
                UiSceneParts.Place(names[i].rectTransform, new Vector2(0.05f, 0.52f), new Vector2(0.68f, 0.95f), Vector2.zero, Vector2.zero);
                details[i] = UiSceneParts.Label("Detail", card, "", 28, TextAnchor.MiddleLeft);
                UiSceneParts.Place(details[i].rectTransform, new Vector2(0.05f, 0.3f), new Vector2(0.68f, 0.54f), Vector2.zero, Vector2.zero);
                details[i].resizeTextForBestFit = true;
                details[i].resizeTextMinSize = 20;
                details[i].resizeTextMaxSize = 28;
                var bar = UiSceneParts.Rect("Bar", card, new Vector2(0.05f, 0.1f), new Vector2(0.66f, 0.24f), Vector2.zero, Vector2.zero);
                fills[i] = UiStyle.Bar(bar);

                // The right column: the stars the room's levels earned over the Play / Replay / lock badge.
                starTexts[i] = UiSceneParts.Label("Stars", card, "", 30, TextAnchor.MiddleCenter);
                UiSceneParts.Place(starTexts[i].rectTransform, new Vector2(0.71f, 0.62f), new Vector2(0.95f, 0.94f), Vector2.zero, Vector2.zero);
                starTexts[i].resizeTextForBestFit = true;
                starTexts[i].resizeTextMinSize = 20;
                starTexts[i].resizeTextMaxSize = 30;
                StarLabels.Beside(starTexts[i], starFirst: true, 30f, isTight: true);
                var status = UiSceneParts.Rect("Status", card, new Vector2(0.71f, 0.08f), new Vector2(0.95f, 0.62f), Vector2.zero, Vector2.zero);
                statuses[i] = UiStyle.Badge(status, CandyLook.Green, 38);
                statusFaces[i] = statuses[i].transform.parent.GetComponent<Image>();
                locks[i] = UiStyle.BadgeIcon(statuses[i], UiSprites.IconLock).gameObject;
                (ribbons[i], ribbonTexts[i]) = BonusRibbon(card);
            }
            var backRect = UiSceneParts.Rect("Back", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-RoomBackWidth / 2f, -(backTop + RoomBackHeight)), new Vector2(RoomBackWidth / 2f, -backTop));
            var (back, backLabel) = UiStyle.Candy(backRect, CandyLook.Blue, 56);

            var component = dim.gameObject.AddComponent<RoomMapPanel>();
            PrototypeSceneBuilder.SetReference(component, "scroll", scroll);
            PrototypeSceneBuilder.SetReference(component, "titleText", title);
            PrototypeSceneBuilder.SetReference(component, "backButton", back);
            PrototypeSceneBuilder.SetReference(component, "backLabel", backLabel);
            UiSceneParts.SetArray(component, "cards", cards);
            UiSceneParts.SetArray(component, "cardFaces", cardFaces);
            UiSceneParts.SetArray(component, "nameTexts", names);
            UiSceneParts.SetArray(component, "detailTexts", details);
            UiSceneParts.SetArray(component, "statusTexts", statuses);
            UiSceneParts.SetArray(component, "statusFaces", statusFaces);
            UiSceneParts.SetArray(component, "starTexts", starTexts);
            UiSceneParts.SetArray(component, "locks", locks);
            UiSceneParts.SetArray(component, "fills", fills);
            UiSceneParts.SetArray(component, "cardGroups", groups);
            UiSceneParts.SetArray(component, "ribbons", ribbons);
            UiSceneParts.SetArray(component, "ribbonTexts", ribbonTexts);
            PrototypeSceneBuilder.SetReference(component, "cardSprite", UiSprites.CardCream);
            PrototypeSceneBuilder.SetReference(component, "currentCardSprite", UiSprites.CardCurrent);
            PrototypeSceneBuilder.SetReference(component, "playSprite", UiSprites.ButtonFace(CandyLook.Green.Pack));
            PrototypeSceneBuilder.SetReference(component, "replaySprite", UiSprites.ButtonFace(CandyLook.Blue.Pack));
            PrototypeSceneBuilder.SetReference(component, "lockedSprite", UiSprites.ButtonFace(CandyLook.Black.Pack));
            dim.gameObject.SetActive(false);
            return component;
        }

        /// <summary>
        /// The level picker: a notebook with a five-column grid of pack cards (number over three small stars, or a padlock)
        /// and Back. LevelPickerPanel sizes the notebook to the rows it shows.
        /// </summary>
        private static LevelPickerPanel BuildLevelPicker(Transform canvas)
        {
            var dim = UiSceneParts.Rect("Level Picker", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = UiStyle.Dim; // blocks taps on the game below
            var panel = UiSceneParts.Centred("Panel", dim, RoomPanelWidth, LevelPickerPanel.HeightFor(PickerCells));
            var title = UiStyle.Notebook(panel, "Levels");
            var pop = dim.gameObject.AddComponent<PopIn>();
            PrototypeSceneBuilder.SetReference(pop, "target", panel);
            var grid = UiSceneParts.Row("Grid", panel, LevelPickerPanel.GridTop, 0f, RoomCardInset);
            float gridWidth = RoomPanelWidth - 2f * RoomCardInset;
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = LevelPickerPanel.Columns;
            layout.spacing = new Vector2(PickerColumnGap, LevelPickerPanel.RowGap);
            layout.cellSize = new Vector2(
                (gridWidth - (LevelPickerPanel.Columns - 1) * PickerColumnGap) / LevelPickerPanel.Columns, LevelPickerPanel.CellHeight);
            layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            layout.childAlignment = TextAnchor.UpperLeft;
            var cells = new Button[PickerCells];
            var faces = new Image[PickerCells];
            var numbers = new Text[PickerCells];
            var stars = new Image[PickerCells * LevelPickerPanel.StarsPerCell];
            var locks = new GameObject[PickerCells];
            var groups = new CanvasGroup[PickerCells];
            for (int i = 0; i < PickerCells; i++)
            {
                var cell = UiSceneParts.Rect($"Level {i + 1}", grid, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                faces[i] = UiStyle.Card(cell);
                groups[i] = cell.gameObject.AddComponent<CanvasGroup>();
                cells[i] = cell.gameObject.AddComponent<Button>();
                cells[i].targetGraphic = faces[i];
                numbers[i] = UiSceneParts.Label("Number", cell, "", PickerNumberSize, TextAnchor.MiddleCenter);
                UiSceneParts.Place(numbers[i].rectTransform, new Vector2(0f, 0.46f), new Vector2(1f, 0.94f), Vector2.zero, Vector2.zero);
                for (int s = 0; s < LevelPickerPanel.StarsPerCell; s++)
                {
                    float left = PickerStarsInset + s * (1f - 2f * PickerStarsInset) / LevelPickerPanel.StarsPerCell;
                    float right = left + (1f - 2f * PickerStarsInset) / LevelPickerPanel.StarsPerCell;
                    var star = UiSceneParts.Rect($"Star {s + 1}", cell, new Vector2(left, 0.1f), new Vector2(right, 0.42f), Vector2.zero, Vector2.zero);
                    var icon = stars[i * LevelPickerPanel.StarsPerCell + s] = star.gameObject.AddComponent<Image>();
                    icon.sprite = UiSprites.IconStar;
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    var outline = star.gameObject.AddComponent<Outline>();
                    outline.effectColor = UiStyle.Ink;
                    outline.effectDistance = new Vector2(PickerStarOutline, -PickerStarOutline);
                }
                var padlock = UiSceneParts.Rect("Lock", cell, new Vector2(0.28f, 0.08f), new Vector2(0.72f, 0.44f), Vector2.zero, Vector2.zero);
                var padlockImage = padlock.gameObject.AddComponent<Image>();
                padlockImage.sprite = UiSprites.IconLock;
                padlockImage.preserveAspect = true;
                padlockImage.raycastTarget = false;
                locks[i] = padlock.gameObject;
            }
            var backRect = UiSceneParts.Rect("Back", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-RoomBackWidth / 2f, LevelPickerPanel.Foot), new Vector2(RoomBackWidth / 2f, LevelPickerPanel.Foot + LevelPickerPanel.BackHeight));
            var (back, backLabel) = UiStyle.Candy(backRect, CandyLook.Blue, 56);

            var component = dim.gameObject.AddComponent<LevelPickerPanel>();
            PrototypeSceneBuilder.SetReference(component, "panel", panel);
            PrototypeSceneBuilder.SetReference(component, "titleText", title);
            PrototypeSceneBuilder.SetReference(component, "backButton", back);
            PrototypeSceneBuilder.SetReference(component, "backLabel", backLabel);
            UiSceneParts.SetArray(component, "cells", cells);
            UiSceneParts.SetArray(component, "faces", faces);
            UiSceneParts.SetArray(component, "numbers", numbers);
            UiSceneParts.SetArray(component, "stars", stars);
            UiSceneParts.SetArray(component, "locks", locks);
            UiSceneParts.SetArray(component, "groups", groups);
            PrototypeSceneBuilder.SetReference(component, "cardSprite", UiSprites.CardCream);
            PrototypeSceneBuilder.SetReference(component, "currentCardSprite", UiSprites.CardCurrent);
            dim.gameObject.SetActive(false);
            return component;
        }

        /// <summary>The yellow pack ribbon over a bonus card's top-right corner ("Bonus"); hidden on room cards.</summary>
        private static (GameObject, Text) BonusRibbon(RectTransform card)
        {
            var corner = new Vector2(0.97f, 1f);
            var rect = UiSceneParts.Rect("Ribbon", card, corner, corner,
                new Vector2(-BonusRibbonWidth, BonusRibbonOverlap - BonusRibbonHeight), new Vector2(0f, BonusRibbonOverlap));
            var label = UiStyle.Tab(rect, UiSprites.Ribbon, BonusRibbonHeight, BonusRibbonTextSize);
            rect.gameObject.SetActive(false);
            return (rect.gameObject, label);
        }

        /// <summary>The cards' scroll view: a masked viewport under the title, its content stacking the active cards
        /// top-down (inactive ones take no room) and growing to fit them.</summary>
        private static (ScrollRect, RectTransform) RoomList(RectTransform panel)
        {
            var viewport = UiSceneParts.Row("Cards", panel, RoomPanelTop, RoomListHeight, RoomCardInset);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f); // drag anywhere in the list
            var content = UiSceneParts.Row("Content", viewport, 0f, 0f, 0f);
            content.pivot = new Vector2(0.5f, 1f);
            var stack = content.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.spacing = RoomCardGap;
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;
            return (scroll, content);
        }

        /// <summary>A label on the left and an on/off switch on the right, `top` px down the panel; the whole row is the tap target.</summary>
        private static (Toggle, Text) Toggle(string name, Transform panel, float top)
        {
            var row = UiSceneParts.Row(name, panel, top, PauseToggleHeight, PauseInset);
            row.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f); // invisible hit area
            var label = UiSceneParts.Label("Label", row, name, 60, TextAnchor.MiddleLeft);
            UiSceneParts.Place(label.rectTransform, Vector2.zero, new Vector2(0.7f, 1f), Vector2.zero, Vector2.zero);
            return (UiStyle.Switch(row), label);
        }
    }
}
