using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using ElJem.Characters.Dialogue;

namespace ElJem.Audio
{
    /// <summary>
    /// Centralized voice-over audio controller managing two strict, non-overlapping layers:
    /// 1) Historical Documentary Narrator (dedicated 2D channel + bottom subtitle bar)
    /// 2) Character Dialogue channel supporting Main Player (Voice 1) and Shared NPC (Voice 2)
    ///    with clean interruption, skip fade-out, subtitle sync callbacks, and safe missing-clip fallback.
    /// </summary>
    public sealed class NarratorAudioController : MonoBehaviour
    {
        public static NarratorAudioController Instance { get; private set; }

        private AudioSource narratorSource;
        private AudioSource dialogueVoiceSource;

        private Canvas subtitleCanvas;
        private GameObject subtitlePanel;
        private Text speakerLabelText;
        private Text subtitleBodyText;

        private Coroutine activeNarratorRoutine;
        private Coroutine activeDialogueRoutine;
        private Coroutine fadeStopRoutine;
        private bool isPaused;

        public float VoiceVolume { get; private set; } = 0.95f;
        public bool IsSpeaking { get; private set; }
        public bool IsDialogueSpeaking { get; private set; }

        public static NarratorAudioController EnsureExists()
        {
            if (Instance != null)
                return Instance;

            Instance = FindAnyObjectByType<NarratorAudioController>();
            if (Instance != null)
                return Instance;

            var audioGo = new GameObject("ElJem Narrator Audio");
            Instance = audioGo.AddComponent<NarratorAudioController>();
            DontDestroyOnLoad(audioGo);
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
            DontDestroyOnLoad(gameObject);

            narratorSource = gameObject.AddComponent<AudioSource>();
            narratorSource.playOnAwake = false;
            narratorSource.spatialBlend = 0f;
            narratorSource.priority = 24;

            var dlgGo = new GameObject("CharacterDialogueVoice");
            dlgGo.transform.SetParent(transform, false);
            dialogueVoiceSource = dlgGo.AddComponent<AudioSource>();
            dialogueVoiceSource.playOnAwake = false;
            dialogueVoiceSource.spatialBlend = 0f;
            dialogueVoiceSource.minDistance = 2.5f;
            dialogueVoiceSource.maxDistance = 20.0f;
            dialogueVoiceSource.rolloffMode = AudioRolloffMode.Linear;
            dialogueVoiceSource.priority = 32;

            BuildSubtitleUI();
            ApplyVolume();
        }

        public void SetVoiceVolume(float value)
        {
            VoiceVolume = Mathf.Clamp01(value);
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            if (narratorSource != null) narratorSource.volume = VoiceVolume;
            if (dialogueVoiceSource != null && fadeStopRoutine == null)
                dialogueVoiceSource.volume = VoiceVolume;
        }

        public void PlayNarratorClip(string voiceKey, string subtitleText, string speakerTitle = "Documentary Narrator", float fallbackDuration = 0f)
        {
            if (string.IsNullOrEmpty(subtitleText) && string.IsNullOrEmpty(voiceKey))
                return;

            StopNarratorLine();
            string speaker = string.IsNullOrEmpty(speakerTitle) ? "Documentary Narrator" : speakerTitle;
            AudioClip clip = LoadVoiceClip(voiceKey, isNarrator: true);
            activeNarratorRoutine = StartCoroutine(PlayNarratorRoutine(clip, speaker, subtitleText, fallbackDuration));
        }

        /// <summary>
        /// Plays a character dialogue line using the single primary dialogue AudioSource.
        /// Automatically selects Main Player vs Shared NPC voice path, interrupts any active narrator
        /// or prior speech cleanly, and invokes onLineCompleted when playback (or readable fallback) ends.
        /// </summary>
        public void PlayDialogueVoice(
            string voiceKey,
            DialogueSpeakerType speakerType,
            string subtitleText,
            Transform speakerTransform,
            Action onLineCompleted = null)
        {
            // Prevent narrator monologue and character speech from overlapping
            StopNarratorLine();
            StopDialogueVoiceImmediate();

            AudioClip clip = LoadDialogueClip(voiceKey, speakerType);

            if (speakerType == DialogueSpeakerType.MainPlayer || speakerTransform == null)
            {
                dialogueVoiceSource.spatialBlend = 0f;
            }
            else
            {
                dialogueVoiceSource.transform.position = speakerTransform.position + Vector3.up * 1.6f;
                dialogueVoiceSource.spatialBlend = 0.25f;
            }

            activeDialogueRoutine = StartCoroutine(PlayDialogueRoutine(clip, subtitleText, onLineCompleted));
        }

