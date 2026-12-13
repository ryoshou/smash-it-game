using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// A bonus set (bonus sets spec): about 10 themed levels, an optional side trip that opens once the main path is past
    /// room `afterRoom`. Written by an editor builder (e.g. BirthdayBashLevelBuilder), like the rooms.
    /// </summary>
    [CreateAssetMenu(menuName = "Smash/Bonus Set")]
    public sealed class BonusSet : ScriptableObject
    {
        /// <summary>Save key and analytics name; never change it once shipped.</summary>
        public string id;
        /// <summary>The 1-based room this set follows on the room map.</summary>
        public int afterRoom;
        public RoomTheme theme;
        public LevelDef[] levels = new LevelDef[0];

        public int Count => levels.Length;

        /// <summary>Clamped, never wrapped: a set ends with Set complete.</summary>
        public LevelDef At(int index) => levels[Mathf.Clamp(index, 0, levels.Length - 1)];
    }
}
