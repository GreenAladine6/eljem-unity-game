using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ElJem.Characters.Combat
{
    /// <summary>Overlays the reused humanoid combat clips on the player's existing locomotion controller.</summary>
    public sealed class CombatAnimationPlayer : MonoBehaviour
    {
        private Animator animator;
        private CombatAnimationSet clips;
        private PlayableGraph graph;
        private AnimatorControllerPlayable locomotion;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable action;
        private Coroutine actionRoutine;
        private bool actionConnected;
        private bool holdingBlock;

        public void Bind(Animator targetAnimator, CombatAnimationSet animationSet)
        {
            StopGraph();
            animator = targetAnimator;
            clips = animationSet;
            if (animator == null || animator.runtimeAnimatorController == null || clips == null)
                return;

            graph = PlayableGraph.Create("El Jem Combat Animations");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            locomotion = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
            mixer = AnimationMixerPlayable.Create(graph, 2, true);
            graph.Connect(locomotion, 0, mixer, 0);
            mixer.SetInputWeight(0, 1f);

            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Combat", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        public void PlayAttack() => PlayOneShot(clips != null ? clips.attack : null);
        public void PlayDodge() => PlayOneShot(clips != null ? clips.dodge : null);
        public void PlayHit() => PlayOneShot(clips != null ? clips.hit : null);
        public void PlayVictory() => PlayOneShot(clips != null ? clips.victory : null);

        public void SetBlocking(bool blocking)
        {
            if (blocking == holdingBlock)
                return;
            holdingBlock = blocking;
            if (blocking)
                BeginAction(clips != null ? clips.block : null, true);
            else
                ReturnToLocomotion();
        }

        private void PlayOneShot(AnimationClip clip)
        {
            if (clip != null)
                BeginAction(clip, false);
        }

        private void BeginAction(AnimationClip clip, bool holdAtGuard)
        {
            if (!graph.IsValid() || clip == null)
                return;

            if (actionRoutine != null)
                StopCoroutine(actionRoutine);
            DisconnectAction();

            action = AnimationClipPlayable.Create(graph, clip);
            action.SetTime(0d);
            action.SetSpeed(1d);
            graph.Connect(action, 0, mixer, 1);
            actionConnected = true;
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 0f);
            actionRoutine = StartCoroutine(PlayRoutine(clip, holdAtGuard));
        }

        private IEnumerator PlayRoutine(AnimationClip clip, bool holdAtGuard)
        {
            yield return FadeToAction(1f, 0.10f);

            if (holdAtGuard)
            {
                yield return new WaitForSeconds(Mathf.Min(0.35f, Mathf.Max(0.12f, clip.length * 0.35f)));
                if (action.IsValid())
                    action.SetSpeed(0d);
                actionRoutine = null;
                yield break;
            }

            float remaining = Mathf.Max(0f, clip.length - 0.16f);
            if (remaining > 0f)
                yield return new WaitForSeconds(remaining);
            yield return FadeToAction(0f, 0.14f);
            DisconnectAction();
            actionRoutine = null;
        }

        private void ReturnToLocomotion()
        {
            if (actionRoutine != null)
                StopCoroutine(actionRoutine);
            actionRoutine = StartCoroutine(ReleaseRoutine());
        }

        private IEnumerator ReleaseRoutine()
        {
            yield return FadeToAction(0f, 0.12f);
            DisconnectAction();
            actionRoutine = null;
        }

        private IEnumerator FadeToAction(float target, float duration)
        {
            if (!mixer.IsValid())
                yield break;
            float start = mixer.GetInputWeight(1);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float weight = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                mixer.SetInputWeight(1, weight);
                mixer.SetInputWeight(0, 1f - weight);
                yield return null;
            }
            mixer.SetInputWeight(1, target);
            mixer.SetInputWeight(0, 1f - target);
        }

        private void DisconnectAction()
        {
            if (mixer.IsValid())
            {
                mixer.SetInputWeight(1, 0f);
                mixer.DisconnectInput(1);
                mixer.SetInputWeight(0, 1f);
            }
            actionConnected = false;
            action = default;
        }

        private void StopGraph()
        {
            if (actionRoutine != null)
                StopCoroutine(actionRoutine);
            actionRoutine = null;
            if (graph.IsValid())
                graph.Destroy();
            actionConnected = false;
            holdingBlock = false;
        }

        private void OnDestroy()
        {
            StopGraph();
        }
    }
}
