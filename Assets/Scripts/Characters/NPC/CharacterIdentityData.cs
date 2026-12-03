using UnityEngine;
using ElJem.Characters.Timeline;

namespace ElJem.Characters.Data
{
    public enum NPCIdleBehavior
    {
        StandingIdle = 0,
        PatrolWaypoints = 1,
        Seated = 2,
        InspectingOrWorking = 3,
        Observing = 4
    }

    public enum ChapterAssociation
    {
        MainCharacter = 0,
        Chapter01_TheForgottenCoin = 1,
        Chapter02_DayOfTheSpectacle = 2,
        Chapter03_BeneathTheArena = 3,
        Chapter04_PeopleOfThysdrus = 4,
        Chapter05_TheYear238 = 5,
        Chapter06_TheLastMemory = 6,
        Background = 7
    }

    /// <summary>
    /// Reusable identity profile for any NPC or character in Modern (2026) or Roman (238 AD) El Jem.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCharacterIdentity", menuName = "El Jem/Characters/Character Identity")]
    public class CharacterIdentityData : ScriptableObject
    {
        [Header("Identity")]
        public string characterId;
        public string displayName;
        public string roleTitle;
        public ChapterAssociation chapter = ChapterAssociation.Background;
        public HistoricalPeriod historicalPeriod = HistoricalPeriod.Modern2026;
        [TextArea(2, 4)] public string historicalContextBio;

        [Header("Assets & Skin Configuration")]
        public GameObject characterPrefab;
        public Material romanSkinMaterial;
        public Material modernSkinMaterial;
        public RuntimeAnimatorController animatorController;

        [Header("Animation Clips")]
        public AnimationClip idleAnimation;
        public AnimationClip walkAnimation;
        public AnimationClip talkAnimation;
        public AnimationClip workAnimation;

        [Header("Behavior & Animation")]
        public NPCIdleBehavior idleBehavior = NPCIdleBehavior.StandingIdle;
        public string greetingTrigger = "Wave";
        public string talkingTrigger = "Talk";
        public string ambientActionTrigger = "LookAround";
        [Range(0.8f, 2.2f)] public float walkSpeed = 1.45f;
    }
}
