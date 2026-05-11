using UnityEngine;
using System.Collections.Generic;

namespace Effect
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class Custom2DLine : MonoBehaviour
    {
        [SerializeField] private float m_width = 0.1f;
        [SerializeField] private float m_extension = 0.05f;
        [SerializeField] private float m_uvScale = 1.0f;
        [SerializeField] private string m_sortingLayerName = "Default";
        [SerializeField] private int m_sortingOrder = 0;
        
        private Mesh m_mesh;
        private MeshFilter m_meshFilter;
        private MeshRenderer m_meshRenderer;

        private List<Vector3> m_vertices = new List<Vector3>();
        private List<int> m_triangles = new List<int>();
        private List<Vector2> m_uvs = new List<Vector2>();

        private void Awake()
        {
            m_meshFilter = GetComponent<MeshFilter>();
            m_meshRenderer = GetComponent<MeshRenderer>();
            
            m_mesh = new Mesh();
            m_mesh.name = "DynamicLineMesh";
            m_mesh.MarkDynamic();
            m_meshFilter.mesh = m_mesh;

            ApplySortingSettings();
        }

        private void OnValidate()
        {
            if (m_meshRenderer == null) m_meshRenderer = GetComponent<MeshRenderer>();
            ApplySortingSettings();
        }

        private void ApplySortingSettings()
        {
            if (m_meshRenderer != null)
            {
                m_meshRenderer.sortingLayerName = m_sortingLayerName;
                m_meshRenderer.sortingOrder = m_sortingOrder;
            }
        }

        public void SetPositions(Vector3[] points)
        {
            if (points == null || points.Length < 2)
            {
                m_mesh.Clear();
                return;
            }

            GenerateMesh(points);
        }

        private void GenerateMesh(Vector3[] points)
        {
            m_vertices.Clear();
            m_triangles.Clear();
            m_uvs.Clear();

            float totalDist = 0;
            float radius = m_width * 0.5f;

            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 start = points[i];
                Vector3 end = points[i + 1];
                start.z = 0;
                end.z = 0;

                Vector3 dir = (end - start).normalized;
                if (dir == Vector3.zero) continue;

                float segmentLen = Vector3.Distance(start, end);
                Vector3 normal = new Vector3(-dir.y, dir.x, 0) * radius;

                // 稍微向两头延伸一点，确保转角衔接
                Vector3 extendedStart = start - dir * m_extension;
                Vector3 extendedEnd = end + dir * m_extension;

                int vIndex = m_vertices.Count;

                m_vertices.Add(extendedStart + normal);
                m_vertices.Add(extendedStart - normal);
                m_vertices.Add(extendedEnd + normal);
                m_vertices.Add(extendedEnd - normal);

                // 计算 UV：U 轴根据累计距离平铺，V 轴 0-1
                float uStart = (totalDist - m_extension) * m_uvScale;
                float uEnd = (totalDist + segmentLen + m_extension) * m_uvScale;

                m_uvs.Add(new Vector2(uStart, 1));
                m_uvs.Add(new Vector2(uStart, 0));
                m_uvs.Add(new Vector2(uEnd, 1));
                m_uvs.Add(new Vector2(uEnd, 0));

                m_triangles.Add(vIndex + 0);
                m_triangles.Add(vIndex + 2);
                m_triangles.Add(vIndex + 1);

                m_triangles.Add(vIndex + 1);
                m_triangles.Add(vIndex + 2);
                m_triangles.Add(vIndex + 3);

                totalDist += segmentLen;
            }

            m_mesh.Clear();
            m_mesh.SetVertices(m_vertices);
            m_mesh.SetTriangles(m_triangles, 0);
            m_mesh.SetUVs(0, m_uvs);
            m_mesh.RecalculateBounds();
        }

        public void Clear()
        {
            if (m_mesh != null) m_mesh.Clear();
        }
    }
}
