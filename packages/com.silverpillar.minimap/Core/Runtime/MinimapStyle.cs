using UnityEngine;

namespace SilverPillar.Minimap
{
    [CreateAssetMenu(menuName="SilverPillar/Minimap/Style")]
    public sealed class MinimapStyle : ScriptableObject
    {
        public Color Normal = new Color(.22f,.30f,.40f);
        public Color Corridor = new Color(.22f,.30f,.40f);
        public Color Entrance = new Color(.20f,.38f,.34f);
        public Color Exit = new Color(.25f,.40f,.35f);
        public Color Combat = new Color(.42f,.23f,.25f);
        public Color Boss = new Color(.40f,.22f,.43f);
        public Color Treasure = new Color(.44f,.36f,.20f);
        public Color Stairs = new Color(.26f,.36f,.48f);
        public Color Discovered = new Color(.13f,.17f,.23f);
        public Color Hidden = new Color(.08f,.10f,.13f,.65f);
        public Color Wall = new Color(.62f,.70f,.80f);
        public Color DiscoveredWall = new Color(.31f,.37f,.45f);
        public Color HiddenWall = new Color(.20f,.24f,.30f);
        public Color OpenDoor = new Color(.77f,.66f,.42f);
        public Color ClosedDoor = new Color(.80f,.45f,.24f);
        public Color LockedDoor = new Color(.89f,.26f,.30f);
        public Color Player = new Color(.65f,.85f,1f);
        public Color Fog = new Color(.03f,.04f,.06f,.85f);
        [Min(.01f)] public float WallWidth=.16f;
        [Min(.01f)] public float DoorWidth=.24f;
        public bool DrawHiddenRooms;
        public bool DrawDoorsInDiscoveredRooms = true;
        public bool DrawWalls = true;
        public Color RoomColor(MinimapRoomType type)
        {
            switch(type)
            {
                case MinimapRoomType.Corridor:return Corridor;
                case MinimapRoomType.Entrance:return Entrance;
                case MinimapRoomType.Exit:return Exit;
                case MinimapRoomType.Combat:return Combat;
                case MinimapRoomType.Boss:return Boss;
                case MinimapRoomType.Treasure:return Treasure;
                case MinimapRoomType.Stairs:return Stairs;
                default:return Normal;
            }
        }
        public Color DoorColor(MinimapDoorState state)
            => state==MinimapDoorState.Locked?LockedDoor:state==MinimapDoorState.Closed?ClosedDoor:OpenDoor;
    }
}
