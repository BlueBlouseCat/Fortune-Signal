using Terrain.Encounter;
using UnityEngine;

namespace Terrain.Content
{
    [CreateAssetMenu(menuName = "Encounters/Monster")]
    public class MonsterData : EncounterData
    {
        [SerializeField] private int m_health;
        public int health => m_health;

        [SerializeField] private int m_attack;
        public int attack => m_attack;

        [SerializeField] private Sprite m_sprite;
        public Sprite sprite => m_sprite;
    }
}