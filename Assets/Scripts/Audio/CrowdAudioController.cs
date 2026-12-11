using System.Collections;
using UnityEngine;

namespace ElJem.Audio
{
    public enum ArenaCrowdState
    {
        Silent = 0,
        PreCombatMurmur = 1,
        GladiatorEntrance = 2,
        LionEntrance = 3,
        ActiveCombat = 4,
        Victory = 5,
        Defeat = 6,
        AncientAmbience = 7
    }

    /// <summary>
    /// Layered Roman amphitheatre crowd audio system:
    /// - Continuous murmur bed + excitement swell bed
    /// - Cooldown-gated randomized reaction one-shots (hit, dodge, lion attack)
    /// - Smooth crossfades and automatic ducking under narrator voice-over
    /// </summary>
    public sealed class CrowdAudioController : MonoBehaviour
    {
        public static CrowdAudioController Instance { get; private set; }

        private AudioSource murmurSource;
        private AudioSource excitementSource;
        private AudioSource reactionSource;

        private AudioClip murmurClip;
        private AudioClip excitementClip;
        private AudioClip entranceCheerClip;
        private AudioClip[] hitReactClips;
        private AudioClip dodgeReactClip;
        private AudioClip lionTensionClip;
        private AudioClip victoryRoarClip;
        private AudioClip defeatGaspClip;

        private ArenaCrowdState currentState = ArenaCrowdState.Silent;
        private float targetMurmurVol;
        private float targetExciteVol;
        private float currentMurmurVol;
        private float currentExciteVol;
        private float nextHitReactionTime;
        private float nextDodgeReactionTime;
        private float nextLionReactionTime;
        private bool voiceDucked;

        public static CrowdAudioController EnsureExists()
        {
            if (Instance != null)
                return Instance;
            Instance = FindAnyObjectByType<CrowdAudioController>();
            if (Instance != null)
                return Instance;
            var go = new GameObject("ElJem Crowd Audio");
            Instance = go.AddComponent<CrowdAudioController>();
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

            murmurSource = CreateLoopSource("CrowdMurmurSource", 0.25f);
            excitementSource = CreateLoopSource("CrowdExcitementSource", 0.1f);
            reactionSource = gameObject.AddComponent<AudioSource>();
            reactionSource.playOnAwake = false;
            reactionSource.spatialBlend = 0f;

            LoadClips();
        }

        private AudioSource CreateLoopSource(string childName, float initialVol)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = initialVol;
            return src;
        }

        private void LoadClips()
        {
            murmurClip = Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_Murmur_Loop");
            excitementClip = Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_Excitement_Loop");
            entranceCheerClip = Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_EntranceCheer");
            hitReactClips = new[]
            {
                Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_HitReact_01"),
                Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_HitReact_02")
            };
            dodgeReactClip = Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_DodgeReact_01");
            lionTensionClip = Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_LionTension");
            victoryRoarClip = Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_VictoryRoar");
            defeatGaspClip = Resources.Load<AudioClip>("ElJemAudio/Crowd/CROWD_DefeatGasp");

            if (murmurClip != null)
                murmurSource.clip = murmurClip;
            if (excitementClip != null)
                excitementSource.clip = excitementClip;
        }

        public void SetVoiceDucked(bool ducked)
        {
            voiceDucked = ducked;
        }

        public void SetCrowdState(ArenaCrowdState state)
        {
            currentState = state;

            if (state == ArenaCrowdState.Silent)
            {
                targetMurmurVol = 0f;
                targetExciteVol = 0f;
                return;
            }

            if (murmurSource != null && murmurClip != null && !murmurSource.isPlaying)
                murmurSource.Play();
            if (excitementSource != null && excitementClip != null && !excitementSource.isPlaying)
                excitementSource.Play();

            switch (state)
            {
                case ArenaCrowdState.PreCombatMurmur:
                    targetMurmurVol = 0.24f;
                    targetExciteVol = 0.04f;
                    break;
                case ArenaCrowdState.GladiatorEntrance:
                    targetMurmurVol = 0.28f;
                    targetExciteVol = 0.24f;
                    PlayReaction(entranceCheerClip, 0.48f);
                    break;
                case ArenaCrowdState.LionEntrance:
                    targetMurmurVol = 0.26f;
                    targetExciteVol = 0.34f;
                    PlayReaction(lionTensionClip, 0.50f);
                    break;
                case ArenaCrowdState.ActiveCombat:
                    targetMurmurVol = 0.26f;
                    targetExciteVol = 0.26f;
                    break;
                case ArenaCrowdState.Victory:
                    targetMurmurVol = 0.22f;
                    targetExciteVol = 0.44f;
                    PlayReaction(victoryRoarClip, 0.68f);
                    break;
                case ArenaCrowdState.Defeat:
                    targetMurmurVol = 0.22f;
                    targetExciteVol = 0.08f;
                    PlayReaction(defeatGaspClip, 0.52f);
                    break;
                case ArenaCrowdState.AncientAmbience:
                    targetMurmurVol = 0.11f;
                    targetExciteVol = 0f;
                    break;
            }
        }

        public void TriggerPlayerHitReaction()
        {
            if (Time.unscaledTime < nextHitReactionTime || hitReactClips == null || hitReactClips.Length == 0)
                return;
            nextHitReactionTime = Time.unscaledTime + 2.2f;
            AudioClip clip = hitReactClips[Random.Range(0, hitReactClips.Length)];
            PlayReaction(clip, 0.46f);
        }

        public void TriggerPlayerDodgeReaction()
        {
            if (Time.unscaledTime < nextDodgeReactionTime || dodgeReactClip == null)
                return;
            nextDodgeReactionTime = Time.unscaledTime + 2.6f;
            PlayReaction(dodgeReactClip, 0.42f);
        }

        public void TriggerLionAttackReaction()
        {
            if (Time.unscaledTime < nextLionReactionTime || lionTensionClip == null)
                return;
            nextLionReactionTime = Time.unscaledTime + 3.4f;
            PlayReaction(lionTensionClip, 0.40f);
        }

        private void PlayReaction(AudioClip clip, float baseVol)
        {
            if (reactionSource == null || clip == null)
                return;
            float sfxScale = ElJemAudioManager.Instance != null ? ElJemAudioManager.Instance.SfxVolume : 0.85f;
            float duck = voiceDucked ? 0.35f : 1.0f;
            reactionSource.pitch = Random.Range(0.95f, 1.05f);
            reactionSource.PlayOneShot(clip, baseVol * sfxScale * duck);
        }

        private void Update()
        {
            float ambScale = ElJemAudioManager.Instance != null ? ElJemAudioManager.Instance.AmbienceVolume : 0.65f;
            float duck = voiceDucked ? 0.32f : 1.0f;
            float rate = Time.unscaledDeltaTime * 2.2f;

            currentMurmurVol = Mathf.MoveTowards(currentMurmurVol, targetMurmurVol * ambScale * duck, rate);
            currentExciteVol = Mathf.MoveTowards(currentExciteVol, targetExciteVol * ambScale * duck, rate);

            if (murmurSource != null)
            {
                murmurSource.volume = currentMurmurVol;
                if (currentState == ArenaCrowdState.Silent && currentMurmurVol <= 0.005f && murmurSource.isPlaying)
                    murmurSource.Stop();
            }
            if (excitementSource != null)
            {
                excitementSource.volume = currentExciteVol;
                if (currentState == ArenaCrowdState.Silent && currentExciteVol <= 0.005f && excitementSource.isPlaying)
                    excitementSource.Stop();
            }
        }
    }
}
