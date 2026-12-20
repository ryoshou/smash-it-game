using Game.Core;
using Game.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// Portrait canvas with the HUD (top, inside the safe area) and the result panel (centre), plus the EventSystem.
    /// The look (font, rounded shapes, palette) is UiStyle's.
    /// </summary>
    internal static class UiSceneParts
    {
        private static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);
        // The floating HUD (owner, 2026-12-10): no bar behind it. Shots tile top left under its tab, Level label in the
        // middle, the gear top right. Reference px.
        private const float HudHeight = 230f;
        private const float HudSide = 36f;  // in from the screen's rounded corners
        private const float ShotsTileSize = 170f;
        private const float ShotsTabWidth = 150f;
        private const float ShotsTabHeight = 58f;
        private const float ShotsTabRise = 16f;  // the tab's top above the tile's: it covers the tile's top band
        private const float ShotsTileUnits = 2.4f;  // a thin top band, hidden under the tab
        private const int ShotsNumberSize = 96;
        private const float LevelWidth = 380f;
        private const float LevelHeight = 76f;
        private const float LevelTop = 30f;
        private const float GearTop = 10f;
        private const int LevelTextSize = 44;
        private const int HudLabelMinSize = 20;
        private const int DebugSliderCount = 7;
        // The result card, in reference px: the notebook strip, the main button, the reveal bar or Retry, then Home and Replay.
        private const float ResultWidth = 864f;
        private const float StarSize = 110f;
        private const float StarGap = 16f;
        private const float StarOutline = 4f;
        private const float DoubleStarSize = 56f;
        private const float StarsTextHeight = 56f;
        private const float DoubleHeight = 100f;  // the "double your stars" button under the stars
        private const float StarsBand = StarSize + StarsTextHeight + ResultGap + DoubleHeight + ResultGap;  // stars + double, above the buttons
        private const float ResultHeight = 584f + StarsBand;
        private const float StarsTop = 110f;  // clear of the notebook strip
        private const float ResultTop = StarsTop + StarsBand;
        private const float ResultInset = 60f;
        private const float ResultPrimaryHeight = 140f;
        private const float ResultGap = 24f;
        private const float ResultSecondaryHeight = 110f;
        private const float ResultIconGap = 40f;
        private const float ResultDrop = ResultHeight / 2f - ResultTop - ResultPrimaryHeight / 2f;
        private const float SunburstScale = 1.6f;  // the rays' side, by the card's width

        public readonly struct Parts
        {
            public readonly Transform Canvas;
            /// <summary>Full-screen rect fitted to the safe area: screens with corner buttons build inside it.</summary>
            public readonly Transform Safe;
            public readonly Hud Hud;
            public readonly Text LevelLabel;
            public readonly ResultPanel Result;

            public Parts(Transform canvas, Transform safe, Hud hud, Text levelLabel, ResultPanel result)
            {
                Canvas = canvas;
                Safe = safe;
                Hud = hud;
                LevelLabel = levelLabel;
                Result = result;
            }
        }

        public static Parts Build()
        {
            var canvasGo = new GameObject("UI", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();

            var safe = Rect("Safe Area", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Its edges default to none, which insets nothing: every edge, so the notch, Dynamic Island and home bar stay clear.
            var safeArea = safe.gameObject.AddComponent<SafeArea>();
            safeArea.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left |
                             SafeArea.SafeAreaMode.Right;
            var hud = BuildHud(safe, out Text levelLabel);
            return new Parts(canvasGo.transform, safe, hud, levelLabel, BuildResult(canvasGo.transform));
        }

        private static Hud BuildHud(Transform canvas, out Text levelLabel)
        {
            var hud = Rect("HUD", canvas, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -HudHeight), Vector2.zero);
            var topLeft = new Vector2(0f, 1f);
            var topRight = Vector2.one;
            var topCentre = new Vector2(0.5f, 1f);

            // Shots: the number on a cream tile, its "Shots" tab across the tile's top edge (the tile's band).
            float tileTop = -ShotsTabRise;
            var shots = Rect("Shots", hud, topLeft, topLeft, new Vector2(HudSide, tileTop - ShotsTileSize),
                new Vector2(HudSide + ShotsTileSize, 0f));
            var tile = Rect("Tile", shots, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, tileTop));
            var tileImage = UiStyle.Card(tile);
            tileImage.pixelsPerUnitMultiplier = ShotsTileUnits;
            tileImage.raycastTarget = false;
            var number = Label("Label", shots, "", ShotsNumberSize, TextAnchor.MiddleCenter);
            Place(number.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 14f), new Vector2(-12f, -ShotsTabHeight));
            number.color = UiStyle.Ink;
            number.resizeTextForBestFit = true;
            number.resizeTextMinSize = HudLabelMinSize;
            number.resizeTextMaxSize = ShotsNumberSize;
            number.raycastTarget = false;
            var tab = Rect("Tab", shots, topCentre, topCentre, new Vector2(-ShotsTabWidth / 2f, -ShotsTabHeight), new Vector2(ShotsTabWidth / 2f, 0f));
            var title = UiStyle.Tab(tab, UiSprites.HeaderTab, ShotsTabHeight, 34);

            var level = Rect("Level", hud, topCentre, topCentre, new Vector2(-LevelWidth / 2f, -LevelTop - LevelHeight),
                new Vector2(LevelWidth / 2f, -LevelTop));
            var levelText = UiStyle.Tab(level, UiSprites.HeaderTab, LevelHeight, LevelTextSize);
            levelText.resizeTextMinSize = HudLabelMinSize;

            // owner: the gear, no pause icon, nothing behind it
            var pause = UiStyle.IconButton(Rect("Pause", hud, topRight, topRight,
                new Vector2(-HudSide - UiStyle.IconButtonSize.x, -GearTop - UiStyle.IconButtonSize.y),
                new Vector2(-HudSide, -GearTop)), CandyLook.Yellow, UiSprites.IconGear);

            var component = hud.gameObject.AddComponent<Hud>();
            PrototypeSceneBuilder.SetReference(component, "shotsText", number);
            PrototypeSceneBuilder.SetReference(component, "shotsTitleText", title);
            PrototypeSceneBuilder.SetReference(component, "levelText", levelText);
            PrototypeSceneBuilder.SetReference(component, "pauseButton", pause);
            levelLabel = levelText;
            return component;
        }

        private static ResultPanel BuildResult(Transform canvas)
        {
            // A light dim over the room (the confetti still shows through) with the candy card on it. The dim lets taps
            // through, so the HUD's Pause (and Home) still work when the lose screen offers only Retry.
            var root = Rect("Result Panel", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = UiStyle.LightDim;
            dim.raycastTarget = false;
            // The win's rays, drawn before the card so they turn behind it (ResultPanel shows them on a win only).
            // Card and rays sit ResultDrop below the screen's centre, so the main button (Next) lands mid-screen, where the
            // thumb reaches easily (owner, 2026-12-10).
            var drop = new Vector2(0f, -ResultDrop);
            var rays = Centred("Sunburst", root, ResultWidth * SunburstScale, ResultWidth * SunburstScale);
            rays.anchoredPosition = drop;
            var raysImage = rays.gameObject.AddComponent<Image>();
            raysImage.sprite = UiSprites.Sunburst;
            raysImage.raycastTarget = false;
            rays.gameObject.AddComponent<Spin>();
            var panel = Centred("Card", root, ResultWidth, ResultHeight);
            panel.anchoredPosition = drop;
            var title = UiStyle.Notebook(panel, "Desk cleared!");
            var pop = root.gameObject.AddComponent<PopIn>();
            PrototypeSceneBuilder.SetReference(pop, "target", panel);
            var stars = BuildStarsRow(panel);
            var (doubleButton, doubleLabel) = UiStyle.Candy(Row("Double Stars", panel,
                StarsTop + StarSize + StarsTextHeight + ResultGap, DoubleHeight, ResultInset + 40f), CandyLook.Yellow, 48);
            StarLabels.Beside(doubleLabel, starFirst: false, DoubleStarSize, isTight: true);
            doubleButton.gameObject.SetActive(false);
            var (primary, primaryLabel) = UiStyle.Candy(Row("Primary", panel, ResultTop, ResultPrimaryHeight, ResultInset), CandyLook.Green, 64);
            var nextIcon = UiStyle.TrailingIcon(primaryLabel, UiSprites.IconNext);
            float secondTop = ResultTop + ResultPrimaryHeight + ResultGap;
            var (secondary, secondaryLabel) = UiStyle.Candy(Row("Secondary", panel, secondTop, ResultSecondaryHeight, ResultInset),
                CandyLook.Blue, 64);

            // Home and Replay, round and blue, under the second row (ResultPanel centres Home when Replay is hidden).
            float iconTop = secondTop + ResultSecondaryHeight + ResultGap;
            var topCentre = new Vector2(0.5f, 1f);
            var home = UiStyle.IconButton(Rect("Home", panel, topCentre, topCentre,
                new Vector2(-ResultIconGap / 2f - UiStyle.IconButtonSize.x, -(iconTop + UiStyle.IconButtonSize.y)),
                new Vector2(-ResultIconGap / 2f, -iconTop)), CandyLook.Blue, UiSprites.IconHome);
            var replay = UiStyle.IconButton(Rect("Replay", panel, topCentre, topCentre,
                new Vector2(ResultIconGap / 2f, -(iconTop + UiStyle.IconButtonSize.y)),
                new Vector2(ResultIconGap / 2f + UiStyle.IconButtonSize.x, -iconTop)), CandyLook.Blue, UiSprites.IconReplay);

            // The reveal bar sits where the second button would be; a win shows Next over it.
            var reveal = Row("Reveal", panel, secondTop, ResultSecondaryHeight, ResultInset - 20f);
            var revealText = Label("Text", reveal, "", 44, TextAnchor.MiddleCenter);
            Place(revealText.rectTransform, new Vector2(0f, 0.45f), Vector2.one, Vector2.zero, Vector2.zero);
            var bar = Rect("Bar", reveal, new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.38f), Vector2.zero, Vector2.zero);
            var fill = UiStyle.Bar(bar);

            var component = root.gameObject.AddComponent<ResultPanel>();
            PrototypeSceneBuilder.SetReference(component, "revealRoot", reveal.gameObject);
            PrototypeSceneBuilder.SetReference(component, "revealText", revealText);
            PrototypeSceneBuilder.SetReference(component, "revealFill", fill);
            PrototypeSceneBuilder.SetReference(component, "sunburst", rays.gameObject);
            PrototypeSceneBuilder.SetReference(component, "starsRow", stars);
            PrototypeSceneBuilder.SetReference(component, "doubleButton", doubleButton);
            PrototypeSceneBuilder.SetReference(component, "doubleLabel", doubleLabel);
            PrototypeSceneBuilder.SetReference(component, "card", panel);
            var below = new SerializedObject(component);
            var rows = new Object[] { primary.transform, secondary.transform, reveal, home.transform, replay.transform };
            var rowList = below.FindProperty("rowsBelowStars");
            rowList.arraySize = rows.Length;
            for (int i = 0; i < rows.Length; i++) rowList.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
            below.FindProperty("starsBandHeight").floatValue = StarsBand;
            below.FindProperty("doubleBandHeight").floatValue = DoubleHeight + ResultGap;
            below.ApplyModifiedPropertiesWithoutUndo();
            PrototypeSceneBuilder.SetReference(component, "title", title);
            PrototypeSceneBuilder.SetReference(component, "primary", primary);
            PrototypeSceneBuilder.SetReference(component, "primaryLabel", primaryLabel);
            PrototypeSceneBuilder.SetReference(component, "trailingIcon", nextIcon);
            PrototypeSceneBuilder.SetReference(component, "nextSprite", UiSprites.IconNext);
            PrototypeSceneBuilder.SetReference(component, "adSprite", UiSprites.IconAd);
            PrototypeSceneBuilder.SetReference(component, "secondary", secondary);
            PrototypeSceneBuilder.SetReference(component, "secondaryLabel", secondaryLabel);
            PrototypeSceneBuilder.SetReference(component, "homeButton", home);
            PrototypeSceneBuilder.SetReference(component, "replayButton", replay);
            root.gameObject.SetActive(false);
            return component;
        }

        /// <summary>Three stars (tinted by StarsRow), then "+N" and the balance side by side under them.</summary>
        private static StarsRow BuildStarsRow(RectTransform panel)
        {
            float width = StarSize * 3f + StarGap * 2f;
            var root = Rect("Stars", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-width / 2f, -(StarsTop + StarSize + StarsTextHeight)), new Vector2(width / 2f, -StarsTop));
            var icons = new Image[3];
            for (int i = 0; i < icons.Length; i++)
            {
                float left = i * (StarSize + StarGap);
                var star = Rect($"Star {i + 1}", root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(left, -StarSize), new Vector2(left + StarSize, 0f));
                icons[i] = star.gameObject.AddComponent<Image>();
                icons[i].sprite = UiSprites.IconStar;
                icons[i].raycastTarget = false;
                var outline = star.gameObject.AddComponent<Outline>();
                outline.effectColor = UiStyle.Ink;
                outline.effectDistance = new Vector2(StarOutline, -StarOutline);
            }
            var added = Label("Added", root, "", 44, TextAnchor.MiddleCenter);
            Place(added.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(0f, StarsTextHeight));
            var balance = Label("Balance", root, "", 44, TextAnchor.MiddleCenter);
            Place(balance.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, StarsTextHeight));
            StarLabels.Beside(added, starFirst: false, StarsTextHeight * 0.8f, isTight: true);
            StarLabels.Beside(balance, starFirst: true, StarsTextHeight * 0.8f, isTight: true);
            var row = root.gameObject.AddComponent<StarsRow>();
            var so = new SerializedObject(row);
            var list = so.FindProperty("stars");
            list.arraySize = icons.Length;
            for (int i = 0; i < icons.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = icons[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            PrototypeSceneBuilder.SetReference(row, "addedText", added);
            PrototypeSceneBuilder.SetReference(row, "balanceText", balance);
            return row;
        }

        /// <summary>Hidden tuning panel in the top half (away from the pouch); the level label becomes its toggle.</summary>
        public static Transform BuildDebugPanel(Parts parts, GameBootstrap bootstrap, ShotTuning tuningAsset)
        {
            parts.LevelLabel.raycastTarget = true;
            var toggle = parts.LevelLabel.gameObject.AddComponent<Button>();
            toggle.targetGraphic = parts.LevelLabel;
            toggle.transition = Selectable.Transition.None;

            var host = Rect("Debug Tuning", parts.Canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var panel = Rect("Panel", host, new Vector2(0.03f, 0.5f), new Vector2(0.97f, 0.9f), Vector2.zero, Vector2.zero);
            UiStyle.Panel(panel, UiStyle.Paper);

            var sliders = new Slider[DebugSliderCount];
            var labels = new Text[DebugSliderCount];
            float rowHeight = 0.8f / DebugSliderCount;
            for (int i = 0; i < DebugSliderCount; i++)
            {
                float top = 1f - i * rowHeight - 0.01f;
                labels[i] = Label($"Label {i}", panel, "", 34, TextAnchor.MiddleLeft);
                Place(labels[i].rectTransform, new Vector2(0.04f, top - rowHeight), new Vector2(0.5f, top), Vector2.zero, Vector2.zero);
                var slider = DefaultControls.CreateSlider(new DefaultControls.Resources());
                slider.name = $"Slider {i}";
                slider.transform.SetParent(panel, false);
                Place((RectTransform)slider.transform, new Vector2(0.52f, top - rowHeight * 0.75f),
                    new Vector2(0.96f, top - rowHeight * 0.25f), Vector2.zero, Vector2.zero);
                sliders[i] = slider.GetComponent<Slider>();
            }
            var readout = Label("Readout", panel, "", 22, TextAnchor.UpperLeft);
            readout.verticalOverflow = VerticalWrapMode.Overflow;
            Place(readout.rectTransform, new Vector2(0.04f, 0.02f), new Vector2(0.56f, 0.19f), Vector2.zero, Vector2.zero);
            var (cat, catLabel) = Button("Cat", panel, new Vector2(0.58f, 0.04f), new Vector2(0.76f, 0.17f), 36);
            catLabel.text = DebugTuningPanel.CatLabel(CatAnimatorBuilder.Skins[0]);
            var (reset, _) = Button("Reset", panel, new Vector2(0.78f, 0.04f), new Vector2(0.96f, 0.17f), 40);

            var component = host.gameObject.AddComponent<DebugTuningPanel>();
            PrototypeSceneBuilder.SetReference(component, "bootstrap", bootstrap);
            PrototypeSceneBuilder.SetReference(component, "tuningAsset", tuningAsset);
            PrototypeSceneBuilder.SetReference(component, "toggleTarget", toggle);
            PrototypeSceneBuilder.SetReference(component, "panelRoot", panel.gameObject);
            PrototypeSceneBuilder.SetReference(component, "readout", readout);
            PrototypeSceneBuilder.SetReference(component, "resetButton", reset);
            PrototypeSceneBuilder.SetReference(component, "catButton", cat);
            PrototypeSceneBuilder.SetReference(component, "catLabel", catLabel);
            SetArray(component, "sliders", sliders);
            SetArray(component, "sliderLabels", labels);
            return panel;
        }

        internal static void SetArray(Object target, string field, Object[] values)
        {
            var so = new UnityEditor.SerializedObject(target);
            var array = so.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetColor(Object target, string field, Color value)
        {
            var so = new UnityEditor.SerializedObject(target);
            so.FindProperty(field).colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A rect hung from its parent's top edge: `top` px down, `height` tall, `inset` in from both sides.</summary>
        internal static RectTransform Row(string name, Transform parent, float top, float height, float inset) =>
            Rect(name, parent, new Vector2(0f, 1f), Vector2.one, new Vector2(inset, -(top + height)), new Vector2(-inset, -top));

        /// <summary>A rect sat on its parent's bottom edge: `bottom` px up, `height` tall, `inset` in from both sides.</summary>
        internal static RectTransform BottomRow(string name, Transform parent, float bottom, float height, float inset) =>
            Rect(name, parent, Vector2.zero, new Vector2(1f, 0f), new Vector2(inset, bottom), new Vector2(-inset, bottom + height));

        /// <summary>A fixed-size rect centred on its parent.</summary>
        internal static RectTransform Centred(string name, Transform parent, float width, float height)
        {
            var half = new Vector2(0.5f, 0.5f);
            return Rect(name, parent, half, half, new Vector2(-width / 2f, -height / 2f), new Vector2(width / 2f, height / 2f));
        }

        internal static (Button, Text) Button(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, int fontSize = 64,
            CandyLook? look = null) =>
            UiStyle.Candy(Rect(name, parent, anchorMin, anchorMax, Vector2.zero, Vector2.zero), look ?? CandyLook.Green, fontSize);

        internal static Text Label(string name, Transform parent, string text, int size, TextAnchor anchor)
        {
            var label = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            label.transform.SetParent(parent, false);
            label.font = UiStyle.Font;
            label.text = text;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = UiStyle.Ink;
            label.raycastTarget = false;
            return label;
        }

        internal static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Place(rect, anchorMin, anchorMax, offsetMin, offsetMax);
            return rect;
        }

        internal static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
