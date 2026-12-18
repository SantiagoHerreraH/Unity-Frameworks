using UnityEngine;

namespace SilverPillar.Minimap
{
    [CreateAssetMenu(menuName = "SilverPillar/Minimap/Style")]
    public sealed class MinimapStyle : ScriptableObject
    {
        public Color Normal = new Color(0.22f, 0.30f, 0.40f);
        public Color Corridor = new Color(0.22f, 0.30f, 0.40f);
        public Color Entrance = new Color(0.20f, 0.38f, 0.34f);
        public Color Exit = new Color(0.25f, 0.40f, 0.35f);
        public Color Combat = new Color(0.42f, 0.23f, 0.25f);
        public Color Boss = new Color(0.40f, 0.22f, 0.43f);
        public Color Treasure = new Color(0.44f, 0.36f, 0.20f);
        public Color Stairs = new Color(0.26f, 0.36f, 0.48f);
        public Color Discovered = new Color(0.13f, 0.17f, 0.23f);
        public Color Hidden = new Color(0.08f, 0.10f, 0.13f, 0.65f);
        public Color Wall = new Color(0.62f, 0.70f, 0.80f);
        public Color DiscoveredWall = new Color(0.31f, 0.37f, 0.45f);
        public Color HiddenWall = new Color(0.20f, 0.24f, 0.30f);
        public Color OpenDoor = new Color(0.77f, 0.66f, 0.42f);
        public Color ClosedDoor = new Color(0.80f, 0.45f, 0.24f);
        public Color LockedDoor = new Color(0.89f, 0.26f, 0.30f);
        public Color Fog = new Color(0.03f, 0.04f, 0.06f, 0.85f);
        [Min(0.01f)]
        public float WallWidth = 0.16f;
        [Min(0.01f)]
        public float DoorWidth = 0.24f;
        public bool DrawHiddenRooms;
        public bool DrawDoorsInDiscoveredRooms = true;
        public bool DrawWalls = true;
        public Color RoomColor(MinimapRoomType type)
        {
            switch (type)
            {
                case MinimapRoomType.Corridor:
                    return Corridor;
                case MinimapRoomType.Entrance:
                    return Entrance;
                case MinimapRoomType.Exit:
                    return Exit;
                case MinimapRoomType.Combat:
                    return Combat;
                case MinimapRoomType.Boss:
                    return Boss;
                case MinimapRoomType.Treasure:
                    return Treasure;
                case MinimapRoomType.Stairs:
                    return Stairs;
                default:
                    return Normal;
            }
        }

        public Color DoorColor(MinimapDoorState state)
            => state == MinimapDoorState.Locked ? LockedDoor : state == MinimapDoorState.Closed ? ClosedDoor : OpenDoor;
    }
}
