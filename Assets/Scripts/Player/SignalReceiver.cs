using System;
using Controller;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Player
{
    [RequireComponent(typeof(PlayerMovement))]
    public class SignalReceiver : MonoBehaviour
    {
        private PlayerMovement m_playerMovement;
        private Tilemap m_tilemap;
        private TilemapTraversalSignalTracker m_tilemapDataManager;

        private int m_signalStrength;
        [SerializeField] private int m_maxSignalStrength;
        public event Action<int> OnSignalStrengthChanged;

        private Vector3 m_targetPosition; // 真正的目标点位置

        [Header("Signal Area Settings")] [SerializeField]
        private float m_radiusFactor = 0.5f; // 距离影响半径的系数

        [SerializeField] private float m_minRadius = 1.0f; // 最小半径
        [SerializeField] private float m_noiseScale = 0.1f; // 噪声缩放 (越小相邻格子间偏移越圆滑)

        private Vector3 m_currentSignalCenter;
        private float m_currentSignalRadius;

        // 事件：中心点, 半径, 是否激活（信号满格时为 true）
        public event Action<Vector3, float> OnSignalAreaUpdated;

        private void Awake()
        {
            m_playerMovement = GetComponent<PlayerMovement>();
            m_playerMovement.OnPlayerMove += HandlePlayerMove;
        }

        private void Start()
        {
            m_tilemap = GameManager.instance.tilemap;
            m_tilemapDataManager = GameManager.instance.tilemapDataManager;

            m_targetPosition = m_tilemap.GetCellCenterWorld(m_tilemapDataManager.SignalStationCell);
            CheckAndUpdateSignal(m_playerMovement.location);
        }

        private void OnDestroy()
        {
            m_playerMovement.OnPlayerMove -= HandlePlayerMove;
        }

        private void HandlePlayerMove(Vector3Int pos)
        {
            TerrainTile tile = m_tilemap.GetTile<TerrainTile>(pos);
            if (tile == null) return;

            // 更新信号强度
            SetSignalStrength(tile.terrainType == TerrainType.Mountain
                ? Math.Clamp(m_signalStrength + 1, 0, m_maxSignalStrength)
                : Math.Clamp(m_signalStrength - 1, 0, m_maxSignalStrength));

            // 移动后根据信号强度决定是否更新圆圈
            CheckAndUpdateSignal(pos);
        }

        private void CheckAndUpdateSignal(Vector3Int pos)
        {
            if (m_signalStrength >= m_maxSignalStrength)
            {
                UpdateSignalArea(pos);
            }
            else
            {
                // 信号不满，圆圈消失
                OnSignalAreaUpdated?.Invoke(Vector3.zero, 0);
            }
        }

        private void UpdateSignalArea(Vector3Int playerPosInt)
        {
            Vector3 playerWorldPos = m_tilemap.GetCellCenterWorld(playerPosInt);
            float distance = Vector3.Distance(playerWorldPos, m_targetPosition);

            // 1. 半径计算
            m_currentSignalRadius = Mathf.Max(m_minRadius, distance * m_radiusFactor);

            // 2. 利用 Perlin 噪声的连贯确定性偏移
            float noiseX = Mathf.PerlinNoise(playerWorldPos.x * m_noiseScale, playerWorldPos.y * m_noiseScale);
            float noiseY = Mathf.PerlinNoise(playerWorldPos.y * m_noiseScale + 100f,
                playerWorldPos.x * m_noiseScale + 100f);

            Vector3 offsetDirection = new Vector3(noiseX * 2 - 1, noiseY * 2 - 1, 0);
            Vector3 finalOffset = offsetDirection.normalized * (noiseX * m_currentSignalRadius);

            // 3. 计算最终圆心
            m_currentSignalCenter = m_targetPosition + finalOffset;

            // 激活状态下发送更新
            OnSignalAreaUpdated?.Invoke(m_currentSignalCenter, m_currentSignalRadius);
        }

        private void SetSignalStrength(int signalStrength)
        {
            if (signalStrength == m_signalStrength) return;
            m_signalStrength = signalStrength;
            OnSignalStrengthChanged?.Invoke(m_signalStrength);
        }

        private void OnDrawGizmos()
        {
            // 1. 绘制真实目标 (红点)
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(m_targetPosition, 0.3f);

            // 2. 绘制当前的信号区域 (蓝圈和中心点)
            if (m_currentSignalRadius > 0)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawSphere(m_currentSignalCenter, 0.2f);

#if UNITY_EDITOR
                UnityEditor.Handles.color = Color.cyan;
                UnityEditor.Handles.DrawWireDisc(m_currentSignalCenter, Vector3.forward, m_currentSignalRadius);
                UnityEditor.Handles.Label(m_targetPosition + Vector3.up * 0.5f, "Real Signal Target");
                UnityEditor.Handles.Label(m_currentSignalCenter + Vector3.down * 0.5f, "Signal Area Center");
#endif
            }
        }
    }
}