using System;
using Game.Meta;
using Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game
{
    /// <summary>
    /// Android's Back over the app's panels: BackRule picks the step, and it is taken by pressing that panel's own button,
    /// so its locks and callbacks hold. Plain C#, owned by AppController.
    /// </summary>
    public sealed class BackNavigation : IDisposable
    {
        /// <summary>
        /// Android reports Back (button or gesture) as Escape, on a key device it adds with the first press, and a gesture's
        /// press and release share a frame. An action hears every event; polling the key would miss that first Back.
        /// </summary>
        private readonly InputAction press = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
        private readonly AppFlow flow;
        private readonly RoomMapPanel roomMap;
        private readonly LevelPickerPanel levelPicker;
        private readonly PausePanel pause;
        private readonly ClosetPanel closet;
        private readonly ResultPanel result;

        public BackNavigation(AppFlow flow, RoomMapPanel roomMap, LevelPickerPanel levelPicker, PausePanel pause,
            ClosetPanel closet, ResultPanel result)
        {
            this.flow = flow;
            this.roomMap = roomMap;
            this.levelPicker = levelPicker;
            this.pause = pause;
            this.closet = closet;
            this.result = result;
            press.Enable();
        }

        public bool WasPressed => press.WasPerformedThisFrame();

        public void Dispose() => press.Dispose();

        /// <summary>Takes one step back and returns which.</summary>
        public BackAction GoBack()
        {
            var action = BackRule.For(flow.Screen, Open);
            switch (action)
            {
                case BackAction.CloseCloset: closet.GoBack(); break;
                case BackAction.ClosePicker: levelPicker.GoBack(); break;
                case BackAction.CloseRoomMap: roomMap.GoBack(); break;
                case BackAction.CloseSettings:
                case BackAction.ResumeRound: pause.GoBack(); break;
                case BackAction.PauseRound: flow.Pause(); break;
                case BackAction.ResultToHome: result.GoBack(); break;
                case BackAction.LeaveApp: LeaveApp(); break;
            }
            return action;
        }

        private OpenPanels Open =>
            If(roomMap, OpenPanels.RoomMap) | If(levelPicker, OpenPanels.LevelPicker) | If(pause, OpenPanels.Settings) |
            If(closet, OpenPanels.Closet) | If(result, OpenPanels.Result);

        private static OpenPanels If(Component panel, OpenPanels flag) =>
            panel.gameObject.activeInHierarchy ? flag : OpenPanels.None;

        /// <summary>To the phone's home screen with the app kept warm, as Android does by default; nothing elsewhere.</summary>
        private static void LeaveApp()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UnityEngine.Android.AndroidApplication.currentActivity.Call<bool>("moveTaskToBack", true);
#endif
        }
    }
}
