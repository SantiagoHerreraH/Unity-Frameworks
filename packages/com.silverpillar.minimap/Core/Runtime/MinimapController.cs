using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Minimap
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class MinimapController : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour m_LayoutProvider;
        [SerializeField] private bool m_BuildProviderOnStart;
        [SerializeField] private Transform m_Player;
        [SerializeField] private bool m_AutoTrackPlayerRoom=true;
        [SerializeField] private bool m_DiscoverAdjacentRooms=true;
        [SerializeField] private bool m_RespectHiddenDoors=true;
        [SerializeField,Min(1)] private float m_SpatialCellSize=16;
        [SerializeField,Min(0)] private float m_RoomTrackingInterval=.1f;
        [Header("Optional area exploration")]
        [SerializeField] private bool m_UseFineFog;
        [SerializeField,Min(.1f)] private float m_FogWorldUnitsPerPixel=.5f;
        [SerializeField,Range(16,2048)] private int m_MaxFogResolution=512;
        [SerializeField,Min(.1f)] private float m_FogRevealRadius=5;
        private readonly Dictionary<int,MinimapRoomVisibility> m_Visibility=new Dictionary<int,MinimapRoomVisibility>();
        private readonly Dictionary<int,MinimapDoorState> m_DoorStates=new Dictionary<int,MinimapDoorState>();
        private readonly Dictionary<int,MinimapFogFloor> m_Fog=new Dictionary<int,MinimapFogFloor>();
        private float m_NextTrackTime;
        private int? m_PlayerRoom;
        private int m_PlayerFloor;
        internal MinimapRuntimeLayout Runtime {get;private set;}
        public bool HasLayout=>Runtime!=null;
        public Transform Player=>m_Player;
        public int? PlayerRoomID=>m_PlayerRoom;
        public int PlayerFloorID=>m_PlayerFloor;
        public int Seed=>HasLayout?Runtime.Seed:0;
        public string LayoutSignature=>Runtime?.Signature;
        public Vector2 MapOrigin=>Runtime?.Origin??Vector2.zero;
        public IReadOnlyList<int> FloorIDs=>HasLayout?(IReadOnlyList<int>)Runtime.FloorIDs:Array.Empty<int>();
        public event Action LayoutChanged;
        public event Action<int> RoomChanged;
        public event Action<int> DoorChanged;
        public event Action<int?> PlayerRoomChanged;
        public event Action<int> PlayerFloorChanged;
        public event Action ExplorationReset;

        private void Start()
        {
            if(m_BuildProviderOnStart&&!HasLayout) BuildFromProvider();
        }

        public void BuildFromProvider()
        {
            if(!(m_LayoutProvider is IMinimapLayoutProvider provider))
                throw new InvalidOperationException("Assign a component implementing IMinimapLayoutProvider.");
            SetLayout(provider.BuildLayout());
        }

        public void SetLayout(MinimapLayoutData layout)
        {
            // Validate and triangulate before discarding the previous map.
            var runtime=new MinimapRuntimeLayout(layout,m_SpatialCellSize);
            DisposeFog();
            Runtime=runtime;
            m_Visibility.Clear();m_DoorStates.Clear();m_PlayerRoom=null;
            m_PlayerFloor=runtime.FloorIDs[0];m_NextTrackTime=0;
            foreach(var r in runtime.Rooms.Values)m_Visibility.Add(r.Data.RoomID,r.Data.InitialVisibility);
            foreach(var d in runtime.Doors.Values)m_DoorStates.Add(d.DoorID,d.InitialState);
            if(m_UseFineFog)
                foreach(int floor in runtime.FloorIDs)
                    m_Fog.Add(floor,new MinimapFogFloor(runtime.FloorBounds[floor],m_FogWorldUnitsPerPixel,m_MaxFogResolution));
            LayoutChanged?.Invoke();
            PlayerRoomChanged?.Invoke(null);
            PlayerFloorChanged?.Invoke(m_PlayerFloor);
            if(m_AutoTrackPlayerRoom&&m_Player!=null) RefreshPlayerRoom();
        }
        public void ClearLayout()
        {
            DisposeFog();Runtime=null;m_Visibility.Clear();m_DoorStates.Clear();m_PlayerRoom=null;
            LayoutChanged?.Invoke();PlayerRoomChanged?.Invoke(null);
        }
        public void SetPlayer(Transform player)
        {
            m_Player=player;m_PlayerRoom=null;m_NextTrackTime=0;
            PlayerRoomChanged?.Invoke(null);
            if(m_AutoTrackPlayerRoom)RefreshPlayerRoom();
        }
        public void SetAutomaticTracking(bool enabled){m_AutoTrackPlayerRoom=enabled;m_NextTrackTime=0;}
        private void LateUpdate()
        {
            if(!HasLayout||m_Player==null)return;
            if(m_AutoTrackPlayerRoom && Time.unscaledTime>=m_NextTrackTime)
            {
                m_NextTrackTime=Time.unscaledTime+m_RoomTrackingInterval;
                RefreshPlayerRoom();
            }
            if(m_PlayerRoom.HasValue&&m_Fog.TryGetValue(m_PlayerFloor,out var fog))
                fog.RevealPlayer(MinimapCoordinates.Project(m_Player.position),m_FogRevealRadius);
        }

        public void RefreshPlayerRoom()
        {
            if(HasLayout&&m_Player!=null)
                SetPlayerRoom(Runtime.TryFind(m_Player.position,m_PlayerRoom,out int id)?(int?)id:null);
        }

        // For event-driven tracking, disable automatic tracking and call on room transitions.
        public void SetPlayerRoom(int? id)
        {
            if(id.HasValue&&(!HasLayout||!Runtime.Rooms.ContainsKey(id.Value)))return;
            if(m_PlayerRoom==id)return;
            m_PlayerRoom=id;
            if(id.HasValue)
            {
                var r=Runtime.Rooms[id.Value];
                SetPlayerFloor(r.Data.FloorID);
                RevealRoom(id.Value);
            }
            PlayerRoomChanged?.Invoke(id);
        }

        public void SetPlayerFloor(int floor)
        {
            if(!HasLayout||!Runtime.Floors.ContainsKey(floor)||m_PlayerFloor==floor)return;
            m_PlayerFloor=floor;PlayerFloorChanged?.Invoke(floor);
        }
        public bool TryFindRoom(Vector3 world,out int id)
        {
            id=0;return HasLayout&&Runtime.TryFind(world,null,out id);
        }
        public bool TryGetRoomFloor(int roomID,out int floor)
        {
            floor=0;if(!HasLayout||!Runtime.Rooms.TryGetValue(roomID,out var r))return false;
            floor=r.Data.FloorID;return true;
        }
        public bool TryGetRoomBounds(int roomID,out Rect bounds)
        {bounds=default;if(!HasLayout||!Runtime.Rooms.TryGetValue(roomID,out var r))return false;bounds=r.Bounds;return true;}
        public bool TryGetDoorRooms(int doorID,out int roomA,out int roomB)
        {
            roomA=roomB=0;
            if(!HasLayout||!Runtime.Doors.TryGetValue(doorID,out var d))return false;
            roomA=d.RoomA;roomB=d.RoomB;return true;
        }
        public bool TryGetFloorBounds(int floor,out Rect bounds)
        {bounds=default;return HasLayout&&Runtime.FloorBounds.TryGetValue(floor,out bounds);}
        public MinimapRoomVisibility GetRoomVisibility(int id)=>m_Visibility.TryGetValue(id,out var v)?v:MinimapRoomVisibility.Hidden;
        public MinimapDoorState GetDoorState(int id)=>m_DoorStates.TryGetValue(id,out var state)?state:MinimapDoorState.Hidden;

        public void SetRoomVisibility(int id,MinimapRoomVisibility visibility)
        {
            if(!m_Visibility.TryGetValue(id,out var old)||old==visibility)return;
            m_Visibility[id]=visibility;RoomChanged?.Invoke(id);
        }
        public void DiscoverRoom(int id){if(GetRoomVisibility(id)==MinimapRoomVisibility.Hidden)SetRoomVisibility(id,MinimapRoomVisibility.Discovered);}
        public void RevealRoom(int id)
        {
            if(!HasLayout||!Runtime.Rooms.TryGetValue(id,out var room))return;
            SetRoomVisibility(id,MinimapRoomVisibility.Explored);
            if(!m_DiscoverAdjacentRooms)return;
            foreach(int neighbor in room.Neighbors)
            {
                if(m_RespectHiddenDoors)
                {
                    bool hasDoor=false,visible=false;
                    foreach(var door in room.Doors)
                    {
                        if(door.RoomA!=neighbor&&door.RoomB!=neighbor)continue;
                        hasDoor=true;
                        if(GetDoorState(door.DoorID)!=MinimapDoorState.Hidden){visible=true;break;}
                    }
                    if(hasDoor&&!visible)continue;
                }
                DiscoverRoom(neighbor);
            }
        }
        public void RevealAll()
        {
            if(!HasLayout)return;
            foreach(int id in Runtime.Rooms.Keys)SetRoomVisibility(id,MinimapRoomVisibility.Explored);
            foreach(var fog in m_Fog.Values)fog.RevealAll();
        }
        public void SetDoorState(int id,MinimapDoorState state)
        {
            if(!m_DoorStates.TryGetValue(id,out var old)||old==state)return;
            m_DoorStates[id]=state;DoorChanged?.Invoke(id);
            if(old==MinimapDoorState.Hidden&&state!=MinimapDoorState.Hidden&&m_DiscoverAdjacentRooms)
            {
                var d=Runtime.Doors[id];
                if(GetRoomVisibility(d.RoomA)==MinimapRoomVisibility.Explored)DiscoverRoom(d.RoomB);
                if(GetRoomVisibility(d.RoomB)==MinimapRoomVisibility.Explored)DiscoverRoom(d.RoomA);
            }
        }
        public void RevealArea(int floor,Vector3 position,float radius)
        {
            if(m_Fog.TryGetValue(floor,out var fog))fog.Reveal(MinimapCoordinates.Project(position),radius);
        }
        internal MinimapFogFloor GetFog(int floor)=>m_Fog.TryGetValue(floor,out var f)?f:null;

        public MinimapExplorationData CaptureExploration()
        {
            if(!HasLayout)return null;
            var data=new MinimapExplorationData{LayoutSignature=LayoutSignature,Seed=Seed};
            foreach(var pair in m_Visibility)data.Rooms.Add(new MinimapExplorationData.RoomEntry{ID=pair.Key,Visibility=pair.Value});
            foreach(var pair in m_DoorStates)data.Doors.Add(new MinimapExplorationData.DoorEntry{ID=pair.Key,State=pair.Value});
            foreach(var pair in m_Fog)data.Fog.Add(pair.Value.Capture(pair.Key));
            data.Rooms.Sort((a,b)=>a.ID.CompareTo(b.ID));data.Doors.Sort((a,b)=>a.ID.CompareTo(b.ID));
            return data;
        }
        public string CaptureExplorationJson()=>HasLayout?JsonUtility.ToJson(CaptureExploration()):null;
        public bool RestoreExplorationJson(string json)
        {
            if(string.IsNullOrEmpty(json))return false;
            try{return RestoreExploration(JsonUtility.FromJson<MinimapExplorationData>(json));}
            catch(ArgumentException){return false;}
        }
        public bool RestoreExploration(MinimapExplorationData data)
        {
            if(!HasLayout||data==null||data.Version!=1||data.Seed!=Seed||data.LayoutSignature!=LayoutSignature||
                data.Rooms==null||data.Doors==null)return false;
            ResetState();
            foreach(var r in data.Rooms)
                if(m_Visibility.ContainsKey(r.ID)&&Enum.IsDefined(typeof(MinimapRoomVisibility),r.Visibility))m_Visibility[r.ID]=r.Visibility;
            foreach(var d in data.Doors)
                if(m_DoorStates.ContainsKey(d.ID)&&Enum.IsDefined(typeof(MinimapDoorState),d.State))m_DoorStates[d.ID]=d.State;
            if(data.Fog!=null)foreach(var entry in data.Fog)
                if(entry!=null&&m_Fog.TryGetValue(entry.FloorID,out var fog))fog.Restore(entry);
            ExplorationReset?.Invoke();
            return true;
        }
        public void ResetExploration()
        {
            if(!HasLayout)return;
            ResetState();ExplorationReset?.Invoke();
            if(m_PlayerRoom.HasValue)RevealRoom(m_PlayerRoom.Value);
        }
        private void ResetState()
        {
            foreach(var r in Runtime.Rooms.Values)m_Visibility[r.Data.RoomID]=r.Data.InitialVisibility;
            foreach(var d in Runtime.Doors.Values)m_DoorStates[d.DoorID]=d.InitialState;
            foreach(var fog in m_Fog.Values) fog.Reset();
        }
        private void DisposeFog(){foreach(var f in m_Fog.Values)f.Dispose();m_Fog.Clear();}
        private void OnDestroy(){DisposeFog();}
    }
}
