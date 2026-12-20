using Game.Levels;
using Game.Meta;

namespace Game
{
    /// <summary>
    /// AppController's bonus-set rules (bonus sets spec, goals 4–6): which level a set opens on, what a win records, and
    /// what the analytics report. Plain C#, owned by AppController; the bootstrap holds the set being played.
    /// </summary>
    public sealed class SetPlay
    {
        private readonly GameBootstrap bootstrap;
        private readonly Profile profile;

        public SetPlay(GameBootstrap bootstrap, Profile profile)
        {
            this.bootstrap = bootstrap;
            this.profile = profile;
        }

        public BonusSet Current => bootstrap.CurrentSet;
        public bool IsActive => Current != null;
        public bool IsLastLevel => IsActive && bootstrap.LevelIndex >= Current.Count - 1;
        public string AnalyticsSet => IsActive ? Current.id : AnalyticsEvents.Main;
        /// <summary>A set reports the room it follows.</summary>
        public int RoomNumber => Current.afterRoom;
        public int LevelNumber => bootstrap.LevelIndex + 1;

        /// <summary>The set's first unbeaten level; a finished set replays from its first.</summary>
        public void Play(BonusSet set) =>
            bootstrap.LoadSetLevel(set, BonusProgress.PlayIndex(BonusProgress.Cleared(profile.Data, set.id), set.Count));

        /// <summary>A level picked from the set's picker.</summary>
        public void PlayAt(BonusSet set, int indexInSet) => bootstrap.LoadSetLevel(set, indexInSet);

        public void RecordWin() => profile.RecordSetWin(Current.id, bootstrap.LevelIndex);
    }
}
