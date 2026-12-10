using UnityEngine;

namespace ElJem.Characters.Combat
{
    /// <summary>Small procedural motions keep the authored low-poly lion readable without a rig dependency.</summary>
    public sealed class LionProceduralAnimator : MonoBehaviour
    {
        private Transform head;
        private Transform tail;
        private Transform frontLeft;
        private Transform frontRight;
        private Quaternion headRest;
        private Quaternion tailRest;
        private Quaternion leftRest;
        private Quaternion rightRest;
        private float attackStarted = -100f;
        private float hitStarted = -100f;
        private bool defeated;

        private void Awake()
        {
            head = FindPart("Head");
            tail = FindPart("TailSegment_0");
            frontLeft = FindPart("FrontLeg_LUpper");
            frontRight = FindPart("FrontLeg_RUpper");
            if (head != null) headRest = head.localRotation;
            if (tail != null) tailRest = tail.localRotation;
            if (frontLeft != null) leftRest = frontLeft.localRotation;
            if (frontRight != null) rightRest = frontRight.localRotation;
        }

        public void PlayAttack()
        {
            attackStarted = Time.time;
        }

        public void PlayHit()
        {
            hitStarted = Time.time;
        }

        public void PlayDefeat()
        {
            defeated = true;
        }

        private void Update()
        {
            float breath = Mathf.Sin(Time.time * 2.1f) * 1.4f;
            float attack = Mathf.Clamp01(1f - (Time.time - attackStarted) / 0.82f);
            float hit = Mathf.Clamp01(1f - (Time.time - hitStarted) / 0.24f);

            if (head != null)
            {
                float pitch = defeated ? 42f : breath - attack * 24f + hit * 9f;
                head.localRotation = headRest * Quaternion.Euler(pitch, 0f, 0f);
            }

            if (tail != null)
            {
                float sweep = Mathf.Sin(Time.time * 3.1f) * 12f;
                tail.localRotation = tailRest * Quaternion.Euler(0f, 0f, sweep - attack * 18f);
            }

            if (frontLeft != null)
                frontLeft.localRotation = leftRest * Quaternion.Euler(attack * 24f, 0f, 0f);
            if (frontRight != null)
                frontRight.localRotation = rightRest * Quaternion.Euler(-attack * 18f, 0f, 0f);
        }

        private Transform FindPart(string token)
        {
            foreach (Transform candidate in GetComponentsInChildren<Transform>(true))
                if (candidate.name.Contains(token))
                    return candidate;
            return null;
        }
    }
}
