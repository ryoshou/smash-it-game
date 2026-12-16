using UnityEngine;

namespace Game.Juice
{
    /// <summary>Feedback tuning (sound, shake, haptics, slingshot visuals). Gameplay never reads this. Tune by playing.</summary>
    [CreateAssetMenu(menuName = "Smash/Juice Config")]
    public sealed class JuiceConfig : ScriptableObject
    {
        [Header("Audio")]
        [Min(1)] public int sfxVoices = 8;
        [Min(1)] public int maxHitCopies = 4;
        [Min(1)] public int maxOtherCopies = 2;
        [Tooltip("Impact speed (m/s) at or above which a hit uses the hard sound.")]
        [Min(0f)] public float hardHitSpeed = 3f;
        [Tooltip("Real seconds between impact sounds.")]
        [Min(0f)] public float impactMinInterval = 0.03f;

        [Header("Music")]
        [Range(0f, 1f)] public float musicVolume = 0.35f;
        [Min(0f)] public float musicFadeSeconds = 1.5f;

        [Header("Pull tension")]
        [Tooltip("A tick plays each time pull power crosses a multiple of this.")]
        [Range(0.05f, 1f)] public float pullTickStep = 0.2f;
        public float pullPitchMin = 0.9f;
        public float pullPitchMax = 1.5f;

        [Header("Camera shake")]
        [Tooltip("Impact speed (m/s) above which the camera kicks.")]
        [Min(0f)] public float shakeSpeed = 5f;
        [Min(0f)] public float shakePerSpeed = 0.02f;
        public float shakeMax = 0.15f;
        public float shakeDecaySeconds = 0.25f;

        [Header("Haptics (milliseconds, strength 0–1)")]
        [Min(0)] public int firedHapticMilliseconds = 10;
        [Range(0f, 1f)] public float firedHapticAmount = 0.35f;
        [Min(0)] public int firstContactHapticMilliseconds = 20;
        [Range(0f, 1f)] public float firstContactHapticAmount = 0.6f;
        [Min(0)] public int winHapticMilliseconds = 40;
        [Range(0f, 1f)] public float winHapticAmount = 0.9f;

        [Min(0)] public int shatterHapticMilliseconds = 12;
        [Range(0f, 1f)] public float shatterHapticAmount = 0.4f;

        [Header("Break effects")]
        [Tooltip("Pooled copies of each break effect.")]
        [Min(1)] public int vfxPerKind = 3;
        [Tooltip("Pooled copies of each splash effect (Kitchen spec §6): its splat lingers, and feasts land many at once.")]
        [Min(1)] public int splashVfxPerKind = 8;

        [Header("Chain combo (honest-stacks spec §4)")]
        [Tooltip("A break within this many seconds of the last one extends the chain.")]
        [Min(0.05f)] public float chainWindowSeconds = 0.6f;
        [Tooltip("Chain length that earns the slow-motion moment and the cat's cheer, once per shot.")]
        [Min(2)] public int chainSlowMoAt = 4;
        [Min(0f)] public float slowMoSeconds = 0.4f;
        [Range(0.1f, 1f)] public float slowMoScale = 0.5f;
        [Tooltip("Each step of a chain plays its break sound this much higher.")]
        [Min(0f)] public float chainPitchStep = 0.06f;
        public float chainPitchMax = 1.4f;
        [Tooltip("Pooled copies of each material's hit reaction.")]
        [Min(1)] public int materialFxPerKind = 4;
        [Tooltip("Metres above the contact point a splat lies: clear of the floor and of the rugs on it (RoomKit.RugThickness).")]
        [Min(0f)] public float splatLift = 0.015f;
        [Tooltip("Metres below a food burst that its juice still stains a surface; a burst higher in the air leaves no stain.")]
        [Min(0f)] public float stainReach = 0.2f;

        [Header("Slingshot view")]
        [Tooltip("World metres the pouch moves per screen height of pull.")]
        public float pouchTravel = 2f;

        [Header("Cat")]
        [Tooltip("Seconds after the last pull or shot before the standing cat sits back down on the floor.")]
        [Min(0.5f)] public float catSitDelaySeconds = 3f;
        [Tooltip("Seconds the cat sits before it lies down asleep; any pull or shot wakes it. Must exceed the sit delay.")]
        [Min(1f)] public float catDozeSeconds = 25f;
        [Tooltip("Shortest wait between two blinks, seconds.")]
        [Min(0.5f)] public float catBlinkMinGapSeconds = 2.5f;
        [Tooltip("Longest wait between two blinks, seconds; at least the shortest.")]
        [Min(0.5f)] public float catBlinkMaxGapSeconds = 5.5f;
        [Tooltip("Seconds the eyes stay shut in one blink; shorter than the shortest wait.")]
        [Min(0.02f)] public float catBlinkSeconds = 0.12f;

        public HapticPulse FiredHaptic => new HapticPulse(firedHapticMilliseconds, firedHapticAmount);
        public HapticPulse FirstContactHaptic => new HapticPulse(firstContactHapticMilliseconds, firstContactHapticAmount);
        public HapticPulse WinHaptic => new HapticPulse(winHapticMilliseconds, winHapticAmount);
        public HapticPulse ShatterHaptic => new HapticPulse(shatterHapticMilliseconds, shatterHapticAmount);
    }
}
