using System;
using System.Collections;
using UnityEngine;

namespace ElJem
{
    public static class ElJemEase
    {
        public static float Linear(float t) => Mathf.Clamp01(t);

        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        public static IEnumerator Tween(
            float duration,
            Action<float> apply,
            Func<float, float> ease,
            bool unscaled = true)
        {
            if (duration <= 0.001f)
            {
                apply?.Invoke(1f);
                yield break;
            }

            for (float t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / duration)
            {
                apply?.Invoke(ease(t));
                yield return null;
            }

            apply?.Invoke(1f);
        }
    }
}
