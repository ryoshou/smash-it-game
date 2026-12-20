#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Unity.Notifications.Android;
using UnityEngine;

namespace Game.Notifications
{
    /// <summary>
    /// The package's PermissionRequest has no callback (and backing out of the dialog never changes its Status): this
    /// waits on its Status from a hidden object, tells `done` once the player has answered the system dialog, and goes
    /// away: on an answer, when the app stops waiting (Stop), or after TimeoutSeconds of real time.
    /// </summary>
    public sealed class PermissionPoll : MonoBehaviour
    {
        private PermissionRequest request;
        private Action<bool> done;
        private float giveUpAt;

        /// <summary>Real seconds before the poll gives up on an answer that never comes.</summary>
        public const float TimeoutSeconds = 60f;

        public void Stop() => Destroy(gameObject);

        public static PermissionPoll Begin(PermissionRequest request, Action<bool> done)
        {
            var go = new GameObject(nameof(PermissionPoll));
            DontDestroyOnLoad(go);
            var poll = go.AddComponent<PermissionPoll>();
            poll.request = request;
            poll.done = done;
            poll.giveUpAt = Time.realtimeSinceStartup + TimeoutSeconds;
            return poll;
        }

        private void Update()
        {
            if (request.Status == PermissionStatus.RequestPending)
            {
                if (Time.realtimeSinceStartup >= giveUpAt) Destroy(gameObject);
                return;
            }
            done?.Invoke(request.Status == PermissionStatus.Allowed);
            Destroy(gameObject);
        }
    }
}
#endif
