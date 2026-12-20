using System;

namespace Game.Meta
{
    /// <summary>Everything the game remembers between launches (spec §10). Plain fields for JsonUtility.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = SaveCodec.Version;
        /// <summary>0-based level the player continues from (spec §7: always the highest reached).</summary>
        public int levelIndex;
        public bool sound = true;
        public bool music = true;
        public bool haptics = true;
        public bool removeAds;
        public bool firstRunDone;
        /// <summary>The first-play guide has been seen through to a first shot (FirstPlayCoach).</summary>
        public bool coachDone;
        /// <summary>Bonus sets played (BonusProgress): set ids, and beside each, how many of its levels are beaten.</summary>
        public string[] bonusIds = new string[0];
        public int[] bonusCleared = new int[0];
        /// <summary>Star balance to spend in the Closet (StarLedger).</summary>
        public int stars;
        /// <summary>Best stars per level id (main and bonus ids are distinct), parallel arrays.</summary>
        public string[] starIds = new string[0];
        public int[] starBest = new int[0];
        /// <summary>Closet item ids bought; the free orange cat is always available.</summary>
        public string[] owned = new string[0];
        public string wornCat = CosmeticCatalog.DefaultCat;
        /// <summary>Empty = no hat.</summary>
        public string wornHat = "";
        public bool reminders = true;
        /// <summary>The notification permission has been asked (once, after the first win).</summary>
        public bool reminderAsked;
    }
}
