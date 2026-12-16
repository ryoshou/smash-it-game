using Game.Audio;
using Game.Core;
using Game.Levels;
using UnityEngine;

namespace Game.Juice
{
    /// <summary>
    /// Each prop kind's own hit and break sounds, its break effect, and a light haptic when something shatters or
    /// splashes. Food bursts where it is; its effect's child <see cref="SplatName"/> stains the surface right under the
    /// burst, and is cleared when the burst is in mid-air (<see cref="StainRule"/>).
    /// </summary>
    public sealed class PropFeedback : MonoBehaviour
    {
        public const string SplatName = "Splat";
        private const int KeysPerKind = 2;
        private const int MaxStainHits = 8;
        private readonly RaycastHit[] stainHits = new RaycastHit[MaxStainHits];

        private readonly RateGate hitGate = new RateGate();
        private readonly RateGate breakGate = new RateGate();
        private readonly RateGate materialGate = new RateGate();
        private GameEvents events;
        private JuiceConfig config;
        private PropFeelLibrary library;
        private SfxPlayer sfx;
        private VfxPool vfx;
        private ComboFeedback combo;

        public void Bind(GameEvents events, JuiceConfig config, PropFeelLibrary library, SfxPlayer sfx, VfxPool vfx,
            ComboFeedback combo)
        {
            Unbind();
            this.events = events;
            this.config = config;
            this.library = library;
            this.sfx = sfx;
            this.vfx = vfx;
            this.combo = combo;
            foreach (var feel in library.feels) vfx.Prewarm(feel.breakVfx, Copies(feel.breakVfx));
            foreach (var feel in library.materials) vfx.Prewarm(feel.hitVfx, config.materialFxPerKind);
            events.PropImpact += OnPropImpact;
            events.Broke += OnBroke;
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (events == null) return;
            events.PropImpact -= OnPropImpact;
            events.Broke -= OnBroke;
            events = null;
        }

        private void OnPropImpact(PropKind kind, PropMaterial material, Vector3 point, float speed)
        {
            if (library.TryGetMaterial(material, out var reaction) && speed >= reaction.minSpeed
                && materialGate.TryPass(Time.unscaledTime, config.impactMinInterval))
                vfx.Play(reaction.hitVfx, point);
            if (!library.TryGet(kind, out var feel) || feel.hit == null || speed < feel.hitMinSpeed) return;
            if (!hitGate.TryPass(Time.unscaledTime, config.impactMinInterval)) return;
            sfx.PlayClip(feel.hit.Next(), VoiceKey(kind, 0), feel.hit.Volume(speed), feel.hit.Pitch(speed), config.maxHitCopies);
        }

        private void OnBroke(PropKind kind, Vector3 position, BreakMode mode)
        {
            int chain = combo != null ? combo.CountBreak(position) : 0;
            if (!library.TryGet(kind, out var feel)) return;
            var effect = vfx.Play(feel.breakVfx, position);
            if (mode == BreakMode.Splash) PlaceStain(effect, position);
            if (BreakRule.HasPieces(mode)) HapticsBridge.Play(HapticKind.Light, config.ShatterHaptic);
            if (feel.breakSound == null || !breakGate.TryPass(Time.unscaledTime, config.impactMinInterval)) return;
            float loudest = feel.breakSound.hardSpeed;
            sfx.PlayClip(feel.breakSound.Next(), VoiceKey(kind, 1), feel.breakSound.Volume(loudest),
                feel.breakSound.Pitch(loudest) * (combo != null ? combo.Pitch(chain) : 1f), config.maxHitCopies);
        }

        /// <summary>Lays the splat on the fixed surface just under the burst (desk, floor, furniture), or clears it.</summary>
        private void PlaceStain(ParticleSystem effect, Vector3 burst)
        {
            var splat = effect != null ? effect.transform.Find(SplatName) : null;
            if (splat == null) return;
            float drop = SurfaceDrop(burst);
            if (StainRule.LeavesStain(drop, config.stainReach))
                splat.position = burst + Vector3.down * drop + Vector3.up * config.splatLift;
            else
                splat.GetComponent<ParticleSystem>().Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        /// <summary>
        /// How far below the burst the nearest fixed surface lies; infinity when there is none within reach. Moving
        /// bodies (the ball, other props) are skipped: a stain stays where it lands, so it only goes on what stays put.
        /// </summary>
        private float SurfaceDrop(Vector3 burst)
        {
            int count = Physics.RaycastNonAlloc(burst, Vector3.down, stainHits, config.stainReach + config.splatLift,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var body = stainHits[i].rigidbody;
                if (body != null && !body.isKinematic) continue;
                nearest = Mathf.Min(nearest, stainHits[i].distance);
            }
            return nearest;
        }

        private int Copies(ParticleSystem effect) =>
            effect != null && effect.transform.Find(SplatName) != null ? config.splashVfxPerKind : config.vfxPerKind;

        private static int VoiceKey(PropKind kind, int slot) => SfxBank.Count + (int)kind * KeysPerKind + slot;
    }
}
