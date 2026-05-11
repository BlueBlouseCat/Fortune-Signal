using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Controller
{
    public class PlayerMovement : MonoBehaviour
    {
        private Vector3Int m_location;
        public Vector3Int location => m_location;

        public event Action<Vector3Int> OnPlayerMove;

        private TilemapTraversalSignalTracker m_tilemapDataManager;
        private Tilemap m_tilemap;

        [SerializeField] private float m_moveTime = 0.5f;

        public Vector3 worldPosition => m_tilemap.GetCellCenterWorld(m_location);

        public IUniTaskAsyncEnumerable<Vector3Int> ApplyMovement(List<Vector3Int> input)
        {
            return UniTaskAsyncEnumerable.Create<Vector3Int>(async (writer, token) =>
            {
                if (input == null || input.Count < 2)
                    return;

                for (var i = 1; i < input.Count; i++)
                {
                    var pos = input[i];
                    await MoveTo(pos);
                    await writer.YieldAsync(pos);
                }
            });
        }


        private async UniTask MoveTo(Vector3Int pos)
        {
            await transform.DOMove(GameManager.instance.tilemap.GetCellCenterWorld(pos), m_moveTime)
                .SetEase(Ease.InOutSine)
                .ToUniTask();
            m_location = pos;
            OnPlayerMove?.Invoke(m_location);
        }

        private void Awake()
        {
            m_tilemapDataManager = GameManager.instance.tilemapDataManager;
            m_tilemap = GameManager.instance.tilemap;
        }

        private void Start()
        {
            m_location = m_tilemapDataManager.PlayerSpawnCell;
            transform.position = GameManager.instance.tilemap.GetCellCenterWorld(m_location);
        }
    }
}