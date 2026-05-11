using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Tilemap))]
public class TilemapTraversalSignalTracker : MonoBehaviour
{
    private Tilemap m_groundTilemap;

    [Header("Spawn & Signal")] [SerializeField, Min(1)]
    private int m_minSpawnDistance = 6;

    [SerializeField, Min(1)] private int m_maxRandomAttempts = 128;
    [SerializeField] private bool m_initializeOnAwake = true;
    [SerializeField] private bool m_clearVisitedOnInitialize = true;

    [SerializeField] private Vector3Int m_playerSpawnCell;
    [SerializeField] private Vector3Int m_signalStationCell;

    private readonly HashSet<Vector3Int> m_visitedCells = new HashSet<Vector3Int>();
    private bool m_signalReached;

    public event Action<Vector3Int> OnCellVisited;
    public event Action<Vector3Int, Vector3Int> OnSpawnAndSignalInitialized;
    public event Action<Vector3Int> OnSignalStationReached;

    public int VisitedCellCount => m_visitedCells.Count;
    public Vector3Int PlayerSpawnCell => m_playerSpawnCell;
    public Vector3Int SignalStationCell => m_signalStationCell;
    public bool IsSignalReached => m_signalReached;

    private void Awake()
    {
        m_groundTilemap = GetComponent<Tilemap>();
        if (m_initializeOnAwake)
        {
            InitializeSpawnAndSignal();
        }
    }

    public bool TryRecordVisitedByWorldPosition(Vector3 worldPosition)
    {
        if (!m_groundTilemap)
        {
            return false;
        }

        Vector3Int cell = m_groundTilemap.WorldToCell(worldPosition);
        return TryRecordVisitedCell(cell);
    }

    public bool TryRecordVisitedCell(Vector3Int cell)
    {
        if (!m_groundTilemap || !m_groundTilemap.HasTile(cell))
        {
            return false;
        }

        bool added = m_visitedCells.Add(cell);
        if (!added)
        {
            return false;
        }

        OnCellVisited?.Invoke(cell);

        if (!m_signalReached && cell == m_signalStationCell)
        {
            m_signalReached = true;
            OnSignalStationReached?.Invoke(cell);
        }

        return true;
    }

    public bool HasVisitedCell(Vector3Int cell)
    {
        return m_visitedCells.Contains(cell);
    }

    [ContextMenu("Initialize Spawn And Signal")]
    public bool InitializeSpawnAndSignal()
    {
        if (!m_groundTilemap)
        {
            return false;
        }

        List<Vector3Int> spawnCandidates = CollectValidCells(true);
        List<Vector3Int> signalCandidates = CollectValidCells(false);
        if (spawnCandidates.Count < 1 || signalCandidates.Count < 2)
        {
            return false;
        }

        int minDistance = Mathf.Max(1, m_minSpawnDistance);
        int attempts = Mathf.Max(1, m_maxRandomAttempts);

        for (int i = 0; i < attempts; i++)
        {
            Vector3Int spawn = spawnCandidates[UnityEngine.Random.Range(0, spawnCandidates.Count)];
            Vector3Int station = signalCandidates[UnityEngine.Random.Range(0, signalCandidates.Count)];
            if (spawn == station)
            {
                continue;
            }

            float distance = Vector3Int.Distance(spawn, station);
            if (distance < minDistance)
            {
                continue;
            }

            ApplySpawnAndSignal(spawn, station);
            return true;
        }

        return TryInitializeByFarthestPair(spawnCandidates, signalCandidates, minDistance);
    }

    [ContextMenu("Clear Visited Cells")]
    public void ClearVisitedCells()
    {
        m_visitedCells.Clear();
        m_signalReached = false;
    }

    private void ApplySpawnAndSignal(Vector3Int spawn, Vector3Int station)
    {
        m_playerSpawnCell = spawn;
        m_signalStationCell = station;

        if (m_clearVisitedOnInitialize)
        {
            m_visitedCells.Clear();
        }

        m_signalReached = false;
        OnSpawnAndSignalInitialized?.Invoke(m_playerSpawnCell, m_signalStationCell);
    }

    private bool TryInitializeByFarthestPair(List<Vector3Int> spawnCandidates, List<Vector3Int> signalCandidates, int minDistance)
    {
        float bestDistance = -1f;
        Vector3Int bestSpawn = default;
        Vector3Int bestStation = default;

        for (int i = 0; i < spawnCandidates.Count; i++)
        {
            for (int j = 0; j < signalCandidates.Count; j++)
            {
                if (spawnCandidates[i] == signalCandidates[j])
                {
                    continue;
                }

                float distance = Vector3Int.Distance(spawnCandidates[i], signalCandidates[j]);
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    bestSpawn = spawnCandidates[i];
                    bestStation = signalCandidates[j];
                }
            }
        }

        if (bestDistance < minDistance)
        {
            return false;
        }

        ApplySpawnAndSignal(bestSpawn, bestStation);
        return true;
    }

    private List<Vector3Int> CollectValidCells(bool grassOnly)
    {
        List<Vector3Int> cells = new List<Vector3Int>();
        BoundsInt bounds = m_groundTilemap.cellBounds;

        foreach (Vector3Int cell in bounds.allPositionsWithin)
        {
            if (!m_groundTilemap.HasTile(cell))
            {
                continue;
            }

            if (grassOnly)
            {
                TerrainTile terrainTile = m_groundTilemap.GetTile(cell) as TerrainTile;
                if (!terrainTile || terrainTile.terrainType != TerrainType.Grass)
                {
                    continue;
                }
            }

            if (m_groundTilemap.HasTile(cell))
            {
                cells.Add(cell);
            }
        }

        return cells;
    }
}