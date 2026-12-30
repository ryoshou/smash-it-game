using System;

namespace Game.Meta
{
    /// <summary>The panels that can lie over home or over a round.</summary>
    [Flags]
    public enum OpenPanels
    {
        None = 0,
        RoomMap = 1,
        LevelPicker = 2,
        Settings = 4,
        Closet = 8,
        Result = 16,
    }

    /// <summary>What one press of the phone's Back does.</summary>
    public enum BackAction
    {
        None,
        CloseCloset,
        ClosePicker,
        CloseRoomMap,
        CloseSettings,
        PauseRound,
        ResumeRound,
        ResultToHome,
        LeaveApp,
    }

    /// <summary>
    /// Android's Back (button or gesture): one step back from what is on top. It closes the open panel, pauses a round,
    /// resumes a paused one, goes home from a result, and leaves the app from a bare home screen.
    /// </summary>
    public static class BackRule
    {
        public static BackAction For(AppScreen screen, OpenPanels open) => screen switch
        {
            AppScreen.Home => FromHome(open),
            AppScreen.Playing => Has(open, OpenPanels.Result) ? BackAction.ResultToHome : BackAction.PauseRound,
            AppScreen.Paused => BackAction.ResumeRound,
            _ => BackAction.None, // the splash and the consent step can't be skipped
        };

        private static BackAction FromHome(OpenPanels open)
        {
            if (Has(open, OpenPanels.Closet)) return BackAction.CloseCloset;
            if (Has(open, OpenPanels.LevelPicker)) return BackAction.ClosePicker;
            if (Has(open, OpenPanels.RoomMap)) return BackAction.CloseRoomMap;
            return Has(open, OpenPanels.Settings) ? BackAction.CloseSettings : BackAction.LeaveApp;
        }

        private static bool Has(OpenPanels open, OpenPanels panel) => (open & panel) != 0;
    }
}
