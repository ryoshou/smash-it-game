#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Unity.Notifications.Android;
using UnityEngine;

namespace Game.Notifications
{
    /// <summary>
    /// The package's PermissionRequest has no callback: this waits on its Status from a hidden object, tells `done` once
    /// the player has answered the system dialog, and goes away.
    /// </summary>
    public sealed class PermissionPoll : MonoBehaviour
    {
        private PermissionRequest request;
        private Action<bool> done;

        public static void Begin(PermissionRequest request, Action<bool> done)
        {
            var go = new GameObject(nameof(PermissionPoll));
            DontDestroyOnLoad(go);
            var poll = go.AddComponent<PermissionPoll>();
            poll.request = request;
            poll.done = done;
        }

        private void Update()
        {
            if (request.Status == PermissionStatus.RequestPending) return;
            done?.Invoke(request.Status == PermissionStatus.Allowed);
            Destroy(gameObject);
        }
    }
}
#endif
