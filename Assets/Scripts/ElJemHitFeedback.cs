using System.Collections;
using UnityEngine;

namespace ElJem
{
    public sealed class ElJemHitFeedback : MonoBehaviour
    {
        [SerializeField] private Color hitColor = new Color(0.95f, 0.36f, 0.16f, 1f);
        [SerializeField] private Color blockColor = new Color(0.95f, 0.78f, 0.32f, 1f);
        [SerializeField] private float fxDuration = 0.22f;

        private ElJemCombatant combatant;
        private Vector3 baseScale;
        private bool hasBaseScale;
        private Coroutine popRoutine;

        private void Awake()
        {
            baseScale = transform.localScale;
            hasBaseScale = true;
            combatant = GetComponent<ElJemCombatant>();
            if (combatant != null)
            {
                combatant.OnDamaged += HandleDamaged;
                combatant.OnBlocked += HandleBlocked;
            }
        }

        private void HandleDamaged(ElJemCombatant _, float __)
        {
            TriggerPop(1.08f);
        }

        private void HandleBlocked(ElJemCombatant _, float __)
        {
            TriggerPop(1.05f);
        }

        private void TriggerPop(float peakScale)
        {
            if (!hasBaseScale)
                return;
            if (popRoutine != null)
                StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(PopRoutine(peakScale));
        }

        private IEnumerator PopRoutine(float peakScale)
        {
            yield return ElJemEase.Tween(0.08f, t =>
            {
                transform.localScale = Vector3.Lerp(baseScale, baseScale * peakScale, t);
            }, ElJemEase.OutCubic, unscaled: false);

            yield return ElJemEase.Tween(0.11f, t =>
            {
                transform.localScale = Vector3.Lerp(baseScale * peakScale, baseScale, t);
            }, ElJemEase.OutBack, unscaled: false);

            transform.localScale = baseScale;
            popRoutine = null;
        }

        private void OnDestroy()
        {
            if (hasBaseScale)
                transform.localScale = baseScale;

            if (combatant != null)
            {
                combatant.OnDamaged -= HandleDamaged;
                combatant.OnBlocked -= HandleBlocked;
            }
        }
    }
}
