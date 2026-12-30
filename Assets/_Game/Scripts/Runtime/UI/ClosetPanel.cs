using System;
using System.Collections.Generic;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The Closet (stars spec): a notebook hung from the top of the screen (the cat stands at the bottom), so the real cat stays in view under it. Two
    /// tabs (Cats, Hats), a grid of cards. Tapping a card tries that item on the cat (owned or not); its button buys
    /// (after a confirm), wears, or reads Worn. The panel only shows and reports; ClosetFlow decides and saves.
    /// Buying locks the confirm and Close until the flow refreshes the panel, so a double tap acts once.
    /// </summary>
    public sealed class ClosetPanel : MonoBehaviour
    {
        public const int Columns = 3;
        public const int Rows = 2;
        public const int CellCount = Columns * Rows;
        /// <summary>The notebook's height above the first row (clear of the strip, the tabs and a gap), a card, the gap
        /// between cards, and the foot (Take off / Close, with their gap above and the notebook's edge under).</summary>
        public const float GridTop = 212f;
        public const float CardHeight = 270f;
        public const float CardGap = 14f;
        public const float FootGap = 28f;
        public const float FootHeight = 110f;
        public const float FootBottom = 36f;

        [SerializeField] private RectTransform panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text balanceText;
        [SerializeField] private Button catsTab;
        [SerializeField] private Text catsTabLabel;
        [SerializeField] private Button hatsTab;
        [SerializeField] private Text hatsTabLabel;
        [SerializeField] private Image catsTabFace;
        [SerializeField] private Image hatsTabFace;
        [SerializeField] private Sprite tabOnSprite;
        [SerializeField] private Sprite tabOffSprite;
        [SerializeField] private Button[] cards;
        [SerializeField] private Image[] cardFaces;
        [SerializeField] private Text[] names;
        [SerializeField] private Image[] badges;
        [SerializeField] private Button[] actions;
        [SerializeField] private Text[] actionLabels;
        [SerializeField] private Button takeOffButton;
        [SerializeField] private Text takeOffLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text closeLabel;
        [SerializeField] private GameObject confirmRoot;
        [SerializeField] private Text confirmTitle;
        [SerializeField] private Text confirmText;
        [SerializeField] private Button confirmYes;
        [SerializeField] private Text confirmYesLabel;
        [SerializeField] private Button confirmNo;
        [SerializeField] private Text confirmNoLabel;
        [SerializeField] private Sprite cardSprite;
        [SerializeField] private Sprite triedCardSprite;
        [SerializeField] private Color catBadgeColor = new Color(1f, 0.6f, 0.24f, 1f);
        [SerializeField] private Color hatBadgeColor = new Color(0.36f, 0.29f, 0.84f, 1f);
        [SerializeField] private Color actionTextColor = Color.white;
        [SerializeField] private Color greyedActionTextColor = new Color(0.3f, 0.22f, 0.3f, 1f);

        private CosmeticCatalog catalog;
        private UiStrings strings;
        private Action<CosmeticItem> onTryOn;
        private Action<CosmeticItem> onBuy;
        private Action<CosmeticItem> onWear;
        private Action onTakeOffHat;
        private Action onClose;
        private SaveData save;
        private CosmeticKind tab;
        private readonly List<CosmeticItem> shelf = new List<CosmeticItem>();
        private CosmeticItem pendingBuy;
        private bool isLocked;

        /// <summary>The cat on show: the worn one until another is tried on.</summary>
        public CosmeticItem TriedCat { get; private set; }

        /// <summary>The hat on show (null: none): the worn one until another is tried on.</summary>
        public CosmeticItem TriedHat { get; private set; }

        /// <summary>The notebook's height for this many card rows, so a tab with one row has no empty band.</summary>
        public static float HeightFor(int rows) =>
            GridTop + rows * CardHeight + (rows - 1) * CardGap + FootGap + FootHeight + FootBottom;

        public void Show(CosmeticCatalog closetCatalog, SaveData data, UiStrings uiStrings, Action<CosmeticItem> tryOn,
            Action<CosmeticItem> buy, Action<CosmeticItem> wear, Action takeOffHat, Action close)
        {
            catalog = closetCatalog;
            strings = uiStrings;
            onTryOn = tryOn;
            onBuy = buy;
            onWear = wear;
            onTakeOffHat = takeOffHat;
            onClose = close;
            titleText.text = strings.closet;
            catsTabLabel.text = strings.catsTab;
            hatsTabLabel.text = strings.hatsTab;
            takeOffLabel.text = strings.takeOff;
            closeLabel.text = strings.close;
            confirmTitle.text = strings.closet;
            confirmYesLabel.text = strings.buy;
            confirmNoLabel.text = strings.cancel;
            tab = CosmeticKind.Cat;
            Listen(catsTab, () => ShowTab(CosmeticKind.Cat));
            Listen(hatsTab, () => ShowTab(CosmeticKind.Hat));
            Listen(takeOffButton, TakeOff);
            Listen(closeButton, Close);
            Listen(confirmYes, ConfirmBuy);
            Listen(confirmNo, CancelBuy);
            gameObject.SetActive(true);
            Refresh(data);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The phone's Back: Cancel while the buy question is up, otherwise Close.</summary>
        public void GoBack() => (confirmRoot.activeSelf ? confirmNo : closeButton).onClick.Invoke();

        /// <summary>Shows the save again (after a buy, a wear or taking the hat off): the worn items are on show and the
        /// panel takes taps again.</summary>
        public void Refresh(SaveData data)
        {
            save = data;
            TriedCat = Closet.WornCat(save, catalog);
            TriedHat = Closet.WornHat(save, catalog);
            pendingBuy = null;
            isLocked = false;
            confirmRoot.SetActive(false);
            Render();
        }

        private void ShowTab(CosmeticKind kind)
        {
            tab = kind;
            Render();
        }

        private void Render()
        {
            balanceText.text = string.Format(strings.starBalanceFormat, save.stars);
            catsTabFace.sprite = tab == CosmeticKind.Cat ? tabOnSprite : tabOffSprite;
            hatsTabFace.sprite = tab == CosmeticKind.Hat ? tabOnSprite : tabOffSprite;
            takeOffButton.gameObject.SetActive(tab == CosmeticKind.Hat);
            takeOffButton.interactable = TriedHat != null || !string.IsNullOrEmpty(save.wornHat);
            shelf.Clear();
            shelf.AddRange(Closet.Shelf(catalog, tab));
            if (shelf.Count > cards.Length)
                Debug.LogError($"{nameof(ClosetPanel)}: {shelf.Count} items but only {cards.Length} cards; showing the first {cards.Length}.", this);
            int rows = Mathf.Max(1, (Mathf.Min(shelf.Count, cards.Length) + Columns - 1) / Columns);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, HeightFor(rows));
            for (int i = 0; i < cards.Length; i++)
            {
                bool isUsed = i < shelf.Count;
                cards[i].gameObject.SetActive(isUsed);
                if (isUsed) RenderCard(i, shelf[i]);
            }
        }

        private void RenderCard(int i, CosmeticItem item)
        {
            bool isTried = item == TriedCat || item == TriedHat;
            cardFaces[i].sprite = isTried ? triedCardSprite : cardSprite;
            names[i].text = strings.CosmeticName(item.id);
            badges[i].color = item.kind == CosmeticKind.Cat ? catBadgeColor : hatBadgeColor;
            Listen(cards[i], () => TryOn(item));
            var state = Closet.StateOf(save, item);
            actionLabels[i].text = state switch
            {
                ItemState.Worn => strings.worn,
                ItemState.Owned => strings.wear,
                _ => string.Format(strings.starBalanceFormat, item.price),
            };
            bool isPressable = state == ItemState.Buyable || state == ItemState.Owned;
            actions[i].interactable = isPressable;
            InkAction(actionLabels[i], isPressable);
            Listen(actions[i], () => PressAction(item, state));
        }

        /// <summary>White with its outline on a live button; plain dark ink on a greyed one, where white vanishes (a price
        /// the player is saving for has to be readable).</summary>
        private void InkAction(Text label, bool isPressable)
        {
            label.color = isPressable ? actionTextColor : greyedActionTextColor;
            if (label.TryGetComponent<Outline>(out var outline)) outline.enabled = isPressable;
        }

        private void TryOn(CosmeticItem item)
        {
            if (isLocked) return;
            if (item.kind == CosmeticKind.Cat) TriedCat = item;
            else TriedHat = item;
            Render();
            onTryOn(item);
        }

        private void PressAction(CosmeticItem item, ItemState state)
        {
            if (isLocked) return;
            switch (state)
            {
                case ItemState.Buyable:
                    pendingBuy = item;
                    confirmText.text = string.Format(strings.buyConfirmFormat, strings.CosmeticName(item.id), item.price);
                    confirmRoot.SetActive(true);
                    break;
                case ItemState.Owned:
                    isLocked = true;
                    onWear(item);
                    break;
            }
        }

        private void ConfirmBuy()
        {
            if (isLocked || pendingBuy == null) return;
            var item = pendingBuy;
            isLocked = true;
            pendingBuy = null;
            confirmRoot.SetActive(false);
            onBuy(item);
        }

        private void CancelBuy()
        {
            pendingBuy = null;
            confirmRoot.SetActive(false);
        }

        private void TakeOff()
        {
            if (isLocked) return;
            isLocked = true;
            onTakeOffHat();
        }

        private void Close()
        {
            if (isLocked) return;
            isLocked = true;
            onClose();
        }

        private static void Listen(Button button, Action onClick)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick());
        }
    }
}
