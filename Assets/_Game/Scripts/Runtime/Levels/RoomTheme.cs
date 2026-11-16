using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// A room's look and sound (spec §6.1: each room has its own backdrop, desk style and music) and its accent, the
    /// colour the UI's badges and map card take while the player is in it.
    /// </summary>
    [CreateAssetMenu(menuName = "Smash/Room Theme")]
    public sealed class RoomTheme : ScriptableObject
    {
        /// <summary>The candy purple a level with no room (or an old theme) shows.</summary>
        public static readonly Color DefaultAccent = new Color32(0x5B, 0x4B, 0xD6, 255);

        public GameObject backdropPrefab;
        public AudioClip music;
        public Color background = new Color(0.98f, 0.89f, 0.84f);
        public Color accent = DefaultAccent;

        public static Color AccentOf(RoomTheme theme) => theme != null ? theme.accent : DefaultAccent;
    }
}
