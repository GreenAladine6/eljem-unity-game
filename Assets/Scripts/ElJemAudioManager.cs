using UnityEngine;
using ElJem.Audio;

namespace ElJem
{
    /// <summary>
    /// Centralized audio manager handling SFX, layered present-day outdoor ambience
    /// (Mediterranean wind + distant visitors), footsteps, scene transition audio,
    /// and volume/ducking coordination with NarratorAudioController and CrowdAudioController.
    /// </summary>
    public sealed class ElJemAudioManager : MonoBehaviour
    {
        public static ElJemAudioManager Instance { get; private set; }

        private const int SampleRate = 22050;

        private AudioSource sfxSource;
        private AudioSource ambientWindSource;
        private AudioSource ambientVisitorsSource;

        private AudioClip swingClip;
        private AudioClip hitClip;
        private AudioClip blockClip;
        private AudioClip dodgeClip;
        private AudioClip hurtClip;
        private AudioClip pickupClip;
        private AudioClip milestoneClip;
        private AudioClip uiClickClip;
        private AudioClip ambientWindClip;
        private AudioClip ambientVisitorsClip;
        private AudioClip footstepStoneClip;
        private AudioClip footstepSandClip;
        private AudioClip transitionClip;
        private AudioClip lionRoarClip;
        private AudioClip crowdCheerClip;

        public float MusicVolume { get; private set; } = 0.60f;
        public float AmbienceVolume { get; private set; } = 0.65f;
        public float SfxVolume { get; private set; } = 0.85f;
        public float VoiceVolume => NarratorAudioController.Instance != null ? NarratorAudioController.Instance.VoiceVolume : 0.95f;
        private bool isDucked;
        private bool isVoiceDucked;
        private bool presentDayMode = true;

        public static ElJemAudioManager EnsureExists()
        {
            if (Instance != null)
                return Instance;

            Instance = FindFirstObjectByType<ElJemAudioManager>();
            if (Instance != null)
                return Instance;

            var go = new GameObject("ElJem Audio Manager");
            Instance = go.AddComponent<ElJemAudioManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            ambientWindSource = gameObject.AddComponent<AudioSource>();
            ambientWindSource.playOnAwake = false;
            ambientWindSource.loop = true;
            ambientWindSource.spatialBlend = 0f;

            ambientVisitorsSource = gameObject.AddComponent<AudioSource>();
            ambientVisitorsSource.playOnAwake = false;
            ambientVisitorsSource.loop = true;
            ambientVisitorsSource.spatialBlend = 0f;

            GenerateClips();
            ApplyVolumes();
            StartAmbient();
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            AmbienceVolume = MusicVolume;
            ApplyVolumes();
        }

