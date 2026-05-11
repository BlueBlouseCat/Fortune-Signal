using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using Effect;

namespace Controller
{
    public class TilemapInteract : MonoBehaviour, IPointerDownHandler, IPointerMoveHandler, IPointerUpHandler
    {
        [SerializeField] private Tilemap m_tilemap;
        [SerializeField] private Custom2DLine m_routeMark;
        [SerializeField] private GameObject m_horizontalFootprintPrefab;
        [SerializeField] private Transform m_footprintContainer;

        [SerializeField] private int m_maxConnection = 5;
        [SerializeField] private float m_cellSelectRadius = 0.4f;

        private Camera m_camera;
        private List<Vector3Int> m_path;
        private List<GameObject> m_footprintPool = new List<GameObject>();
        private Vector3 m_mousePos;

        private UniTaskCompletionSource<List<Vector3Int>> m_inputTcs;
        private bool m_isWaitingForInput;
        private PlayerMovement m_playerMovement;

        public void SetMaxConnection(int maxConnection)
        {
            m_maxConnection = Mathf.Max(1, maxConnection);
        }

        private void Awake()
        {
            m_camera = Camera.main;
            m_path = new List<Vector3Int>();
            m_playerMovement = GameManager.instance.playerMovement;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!m_isWaitingForInput || eventData.button != PointerEventData.InputButton.Left) return;

            m_mousePos = GetMouseWorldPos(eventData.position);
            var cellPos = m_tilemap.WorldToCell(m_mousePos);

            if (cellPos == m_playerMovement.location)
            {
                m_path.Clear();
                m_path.Add(cellPos);
                UpdateRouteMark();
            }
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (!m_isWaitingForInput || eventData.button != PointerEventData.InputButton.Left) return;
            if (m_path.Count <= 0) return;

            m_mousePos = GetMouseWorldPos(eventData.position);
            var cellPos = m_tilemap.WorldToCell(m_mousePos);

            var distance = (m_tilemap.GetCellCenterWorld(cellPos) - m_mousePos).magnitude;
            if (distance > m_cellSelectRadius)
            {
                UpdateRouteMark();
                return;
            }

            if (!m_path.Contains(cellPos) && m_tilemap.HasTile(cellPos))
            {
                if (m_path.Count < m_maxConnection + 1)
                {
                    if (IsAdjacent(m_path[m_path.Count - 1], cellPos))
                    {
                        m_path.Add(cellPos);
                    }
                }
            }
            else if (m_path.Count >= 2 && cellPos == m_path[m_path.Count - 2])
            {
                m_path.RemoveAt(m_path.Count - 1);
            }

            UpdateRouteMark();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!m_isWaitingForInput || eventData.button != PointerEventData.InputButton.Left) return;
            if (m_path.Count <= 0) return;

            var result = new List<Vector3Int>(m_path);

            // 路径确定，清空列表但不销毁物体，使脚印留在场景中
            m_footprintPool.Clear();

            m_path.Clear();
            UpdateRouteMark();

            if (result.Count > 1)
            {
                m_isWaitingForInput = false;
                m_inputTcs?.TrySetResult(result);
            }
        }

        private void UpdateRouteMark()
        {
            ClearFootprints();

            if (m_path.Count == 0)
            {
                m_routeMark.Clear();
                return;
            }

            // 更新 Custom2DLine
            var pathWorldPos = m_path.ConvertAll(p => m_tilemap.GetCellCenterWorld(p));
            m_routeMark.SetPositions(pathWorldPos.ToArray());

            if (m_path.Count < 2)
            {
                return;
            }

            // 实例化预览脚印
            for (int i = 0; i < m_path.Count - 1; i++)
            {
                Vector3Int next = m_path[i + 1];

                Vector3 startPos = m_tilemap.GetCellCenterWorld(next);

                // 直接实例化，不进行旋转
                GameObject footprint = Instantiate(m_horizontalFootprintPrefab, startPos, Quaternion.identity,
                    m_footprintContainer);
                m_footprintPool.Add(footprint);
            }
        }

        private void ClearFootprints()
        {
            foreach (var go in m_footprintPool)
            {
                if (go != null) Destroy(go);
            }

            m_footprintPool.Clear();
        }

        private Vector3 GetMouseWorldPos(Vector2 screenPos)
        {
            return m_camera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -m_camera.transform.position.z));
        }

        private bool IsAdjacent(Vector3Int a, Vector3Int b)
        {
            return Mathf.Abs(a.x - b.x) <= 1 && Mathf.Abs(a.y - b.y) <= 1;
        }

        public async UniTask<List<Vector3Int>> WaitForPlayerInput()
        {
            m_inputTcs = new UniTaskCompletionSource<List<Vector3Int>>();
            m_isWaitingForInput = true;
            return await m_inputTcs.Task;
        }
    }
}