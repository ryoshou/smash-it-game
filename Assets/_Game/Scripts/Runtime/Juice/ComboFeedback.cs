using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Juice
{
    /// <summary>
    /// Celebrates chains (honest-stacks spec §4): breaks that follow each other in a shot pop a rising "×N" where they
    /// happen and play a step higher; at chainSlowMoAt the game slows for a moment and the cat cheers, once per shot.
    /// PropFeedback reports each break through <see cref="CountBreak"/>, so the count is in before the sound plays.
    /// </summary>
    public sealed class ComboFeedback : MonoBehaviour
    {
        private const int MaxShown = 30;
        private const float LabelSeconds = 0.8f;
        private const float LabelRise = 90f;

        [SerializeField] private Text[] labels = new Text[0];
        [SerializeField] private Camera cam;

        private static readonly string[] Texts = BuildTexts();

        private ChainCounter chain;
        private GameEvents events;
        private JuiceConfig config;
        private SlowMo slowMo;
        private CatReactions cat;
        private float[] shownAt;
        private Vector3[] shownWhere;
        private int next;

        /// <summary>The longest chain since the last shot began.</summary>
        public int Longest { get; private set; }

        public void Bind(GameEvents gameEvents, JuiceConfig juice, SlowMo slow, CatReactions catReactions)
        {
            Unbind();
            events = gameEvents;
            config = juice;
            slowMo = slow;
            cat = catReactions;
            chain = new ChainCounter(juice.chainWindowSeconds, juice.chainSlowMoAt);
            shownAt = new float[labels.Length];
            shownWhere = new Vector3[labels.Length];
            foreach (var label in labels) label.gameObject.SetActive(false);
            events.Fired += OnFired;
            events.ShotResolved += OnShotResolved;
            events.RoundEnded += OnRoundEnded;
        }

        /// <summary>Counts a break at a world point; returns the chain length (0 outside a shot).</summary>
        public int CountBreak(Vector3 at)
        {
            if (chain == null) return 0;
            int length = chain.OnBreak(Time.time);
            if (length > Longest) Longest = length;
            if (length >= 2) Show(length, at);
            if (chain.TakeSlowMo())
            {
                slowMo.Play(config.slowMoSeconds, config.slowMoScale);
                cat.Cheer();
            }
            return length;
        }

        /// <summary>The break sound's pitch for a chain of this length: a step up per link, capped.</summary>
        public float Pitch(int length) =>
            length <= 1 ? 1f : Mathf.Min(config.chainPitchMax, 1f + (length - 1) * config.chainPitchStep);

        private void OnFired(Vector3 velocity)
        {
            chain.BeginShot();
            Longest = 0;
        }

        private void OnShotResolved(int cleared) => chain.EndShot();

        private void OnRoundEnded(RoundState state) => chain.EndShot();

        private void Show(int length, Vector3 at)
        {
            if (labels.Length == 0) return;
            var label = labels[next];
            label.text = Texts[Mathf.Min(length, MaxShown)];
            shownAt[next] = Time.unscaledTime;
            shownWhere[next] = at;
            label.gameObject.SetActive(true);
            next = (next + 1) % labels.Length;
        }

        private void Update()
        {
            if (shownAt == null) return;
            for (int i = 0; i < labels.Length; i++)
            {
                var label = labels[i];
                if (!label.gameObject.activeSelf) continue;
                float t = (Time.unscaledTime - shownAt[i]) / LabelSeconds;
                if (t >= 1f)
                {
                    label.gameObject.SetActive(false);
                    continue;
                }
                var screen = cam.WorldToScreenPoint(shownWhere[i]);
                label.rectTransform.position = screen + Vector3.up * (LabelRise * t);
                label.transform.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(0.6f, 1.15f, t / 0.15f) : 1f);
                var colour = label.color;
                colour.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                label.color = colour;
            }
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (events == null) return;
            events.Fired -= OnFired;
            events.ShotResolved -= OnShotResolved;
            events.RoundEnded -= OnRoundEnded;
            events = null;
        }

        private static string[] BuildTexts()
        {
            var texts = new string[MaxShown + 1];
            for (int i = 0; i <= MaxShown; i++) texts[i] = "×" + i;
            return texts;
        }
    }
}
