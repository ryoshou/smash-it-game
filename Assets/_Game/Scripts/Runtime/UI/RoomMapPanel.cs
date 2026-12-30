using System;
using System.Collections.Generic;
using Game.Levels;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The room map, opened from home: one card per room with its levels, a progress bar and a Play (green) or Replay
    /// (blue) badge, or a black badge with a lock. One UI look, no room colours (owner, 2026-12-04): the current room's
    /// card is the yellow pack card, the others cream; the badge's pack sprite shows the state.
    /// Tapping a room that isn't locked opens its level picker; each card shows the stars its levels earned. The cards scroll (twelve don't fit a phone,
    /// rooms 9–12 spec §7); the map opens with the current room's card centred where the list allows.
    /// </summary>
    public sealed class RoomMapPanel : MonoBehaviour
    {
        private const float LockedAlpha = 0.45f;

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Text titleText;
        [SerializeField] private Button backButton;
        [SerializeField] private Text backLabel;
        [SerializeField] private Button[] cards;
        [SerializeField] private Image[] cardFaces;
        [SerializeField] private Text[] nameTexts;
        [SerializeField] private Text[] detailTexts;
        [SerializeField] private Text[] statusTexts;
        [SerializeField] private Text[] starTexts;
        [SerializeField] private Image[] statusFaces;
        [SerializeField] private GameObject[] locks;
        [SerializeField] private RectTransform[] fills;
        [SerializeField] private CanvasGroup[] cardGroups;
        [SerializeField] private GameObject[] ribbons;
        [SerializeField] private Text[] ribbonTexts;
        /// <summary>Card slots past this index are bonus cards ("Bonus 1"…), placed after their room at Show.</summary>
        [SerializeField] private int roomSlots = 12;
        [SerializeField] private Sprite cardSprite;
        [SerializeField] private Sprite currentCardSprite;
        [SerializeField] private Sprite playSprite;
        [SerializeField] private Sprite replaySprite;
        [SerializeField] private Sprite lockedSprite;

        /// <summary>The rooms in order, each bonus set's card right below the room it follows (BonusMap.Entries).</summary>
        public void Show(IReadOnlyList<MapEntry> entries, UiStrings strings, Action<RoomEntry> onPickRoom,
            Action<BonusSet> onPickSet, Action onBack)
        {
            titleText.text = strings.rooms;
            backLabel.text = strings.back;
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => onBack());
            for (int i = 0; i < cards.Length; i++) cards[i].gameObject.SetActive(false);
            int room = 0, bonus = roomSlots, current = 0;
            foreach (var entry in entries)
            {
                int slot = entry.Kind == MapEntryKind.Room ? room++ : bonus++;
                if (slot >= cards.Length || (entry.Kind == MapEntryKind.Room && slot >= roomSlots)) continue;
                cards[slot].gameObject.SetActive(true);
                cards[slot].transform.SetAsLastSibling();
                if (entry.Kind == MapEntryKind.Room)
                {
                    ShowCard(slot, entry, strings, onPickRoom);
                    if (entry.Room.State == RoomState.Current) current = slot;
                }
                else ShowBonusCard(slot, entry, strings, onPickSet);
            }
            gameObject.SetActive(true);
            ScrollToCard(current);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The phone's Back: the same as tapping Back.</summary>
        public void GoBack() => backButton.onClick.Invoke();

        /// <summary>Scrolls the list so card `index` sits in the middle of the viewport, clamped to the list's ends.</summary>
        private void ScrollToCard(int index)
        {
            if (scroll == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            Canvas.ForceUpdateCanvases();
            var content = scroll.content;
            float viewHeight = scroll.viewport.rect.height;
            float overflow = content.rect.height - viewHeight;
            if (overflow <= 0f) return;
            var card = (RectTransform)cards[index].transform;
            float top = Mathf.Clamp(CardMiddleFromTop(card) - viewHeight / 2f, 0f, overflow);
            scroll.verticalNormalizedPosition = 1f - top / overflow;
        }

        /// <summary>Distance from the content's top edge to the card's middle (cards hang from the top).</summary>
        private static float CardMiddleFromTop(RectTransform card)
        {
            var corners = new Vector3[4];
            card.GetLocalCorners(corners);
            float middle = card.localPosition.y + (corners[0].y + corners[1].y) / 2f;
            var content = (RectTransform)card.parent;
            return content.rect.yMax - middle;
        }

        private void ShowCard(int i, MapEntry entry, UiStrings strings, Action<RoomEntry> onPick)
        {
            var room = entry.Room;
            bool locked = room.State == RoomState.Locked;
            bool done = room.State == RoomState.Done;
            nameTexts[i].text = strings.RoomName(room.Number);
            detailTexts[i].text = string.Format(strings.roomLevelsFormat, room.FirstIndex + 1, room.LastIndex + 1) + "  ·  " +
                                  string.Format(strings.roomProgressFormat, room.Cleared, room.Count);
            fills[i].anchorMax = new Vector2(room.Count > 0 ? (float)room.Cleared / room.Count : 0f, 1f);
            cardFaces[i].sprite = room.State == RoomState.Current ? currentCardSprite : cardSprite;
            statusTexts[i].text = locked ? "" : done ? strings.roomReplay : strings.roomPlay;
            statusFaces[i].sprite = locked ? lockedSprite : done ? replaySprite : playSprite;
            starTexts[i].text = locked ? "" : string.Format(strings.roomStarsFormat, entry.StarsEarned, entry.StarsMax);
            locks[i].SetActive(locked);
            cardGroups[i].alpha = room.CanPlay ? 1f : LockedAlpha;
            cards[i].interactable = room.CanPlay;
            cards[i].onClick.RemoveAllListeners();
            if (room.CanPlay) cards[i].onClick.AddListener(() => onPick(room));
            SetRibbon(i, null);
        }

        /// <summary>A bonus card: the set's name, its progress (or "Finish Kitchen" while locked) and the Bonus ribbon.</summary>
        private void ShowBonusCard(int i, MapEntry entry, UiStrings strings, Action<BonusSet> onPick)
        {
            var bonus = entry.Bonus;
            bool locked = bonus.State == BonusState.Locked;
            bool done = bonus.State == BonusState.Done;
            int count = bonus.Set.Count;
            nameTexts[i].text = strings.SetName(bonus.Set.id);
            detailTexts[i].text = locked
                ? string.Format(strings.bonusLockedFormat, strings.RoomName(bonus.AfterRoom))
                : string.Format(strings.roomProgressFormat, bonus.Cleared, count);
            fills[i].anchorMax = new Vector2(count > 0 ? (float)bonus.Cleared / count : 0f, 1f);
            cardFaces[i].sprite = cardSprite;
            statusTexts[i].text = locked ? "" : done ? strings.roomReplay : strings.roomPlay;
            statusFaces[i].sprite = locked ? lockedSprite : done ? replaySprite : playSprite;
            starTexts[i].text = locked ? "" : string.Format(strings.roomStarsFormat, entry.StarsEarned, entry.StarsMax);
            locks[i].SetActive(locked);
            cardGroups[i].alpha = bonus.CanPlay ? 1f : LockedAlpha;
            cards[i].interactable = bonus.CanPlay;
            cards[i].onClick.RemoveAllListeners();
            var set = bonus.Set;
            if (bonus.CanPlay) cards[i].onClick.AddListener(() => onPick(set));
            SetRibbon(i, strings.bonusRibbon);
        }

        private void SetRibbon(int i, string text)
        {
            if (ribbons == null || i >= ribbons.Length || ribbons[i] == null) return;
            ribbons[i].SetActive(text != null);
            if (text != null) ribbonTexts[i].text = text;
        }
    }
}
