using Game.Core;
using Game.Juice;
using UnityEngine;

namespace Game.View
{
    /// <summary>Stretches the bands, moves the pouch with the pull and places the aim-preview dots.</summary>
    public sealed class SlingshotView : MonoBehaviour
    {
        [SerializeField] private JuiceConfig juice;
        [SerializeField] private Transform pouchRest;
        [SerializeField] private Transform pouchVisual;
        [SerializeField] private Transform forkLeftTip;
        [SerializeField] private Transform forkRightTip;
        [Tooltip("Round rubber cords: each is stretched along its local +Z from a fork tie to the pouch, scaled x/y to its thickness.")]
        [SerializeField] private Transform bandLeft;
        [SerializeField] private Transform bandRight;
        [SerializeField] private float bandThickness;
        [SerializeField] private Transform[] dots;
        [Tooltip("The bands meet the loaded ball this far either side of its centre, so they hold it rather than pierce it.")]
        [SerializeField] private float bandGrip;

        private SlingshotGesture gesture;
        private ShotTuning tuning;
        private Vector3[] dotPositions;
        private bool dotsVisible = true;

        public void Bind(SlingshotGesture gesture, ShotTuning tuning)
        {
            this.gesture = gesture;
            this.tuning = tuning;
        }

        private void Awake()
        {
            dotPositions = new Vector3[dots.Length];
            SetDotsVisible(false);
        }

        private void LateUpdate()
        {
            Vector2 pull = gesture != null && gesture.IsHolding ? gesture.Pull : Vector2.zero;
            pouchVisual.position = pouchRest.position + new Vector3(pull.x, pull.y * 0.5f, pull.y) * juice.pouchTravel;
            var side = transform.right * bandGrip;
            Stretch(bandLeft, forkLeftTip.position, pouchVisual.position - side);
            Stretch(bandRight, forkRightTip.position, pouchVisual.position + side);
            UpdateDots(pull);
        }

        private void Stretch(Transform band, Vector3 from, Vector3 to)
        {
            var along = to - from;
            float length = along.magnitude;
            if (length < Mathf.Epsilon) return;
            band.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(along / length, transform.up));
            band.localScale = new Vector3(bandThickness, bandThickness, length);
        }

        private void UpdateDots(Vector2 pull)
        {
            var launch = gesture != null && gesture.IsHolding ? SlingshotMath.Compute(pull, tuning) : LaunchResult.None;
            SetDotsVisible(launch.Fired);
            if (!launch.Fired) return;

            int steps = TrajectoryMath.StepsPerDot(tuning.previewSeconds, dots.Length, Time.fixedDeltaTime);
            TrajectoryMath.Sample(pouchRest.position, launch.Velocity, Physics.gravity, Time.fixedDeltaTime, steps, dotPositions);
            for (int i = 0; i < dots.Length; i++) dots[i].position = dotPositions[i];
        }

        private void SetDotsVisible(bool visible)
        {
            if (visible == dotsVisible) return;
            dotsVisible = visible;
            foreach (var dot in dots) dot.gameObject.SetActive(visible);
        }
    }
}
