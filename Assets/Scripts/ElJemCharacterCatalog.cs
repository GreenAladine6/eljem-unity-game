using UnityEngine;
using ElJem.Characters.Data;
using ElJem.Characters.Dialogue;

namespace ElJem
{
    [CreateAssetMenu(fileName = "ElJemCharacterCatalog", menuName = "El Jem/Character Catalog")]
    public sealed class ElJemCharacterCatalog : ScriptableObject
    {
        [Header("Main Player")]
        public GameObject playerPrefab;

        [Header("Gladiators (Chapter 02)")]
        public GameObject gladiatorThraexPrefab;
        public GameObject gladiatorRetiariusPrefab;
        public GameObject gladiatorMurmilloPrefab;

        [Header("Roman Arena Cast (Chapter 02)")]
        public GameObject[] romanArenaCastPrefabs;

        [Header("Roman Citizens & Merchants")]
        public GameObject[] romanCitizenPrefabs;

        [Header("Underground Workers (Chapter 03)")]
        public GameObject[] undergroundWorkerPrefabs;

        [Header("Modern Archaeological Cast")]
        public GameObject[] modernNpcPrefabs;

        [Header("Artifacts")]
        public HistoricalObjectData[] artifacts;

        [Header("Dialogues")]
        public DialogueData[] dialogues;
    }
}
