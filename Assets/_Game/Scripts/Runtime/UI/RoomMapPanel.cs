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
    /// Tapping a room that isn't locked plays it (RoomProgress.PlayIndex). The cards scroll (twelve don't fit a phone,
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
        [SerializeField] private Image[] statusFaces;
        [SerializeField] private GameObject[] locks;
        [SerializeField] private RectTransform[] fills;
        [SerializeField] private CanvasGroup[] cardGroups;
        [SerializeField] private Sprite cardSprite;
        [SerializeField] private Sprite currentCardSprite;
        [SerializeField] private Sprite playSprite;
        [SerializeField] private Sprite replaySprite;
        [SerializeField] private Sprite lockedSprite;

        public void Show(IReadOnlyList<RoomEntry> rooms, UiStrings strings, Action<RoomEntry> onPick, Action onBack)
        {
            titleText.text = strings.rooms;
            backLabel.text = strings.back;
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => onBack());
            for (int i = 0; i < cards.Length; i++)
            {
                bool hasRoom = i < rooms.Count;
                cards[i].gameObject.SetActive(hasRoom);
                if (hasRoom) ShowCard(i, rooms[i], strings, onPick);
            }
            gameObject.SetActive(true);
            ScrollToCurrent(rooms);
        }

        public void Hide() => gameObject.SetActive(false);

        private void ScrollToCurrent(IReadOnlyList<RoomEntry> rooms)
        {
            int current = 0;
            for (int i = 0; i < rooms.Count && i < cards.Length; i++)
                if (rooms[i].State == RoomState.Current) current = i;
            ScrollToCard(current);
        }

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

        private void ShowCard(int i, RoomEntry room, UiStrings strings, Action<RoomEntry> onPick)
        {
            bool locked = room.State == RoomState.Locked;
            bool done = room.State == RoomState.Done;
            nameTexts[i].text = strings.RoomName(room.Number);
            detailTexts[i].text = string.Format(strings.roomLevelsFormat, room.FirstIndex + 1, room.LastIndex + 1) + "  ·  " +
                                  string.Format(strings.roomProgressFormat, room.Cleared, room.Count);
            fills[i].anchorMax = new Vector2(room.Count > 0 ? (float)room.Cleared / room.Count : 0f, 1f);
            cardFaces[i].sprite = room.State == RoomState.Current ? currentCardSprite : cardSprite;
            statusTexts[i].text = locked ? "" : done ? strings.roomReplay : strings.roomPlay;
            statusFaces[i].sprite = locked ? lockedSprite : done ? replaySprite : playSprite;
            locks[i].SetActive(locked);
            cardGroups[i].alpha = room.CanPlay ? 1f : LockedAlpha;
            cards[i].interactable = room.CanPlay;
            cards[i].onClick.RemoveAllListeners();
            if (room.CanPlay) cards[i].onClick.AddListener(() => onPick(room));
        }
    }
}
