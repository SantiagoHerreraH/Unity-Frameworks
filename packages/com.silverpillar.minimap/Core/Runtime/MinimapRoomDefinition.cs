using System;
using UnityEngine;

namespace SilverPillar.Minimap
{
    // Attach to room prefab root. Edgar can use just metadata or an optional custom footprint.
    [DisallowMultipleComponent]
    public sealed class MinimapRoomDefinition : MonoBehaviour
    {
        public int RoomID;
        public int FloorID;
        public bool OverrideGeneratedFloor;
        public MinimapRoomType RoomType;
        public bool OverrideGeneratedRoomType;
        public MinimapRoomVisibility InitialVisibility;
        public bool OverrideGeneratedFootprint;
        public Vector2[] LocalFootprint =
        {
            new Vector2(-4, -4),
            new Vector2(4, -4),
            new Vector2(4, 4),
            new Vector2(-4, 4)
        };
        public float LocalElevation;
        public float LocalMinY = -0.5f;
        public float LocalMaxY = 3f;
        public bool OverrideGeneratedHeight;
        public MinimapRoomDefinition[] Connections = Array.Empty<MinimapRoomDefinition>();
        public Vector2[] GetWorldFootprint()
        {
            if (LocalFootprint == null)
            {
                return null;
            }
            var points = new Vector2[LocalFootprint.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = MinimapCoordinates.Project(transform.TransformPoint(new Vector3(LocalFootprint[i].x, LocalElevation,
                    LocalFootprint[i].y)));
            }
            return points;
        }

        public void GetWorldHeight(out float elevation, out float min, out float max)
        {
            elevation = transform.TransformPoint(new Vector3(0, LocalElevation, 0)).y;
            float a = transform.TransformPoint(new Vector3(0, LocalMinY, 0)).y;
            float b = transform.TransformPoint(new Vector3(0, LocalMaxY, 0)).y;
            min = Mathf.Min(a, b);
            max = Mathf.Max(a, b);
        }

        public MinimapRoomData BuildRoom()
        {
            GetWorldHeight(out float elevation, out float min, out float max);
            var ids = new System.Collections.Generic.List<int>();
            if (Connections != null)
            {
                foreach (var other in Connections)
                {
                    if (other != null && other != this)
                    {
                        ids.Add(other.RoomID);
                    }
                }
            }
            return new MinimapRoomData
            {
                RoomID = RoomID,
                FloorID = FloorID,
                Name = gameObject.name,
                RoomType = RoomType,
                InitialVisibility = InitialVisibility,
                Footprint = GetWorldFootprint(),
                Elevation = elevation,
                MinY = min,
                MaxY = max,
                ConnectedRoomIDs = ids.ToArray(),
                Source = transform
            };
        }

        private void OnDrawGizmosSelected()
        {
            if (LocalFootprint == null || LocalFootprint.Length < 2)
            {
                return;
            }
            Gizmos.color = new Color(0.2f, 0.8f, 1);
            var old = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            for (int i = 0; i < LocalFootprint.Length; i++)
            {
                var a = LocalFootprint[i];
                var b = LocalFootprint[(i + 1) % LocalFootprint.Length];
                Gizmos.DrawLine(new Vector3(a.x, LocalElevation, a.y), new Vector3(b.x, LocalElevation, b.y));
            }
            Gizmos.matrix = old;
        }
    }
}
