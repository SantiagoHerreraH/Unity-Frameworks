using System;
using System.Collections.Generic;

namespace SilverPillar.Minimap
{
    [Serializable]
    public sealed class MinimapExplorationData
    {
        public int Version = 1;
        public string LayoutSignature;
        public int Seed;
        public List<RoomEntry> Rooms = new List<RoomEntry>();
        public List<DoorEntry> Doors = new List<DoorEntry>();
        public List<FogEntry> Fog = new List<FogEntry>();
        [Serializable]
        public struct RoomEntry
        {
            public int ID;
            public MinimapRoomVisibility Visibility;
        }

        [Serializable]
        public struct DoorEntry
        {
            public int ID;
            public MinimapDoorState State;
        }

        [Serializable]
        public sealed class FogEntry
        {
            public int FloorID, Width, Height;
            public List<int> Revealed = new List<int>();
        }
    }
}
