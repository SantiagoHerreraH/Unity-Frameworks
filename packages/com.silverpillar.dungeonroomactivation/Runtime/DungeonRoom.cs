using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.DungeonRooms
{
    /// <summary>
    /// A permanently active room root containing the local detection volume and graph links.
    /// Nothing is deactivated unless explicitly marked with DungeonRoomActivationGroup.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DungeonRoom : MonoBehaviour
    {
        [Header("Room")]
        [SerializeField]
        private bool m_IsCorridor;
        [SerializeField]
        private List<DungeonRoom> m_Neighbours = new List<DungeonRoom>();

        [Header("Detection")]
        [Tooltip("Keep the authored box instead of replacing it with the generator's polygon.")]
        [SerializeField]
        private bool m_OverrideGeneratedVolume;
        [SerializeField]
        private Vector3 m_LocalCenter = new Vector3(0, 1.5f, 0);
        [SerializeField]
        private Vector3 m_LocalSize = new Vector3(10, 4, 10);

        [Header("Debug")]
        [SerializeField]
        private bool m_DrawGizmos;

        private Vector2[] m_Polygon;
        private Rect m_PolygonBounds;
        private float m_MinY;
        private float m_MaxY;

        public bool IsCorridor => m_IsCorridor;
        public bool OverrideGeneratedVolume => m_OverrideGeneratedVolume;
        public IReadOnlyList<DungeonRoom> Neighbours => m_Neighbours;

        public void SetIsCorridor(bool isCorridor)
        {
            m_IsCorridor = isCorridor;
        }

        public void SetNeighbours(IEnumerable<DungeonRoom> neighbours)
        {
            // Copy before clearing so passing our own Neighbours is safe.
            var unique = new List<DungeonRoom>();
            if (neighbours != null)
            {
                foreach (DungeonRoom neighbour in neighbours)
                {
                    if (neighbour != null && neighbour != this && !unique.Contains(neighbour))
                    {
                        unique.Add(neighbour);
                    }
                }
            }

            m_Neighbours.Clear();
            m_Neighbours.AddRange(unique);
        }

        public void SetLocalBox(Vector3 center, Vector3 size)
        {
            m_LocalCenter = center;
            m_LocalSize = size;
            m_Polygon = null;
        }

        /// <summary>
        /// Ordered polygon in room-local XZ coordinates with vertical limits in local Y.
        /// Concave simple polygons are supported. The room's transform is applied at query time.
        /// </summary>
        public void SetLocalPolygon(Vector2[] vertices, float minY, float maxY)
        {
            if (vertices == null || vertices.Length < 3)
            {
                throw new ArgumentException("A room polygon requires at least three vertices.", nameof(vertices));
            }

            if (float.IsNaN(minY) || float.IsNaN(maxY) || float.IsInfinity(minY) ||
                float.IsInfinity(maxY) || minY > maxY)
            {
                throw new ArgumentException("Invalid room height interval.");
            }

            Vector2 min = vertices[0];
            Vector2 max = vertices[0];
            double area = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 p = vertices[i];
                Vector2 q = vertices[(i + 1) % vertices.Length];
                if (float.IsNaN(p.x) || float.IsNaN(p.y) ||
                    float.IsInfinity(p.x) || float.IsInfinity(p.y))
                {
                    throw new ArgumentException("Room polygon contains a non-finite vertex.", nameof(vertices));
                }

                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
                area += (double)p.x * q.y - (double)q.x * p.y;
            }

            if (Math.Abs(area) <= 1e-8)
            {
                throw new ArgumentException("Room polygon has no area.", nameof(vertices));
            }

            m_Polygon = (Vector2[])vertices.Clone();
            m_PolygonBounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            m_MinY = minY;
            m_MaxY = maxY;
        }

        public bool Contains(Vector3 worldPosition)
        {
            if (!gameObject.activeInHierarchy)
            {
                return false;
            }

            Vector3 local = transform.InverseTransformPoint(worldPosition);
            const float epsilon = 0.0001f;
            if (m_Polygon == null)
            {
                Vector3 half = GetHalfSize();
                Vector3 delta = local - m_LocalCenter;
                return Mathf.Abs(delta.x) <= half.x + epsilon &&
                       Mathf.Abs(delta.y) <= half.y + epsilon &&
                       Mathf.Abs(delta.z) <= half.z + epsilon;
            }

            if (local.y < m_MinY - epsilon || local.y > m_MaxY + epsilon ||
                local.x < m_PolygonBounds.xMin - epsilon || local.x > m_PolygonBounds.xMax + epsilon ||
                local.z < m_PolygonBounds.yMin - epsilon || local.z > m_PolygonBounds.yMax + epsilon)
            {
                return false;
            }

            // Even/odd polygon test, including the boundary. Skip division on horizontal edges.
            Vector2 point = new Vector2(local.x, local.z);
            bool inside = false;
            for (int i = 0, j = m_Polygon.Length - 1; i < m_Polygon.Length; j = i++)
            {
                Vector2 a = m_Polygon[j];
                Vector2 b = m_Polygon[i];
                Vector2 edge = b - a;
                float lengthSquared = edge.sqrMagnitude;
                float t = lengthSquared > 0
                    ? Mathf.Clamp01(Vector2.Dot(point - a, edge) / lengthSquared)
                    : 0;
                if ((point - (a + edge * t)).sqrMagnitude <= epsilon * epsilon)
                {
                    return true;
                }

                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private Vector3 GetHalfSize()
        {
            return new Vector3(Mathf.Abs(m_LocalSize.x), Mathf.Abs(m_LocalSize.y),
                Mathf.Abs(m_LocalSize.z)) * 0.5f;
        }

        private void OnDrawGizmos()
        {
            if (!m_DrawGizmos)
            {
                return;
            }

            Matrix4x4 oldMatrix = Gizmos.matrix;
            Color oldColor = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = m_IsCorridor ? Color.yellow : Color.cyan;

            if (m_Polygon == null)
            {
                Gizmos.DrawWireCube(m_LocalCenter, GetHalfSize() * 2);
            }
            else
            {
                for (int i = 0; i < m_Polygon.Length; i++)
                {
                    Vector2 a = m_Polygon[i];
                    Vector2 b = m_Polygon[(i + 1) % m_Polygon.Length];
                    Vector3 bottom = new Vector3(a.x, m_MinY, a.y);
                    Vector3 top = new Vector3(a.x, m_MaxY, a.y);
                    Gizmos.DrawLine(bottom, new Vector3(b.x, m_MinY, b.y));
                    Gizmos.DrawLine(top, new Vector3(b.x, m_MaxY, b.y));
                    Gizmos.DrawLine(bottom, top);
                }
            }

            Gizmos.matrix = oldMatrix;
            Gizmos.color = oldColor;
        }
    }
}
