using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The drawn star beside a number. The UI font has no star glyph, so the star is an icon and the text only holds the
    /// count: the icon shows while the text has a digit in it and hides for "", "Wear" or "Worn".
    /// </summary>
    public sealed class StarMark : MonoBehaviour
    {
        [SerializeField] private Text text;
        [SerializeField] private GameObject star;

        public static bool HasDigit(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (char c in value) if (c >= '0' && c <= '9') return true;
            return false;
        }

        private void LateUpdate()
        {
            bool shown = HasDigit(text.text);
            if (star.activeSelf != shown) star.SetActive(shown);
        }
    }
}