        /// <summary>
        /// Legacy wrapper preserved for compatibility.
        /// </summary>
        public void PlayNpcDialogueVoice(string voiceKey, string subtitleText, Transform npcTransform, bool showSubtitleBar = false)
        {
            PlayDialogueVoice(voiceKey, DialogueSpeakerType.Npc, subtitleText, npcTransform, null);
        }

        public void PauseVoice()
        {
            isPaused = true;
            if (narratorSource != null && narratorSource.isPlaying) narratorSource.Pause();
            if (dialogueVoiceSource != null && dialogueVoiceSource.isPlaying) dialogueVoiceSource.Pause();
        }

        public void ResumeVoice()
        {
            isPaused = false;
            if (narratorSource != null) narratorSource.UnPause();
            if (dialogueVoiceSource != null) dialogueVoiceSource.UnPause();
        }

        public void StopNarratorLine()
        {
            if (activeNarratorRoutine != null)
            {
                StopCoroutine(activeNarratorRoutine);
                activeNarratorRoutine = null;
            }
            if (narratorSource != null && narratorSource.isPlaying)
                narratorSource.Stop();
            IsSpeaking = false;
            if (subtitlePanel != null)
                subtitlePanel.SetActive(false);
            UpdateDuckState();
        }

        public void StopNpcVoice() => StopDialogueVoice(fadeOut: true);

        public void StopDialogueVoice(bool fadeOut = true)
        {
            if (activeDialogueRoutine != null)
            {
                StopCoroutine(activeDialogueRoutine);
                activeDialogueRoutine = null;
            }
            IsDialogueSpeaking = false;
            UpdateDuckState();

            if (dialogueVoiceSource != null && dialogueVoiceSource.isPlaying)
            {
                if (fadeOut && gameObject.activeInHierarchy)
                {
                    if (fadeStopRoutine != null)
                        StopCoroutine(fadeStopRoutine);
                    fadeStopRoutine = StartCoroutine(FadeOutDialogueSourceRoutine(0.08f));
                }
                else
                {
                    dialogueVoiceSource.Stop();
                    dialogueVoiceSource.volume = VoiceVolume;
                }
            }
        }

        private void StopDialogueVoiceImmediate()
        {
            if (fadeStopRoutine != null)
            {
                StopCoroutine(fadeStopRoutine);
                fadeStopRoutine = null;
            }
            if (activeDialogueRoutine != null)
            {
                StopCoroutine(activeDialogueRoutine);
                activeDialogueRoutine = null;
            }
            if (dialogueVoiceSource != null)
            {
                if (dialogueVoiceSource.isPlaying)
                    dialogueVoiceSource.Stop();
                dialogueVoiceSource.volume = VoiceVolume;
            }
            IsDialogueSpeaking = false;
            UpdateDuckState();
        }

        private IEnumerator FadeOutDialogueSourceRoutine(float duration)
        {
            float startVol = dialogueVoiceSource != null ? dialogueVoiceSource.volume : 0f;
            float t = 0f;
            while (t < duration && dialogueVoiceSource != null && dialogueVoiceSource.isPlaying)
            {
                t += Time.unscaledDeltaTime;
                dialogueVoiceSource.volume = Mathf.Lerp(startVol, 0f, Mathf.Clamp01(t / duration));
                yield return null;
            }
            if (dialogueVoiceSource != null)
            {
                dialogueVoiceSource.Stop();
                dialogueVoiceSource.volume = VoiceVolume;
            }
            fadeStopRoutine = null;
        }