        public void SetAmbienceVolume(float value)
        {
            AmbienceVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetVoiceVolume(float value)
        {
            NarratorAudioController.EnsureExists().SetVoiceVolume(value);
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetDucked(bool ducked)
        {
            isDucked = ducked;
            ApplyVolumes();
        }

        public void SetVoiceDucked(bool ducked)
        {
            isVoiceDucked = ducked;
            CrowdAudioController.Instance?.SetVoiceDucked(ducked);
            ApplyVolumes();
        }

        public void SetSceneAmbienceMode(bool isPresentDay)
        {
            presentDayMode = isPresentDay;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            float pauseDuck = isDucked ? 0.45f : 1f;
            float voiceDuck = isVoiceDucked ? 0.35f : 1f;
            float ambScale = AmbienceVolume * pauseDuck * voiceDuck;

            if (ambientWindSource != null)
                ambientWindSource.volume = ambScale * (presentDayMode ? 0.28f : 0.14f);
            if (ambientVisitorsSource != null)
                ambientVisitorsSource.volume = presentDayMode ? ambScale * 0.16f : 0f;
            if (sfxSource != null)
                sfxSource.volume = SfxVolume;
        }

        public void StartAmbient()
        {
            if (ambientWindSource != null && ambientWindClip != null && !ambientWindSource.isPlaying)
            {
                ambientWindSource.clip = ambientWindClip;
                ambientWindSource.Play();
            }
            if (ambientVisitorsSource != null && ambientVisitorsClip != null && !ambientVisitorsSource.isPlaying)
            {
                ambientVisitorsSource.clip = ambientVisitorsClip;
                ambientVisitorsSource.Play();
            }
        }

        public void PlaySwordSwing() => PlaySfx(swingClip, 0.45f, Random.Range(0.94f, 1.08f));
        public void PlaySwordHit()   => PlaySfx(hitClip, 0.7f, Random.Range(0.92f, 1.08f));
        public void PlayShieldBlock()=> PlaySfx(blockClip, 0.72f, Random.Range(0.95f, 1.06f));
        public void PlayDodge()      => PlaySfx(dodgeClip, 0.4f, Random.Range(0.95f, 1.05f));
        public void PlayPlayerHurt() => PlaySfx(hurtClip, 0.75f, Random.Range(0.92f, 1.02f));
        public void PlayPickup()     => PlaySfx(pickupClip, 0.65f, Random.Range(0.92f, 1.08f));
        public void PlayMilestone()  => PlaySfx(milestoneClip, 0.65f, 1f);
        public void PlayUiClick()    => PlaySfx(uiClickClip, 0.45f, 1f);
        public void PlayLionRoar()   => PlaySfx(lionRoarClip, 0.82f, Random.Range(0.94f, 1.05f));
        public void PlayCrowdCheer() => PlaySfx(crowdCheerClip, 0.70f, Random.Range(0.96f, 1.04f));
        public void PlayEraTransition() => PlaySfx(transitionClip, 0.62f, 1f);
        public void PlayFootstep(bool sand) => PlaySfx(sand ? footstepSandClip : footstepStoneClip, sand ? 0.18f : 0.22f, Random.Range(0.90f, 1.10f));

        private void PlaySfx(AudioClip clip, float baseVol, float pitch)
        {
            if (sfxSource == null || clip == null)
                return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, baseVol * SfxVolume);
        }

        private void GenerateClips()
        {
            swingClip = CreateWhoosh("SFX_SwordSwing", 0.16f, 650f, 210f);
            hitClip = CreateImpact("SFX_SwordHit", 0.14f, 175f, 68f);
            blockClip = CreateMetallicClang("SFX_ShieldBlock", 0.22f, 890f, 1340f);
            dodgeClip = CreateWhoosh("SFX_Dodge", 0.19f, 380f, 160f);
            hurtClip = CreateImpact("SFX_Hurt", 0.18f, 135f, 52f);
            pickupClip = CreateSweep("SFX_Pickup", 0.11f, 880f, 1320f);
            milestoneClip = CreateTriad("SFX_Milestone", 523.25f, 659.25f, 783.99f);
            uiClickClip = CreateNoiseBurst("SFX_UiClick", 0.024f);
            ambientWindClip = Resources.Load<AudioClip>("ElJemAudio/Ambience/AMB_PresentWind") ?? CreateAmbientBed("AMB_DesertArena", 4.5f);
            ambientVisitorsClip = Resources.Load<AudioClip>("ElJemAudio/Ambience/AMB_DistantVisitors");
            footstepStoneClip = Resources.Load<AudioClip>("ElJemAudio/Ambience/SFX_Footstep_Stone");
            footstepSandClip = Resources.Load<AudioClip>("ElJemAudio/Ambience/SFX_Footstep_Sand");
            transitionClip = Resources.Load<AudioClip>("ElJemAudio/Ambience/SFX_EraTransition");
            lionRoarClip = CreateLionRoar("SFX_LionRoar", 0.95f);
            crowdCheerClip = Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_EntranceCheer") ?? CreateCrowdCheer("SFX_CrowdCheer", 1.8f);
        }

        private static AudioClip CreateLionRoar(string name, float duration)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[count];
            var rng = new System.Random(4242);
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(118f, 64f, t) + Mathf.Sin(t * 28f) * 8f;
                phase += 2f * Mathf.PI * freq / SampleRate;
                float growl = Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2.02f) * 0.25f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.08f * (white - lp);
                float env = Mathf.Sin(Mathf.Pow(t, 0.55f) * Mathf.PI) * FadeEnvelope(i, count);
                data[i] = Mathf.Clamp((growl + lp * 1.4f) * env * 0.75f, -0.9f, 0.9f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateCrowdCheer(string name, float duration)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[count];
            var rng = new System.Random(777);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.14f * (white - lp);
                float swell = Mathf.Sin(t * Mathf.PI) * (0.75f + 0.25f * Mathf.Sin(t * 22f));
                data[i] = Mathf.Clamp(lp * swell * FadeEnvelope(i, count) * 0.85f, -0.85f, 0.85f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateSweep(string name, float duration, float fStart, float fEnd)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = FadeEnvelope(i, count) * (1f - t * 0.65f);
                data[i] = Mathf.Sin(phase) * env * 0.5f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateWhoosh(string name, float duration, float fStart, float fEnd)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[count];
            float lp = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = Mathf.Lerp(fStart, fEnd, t) / SampleRate;
                lp += cutoff * 4f * (white - lp);
                float env = Mathf.Sin(t * Mathf.PI) * FadeEnvelope(i, count);
                data[i] = Mathf.Clamp(lp * env * 1.4f, -0.8f, 0.8f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateImpact(string name, float duration, float fStart, float fEnd)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[count];
            float phase = 0f;
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, Mathf.Pow(t, 0.5f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float thud = Mathf.Sin(phase) * (1f - t);
                float snap = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 18f) * 0.45f;
                data[i] = Mathf.Clamp((thud * 0.7f + snap) * FadeEnvelope(i, count), -0.9f, 0.9f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateMetallicClang(string name, float duration, float f1, float f2)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float time = (float)i / SampleRate;
                float ring = Mathf.Sin(2f * Mathf.PI * f1 * time) * 0.5f
                           + Mathf.Sin(2f * Mathf.PI * f2 * time) * 0.35f
                           + Mathf.Sin(2f * Mathf.PI * (f1 * 1.61f) * time) * 0.25f;
                float env = Mathf.Exp(-t * 9.5f) * FadeEnvelope(i, count);
                data[i] = Mathf.Clamp(ring * env * 0.6f, -0.85f, 0.85f);
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateTriad(string name, float n1, float n2, float n3)
        {
            float noteDur = 0.14f;
            float totalDur = 0.46f;
            int count = Mathf.RoundToInt(SampleRate * totalDur);
            var data = new float[count];
            float[] notes = { n1, n2, n3 };
            float[] starts = { 0f, 0.11f, 0.22f };

            for (int n = 0; n < notes.Length; n++)
            {
                int startIdx = Mathf.RoundToInt(starts[n] * SampleRate);
                int len = Mathf.RoundToInt((n == 2 ? 0.24f : noteDur) * SampleRate);
                for (int j = 0; j < len && (startIdx + j) < count; j++)
                {
                    float localT = (float)j / len;
                    float time = (float)j / SampleRate;
                    float s = Mathf.Sin(2f * Mathf.PI * notes[n] * time) * 0.7f
                            + Mathf.Sin(4f * Mathf.PI * notes[n] * time) * 0.15f;
                    float env = FadeEnvelope(j, len) * (1f - localT * 0.55f);
                    data[startIdx + j] = Mathf.Clamp(data[startIdx + j] + s * env * 0.35f, -0.85f, 0.85f);
                }
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateNoiseBurst(string name, float duration)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
            var data = new float[count];
            var rng = new System.Random(1337);
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.5f + white * 0.5f;
                data[i] = prev * (1f - t) * FadeEnvelope(i, count) * 0.5f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateAmbientBed(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            var data = new float[count];
            var rng = new System.Random(238);
            float brown = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown * 0.985f + white * 0.03f, -0.6f, 0.6f);
                float t = (float)i / SampleRate;
                float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / duration);
                data[i] = brown * swell * 0.4f;
            }

            // Crossfade loop ends for seamless playback.
            int fadeSamples = Mathf.Min(1024, count / 10);
            for (int i = 0; i < fadeSamples; i++)
            {
                float a = (float)i / fadeSamples;
                data[i] = Mathf.Lerp(data[count - fadeSamples + i], data[i], a);
            }
            return BuildClip(name, data);
        }

        private static float FadeEnvelope(int sample, int totalSamples)
        {
            int fade = Mathf.Max(8, Mathf.Min(totalSamples / 4, Mathf.RoundToInt(SampleRate * 0.005f)));
            float fadeIn = sample < fade ? (float)sample / fade : 1f;
            int tail = totalSamples - 1 - sample;
            float fadeOut = tail < fade ? (float)tail / fade : 1f;
            return Mathf.Min(fadeIn, fadeOut);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
