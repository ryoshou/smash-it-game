using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.UI
{
    /// <summary>
    /// Nudges a button's face down and shrinks it a little while it is held, so a press feels physical (the pack's
    /// buttons have their lip drawn in, so there is no separate lip to sink onto).
    /// </summary>
    public sealed class ButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float PressDrop = 6f;
        private const float PressScale = 0.95f;

        [SerializeField] private RectTransform face;

        private Vector2 restPosition;
        private bool isDown;

        private void OnDisable() => Release();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isDown) return;
            isDown = true;
            restPosition = face.anchoredPosition;
            face.anchoredPosition = restPosition + Vector2.down * PressDrop;
            face.localScale = Vector3.one * PressScale;
        }

        public void OnPointerUp(PointerEventData eventData) => Release();

        public void OnPointerExit(PointerEventData eventData) => Release();

        private void Release()
        {
            if (!isDown) return;
            isDown = false;
            face.anchoredPosition = restPosition;
            face.localScale = Vector3.one;
        }
    }
}
