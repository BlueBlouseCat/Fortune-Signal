using Terrain.Encounter;
using UnityEngine;

namespace Terrain.Content
{
    [CreateAssetMenu(menuName = "Encounters/Item")]
    public class ItemData : EncounterData
    {
        [SerializeField] private string m_displayName;
        public string displayName => m_displayName;

        [SerializeField] private Sprite m_sprite;
        public Sprite sprite => m_sprite;
    }
}