using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SilverPillar.Minimap
{
    internal enum MinimapMeshLayer
    {
        Fill,
        Fog,
        Wall,
        Door
    }

    // One static uGUI mesh for a spatial chunk/layer. Rebuilt only on a relevant state change.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MinimapMeshGraphic : MaskableGraphic
    {
        private MinimapController m_Controller;
        private MinimapStyle m_Style;
        private List<MinimapRuntimeLayout.Room> m_Rooms;
        private MinimapMeshLayer m_Layer;
        private MinimapFogFloor m_Fog;
        private Vector2 m_WorldCenter;
        public override Texture mainTexture => m_Fog != null ? (Texture) m_Fog.Texture : base.mainTexture;
        internal void Initialize(MinimapController controller, MinimapStyle style, List<MinimapRuntimeLayout.Room> rooms, MinimapMeshLayer layer,
            MinimapFogFloor fog, Vector2 worldCenter)
        {
            m_Controller = controller;
            m_Style = style;
            m_Rooms = rooms;
            m_Layer = layer;
            m_Fog = fog;
            m_WorldCenter = worldCenter;
            raycastTarget = false;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (m_Rooms == null || m_Controller == null || !m_Controller.HasLayout || m_Style == null)
            {
                return;
            }
            foreach (var room in m_Rooms)
            {
                var visibility = m_Controller.GetRoomVisibility(room.Data.RoomID);
                if (visibility == MinimapRoomVisibility.Hidden && !m_Style.DrawHiddenRooms)
                {
                    continue;
                }
                switch (m_Layer)
                {
                    case MinimapMeshLayer.Fill:
                        AddPolygon(vh, room, visibility == MinimapRoomVisibility.Hidden ? m_Style.Hidden :
                            visibility == MinimapRoomVisibility.Discovered ? m_Style.Discovered : m_Style.RoomColor(room.Data.RoomType));
                        break;
                    case MinimapMeshLayer.Fog:
                        if (visibility == MinimapRoomVisibility.Explored && m_Fog != null)
                        {
                            AddPolygon(vh, room, m_Style.Fog);
                        }
                        break;
                    case MinimapMeshLayer.Wall:
                        if (!m_Style.DrawWalls)
                        {
                            break;
                        }
                        Color wall = visibility == MinimapRoomVisibility.Hidden ? m_Style.HiddenWall :
                            visibility == MinimapRoomVisibility.Discovered ? m_Style.DiscoveredWall : m_Style.Wall;
                        for (int i = 0; i < room.Points.Length; i++)
                        {
                            AddLine(vh, room.Points[i], room.Points[(i + 1) % room.Points.Length], m_Style.WallWidth, wall);
                        }
                        break;
                    case MinimapMeshLayer.Door:
                        if (visibility == MinimapRoomVisibility.Hidden ||
                            visibility == MinimapRoomVisibility.Discovered && !m_Style.DrawDoorsInDiscoveredRooms)
                        {
                            break;
                        }
                        foreach (var door in room.Doors)
                        {
                            var state = m_Controller.GetDoorState(door.DoorID);
                            if (state == MinimapDoorState.Hidden)
                            {
                                continue;
                            }
                            bool a = door.RoomA == room.Data.RoomID;
                            AddLine(vh, a ? door.AStart : door.BStart, a ? door.AEnd : door.BEnd, m_Style.DoorWidth, m_Style.DoorColor(state));
                        }
                        break;
                }
            }
        }

        private void AddPolygon(VertexHelper vh, MinimapRuntimeLayout.Room room, Color color)
        {
            int start = vh.currentVertCount;
            foreach (var p in room.Points)
            {
                AddVert(vh, p, color, m_Fog == null ? Vector2.zero : m_Fog.UV(p));
            }
            for (int i = 0; i < room.Triangles.Length; i += 3)
            {
                vh.AddTriangle(start + room.Triangles[i], start + room.Triangles[i + 1], start + room.Triangles[i + 2]);
            }
        }

        private void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            if (width <= 0)
            {
                return;
            }
            Vector2 dir = b - a;
            if (dir.sqrMagnitude < 0.0000001f)
            {
                dir = Vector2.right;
                a -= dir * width * 0.5f;
                b += dir * width * 0.5f;
            }
            dir.Normalize();
            Vector2 n = new Vector2(-dir.y, dir.x) * width * 0.5f;
            int start = vh.currentVertCount;
            AddVert(vh, a - n, color, Vector2.zero);
            AddVert(vh, b - n, color, Vector2.zero);
            AddVert(vh, b + n, color, Vector2.zero);
            AddVert(vh, a + n, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        private void AddVert(VertexHelper vh, Vector2 world, Color color, Vector2 uv)
        {
            var vertex = UIVertex.simpleVert;
            vertex.position = world - m_WorldCenter;
            vertex.color = color;
            vertex.uv0 = uv;
            vh.AddVert(vertex);
        }
    }
}
