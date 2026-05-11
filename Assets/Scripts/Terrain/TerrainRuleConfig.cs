using System;
using System.Collections.Generic;
using System.Linq;
using FieldEvent;
using Terrain.Content;
using Terrain.Encounter;
using UnityEngine;

namespace Terrain
{
    public struct TerrainTriggerResult
    {
        public TerrainEventType eventType;
        public EncounterData encounterData;
        public int staminaCost;
    }

    [Serializable]
    public struct TerrainRuleEntry
    {
        public TerrainType terrainType;
        [Range(0, 100)] public int itemSpawnChance;
        [Range(0, 100)] public int monsterEncounterChance;
        [Range(0, 100)] public int emptyChance;
        [Min(0)] public int staminaCostPerStep;
    }

    [CreateAssetMenu(menuName = "Config/TerrainRuleConfig")]
    public class TerrainRuleConfig : ScriptableObject
    {
        [SerializeField] private List<TerrainRuleEntry> m_entries = new();
        [SerializeField] private List<ItemData> m_itemPool = new();
        [SerializeField] private List<MonsterData> m_monsterPool = new();

        public int GetStaminaCost(TerrainType terrainType)
        {
            var entry = m_entries.Find(e => e.terrainType == terrainType);
            return entry.staminaCostPerStep;
        }

        public TerrainTriggerResult DoRandom(TerrainType terrainType)
        {
            var result = new TerrainTriggerResult { eventType = TerrainEventType.None };

            // 直接在列表中查找对应地形的规则
            var entry = m_entries.Find(e => e.terrainType == terrainType);

            result.staminaCost = entry.staminaCostPerStep;
            
            // 1. 按照配置的权重随机一种类型
            int totalChance = entry.itemSpawnChance + entry.monsterEncounterChance + entry.emptyChance;
            if (totalChance <= 0) return result;

            int roll = UnityEngine.Random.Range(0, totalChance);

            if (roll < entry.itemSpawnChance)
            {
                result.eventType = TerrainEventType.Item;
                result.encounterData = GetRandomFromPool(m_itemPool, terrainType);
            }
            else if (roll < entry.itemSpawnChance + entry.monsterEncounterChance)
            {
                result.eventType = TerrainEventType.Monster;
                result.encounterData = GetRandomFromPool(m_monsterPool, terrainType);
            }

            // 2. 如果随机到了类型但没找到合法的遭遇内容，则降级为 None
            if (result.eventType != TerrainEventType.None && result.encounterData == null)
            {
                result.eventType = TerrainEventType.None;
            }

            return result;
        }

        private T GetRandomFromPool<T>(List<T> pool, TerrainType currentTerrain) where T : EncounterData
        {
            if (pool == null || pool.Count == 0) return null;

            // 3. 筛选出符合地形条件的遭遇
            var validEncounters = pool.Where(data => 
            {
                if (data == null) return false;

                // 阻止地形 (黑名单) 优先级最高
                if (data.blockTerrains != null && data.blockTerrains.Contains(currentTerrain))
                {
                    return false;
                }

                // 触发地形 (白名单): 如果配置了，则必须包含当前地形
                if (data.triggerTerrains != null && data.triggerTerrains.Length > 0)
                {
                    return data.triggerTerrains.Contains(currentTerrain);
                }

                return true;
            }).ToList();

            if (validEncounters.Count == 0) return null;

            return validEncounters[UnityEngine.Random.Range(0, validEncounters.Count)];
        }
    }
}