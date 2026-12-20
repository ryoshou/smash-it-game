using System.Collections.Generic;
using Game.Core;
using Game.Levels;
using Game.Meta;
using UnityEngine;

namespace Game
{
    /// <summary>What a win earned: its stars (1–3), what they added to the balance, and the balance after.</summary>
    public readonly struct WinResult
    {
        public readonly int Stars;
        public readonly int Added;
        public readonly int Balance;

        public WinResult(int stars, int added, int balance)
        {
            Stars = stars;
            Added = added;
            Balance = balance;
        }
    }

    /// <summary>
    /// Turns a win's shots left into stars and saves them. A level missing from the table logs one error and counts as
    /// 1 star, so a gap in the table never blocks a win. Plain C#, owned by AppController.
    /// </summary>
    public sealed class WinStars
    {
        private readonly StarTable table;
        private readonly Profile profile;
        private readonly HashSet<string> reportedMissing = new HashSet<string>();

        public WinStars(StarTable table, Profile profile)
        {
            this.table = table;
            this.profile = profile;
        }

        /// <summary>The latest win's result (all zeros before the first).</summary>
        public WinResult Last { get; private set; }

        /// <summary>True once this win's stars were doubled; the next <see cref="Record"/> clears it.</summary>
        public bool DoubleUsed { get; private set; }

        /// <summary>Adds this win's stars again (the rewarded ad was watched to the end). Returns what was added; 0 and
        /// no change if already used or the win added nothing.</summary>
        public int ApplyDouble()
        {
            if (DoubleUsed || Last.Added <= 0) return 0;
            DoubleUsed = true;
            profile.AddStars(Last.Added);
            Last = new WinResult(Last.Stars, Last.Added, profile.Data.stars);
            return Last.Added;
        }

        public WinResult Record(LevelDef level, int shotsLeft)
        {
            DoubleUsed = false;
            int stars = StarsFor(level.id, shotsLeft);
            int added = profile.RecordStars(level.id, stars);
            Last = new WinResult(stars, added, profile.Data.stars);
            return Last;
        }

        private int StarsFor(string levelId, int shotsLeft)
        {
            if (table != null && table.TryGet(levelId, out var thresholds))
                return StarRule.StarsFor(shotsLeft, thresholds.threeStarShotsLeft, thresholds.twoStarShotsLeft);
            if (reportedMissing.Add(levelId ?? ""))
                Debug.LogError($"{nameof(WinStars)}: no star thresholds for level '{levelId}'; counting it as 1 star.");
            return 1;
        }
    }
}
