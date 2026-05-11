using Cysharp.Threading.Tasks;
using FieldEvent.Battle;
using Player;
using Terrain;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace FieldEvent
{
    public enum TerrainEventType
    {
        None,
        Item,
        Monster,
    }

    public class FieldEventManager : MonoBehaviour
    {
        [SerializeField] private TerrainRuleConfig m_terrainRuleConfig;
        [SerializeField] private TilemapTraversalSignalTracker m_tilemapDataManager;
        [SerializeField] private TerrainTraversalDataManager m_traversalDataManager;

        private Tilemap m_tilemap;
        private PlayerState m_playerState;

        private void Awake()
        {
            m_tilemap = GameManager.instance.tilemap;
            m_playerState = GameManager.instance.playerState;
            m_tilemapDataManager = GameManager.instance.tilemapDataManager;
            if (GameManager.instance != null && GameManager.instance.playerMovement != null)
            {
                m_traversalDataManager = GameManager.instance.playerMovement.GetComponent<TerrainTraversalDataManager>();
            }

            if (m_traversalDataManager == null)
            {
                m_traversalDataManager = FindObjectOfType<TerrainTraversalDataManager>();
            }
        }

        public async UniTask<GameState> TriggerEvent(Vector3Int pos)
        {
            TerrainTile terrainTile = m_tilemap.GetTile(pos) as TerrainTile;
            if (terrainTile == null) return GameState.Goon;

            if (pos == m_tilemapDataManager.SignalStationCell)
            {
                return GameState.GameClear;
            }
            
            TilemapTraversalSignalTracker traversalTracker = GameManager.instance ? GameManager.instance.tilemapDataManager : null;
            bool hasVisited = traversalTracker != null && traversalTracker.HasVisitedCell(pos);

            TerrainTriggerResult result;
            if (hasVisited)
            {
                result = new TerrainTriggerResult
                {
                    eventType = TerrainEventType.None,
                    staminaCost = m_terrainRuleConfig != null ? m_terrainRuleConfig.GetStaminaCost(terrainTile.terrainType) : 0
                };
            }
            else
            {
                result = m_terrainRuleConfig.DoRandom(terrainTile.terrainType);
            }

            m_playerState.ConsumeStamina(result.staminaCost);

            try
            {
                FieldEventBase fieldEvent = result.eventType switch
                {
                    TerrainEventType.Item => new FieldEventItem(result),
                    TerrainEventType.Monster => new FieldEventBattle(result),
                    _ => null
                };

                if (fieldEvent != null)
                    await fieldEvent.Execute();
            }
            finally
            {
                m_traversalDataManager?.RecordExternalResult(pos, result);
                traversalTracker?.TryRecordVisitedCell(pos);
            }

            if (m_playerState.CheckPlayerAlive())
            {
                return GameState.Goon;
            }
            else
            {
                return GameState.GameOver;
            }
        }
    }
}