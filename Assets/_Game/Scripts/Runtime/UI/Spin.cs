using UnityEngine;

namespace Game.UI
{
    /// <summary>Turns its object slowly clockwise (the win's sunburst), on unscaled time so a paused game doesn't stop it.</summary>
    public sealed class Spin : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 20f;

        private void Update() => Step(Time.unscaledDeltaTime);

        public void Step(float seconds) => transform.Rotate(0f, 0f, -degreesPerSecond * seconds);
    }
}