        private IEnumerator PlayNarratorRoutine(AudioClip clip, string speaker, string subtitle, float fallbackDuration)
        {
            IsSpeaking = true;
            UpdateDuckState();

            if (subtitlePanel != null && !string.IsNullOrEmpty(subtitle))
            {
                speakerLabelText.text = speaker.ToUpperInvariant();
                subtitleBodyText.text = subtitle;
                subtitlePanel.SetActive(true);
            }

            float waitSeconds;
            if (clip != null && narratorSource != null)
            {
                narratorSource.volume = VoiceVolume;
                narratorSource.clip = clip;
                narratorSource.Play();
                waitSeconds = clip.length + 0.35f;
            }
            else
            {
                int words = string.IsNullOrEmpty(subtitle) ? 6 : subtitle.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
                waitSeconds = fallbackDuration > 0.1f ? fallbackDuration : Mathf.Clamp(2.8f + words * 0.34f, 4.0f, 11.5f);
            }

            float elapsed = 0f;
            while (elapsed < waitSeconds)
            {
                if (!isPaused)
                    elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (subtitlePanel != null)
                subtitlePanel.SetActive(false);
            IsSpeaking = false;
            UpdateDuckState();
            activeNarratorRoutine = null;
        }

        private IEnumerator PlayDialogueRoutine(AudioClip clip, string subtitle, Action onLineCompleted)
        {
            IsDialogueSpeaking = true;
            UpdateDuckState();

            float waitSeconds;
            if (clip != null && dialogueVoiceSource != null)
            {
                dialogueVoiceSource.volume = VoiceVolume;
                dialogueVoiceSource.clip = clip;
                dialogueVoiceSource.Play();
                waitSeconds = clip.length + 0.45f;
            }
            else
            {
                int words = string.IsNullOrEmpty(subtitle) ? 6 : subtitle.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
                waitSeconds = Mathf.Clamp(3.2f + words * 0.32f, 4.2f, 12.0f);
            }

            float elapsed = 0f;
            while (elapsed < waitSeconds)
            {
                if (!isPaused)
                    elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            IsDialogueSpeaking = false;
            UpdateDuckState();
            activeDialogueRoutine = null;
            onLineCompleted?.Invoke();
        }

        private void UpdateDuckState()
        {
            ElJemAudioManager.Instance?.SetVoiceDucked(IsSpeaking || IsDialogueSpeaking);
        }

        private static AudioClip LoadVoiceClip(string key, bool isNarrator)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            if (isNarrator)
            {
                AudioClip c = Resources.Load<AudioClip>("ElJemAudio/Voices/Narrator/" + key);
                if (c != null) return c;
            }
            return Resources.Load<AudioClip>("ElJemAudio/Voices/" + key);
        }

        private static AudioClip LoadDialogueClip(string key, DialogueSpeakerType speakerType)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            string subFolder = speakerType == DialogueSpeakerType.MainPlayer ? "MP/" : "NPC/";
            AudioClip c = Resources.Load<AudioClip>("ElJemAudio/Voices/" + subFolder + key);
            if (c != null)
                return c;

            return Resources.Load<AudioClip>("ElJemAudio/Voices/" + key);
        }

        private void BuildSubtitleUI()
        {
            if (subtitleCanvas != null)
                return;

            var go = new GameObject("NarratorSubtitleCanvas");
            go.transform.SetParent(transform, false);
            subtitleCanvas = go.AddComponent<Canvas>();
            subtitleCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            subtitleCanvas.sortingOrder = 45;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Sprite white = ElJemEnemyHealthBar.GetWhiteSprite();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            subtitlePanel = new GameObject("NarratorSubtitleBar");
            subtitlePanel.transform.SetParent(go.transform, false);
            var rt = subtitlePanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 92f);
            rt.sizeDelta = new Vector2(1020f, 92f);

            var bg = subtitlePanel.AddComponent<Image>();
            bg.sprite = white;
            bg.color = new Color(0.06f, 0.05f, 0.04f, 0.84f);
            bg.raycastTarget = false;

            speakerLabelText = CreateText(subtitlePanel.transform, "Speaker", font, 14, FontStyle.Bold, new Color(0.95f, 0.78f, 0.40f),
                new Vector2(22f, -32f), new Vector2(-22f, -8f), new Vector2(0f, 1f), new Vector2(1f, 1f));
            subtitleBodyText = CreateText(subtitlePanel.transform, "Body", font, 19, FontStyle.Normal, new Color(0.97f, 0.94f, 0.88f),
                new Vector2(22f, 10f), new Vector2(-22f, -34f), Vector2.zero, Vector2.one);
            subtitleBodyText.alignment = TextAnchor.MiddleCenter;

            subtitlePanel.SetActive(false);
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, FontStyle style, Color color,
            Vector2 offsetMin, Vector2 offsetMax, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.raycastTarget = false;
            return txt;
        }
    }
}
