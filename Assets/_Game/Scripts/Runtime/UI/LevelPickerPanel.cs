using System;
using System.Collections.Generic;
using Game.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The level picker (stars spec, goal 1.5): a room's or a bonus set's levels as a five-column grid of pack cards, each
    /// with its number and best stars (empty outlines if not won yet) or a padlock. The current level's card is yellow.
    /// The panel is as tall as its rows need, so a ten-level set doesn't float in a room-sized notebook.
    /// </summary>
    public sealed class LevelPickerPanel : MonoBehaviour
    {
        public const int Columns = 5;
        public const int StarsPerCell = 3;
        /// <summary>The notebook's height above the first row (clear of the strip), a row, the gap between rows, and the foot.</summary>
        public const float GridTop = 112f;
        public const float CellHeight = 168f;
        public const float RowGap = 14f;
        public const float BackGap = 30f;
        public const float BackHeight = 120f;
        public const float Foot = 36f;
        private const float LockedAlpha = 0.45f;

        [SerializeField] private RectTransform panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Button backButton;
        [SerializeField] private Text backLabel;
        [SerializeField] private Button[] cells;
        [SerializeField] private Image[] faces;
        [SerializeField] private Text[] numbers;
        /// <summary>StarsPerCell icons per cell, cell by cell.</summary>
        [SerializeField] private Image[] stars;
        [SerializeField] private GameObject[] locks;
        [SerializeField] private CanvasGroup[] groups;
        [SerializeField] private Sprite cardSprite;
        [SerializeField] private Sprite currentCardSprite;
        [SerializeField] private Color filledColor = new Color(1f, 0.8f, 0.2f, 1f);
        [SerializeField] private Color emptyColor = new Color(0.35f, 0.25f, 0.2f, 0.35f);

        /// <summary>The panel's height for this many cells: a notebook with its grid rows and Back.</summary>
        public static float HeightFor(int cellCount)
        {
            int rows = Mathf.Max(1, (cellCount + Columns - 1) / Columns);
            return GridTop + rows * CellHeight + (rows - 1) * RowGap + BackGap + BackHeight + Foot;
        }

        public void Show(string title, IReadOnlyList<PickerCell> levels, UiStrings strings, Action<PickerCell> onPick, Action onClose)
        {
            titleText.text = title;
            backLabel.text = strings.back;
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(() => onClose());
            if (levels.Count > cells.Length)
                Debug.LogError($"{nameof(LevelPickerPanel)}: {levels.Count} levels but only {cells.Length} cells; showing the first {cells.Length}.", this);
            int shown = Mathf.Min(levels.Count, cells.Length);
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, HeightFor(shown));
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].gameObject.SetActive(i < shown);
                if (i < shown) ShowCell(i, levels[i], onPick);
            }
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The phone's Back: the same as tapping Back.</summary>
        public void GoBack() => backButton.onClick.Invoke();

        private void ShowCell(int i, PickerCell cell, Action<PickerCell> onPick)
        {
            numbers[i].text = cell.Number.ToString();
            faces[i].sprite = cell.IsCurrent ? currentCardSprite : cardSprite;
            groups[i].alpha = cell.Locked ? LockedAlpha : 1f;
            locks[i].SetActive(cell.Locked);
            for (int s = 0; s < StarsPerCell; s++)
            {
                var star = stars[i * StarsPerCell + s];
                star.gameObject.SetActive(!cell.Locked);
                star.color = s < cell.Stars ? filledColor : emptyColor;
            }
            cells[i].interactable = !cell.Locked;
            cells[i].onClick.RemoveAllListeners();
            if (!cell.Locked) cells[i].onClick.AddListener(() => onPick(cell));
        }
    }
}
