using Game.Meta;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>The phone's Back goes one step back from whatever is on top.</summary>
    public sealed class BackRuleTests
    {
        [TestCase(AppScreen.Splash, OpenPanels.None, BackAction.None)]
        [TestCase(AppScreen.Consent, OpenPanels.None, BackAction.None)]
        [TestCase(AppScreen.Home, OpenPanels.None, BackAction.LeaveApp)]
        [TestCase(AppScreen.Home, OpenPanels.Closet, BackAction.CloseCloset)]
        [TestCase(AppScreen.Home, OpenPanels.LevelPicker, BackAction.ClosePicker)]
        [TestCase(AppScreen.Home, OpenPanels.LevelPicker | OpenPanels.RoomMap, BackAction.ClosePicker)]
        [TestCase(AppScreen.Home, OpenPanels.RoomMap, BackAction.CloseRoomMap)]
        [TestCase(AppScreen.Home, OpenPanels.Settings, BackAction.CloseSettings)]
        [TestCase(AppScreen.Playing, OpenPanels.None, BackAction.PauseRound)]
        [TestCase(AppScreen.Playing, OpenPanels.Result, BackAction.ResultToHome)]
        [TestCase(AppScreen.Paused, OpenPanels.Settings, BackAction.ResumeRound)]
        [TestCase(AppScreen.Paused, OpenPanels.Settings | OpenPanels.Result, BackAction.ResumeRound)]
        public void Back_StepsBackFromWhatIsOnTop(AppScreen screen, OpenPanels open, BackAction expected) =>
            Assert.AreEqual(expected, BackRule.For(screen, open));
    }
}
