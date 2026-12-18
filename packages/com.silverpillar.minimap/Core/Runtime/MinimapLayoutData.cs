using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Minimap
{
    public enum MinimapRoomVisibility
    {
        Hidden,
        Discovered,
        Explored
    }
    public enum MinimapRoomType
    {
        Normal,
        Corridor,
        Entrance,
        Exit,
        Combat,
        Boss,
        Treasure,
        Secret,
        Stairs,
        Custom
    }
    public enum MinimapDoorState
    {
        Open,
        Closed,
        Locked,
        Hidden
    }
    [Serializable]
    public sealed class MinimapRoomData
    {
        public int RoomID;
        public int FloorID;
        public string Name;
        public MinimapRoomType RoomType;
        // Simple, ordered polygon in world XZ. No duplicated closing vertex required.
        public Vector2[] Footprint;
        public float Elevation;
        public float MinY;
        public float MaxY;
        public int[] ConnectedRoomIDs = Array.Empty<int>();
        public MinimapRoomVisibility InitialVisibility;
        public Transform Source;
    }
    [Serializable]
    public sealed class MinimapDoorData
    {
        public int DoorID;
        public int RoomA;
        public int RoomB;
        // Sides are separate: useful for stairs, portals and multi-floor doors.
        public Vector2 AStart, AEnd, BStart, BEnd;
        public MinimapDoorState InitialState = MinimapDoorState.Open;
    }
    [Serializable]
    public sealed class MinimapLayoutData
    {
        public string LayoutKey;
        public int Seed;
        public List<MinimapRoomData> Rooms = new List<MinimapRoomData>();
        public List<MinimapDoorData> Doors = new List<MinimapDoorData>();
    }
    public interface IMinimapLayoutProvider
    {
        MinimapLayoutData BuildLayout();
    }
    public static class MinimapCoordinates
    {
        public static Vector2 Project(Vector3 world) => new Vector2(world.x, world.z);
        public static Vector2 WorldToMap(Vector3 world, Vector2 origin) => Project(world) - origin;
        public static Vector2 Rotate(Vector2 p, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y);
        }
    }
}
