using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Minimap
{
    internal sealed class MinimapRenderer : IDisposable
    {
        private sealed class Chunk
        {
            public readonly List<MinimapMeshGraphic> Graphics = new List<MinimapMeshGraphic>(4);
            public void Dirty()
            {
                foreach (var graphic in Graphics)
                {
                    graphic.SetVerticesDirty();
                }
            }
        }

        private readonly Dictionary<int, Chunk> m_ByRoom = new Dictionary<int, Chunk>();
        private readonly List<Chunk> m_Chunks = new List<Chunk>();
        private readonly Dictionary<int, RectTransform> m_FloorRoots = new Dictionary<int, RectTransform>();
        private RectTransform m_Root;
        private MinimapController m_Controller;
        public void Build(RectTransform parent, MinimapController controller, MinimapStyle style, int floor, int targetVertices)
        {
            m_Controller = controller;
            if (!controller.HasLayout || !controller.Runtime.Floors.TryGetValue(floor, out var rooms))
            {
                return;
            }
            foreach (var pair in m_FloorRoots)
            {
                pair.Value.gameObject.SetActive(pair.Key == floor);
            }
            if (m_FloorRoots.ContainsKey(floor))
            {
                return;
            }
            m_Root = m_Root != null ? m_Root : NewRect("Generated map geometry", parent);
            var floorRoot = NewRect("Floor " + floor, m_Root);
            m_FloorRoots.Add(floor, floorRoot);
            var layers = new RectTransform[4];
            for (int i = 0; i < 4; i++)
            {
                layers[i] = NewRect(((MinimapMeshLayer) i).ToString(), floorRoot);
            }
            var fog = controller.GetFog(floor);
            // Spatial ordering improves RectMask2D chunk culling. Separate layers ensure all doors
            // render above all walls even when adjacent rooms belong to different chunks.
            var sorted = new List<MinimapRuntimeLayout.Room>(rooms);
            sorted.Sort((a, b) =>
            {
                int x = a.Bounds.center.x.CompareTo(b.Bounds.center.x);
                return x != 0 ? x : a.Bounds.center.y.CompareTo(b.Bounds.center.y);
            });
            var current = new List<MinimapRuntimeLayout.Room>();
            int cost = 0;
            foreach (var room in sorted)
            {
                int next = 4 * (room.Points.Length + room.Doors.Count);
                if (current.Count > 0 && cost + next > targetVertices)
                {
                    AddChunk(current, layers, controller, style, fog);
                    current = new List<MinimapRuntimeLayout.Room>();
                    cost = 0;
                }
                current.Add(room);
                cost += next;
            }
            if (current.Count > 0)
            {
                AddChunk(current, layers, controller, style, fog);
            }
        }

        private void AddChunk(List<MinimapRuntimeLayout.Room> rooms, RectTransform[] layers, MinimapController controller, MinimapStyle style,
            MinimapFogFloor fog)
        {
            var chunk = new Chunk();
            m_Chunks.Add(chunk);
            Rect r = rooms[0].Bounds;
            Vector2 min = r.min, max = r.max;
            foreach (var room in rooms)
            {
                min = Vector2.Min(min, room.Bounds.min);
                max = Vector2.Max(max, room.Bounds.max);
                foreach (var d in room.Doors)
                {
                    bool a = d.RoomA == room.Data.RoomID;
                    var p = a ? d.AStart : d.BStart;
                    var q = a ? d.AEnd : d.BEnd;
                    min = Vector2.Min(min, Vector2.Min(p, q));
                    max = Vector2.Max(max, Vector2.Max(p, q));
                }
                m_ByRoom.Add(room.Data.RoomID, chunk);
            }
            Vector2 center = (min + max) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                if (i == 1 && fog == null)
                {
                    continue;
                }
                var rect = NewRect("Chunk " + m_Chunks.Count, layers[i]);
                rect.anchoredPosition = center - controller.MapOrigin;
                rect.sizeDelta = max - min + Vector2.one * Mathf.Max(style.WallWidth, style.DoorWidth) * 2;
                var graphic = rect.gameObject.AddComponent<MinimapMeshGraphic>();
                graphic.Initialize(controller, style, rooms, (MinimapMeshLayer) i, i == 1 ? fog : null, center);
                chunk.Graphics.Add(graphic);
            }
        }

        public void DirtyRoom(int id)
        {
            if (m_ByRoom.TryGetValue(id, out var c))
            {
                c.Dirty();
            }
        }

        public void DirtyDoor(int id)
        {
            if (m_Controller == null || !m_Controller.HasLayout || !m_Controller.Runtime.Doors.TryGetValue(id, out var d))
            {
                return;
            }
            DirtyRoom(d.RoomA);
            if (!m_ByRoom.TryGetValue(d.RoomA, out var a) || !m_ByRoom.TryGetValue(d.RoomB, out var b) || a != b)
            {
                DirtyRoom(d.RoomB);
            }
        }

        public void DirtyAll()
        {
            foreach (var c in m_Chunks)
            {
                c.Dirty();
            }
        }

        public void Dispose()
        {
            if (m_Root != null)
            {
                m_Root.gameObject.SetActive(false);
                DestroyObject(m_Root.gameObject);
            }
            m_Root = null;
            m_ByRoom.Clear();
            m_Chunks.Clear();
            m_FloorRoots.Clear();
            m_Controller = null;
        }

        internal static RectTransform NewRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        internal static void DestroyObject(UnityEngine.Object obj)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }
    }
}
