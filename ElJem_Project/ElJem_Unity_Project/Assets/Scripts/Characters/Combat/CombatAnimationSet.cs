using UnityEngine;

namespace ElJem.Characters.Combat
{
    [CreateAssetMenu(fileName = "ElJemCombatAnimations", menuName = "El Jem/Combat/Animation Set")]
    public sealed class CombatAnimationSet : ScriptableObject
    {
        public AnimationClip attack;
        public AnimationClip dodge;
        public AnimationClip block;
        public AnimationClip hit;
        public AnimationClip victory;
    }
}
