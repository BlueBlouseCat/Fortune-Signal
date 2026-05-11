using Player;
using UnityEngine;

namespace Terrain.Encounter
{
    public abstract class EncounterData : ScriptableObject
    {
        [SerializeField] private TerrainType[] m_triggerTerrains;
        public TerrainType[] triggerTerrains => m_triggerTerrains;

        [SerializeField] private TerrainType[] m_blockTerrains;
        public TerrainType[] blockTerrains => m_blockTerrains;

        [SerializeField] private PlayerAttributeDelta[] m_encounterRewards;
        public PlayerAttributeDelta[] encounterRewards => m_encounterRewards;
    }
}