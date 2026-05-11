using System;
using System.Collections.Generic;
using FieldEvent;
using Terrain;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TerrainTraversalDataManager : MonoBehaviour
{
    [SerializeField] private Tilemap m_groundTilemap;
    [SerializeField] private TerrainRuleConfig m_terrainRuleConfig;
    // [SerializeField] private TerrainEncounterConfig m_terrainEncounterConfig;
    [SerializeField, Min(1)] private int m_recentPathCapacity = 32;
    [SerializeField] private bool m_ignoreConsecutiveSameCell = true;

    [SerializeField] private int m_totalSteps;
    [SerializeField] private int m_totalStaminaCost;

    private readonly Dictionary<TerrainType, int> m_terrainVisitCounts = new Dictionary<TerrainType, int>();
    private readonly Dictionary<TerrainEventType, int> m_eventCounts = new Dictionary<TerrainEventType, int>();
    private readonly Dictionary<string, int> m_spawnedContentCounts = new Dictionary<string, int>();
    private readonly HashSet<Vector3Int> m_uniqueVisitedCells = new HashSet<Vector3Int>();
    private readonly List<Vector3Int> m_recentPath = new List<Vector3Int>();

    public event Action<TerrainTriggerResult, Vector3Int> OnStepRecorded;

    public int TotalSteps => m_totalSteps;
    public int TotalStaminaCost => m_totalStaminaCost;
    public int UniqueVisitedCellCount => m_uniqueVisitedCells.Count;

    public IReadOnlyList<Vector3Int> RecentPath => m_recentPath;

    public bool TryRecordStepByWorldPosition(Vector3 worldPosition, out TerrainTriggerResult result)
    {
        if (!m_groundTilemap)
        {
            result = default;
            return false;
        }

        Vector3Int cellPosition = m_groundTilemap.WorldToCell(worldPosition);
        return TryRecordStepByCell(cellPosition, out result);
    }

    public bool TryRecordStepByCell(Vector3Int cellPosition, out TerrainTriggerResult result)
    {
        if (!m_groundTilemap)
        {
            result = default;
            return false;
        }

        TerrainTile terrainTile = m_groundTilemap.GetTile(cellPosition) as TerrainTile;
        if (!terrainTile)
        {
            result = default;
            return false;
        }

        return TryRecordStep(cellPosition, terrainTile, out result);
    }

    public bool TryRecordStep(Vector3Int cellPosition, TerrainTile terrainTile, out TerrainTriggerResult result)
    {
        if (m_ignoreConsecutiveSameCell && m_recentPath.Count > 0)
        {
            Vector3Int lastCell = m_recentPath[m_recentPath.Count - 1];
            if (lastCell == cellPosition)
            {
                result = default;
                return false;
            }
        }

        TerrainType terrainType = terrainTile ? terrainTile.terrainType : TerrainType.Grass;
        result = m_terrainRuleConfig ? m_terrainRuleConfig.DoRandom(terrainType) : default;

        RecordStepData(cellPosition, result);
        return true;
    }

    public void RecordExternalResult(Vector3Int cellPosition, TerrainTriggerResult result)
    {
        RecordStepData(cellPosition, result);
    }

    public int GetTerrainVisitCount(TerrainType terrainType)
    {
        if (m_terrainVisitCounts.TryGetValue(terrainType, out int count))
        {
            return count;
        }

        return 0;
    }

    public int GetEventCount(TerrainEventType eventType)
    {
        if (m_eventCounts.TryGetValue(eventType, out int count))
        {
            return count;
        }

        return 0;
    }

    public int GetSpawnedContentCount(string contentId)
    {
        if (string.IsNullOrWhiteSpace(contentId))
        {
            return 0;
        }

        if (m_spawnedContentCounts.TryGetValue(contentId, out int count))
        {
            return count;
        }

        return 0;
    }

    [ContextMenu("Clear Traversal Data")]
    public void ClearData()
    {
        m_totalSteps = 0;
        m_totalStaminaCost = 0;
        m_terrainVisitCounts.Clear();
        m_eventCounts.Clear();
        m_spawnedContentCounts.Clear();
        m_uniqueVisitedCells.Clear();
        m_recentPath.Clear();
    }

    private void RecordStepData(Vector3Int cellPosition, TerrainTriggerResult result)
    {
        TerrainType terrainType = TerrainType.Grass;
        int staminaCost = 0;
        if (m_groundTilemap)
        {
            TerrainTile terrainTile = m_groundTilemap.GetTile(cellPosition) as TerrainTile;
            // if (terrainTile)
            // {
            //     terrainType = terrainTile.terrainType;
            //     if (m_terrainRuleConfig)
            //     {
            //         TerrainRuleValues appliedRule = TerrainRuleResolver.Resolve(terrainTile, m_terrainRuleConfig);
            //         staminaCost = Mathf.Max(0, appliedRule.staminaCostPerStep);
            //     }
            //     else
            //     {
            //         staminaCost = Mathf.Max(0, terrainTile.defaultRuleValues.staminaCostPerStep);
            //     }
            // }
        }

        m_totalSteps += 1;
        m_totalStaminaCost += staminaCost;

        m_uniqueVisitedCells.Add(cellPosition);

        if (m_terrainVisitCounts.ContainsKey(terrainType))
        {
            m_terrainVisitCounts[terrainType] += 1;
        }
        else
        {
            m_terrainVisitCounts[terrainType] = 1;
        }

        if (m_eventCounts.ContainsKey(result.eventType))
        {
            m_eventCounts[result.eventType] += 1;
        }
        else
        {
            m_eventCounts[result.eventType] = 1;
        }

        string spawnedContentId = result.encounterData ? result.encounterData.name : string.Empty;
        if (!string.IsNullOrWhiteSpace(spawnedContentId))
        {
            if (m_spawnedContentCounts.ContainsKey(spawnedContentId))
            {
                m_spawnedContentCounts[spawnedContentId] += 1;
            }
            else
            {
                m_spawnedContentCounts[spawnedContentId] = 1;
            }
        }

        m_recentPath.Add(cellPosition);
        if (m_recentPath.Count > m_recentPathCapacity)
        {
            m_recentPath.RemoveAt(0);
        }

        OnStepRecorded?.Invoke(result, cellPosition);
    }
}
