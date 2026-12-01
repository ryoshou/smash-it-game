using UnityEngine;

namespace Game.UI
{
    /// <summary>One moment of the guide's demo shot.</summary>
    public readonly struct CoachPose
    {
        /// <summary>How far the finger has pulled the pouch back, 0 (on it) to 1 (the demo's full pull).</summary>
        public readonly float Pull01;
        public readonly float FingerAlpha;
        /// <summary>1 pressed on the glass; larger while it lands and lifts.</summary>
        public readonly float FingerScale;
        /// <summary>The ghost ball's way along its arc, 0 (pouch) to 1 (desk).</summary>
        public readonly float Flight01;
        public readonly float BallAlpha;

        public CoachPose(float pull01, float fingerAlpha, float fingerScale, float flight01, float ballAlpha)
        {
            Pull01 = pull01;
            FingerAlpha = fingerAlpha;
            FingerScale = fingerScale;
            Flight01 = flight01;
            BallAlpha = ballAlpha;
        }
    }

    /// <summary>
    /// The guide's looping demo, in seconds: the finger lands on the pouch, pulls a ghost ball back, holds, lets go and
    /// lifts away while the ball flies the other way onto the desk; then a short rest before it repeats.
    /// </summary>
    public static class CoachTimeline
    {
        public const float DragStart = 0.35f;
        public const float DragEnd = 1.15f;
        public const float Release = 1.45f;
        public const float FlightSeconds = 0.8f;
        public const float Period = 2.8f;
        private const float LiftSeconds = 0.3f;
        private const float RaisedScale = 1.25f;
        private const float BallFadeFrom = 0.8f;  // the ball fades out over its last fifth, as it lands

        public static CoachPose At(float seconds)
        {
            float t = Mathf.Repeat(seconds, Period);
            if (t < DragStart)
            {
                float land = t / DragStart;
                return new CoachPose(0f, land, Mathf.Lerp(RaisedScale, 1f, land), 0f, 0f);
            }
            if (t < Release)
            {
                float pull = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DragStart, DragEnd, t));
                return new CoachPose(pull, 1f, 1f, 0f, 1f);
            }
            float lift = Mathf.Clamp01((t - Release) / LiftSeconds);
            float flight = Mathf.Clamp01((t - Release) / FlightSeconds);
            float ballAlpha = flight >= 1f ? 0f : 1f - Mathf.InverseLerp(BallFadeFrom, 1f, flight);
            return new CoachPose(1f, 1f - lift, Mathf.Lerp(1f, RaisedScale, lift), flight, ballAlpha);
        }

        /// <summary>A quadratic arc from `from` to `to` whose midpoint rises `height`/2 above the straight line.</summary>
        public static Vector2 Arc(Vector2 from, Vector2 to, float height, float s)
        {
            var control = (from + to) / 2f + Vector2.up * height;
            float u = 1f - s;
            return u * u * from + 2f * u * s * control + s * s * to;
        }
    }
}
