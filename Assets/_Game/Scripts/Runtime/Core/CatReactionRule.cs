namespace Game.Core
{
    /// <summary>
    /// A level win is a dance, props knocked off a cheer, a miss or a loss a stomp (owner 2026-12-12). A win always
    /// beats the shot that won it.
    /// </summary>
    public static class CatReactionRule
    {
        public static CatReaction For(int clearedThisShot, RoundState state)
        {
            if (state == RoundState.Won) return CatReaction.Dance;
            if (state == RoundState.Lost) return CatReaction.Annoyed;
            return clearedThisShot > 0 ? CatReaction.Celebrate : CatReaction.Annoyed;
        }
    }
}
