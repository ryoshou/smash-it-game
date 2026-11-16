using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Retints a candy badge at runtime from one colour: the face takes it and the rim, lip and text stroke take its
    /// CandyShade. Set when a screen opens, never per frame.
    /// </summary>
    public sealed class CandyColors : MonoBehaviour
    {
        [SerializeField] private Image face;
        [SerializeField] private Image rim;
        [SerializeField] private Shadow lip;
        [SerializeField] private Outline stroke;
        [SerializeField] private Text label;

        /// <summary>The whole badge in the accent: face, rim, lip and stroke.</summary>
        public void SetAccent(Color top)
        {
            var dark = CandyShade.Rim(top);
            face.color = top;
            rim.color = dark;
            lip.effectColor = dark;
            stroke.effectColor = dark;
        }

        /// <summary>Only the text in the colour (with its matching stroke); the face keeps its own.</summary>
        public void SetInk(Color ink)
        {
            label.color = ink;
            stroke.effectColor = CandyShade.Rim(ink);
        }
    }
}
