using Game.Levels;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>Every player-visible string (spec §10: externalized, English at launch). One asset per language.</summary>
    [CreateAssetMenu(menuName = "Smash/UI Strings")]
    public sealed class UiStrings : ScriptableObject
    {
        public string shotsTitle = "Shots";

        [Header("Formats ({0} is the value)")]
        public string shotsFormat = "{0}";  // the HUD tile shows the bare number under shotsTitle
        public string levelFormat = "Level {0}";
        public string levelHardFormat = "Level {0} · Hard";
        public string levelFeastFormat = "Level {0} · Feast!";
        public string revealFormat = "New thing to knock over: {0}!";
        public string testPurchaseFormat = "Test purchase: Remove Ads for {0}";
        public string roomLevelsFormat = "Levels {0}–{1}";
        public string roomProgressFormat = "{0} / {1}";
        public string roomClearedFormat = "{0} cleared!";
        public string enterRoomFormat = "Enter the {0}";
        // The star itself is a drawn icon beside these numbers (the UI font has no star glyph).
        public string starsAddedFormat = "+{0}";
        public string starBalanceFormat = "{0}";
        public string roomStarsFormat = "{0}/{1}";
        public string levelsTitleFormat = "{0}";
        public string doubleStarsFormat = "Watch for +{0}";
        public string buyConfirmFormat = "Buy {0}\nfor {1} stars?";
        public string reminderNearItemFormat = "You're {0} stars from the {1}!";

        [Header("Labels")]
        public string winTitle = "Desk cleared!";
        public string next = "Next";
        public string loseTitle = "Out of shots";
        public string continueAd = "Watch for +3 shots";
        public string retry = "Retry";
        public string paused = "Paused";
        public string settings = "Settings";
        public string resume = "Resume";
        public string restart = "Restart level";
        public string sound = "Sound";
        public string music = "Music";
        public string haptics = "Vibration";
        public string restore = "Restore purchases";
        public string restored = "Purchases restored";
        public string nothingToRestore = "Nothing to restore";
        public string privacy = "Privacy policy";
        public string privacyChoices = "Privacy choices";
        public string reminders = "Reminders";
        public string remindersDenied = "Turn on notifications for Kitty Knockout in your phone's settings.";
        [Tooltip("Apple's tracking prompt (Info.plist NSUserTrackingUsageDescription), written at build time.")]
        public string trackingUsageDescription =
            "Your data will be used to show you more relevant ads and keep Kitty Knockout free.";
        public string testAd = "Test ad";
        public string close = "Close";
        public string buy = "Buy";
        public string closet = "Closet";
        public string catsTab = "Cats";
        public string hatsTab = "Hats";
        public string wear = "Wear";
        public string worn = "Worn";
        public string takeOff = "Take off";
        public string cancel = "Cancel";
        public string title = "Kitty Knockout";
        public string subtitle = "cat chaos!";
        public string play = "Play";
        public string noAds = "No Ads";
        public string rooms = "Rooms";
        public string home = "Home";
        public string back = "Back";
        public string roomPlay = "Play";
        public string roomReplay = "Replay";

        [Header("First-play guide")]
        public string coachTitle = "Pull back, let go!";
        public string coachHint = "The ball flies the other way.\nPull further for a stronger, higher shot.";

        [Tooltip("Room map names, in play order.")]
        public string[] roomNames = (string[])DefaultRoomNames.Clone();

        public static readonly string[] DefaultRoomNames =
            {
                "Home Office", "Kitchen", "Café", "Library", "Gaming Den", "Garden", "Game Night", "Haunted Hall",
                "Diner", "Bakery", "Toy Room", "Farmers' Market",
            };

        // Bonus sets (bonus sets spec)
        public string setLevelFormat = "{0} {1}";
        public string setCompleteTitle = "Set complete!";
        public string backToMap = "Back to map";
        public string backToLevels = "Levels";
        public string bonusRibbon = "Bonus";
        public string bonusLockedFormat = "Finish {0}";

        [Tooltip("Bonus set ids, each beside its name in setNames.")]
        public string[] setIds = { "birthday" };
        public string[] setNames = { "Birthday Bash" };

        [Tooltip("Closet item ids, each beside its name in cosmeticNames.")]
        public string[] cosmeticIds = { "Cat", "Cat_Calico", "Cat_Happy", "PartyHat", "ChefHat", "Beret", "StrawHat", "WizardHat", "Crown" };
        public string[] cosmeticNames =
            { "Orange Cat", "Calico Cat", "Happy Cat", "Party Hat", "Chef Hat", "Beret", "Straw Hat", "Wizard Hat", "Crown" };

        [Header("Reminders")]
        public string reminderTitle = "Kitty Knockout";
        [Tooltip("Reminder text when no Closet item is within reach; picked by the day of the year.")]
        public string[] reminderCatLines =
        {
            "Your cat has its eye on that mug…", "The desk looks far too tidy.", "Something on the desk needs knocking over.",
        };

        [Tooltip("Indexed by (int)PropKind.")]
        public string[] propNames = new string[0];

        /// <param name="number">1-based room number.</param>
        public string RoomName(int number) =>
            roomNames != null && number >= 1 && number <= roomNames.Length && !string.IsNullOrEmpty(roomNames[number - 1])
                ? roomNames[number - 1]
                : $"Room {number}";

        /// <summary>The set's display name; the id itself when no name is listed.</summary>
        public string SetName(string setId)
        {
            int i = setIds == null ? -1 : System.Array.IndexOf(setIds, setId);
            return i >= 0 && setNames != null && i < setNames.Length && !string.IsNullOrEmpty(setNames[i]) ? setNames[i] : setId;
        }

        /// <summary>A Closet item's display name; the id itself when no name is listed.</summary>
        public string CosmeticName(string id)
        {
            int i = cosmeticIds == null ? -1 : System.Array.IndexOf(cosmeticIds, id);
            return i >= 0 && cosmeticNames != null && i < cosmeticNames.Length && !string.IsNullOrEmpty(cosmeticNames[i])
                ? cosmeticNames[i]
                : id;
        }

        public string PropName(PropKind kind)
        {
            int i = (int)kind;
            return propNames != null && i < propNames.Length && !string.IsNullOrEmpty(propNames[i])
                ? propNames[i]
                : kind.ToString();
        }
    }
}
