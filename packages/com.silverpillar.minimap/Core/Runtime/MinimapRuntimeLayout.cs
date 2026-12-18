using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SilverPillar.Minimap
{
    internal sealed class MinimapRuntimeLayout
    {
        internal sealed class Room
        {
            public MinimapRoomData Data;
            public Vector2[] Points;
            public int[] Triangles;
            public Rect Bounds;
            public readonly List<int> Neighbors = new List<int>();
            public readonly List<MinimapDoorData> Doors = new List<MinimapDoorData>();
        }

        public readonly Dictionary<int, Room> Rooms = new Dictionary<int, Room>();
        public readonly Dictionary<int, MinimapDoorData> Doors = new Dictionary<int, MinimapDoorData>();
        public readonly Dictionary<int, List<Room>> Floors = new Dictionary<int, List<Room>>();
        public readonly Dictionary<int, Rect> FloorBounds = new Dictionary<int, Rect>();
        public readonly List<int> FloorIDs = new List<int>();
        private readonly Dictionary<Vector2Int, List<Room>> m_Buckets = new Dictionary<Vector2Int, List<Room>>();
        private readonly List<Room> m_LargeRooms = new List<Room>();
        private readonly float m_CellSize;
        public Vector2 Origin { get; }
        public string Signature { get; }
        public int Seed { get; }

        public MinimapRuntimeLayout(MinimapLayoutData layout, float cellSize)
        {
            if (layout == null || layout.Rooms == null || layout.Rooms.Count == 0)
            {
                throw new ArgumentException("Minimap layout must contain rooms.");
            }
            m_CellSize = Mathf.Max(1f, cellSize);
            Seed = layout.Seed;
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = -min;
            foreach (var input in layout.Rooms)
            {
                if (input == null || input.RoomID < 0 || Rooms.ContainsKey(input.RoomID))
                {
                    throw new ArgumentException("Room IDs must be unique non-negative integers.");
                }
                if (float.IsNaN(input.Elevation) || float.IsInfinity(input.Elevation) ||
                    float.IsNaN(input.MinY) || float.IsInfinity(input.MinY) ||
                    float.IsNaN(input.MaxY) || float.IsInfinity(input.MaxY) || input.MaxY < input.MinY)
                {
                    throw new ArgumentException("Invalid room elevation bounds.");
                }
                var points = MinimapPolygon.Clean(input.Footprint);
                if (points.Length > 15000)
                {
                    throw new ArgumentException("Room has more than 15,000 footprint corners; split it into smaller regions.");
                }
                var data = new MinimapRoomData
                {
                    RoomID = input.RoomID,
                    FloorID = input.FloorID,
                    Name = input.Name,
                    RoomType = input.RoomType,
                    Footprint = points,
                    Elevation = input.Elevation,
                    MinY = input.MinY,
                    MaxY = input.MaxY,
                    ConnectedRoomIDs = input.ConnectedRoomIDs == null ? Array.Empty<int>() : (int[])input.ConnectedRoomIDs.Clone(),
                    InitialVisibility = input.InitialVisibility,
                    Source = input.Source
                };
                var room = new Room
                {
                    Data = data,
                    Points = points,
                    Triangles = MinimapPolygon.Triangulate(points),
                    Bounds = MinimapPolygon.Bounds(points)
                };
                Rooms.Add(data.RoomID, room);
                if (!Floors.TryGetValue(data.FloorID, out var floor))
                {
                    floor = new List<Room>();
                    Floors.Add(data.FloorID, floor);
                    FloorIDs.Add(data.FloorID);
                }
                floor.Add(room);
                min = Vector2.Min(min, room.Bounds.min);
                max = Vector2.Max(max, room.Bounds.max);
                if (FloorBounds.TryGetValue(data.FloorID, out var old))
                {
                    FloorBounds[data.FloorID] = Union(old, room.Bounds);
                }
                else
                {
                    FloorBounds.Add(data.FloorID, room.Bounds);
                }
                AddSpatial(room);
            }
            Origin = (min + max) * 0.5f;
            FloorIDs.Sort();
            foreach (var floor in Floors.Values)
            {
                floor.Sort((a, b) => a.Data.RoomID.CompareTo(b.Data.RoomID));
            }
            foreach (var room in Rooms.Values)
            {
                foreach (int id in room.Data.ConnectedRoomIDs)
                {
                    if (!Rooms.TryGetValue(id, out var other))
                    {
                        throw new ArgumentException("Unknown connected room: " + id);
                    }
                    Link(room, other);
                }
            }
            if (layout.Doors != null)
            {
                foreach (var input in layout.Doors)
                {
                    if (input == null || Doors.ContainsKey(input.DoorID) || input.RoomA == input.RoomB ||
                        !Rooms.TryGetValue(input.RoomA, out var a) || !Rooms.TryGetValue(input.RoomB, out var b))
                    {
                        throw new ArgumentException("Invalid door or duplicate DoorID.");
                    }
                    var door = new MinimapDoorData
                    {
                        DoorID = input.DoorID,
                        RoomA = input.RoomA,
                        RoomB = input.RoomB,
                        AStart = input.AStart,
                        AEnd = input.AEnd,
                        BStart = input.BStart,
                        BEnd = input.BEnd,
                        InitialState = input.InitialState
                    };
                    if (!Finite(door.AStart) || !Finite(door.AEnd) || !Finite(door.BStart) || !Finite(door.BEnd))
                    {
                        throw new ArgumentException("Non-finite door coordinate.");
                    }
                    Doors.Add(door.DoorID, door);
                    a.Doors.Add(door);
                    b.Doors.Add(door);
                    Link(a, b);
                    if (a.Doors.Count > 15000 || b.Doors.Count > 15000)
                    {
                        throw new ArgumentException("Too many doors in one room.");
                    }
                }
            }
            Signature = ComputeSignature(layout.LayoutKey);
        }

        private static bool Finite(Vector2 p) => !float.IsNaN(p.x) && !float.IsInfinity(p.x) && !float.IsNaN(p.y) && !float.IsInfinity(p.y);
        private static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax,
            b.xMax), Mathf.Max(a.yMax, b.yMax));
        private static void Link(Room a, Room b)
        {
            if (a == b)
            {
                return;
            }
            if (!a.Neighbors.Contains(b.Data.RoomID))
            {
                a.Neighbors.Add(b.Data.RoomID);
            }
            if (!b.Neighbors.Contains(a.Data.RoomID))
            {
                b.Neighbors.Add(a.Data.RoomID);
            }
        }

        private Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / m_CellSize), Mathf.FloorToInt(p.y / m_CellSize));
        private void AddSpatial(Room room)
        {
            var a = Cell(room.Bounds.min);
            var b = Cell(room.Bounds.max);
            if (((long)b.x - a.x + 1) * ((long)b.y - a.y + 1) > 4096)
            {
                m_LargeRooms.Add(room);
                return;
            }
            for (int x = a.x; x <= b.x; x++)
            {
                for (int y = a.y; y <= b.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!m_Buckets.TryGetValue(cell, out var list))
                    {
                        list = new List<Room>();
                        m_Buckets.Add(cell, list);
                    }
                    list.Add(room);
                }
            }
        }

        public bool TryFind(Vector3 world, int preferredRoom, out int id)
        {
            Vector2 p = MinimapCoordinates.Project(world);
            Room best = null;
            float bestDistance = float.PositiveInfinity;
            if (m_Buckets.TryGetValue(Cell(p), out var list))
            {
                Consider(list, p, world.y, preferredRoom, ref best, ref bestDistance);
            }
            Consider(m_LargeRooms, p, world.y, preferredRoom, ref best, ref bestDistance);
            id = best == null ? MinimapController.NoRoom : best.Data.RoomID;
            return best != null;
        }

        private static void Consider(List<Room> rooms, Vector2 p, float y, int preferred, ref Room best, ref float distance)
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                var d = r.Data;
                if (y < d.MinY || y > d.MaxY || p.x < r.Bounds.xMin || p.x > r.Bounds.xMax || p.y < r.Bounds.yMin || p.y > r.Bounds.yMax)
                {
                    continue;
                }
                float delta = Mathf.Abs(y - d.Elevation);
                if (delta > distance || !MinimapPolygon.Contains(r.Points, p))
                {
                    continue;
                }
                if (best == null || delta < distance || d.RoomID == preferred || (best.Data.RoomID != preferred && d.RoomID < best.Data.RoomID))
                {
                    best = r;
                    distance = delta;
                }
            }
        }

        // Stable across sessions for identical provider IDs and geometry.
        private string ComputeSignature(string key)
        {
            ulong hash = 14695981039346656037UL;
            void Add(string s)
            {
                unchecked
                {
                    foreach (char c in s)
                    {
                        hash ^= c;
                        hash *= 1099511628211UL;
                    }
                    hash ^= 255;
                    hash *= 1099511628211UL;
                }
            }
            void Number(int i) => Add(i.ToString(CultureInfo.InvariantCulture));
            void Float(float f) => Add(f.ToString("R", CultureInfo.InvariantCulture));
            Add(key ?? "");
            Number(Seed);
            var ids = new List<int>(Rooms.Keys);
            ids.Sort();
            foreach (int id in ids)
            {
                var r = Rooms[id];
                Number(id);
                Number(r.Data.FloorID);
                Float(r.Data.Elevation);
                Number(r.Points.Length);
                foreach (var p in r.Points)
                {
                    Float(p.x);
                    Float(p.y);
                }
                r.Neighbors.Sort();
                Number(r.Neighbors.Count);
                foreach (int neighbor in r.Neighbors)
                {
                    Number(neighbor);
                }
            }
            ids = new List<int>(Doors.Keys);
            ids.Sort();
            foreach (int id in ids)
            {
                var d = Doors[id];
                Number(id);
                Number(d.RoomA);
                Number(d.RoomB);
                Float(d.AStart.x);
                Float(d.AStart.y);
                Float(d.AEnd.x);
                Float(d.AEnd.y);
                Float(d.BStart.x);
                Float(d.BStart.y);
                Float(d.BEnd.x);
                Float(d.BEnd.y);
            }
            return hash.ToString("X16", CultureInfo.InvariantCulture);
        }
    }
}
