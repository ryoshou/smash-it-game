using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Editor
{
    /// <summary>
    /// The Closet (stars spec): a notebook hung from the top of the screen (the cat stands at the bottom, so it stays in view); two tabs, a
    /// balance, a three-by-two grid of cards (name, a coloured badge, a button) and Take off / Close. A buy confirm covers
    /// the notebook. Home is hidden while it is open, so it needs no dim behind it.
    /// </summary>
    internal static class ClosetSceneParts
    {
        private const float PanelWidth = 900f;
        private const float PanelTop = 48f;  // the rings stand above the notebook's edge, so it sits a little under the screen's top
        private const float Inset = 40f;
        private const float TabsTop = 112f;  // clear of the notebook strip
        private const float TabHeight = 84f;
        private const float TabWidth = 220f;
        private const float TabGap = 14f;
        private const float BalanceWidth = 300f;
        
        private const float FootWidth = 300f;
        private const int CardNameSize = 40;
        private const int CardNameMinSize = 24;
        private const int ActionSize = 44;
        private const int TabTextSize = 50;
        private const int BalanceSize = 60;
        private const int FootSize = 52;
        private const float ConfirmWidth = 700f;
        private const float ConfirmHeight = 460f;
        private const float ConfirmButtonHeight = 120f;
        private const float ConfirmFoot = 36f;
        private const int ConfirmTextSize = 56;

        public static ClosetPanel Build(Transform canvas)
        {
            // Hung from the top: the cat stands at the bottom of the screen, so the notebook leaves it in view.
            float height = ClosetPanel.HeightFor(ClosetPanel.Rows);
            var top = new Vector2(0.5f, 1f);
            var panel = UiSceneParts.Rect("Closet", canvas, top, top, Vector2.zero, Vector2.zero);
            panel.pivot = top;
            panel.sizeDelta = new Vector2(PanelWidth, height);
            panel.anchoredPosition = new Vector2(0f, -PanelTop);
            var title = UiStyle.Notebook(panel, "Closet");
            var component = panel.gameObject.AddComponent<ClosetPanel>();

            var (catsTab, catsTabLabel) = Tab(panel, "Cats Tab", 0);
            var (hatsTab, hatsTabLabel) = Tab(panel, "Hats Tab", 1);
            var balance = UiSceneParts.Label("Balance", panel, "", BalanceSize, TextAnchor.MiddleRight);
            UiSceneParts.Place(balance.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-Inset - BalanceWidth, -(TabsTop + TabHeight)), new Vector2(-Inset, -TabsTop));
            StarLabels.Beside(balance, starFirst: true, BalanceSize, isTight: true);

            var (cards, faces, names, badges, actions, actionLabels) = Cards(panel);
            var (takeOff, takeOffLabel) = Foot(panel, "Take Off", CandyLook.Red, true);
            var (close, closeLabel) = Foot(panel, "Close", CandyLook.Blue, false);
            var confirm = Confirm(panel);

            PrototypeSceneBuilder.SetReference(component, "panel", panel);
            PrototypeSceneBuilder.SetReference(component, "titleText", title);
            PrototypeSceneBuilder.SetReference(component, "balanceText", balance);
            PrototypeSceneBuilder.SetReference(component, "catsTab", catsTab);
            PrototypeSceneBuilder.SetReference(component, "catsTabLabel", catsTabLabel);
            PrototypeSceneBuilder.SetReference(component, "hatsTab", hatsTab);
            PrototypeSceneBuilder.SetReference(component, "hatsTabLabel", hatsTabLabel);
            PrototypeSceneBuilder.SetReference(component, "catsTabFace", (Image)catsTab.targetGraphic);
            PrototypeSceneBuilder.SetReference(component, "hatsTabFace", (Image)hatsTab.targetGraphic);
            PrototypeSceneBuilder.SetReference(component, "tabOnSprite", UiSprites.ButtonFace(CandyLook.Yellow.Pack));
            PrototypeSceneBuilder.SetReference(component, "tabOffSprite", UiSprites.ButtonFace(CandyLook.Blue.Pack));
            UiSceneParts.SetArray(component, "cards", cards);
            UiSceneParts.SetArray(component, "cardFaces", faces);
            UiSceneParts.SetArray(component, "names", names);
            UiSceneParts.SetArray(component, "badges", badges);
            UiSceneParts.SetArray(component, "actions", actions);
            UiSceneParts.SetArray(component, "actionLabels", actionLabels);
            PrototypeSceneBuilder.SetReference(component, "takeOffButton", takeOff);
            PrototypeSceneBuilder.SetReference(component, "takeOffLabel", takeOffLabel);
            PrototypeSceneBuilder.SetReference(component, "closeButton", close);
            PrototypeSceneBuilder.SetReference(component, "closeLabel", closeLabel);
            PrototypeSceneBuilder.SetReference(component, "confirmRoot", confirm.Root);
            PrototypeSceneBuilder.SetReference(component, "confirmTitle", confirm.Title);
            PrototypeSceneBuilder.SetReference(component, "confirmText", confirm.Body);
            PrototypeSceneBuilder.SetReference(component, "confirmYes", confirm.Yes);
            PrototypeSceneBuilder.SetReference(component, "confirmYesLabel", confirm.YesLabel);
            PrototypeSceneBuilder.SetReference(component, "confirmNo", confirm.No);
            PrototypeSceneBuilder.SetReference(component, "confirmNoLabel", confirm.NoLabel);
            PrototypeSceneBuilder.SetReference(component, "cardSprite", UiSprites.CardCream);
            PrototypeSceneBuilder.SetReference(component, "triedCardSprite", UiSprites.CardCurrent);
            panel.gameObject.SetActive(false);
            return component;
        }

        private static (Button, Text) Tab(RectTransform panel, string name, int index)
        {
            float left = Inset + index * (TabWidth + TabGap);
            var rect = UiSceneParts.Rect(name, panel, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left, -(TabsTop + TabHeight)), new Vector2(left + TabWidth, -TabsTop));
            return UiStyle.Candy(rect, CandyLook.Blue, TabTextSize);
        }

        private static (Button[], Image[], Text[], Image[], Button[], Text[]) Cards(RectTransform panel)
        {
            float gridWidth = PanelWidth - 2f * Inset;
            float gridHeight = ClosetPanel.Rows * ClosetPanel.CardHeight + (ClosetPanel.Rows - 1) * ClosetPanel.CardGap;
            var grid = UiSceneParts.Row("Grid", panel, ClosetPanel.GridTop, gridHeight, Inset);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = ClosetPanel.Columns;
            layout.spacing = new Vector2(ClosetPanel.CardGap, ClosetPanel.CardGap);
            layout.cellSize = new Vector2((gridWidth - (ClosetPanel.Columns - 1) * ClosetPanel.CardGap) / ClosetPanel.Columns, ClosetPanel.CardHeight);
            layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            layout.childAlignment = TextAnchor.UpperLeft;
            var cards = new Button[ClosetPanel.CellCount];
            var faces = new Image[ClosetPanel.CellCount];
            var names = new Text[ClosetPanel.CellCount];
            var badges = new Image[ClosetPanel.CellCount];
            var actions = new Button[ClosetPanel.CellCount];
            var labels = new Text[ClosetPanel.CellCount];
            for (int i = 0; i < ClosetPanel.CellCount; i++)
            {
                var cell = UiSceneParts.Rect($"Item {i + 1}", grid, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                faces[i] = UiStyle.Card(cell);
                cards[i] = cell.gameObject.AddComponent<Button>();
                cards[i].targetGraphic = faces[i];
                names[i] = UiSceneParts.Label("Name", cell, "", CardNameSize, TextAnchor.MiddleCenter);
                UiSceneParts.Place(names[i].rectTransform, new Vector2(0.04f, 0.7f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero);
                names[i].resizeTextForBestFit = true;
                names[i].resizeTextMinSize = CardNameMinSize;
                names[i].resizeTextMaxSize = CardNameSize;
                var badge = UiSceneParts.Rect("Badge", cell, new Vector2(0.28f, 0.38f), new Vector2(0.72f, 0.7f), Vector2.zero, Vector2.zero);
                badges[i] = badge.gameObject.AddComponent<Image>();
                badges[i].sprite = UiSprites.Circle;
                badges[i].preserveAspect = true;
                badges[i].raycastTarget = false;
                var action = UiSceneParts.Rect($"Item {i + 1} Action", cell, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.34f), Vector2.zero, Vector2.zero);
                (actions[i], labels[i]) = UiStyle.Candy(action, CandyLook.Green, ActionSize);
                StarLabels.Beside(labels[i], starFirst: true, ActionSize, isTight: true);
            }
            return (cards, faces, names, badges, actions, labels);
        }

        /// <summary>Take off sits on the left, Close on the right, on the notebook's foot.</summary>
        private static (Button, Text) Foot(RectTransform panel, string name, CandyLook look, bool isLeft)
        {
            var anchor = new Vector2(isLeft ? 0f : 1f, 0f);
            float edge = isLeft ? Inset : -Inset - FootWidth;
            var rect = UiSceneParts.Rect(name, panel, anchor, anchor, new Vector2(edge, ClosetPanel.FootBottom),
                new Vector2(edge + FootWidth, ClosetPanel.FootBottom + ClosetPanel.FootHeight));
            return UiStyle.Candy(rect, look, FootSize);
        }

        private readonly struct ConfirmParts
        {
            public readonly GameObject Root;
            public readonly Text Title, Body, YesLabel, NoLabel;
            public readonly Button Yes, No;

            public ConfirmParts(GameObject root, Text title, Text body, Button yes, Text yesLabel, Button no, Text noLabel)
            {
                Root = root;
                Title = title;
                Body = body;
                Yes = yes;
                YesLabel = yesLabel;
                No = no;
                NoLabel = noLabel;
            }
        }

        /// <summary>The buy question: a dim over the notebook (so taps behind it do nothing) and a small notebook on it.</summary>
        private static ConfirmParts Confirm(RectTransform panel)
        {
            var dim = UiSceneParts.Rect("Confirm", panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = UiStyle.Dim;
            var box = UiSceneParts.Centred("Box", dim, ConfirmWidth, ConfirmHeight);
            var title = UiStyle.Notebook(box, "Closet");
            var body = UiSceneParts.Label("Question", box, "", ConfirmTextSize, TextAnchor.MiddleCenter);
            UiSceneParts.Place(body.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(Inset, ConfirmFoot + ConfirmButtonHeight + 16f), new Vector2(-Inset, -UiStyle.StripReach - 8f));
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = CardNameMinSize;
            body.resizeTextMaxSize = ConfirmTextSize;
            float half = (ConfirmWidth - 2f * Inset - ClosetPanel.CardGap) / 2f;
            var yesRect = UiSceneParts.Rect("Confirm Yes", box, Vector2.zero, Vector2.zero,
                new Vector2(Inset, ConfirmFoot), new Vector2(Inset + half, ConfirmFoot + ConfirmButtonHeight));
            var (yes, yesLabel) = UiStyle.Candy(yesRect, CandyLook.Green, FootSize);
            var noRect = UiSceneParts.Rect("Confirm No", box, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-Inset - half, ConfirmFoot), new Vector2(-Inset, ConfirmFoot + ConfirmButtonHeight));
            var (no, noLabel) = UiStyle.Candy(noRect, CandyLook.Blue, FootSize);
            dim.gameObject.SetActive(false);
            return new ConfirmParts(dim.gameObject, title, body, yes, yesLabel, no, noLabel);
        }
    }
}
