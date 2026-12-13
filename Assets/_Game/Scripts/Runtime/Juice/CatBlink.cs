using Game.Core;
using UnityEngine;

namespace Game.Juice
{
    /// <summary>
    /// Blinks the cat: Meshy paints the eyes into the texture, so a blink shows the cat's "eyes shut" copy of it
    /// (made by tools/blender/cat/blink.py) through a property block; the material asset is never edited.
    /// Sits beside the cat's Animator; <see cref="CatReactions"/> starts it and holds the eyes shut while it dozes.
    /// </summary>
    public sealed class CatBlink : MonoBehaviour
    {
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        [SerializeField] private Renderer face;
        [SerializeField] private Texture2D closedEyes;

        private MaterialPropertyBlock block;
        private BlinkClock clock;
        private bool isShut;

        public void Begin(BlinkClock blinkClock)
        {
            clock = blinkClock;
            Show(false);
        }

        public bool HoldClosed
        {
            get => clock != null && clock.HoldClosed;
            set
            {
                if (clock != null) clock.HoldClosed = value;
            }
        }

        /// <summary>Eyes shut or open now, whatever the clock says (snapshots).</summary>
        public void Show(bool shut)
        {
            if (face == null || closedEyes == null) return;
            block ??= new MaterialPropertyBlock();
            isShut = shut;
            if (shut)
            {
                face.GetPropertyBlock(block);
                block.SetTexture(BaseMap, closedEyes);
                face.SetPropertyBlock(block);
            }
            else
            {
                face.SetPropertyBlock(null);
            }
        }

        private void Update()
        {
            if (clock == null) return;
            bool shut = clock.Tick(Time.deltaTime);
            if (shut != isShut) Show(shut);
        }
    }
}
