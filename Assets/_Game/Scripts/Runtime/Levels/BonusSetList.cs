using UnityEngine;

namespace Game.Levels
{
    /// <summary>Every bonus set, in room-map order (BonusSetListBuilder writes it).</summary>
    public sealed class BonusSetList : ScriptableObject
    {
        public BonusSet[] sets = new BonusSet[0];
    }
}
