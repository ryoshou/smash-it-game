using System.Collections.Generic;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>The player's save. Every change writes through to the store at once, so a kill never loses it.</summary>
    public sealed class Profile
    {
        private readonly ISaveStore store;

        public Profile(ISaveStore store)
        {
            this.store = store;
            Data = SaveCodec.Read(store.Load());
        }

        /// <summary>Read-only use: change it through the setters.</summary>
        public SaveData Data { get; private set; }

        public void RecordWin(int levelIndex)
        {
            Data.levelIndex = Mathf.Max(Data.levelIndex, levelIndex + 1);
            Flush();
        }

        /// <summary>A bonus-set win: never touches the main levelIndex.</summary>
        public void RecordSetWin(string setId, int levelInSet)
        {
            BonusProgress.RecordWin(Data, setId, levelInSet);
            Flush();
        }

        /// <summary>Records a win's stars for a level id; returns the stars it added to the balance.</summary>
        public int RecordStars(string levelId, int stars)
        {
            int added = StarLedger.RecordWin(Data, levelId, stars);
            Flush();
            return added;
        }

        public void AddStars(int amount)
        {
            StarLedger.Add(Data, amount);
            Flush();
        }

        /// <summary>Debug: clears the balance and every level's best.</summary>
        public void ResetStars()
        {
            Data.stars = 0;
            Data.starIds = new string[0];
            Data.starBest = new int[0];
            Flush();
        }

        /// <summary>Debug: owns every given id (no cost, no duplicates).</summary>
        public void OwnAll(IEnumerable<string> ids)
        {
            var owned = new List<string>(Data.owned);
            foreach (string id in ids)
                if (!string.IsNullOrEmpty(id) && !owned.Contains(id)) owned.Add(id);
            Data.owned = owned.ToArray();
            Flush();
        }

        /// <summary>Buys and wears a Closet item; false when it is owned already or costs more than the balance.</summary>
        public bool BuyItem(CosmeticItem item)
        {
            if (!Closet.TryBuy(Data, item)) return false;
            Flush();
            return true;
        }

        public bool WearItem(CosmeticItem item)
        {
            if (!Closet.Wear(Data, item)) return false;
            Flush();
            return true;
        }

        public void TakeOffHat()
        {
            Closet.TakeOffHat(Data);
            Flush();
        }

        /// <summary>Debug jump: sets the saved level outright, even backwards.</summary>
        public void JumpTo(int levelIndex)
        {
            Data.levelIndex = Mathf.Clamp(levelIndex, 0, SaveCodec.MaxLevelIndex);
            Flush();
        }

        public void SetSound(bool on) { Data.sound = on; Flush(); }
        public void SetMusic(bool on) { Data.music = on; Flush(); }
        public void SetHaptics(bool on) { Data.haptics = on; Flush(); }
        public void SetReminders(bool on) { Data.reminders = on; Flush(); }
        public void MarkReminderAsked() { Data.reminderAsked = true; Flush(); }
        public void SetRemoveAds(bool owned) { Data.removeAds = owned; Flush(); }
        public void MarkFirstRunDone() { Data.firstRunDone = true; Flush(); }
        public void MarkCoachDone() { Data.coachDone = true; Flush(); }

        public void ResetAll()
        {
            Data = new SaveData();
            Flush();
        }

        private void Flush() => store.Save(SaveCodec.Write(Data));
    }
}
