using System;
using UnityEngine;
using ElJem.Characters.Timeline;

namespace ElJem.Characters.Player
{
    /// <summary>
    /// Switches the Main Player's active historical appearance (Modern 2026 vs. Roman 238 AD)
    /// while preserving character identity, position, velocity, and shared Humanoid animation state.
    /// </summary>
    public class PlayerAppearanceController : MonoBehaviour
    {
        [Header("Timeline Visual Variants")]
        [SerializeField] private GameObject modernModelRoot;
        [SerializeField] private Animator modernAnimator;
        [SerializeField] private Avatar modernAvatar;

        [SerializeField] private GameObject romanModelRoot;
        [SerializeField] private Animator romanAnimator;
        [SerializeField] private Avatar romanAvatar;

        [SerializeField] private HistoricalPeriod activePeriod = HistoricalPeriod.Modern2026;

        public HistoricalPeriod ActivePeriod => activePeriod;
        public Animator ActiveAnimator => activePeriod == HistoricalPeriod.Modern2026 ? modernAnimator : romanAnimator;
        public CharacterIKController ActiveIKController => ActiveAnimator != null ? ActiveAnimator.GetComponent<CharacterIKController>() : null;

        public event Action<HistoricalPeriod, Animator> OnAppearanceChanged;

        private void Awake()
        {
            ApplyPeriodImmediate(activePeriod);
        }

        public void SetPeriod(HistoricalPeriod period)
        {
            if (activePeriod == period && ActiveAnimator != null && ActiveAnimator.gameObject.activeInHierarchy)
                return;

            ApplyPeriodImmediate(period);
        }

        public void ToggleAppearance()
        {
            HistoricalPeriod next = activePeriod == HistoricalPeriod.Modern2026
                ? HistoricalPeriod.Roman238AD
                : HistoricalPeriod.Modern2026;
            SetPeriod(next);
        }

        public void ApplyPeriodImmediate(HistoricalPeriod period)
        {
            // Snapshot locomotion parameters from currently active animator so transitions remain seamless.
            float speed = 0f;
            float turnAngle = 0f;
            bool isCrouching = false;
            bool isGrounded = true;

            Animator previous = ActiveAnimator;
            if (previous != null)
            {
                speed = SafeGetFloat(previous, "Speed");
                turnAngle = SafeGetFloat(previous, "TurnAngle");
                isCrouching = SafeGetBool(previous, "IsCrouching");
                isGrounded = SafeGetBool(previous, "IsGrounded", true);
            }

            activePeriod = period;
            bool showModern = period == HistoricalPeriod.Modern2026;

            if (modernModelRoot != null)
                modernModelRoot.SetActive(showModern);
            if (romanModelRoot != null)
                romanModelRoot.SetActive(!showModern);

            if (modernAnimator != null && modernAvatar != null)
                modernAnimator.avatar = modernAvatar;
            if (romanAnimator != null && romanAvatar != null)
                romanAnimator.avatar = romanAvatar;

            Animator next = ActiveAnimator;
            if (next != null)
            {
                next.Rebind();
                SafeSetFloat(next, "Speed", speed);
                SafeSetFloat(next, "TurnAngle", turnAngle);
                SafeSetBool(next, "IsCrouching", isCrouching);
                SafeSetBool(next, "IsGrounded", isGrounded);
                next.Update(0f);
            }

            OnAppearanceChanged?.Invoke(activePeriod, next);
        }

        private static float SafeGetFloat(Animator anim, string param)
        {
            foreach (var p in anim.parameters)
                if (p.name == param && p.type == AnimatorControllerParameterType.Float)
                    return anim.GetFloat(param);
            return 0f;
        }

        private static bool SafeGetBool(Animator anim, string param, bool fallback = false)
        {
            foreach (var p in anim.parameters)
                if (p.name == param && p.type == AnimatorControllerParameterType.Bool)
                    return anim.GetBool(param);
            return fallback;
        }

        private static void SafeSetFloat(Animator anim, string param, float val)
        {
            foreach (var p in anim.parameters)
                if (p.name == param && p.type == AnimatorControllerParameterType.Float)
                {
                    anim.SetFloat(param, val);
                    return;
                }
        }

        private static void SafeSetBool(Animator anim, string param, bool val)
        {
            foreach (var p in anim.parameters)
                if (p.name == param && p.type == AnimatorControllerParameterType.Bool)
                {
                    anim.SetBool(param, val);
                    return;
                }
        }
    }
}
