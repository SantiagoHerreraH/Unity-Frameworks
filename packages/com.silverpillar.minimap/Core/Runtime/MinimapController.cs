using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace SilverPillar.Minimap
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class MinimapController : SingletonComponent<MinimapController>
    {
        public const int NoRoom = -1;

        [Title("Layout Provider")]
        [OdinSerialize, ShowInInspector]
        private IMinimapLayoutProvider m_LayoutProvider;

        [SerializeField]
        private bool m_BuildProviderOnStart;

        [Title("Focus Room")]
        [InfoBox("The object that determines which part of the minimap is shown. Register it at runtime with MinimapFocus or SetFocus.")]
        [SerializeField, FormerlySerializedAs("m_AutoTrackPlayerRoom")]
        private bool m_AutoTrackFocusRoom = true;

        [SerializeField, Min(0), ShowIf(nameof(m_AutoTrackFocusRoom))]
        private float m_RoomTrackingInterval = 0.1f;

        [SerializeField]
        private bool m_DiscoverAdjacentRooms = true;

        [SerializeField]
        private bool m_RespectHiddenDoors = true;

        [Title("Layout")]
        [SerializeField, Min(1)]
        private float m_SpatialCellSize = 16;

        [Title("Area Exploration")]
        [SerializeField]
        private bool m_UseFineFog;

        [SerializeField, ShowIf(nameof(m_UseFineFog)), Min(0.1f)]
        private float m_FogWorldUnitsPerPixel = 0.5f;

        [SerializeField, ShowIf(nameof(m_UseFineFog)), Range(16, 2048)]
        private int m_MaxFogResolution = 512;

        [SerializeField, ShowIf(nameof(m_UseFineFog)), Min(0.1f)]
        private float m_FogRevealRadius = 5;

        [Title("Events")]
        [SerializeField]
        private UnityEvent m_LayoutChanged = new UnityEvent();

        [SerializeField]
        private UnityEvent<int> m_RoomChanged = new UnityEvent<int>();

        [SerializeField]
        private UnityEvent<int> m_DoorChanged = new UnityEvent<int>();

        [SerializeField]
        private UnityEvent<Transform> m_FocusChanged = new UnityEvent<Transform>();

        [SerializeField]
        private UnityEvent m_FocusAppearanceChanged = new UnityEvent();

        [SerializeField, FormerlySerializedAs("m_PlayerRoomChanged")]
        private UnityEvent<int> m_FocusRoomChanged = new UnityEvent<int>();

        [SerializeField, FormerlySerializedAs("m_PlayerFloorChanged")]
        private UnityEvent<int> m_FocusFloorChanged = new UnityEvent<int>();

        [SerializeField]
        private UnityEvent m_ExplorationReset = new UnityEvent();

        private readonly Dictionary<int, MinimapRoomVisibility> m_Visibility =
            new Dictionary<int, MinimapRoomVisibility>();

        private readonly Dictionary<int, MinimapDoorState> m_DoorStates =
            new Dictionary<int, MinimapDoorState>();

        private readonly Dictionary<int, MinimapFogFloor> m_Fog =
            new Dictionary<int, MinimapFogFloor>();

        private Transform m_Focus;
        private MinimapFocus m_FocusDefinition;
        private float m_NextTrackTime;
        private int m_FocusRoom = NoRoom;
        private int m_FocusFloor;

        // The singleton's lifecycle-ready reference. Consumers may subscribe before it exists,
        // without polling or invoking a potentially lazy Instance getter during startup.
        public static MinimapController ActiveController { get; private set; }
        public static event Action<MinimapController> ActiveControllerChanged;

        internal MinimapRuntimeLayout Runtime { get; private set; }
        public bool HasLayout => Runtime != null;
        public Transform Focus => m_Focus;
        public MinimapFocus FocusDefinition => m_FocusDefinition;
        public int FocusRoomID => m_FocusRoom;
        public int FocusFloorID => m_FocusFloor;
        public int Seed => HasLayout ? Runtime.Seed : 0;
        public string LayoutSignature => Runtime?.Signature;
        public Vector2 MapOrigin => Runtime?.Origin ?? Vector2.zero;
        public IReadOnlyList<int> FloorIDs => HasLayout
            ? (IReadOnlyList<int>)Runtime.FloorIDs
            : Array.Empty<int>();

        public UnityEvent LayoutChanged => m_LayoutChanged;
        public UnityEvent<int> RoomChanged => m_RoomChanged;
        public UnityEvent<int> DoorChanged => m_DoorChanged;
        public UnityEvent<Transform> FocusChanged => m_FocusChanged;
        public UnityEvent FocusAppearanceChanged => m_FocusAppearanceChanged;
        public UnityEvent<int> FocusRoomChanged => m_FocusRoomChanged;
        public UnityEvent<int> FocusFloorChanged => m_FocusFloorChanged;
        public UnityEvent ExplorationReset => m_ExplorationReset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActiveController()
        {
            ActiveController = null;
            ActiveControllerChanged = null;
        }

        protected override void OnAwake()
        {
            ActiveController = this;
            MinimapFocus.ApplyPendingFocus(this);
            ActiveControllerChanged?.Invoke(this);
        }

        protected override void OnShutdown()
        {
            // Do not hide the base class's OnDestroy: its singleton cleanup must run.
            if (ReferenceEquals(ActiveController, this))
            {
                MinimapFocus.RememberFocus(m_FocusDefinition);
                ActiveController = null;
                ActiveControllerChanged?.Invoke(null);
            }

            DisposeFog();
            Runtime = null;
            m_Visibility.Clear();
            m_DoorStates.Clear();
            m_Focus = null;
            m_FocusDefinition = null;
            m_FocusRoom = NoRoom;
        }

        private void Start()
        {
            if (m_BuildProviderOnStart && !HasLayout)
            {
                BuildFromProvider();
            }
        }

        public void SetLayoutProvider(IMinimapLayoutProvider provider)
        {
            m_LayoutProvider = provider;
        }

        public void BuildFromProvider()
        {
            if (m_LayoutProvider == null ||
                (m_LayoutProvider is UnityEngine.Object unityObject && unityObject == null))
            {
                throw new InvalidOperationException("Assign an IMinimapLayoutProvider before building the minimap.");
            }

            SetLayout(m_LayoutProvider.BuildLayout());
        }

        public void SetLayout(MinimapLayoutData layout)
        {
            // Validate and triangulate before discarding the previous map.
            var runtime = new MinimapRuntimeLayout(layout, m_SpatialCellSize);

            DisposeFog();
            Runtime = runtime;
            m_Visibility.Clear();
            m_DoorStates.Clear();
            m_FocusRoom = NoRoom;
            m_FocusFloor = runtime.FloorIDs[0];
            m_NextTrackTime = 0;

            foreach (var room in runtime.Rooms.Values)
            {
                m_Visibility.Add(room.Data.RoomID, room.Data.InitialVisibility);
            }

            foreach (var door in runtime.Doors.Values)
            {
                m_DoorStates.Add(door.DoorID, door.InitialState);
            }

            if (m_UseFineFog)
            {
                foreach (int floor in runtime.FloorIDs)
                {
                    m_Fog.Add(floor, new MinimapFogFloor(runtime.FloorBounds[floor], m_FogWorldUnitsPerPixel, m_MaxFogResolution));
                }
            }

            m_LayoutChanged.Invoke();
            m_FocusRoomChanged.Invoke(NoRoom);
            m_FocusFloorChanged.Invoke(m_FocusFloor);

            if (m_AutoTrackFocusRoom && m_Focus != null)
            {
                RefreshFocusRoom();
            }
        }

        public void ClearLayout()
        {
            DisposeFog();
            Runtime = null;
            m_Visibility.Clear();
            m_DoorStates.Clear();
            m_FocusRoom = NoRoom;
            m_FocusFloor = 0;
            m_NextTrackTime = 0;

            m_LayoutChanged.Invoke();
            m_FocusRoomChanged.Invoke(NoRoom);
        }

        public void SetFocus(Transform focus)
        {
            // Normalize Unity's destroyed-object references into actual nulls.
            if (focus == null)
            {
                focus = null;
            }

            var definition = focus != null ? focus.GetComponent<MinimapFocus>() : null;
            if (ReferenceEquals(m_Focus, focus) && (focus != null || m_FocusRoom == NoRoom))
            {
                if (m_FocusDefinition != definition)
                {
                    m_FocusDefinition = definition;
                    m_FocusAppearanceChanged.Invoke();
                }

                return;
            }

            m_Focus = focus;
            m_FocusDefinition = definition;
            m_NextTrackTime = 0;

            if (m_FocusRoom != NoRoom)
            {
                m_FocusRoom = NoRoom;
                m_FocusRoomChanged.Invoke(NoRoom);
            }

            m_FocusChanged.Invoke(m_Focus);

            if (m_AutoTrackFocusRoom)
            {
                RefreshFocusRoom();
            }
        }

        internal void NotifyFocusAppearanceChanged(MinimapFocus focus)
        {
            if (m_FocusDefinition == focus)
            {
                m_FocusAppearanceChanged.Invoke();
            }
        }

        public void SetAutomaticTracking(bool enabled)
        {
            m_AutoTrackFocusRoom = enabled;
            m_NextTrackTime = 0;

            if (enabled)
            {
                RefreshFocusRoom();
            }
        }

        private void LateUpdate()
        {
            if (m_Focus == null)
            {
                if (!ReferenceEquals(m_Focus, null))
                {
                    SetFocus(null);
                }

                return;
            }

            if (!HasLayout)
            {
                return;
            }

            if (m_AutoTrackFocusRoom && Time.unscaledTime >= m_NextTrackTime)
            {
                m_NextTrackTime = Time.unscaledTime + m_RoomTrackingInterval;
                RefreshFocusRoom();
            }

            if (m_FocusRoom >= 0 && m_Fog.TryGetValue(m_FocusFloor, out var fog))
            {
                fog.RevealPlayer(MinimapCoordinates.Project(m_Focus.position), m_FogRevealRadius);
            }
        }

        public void RefreshFocusRoom()
        {
            if (HasLayout && m_Focus != null)
            {
                int room = Runtime.TryFind(m_Focus.position, m_FocusRoom, out int id) ? id : NoRoom;
                SetFocusRoom(room);
            }
        }

        // For event-driven tracking, disable automatic tracking and call on room transitions.
        public void SetFocusRoom(int id)
        {
            // Every negative ID means "no room"; expose just one sentinel.
            if (id < 0)
            {
                id = NoRoom;
            }

            if (id != NoRoom && (!HasLayout || !Runtime.Rooms.ContainsKey(id)))
            {
                return;
            }

            if (m_FocusRoom == id)
            {
                return;
            }

            m_FocusRoom = id;

            if (id != NoRoom)
            {
                var room = Runtime.Rooms[id];
                SetFocusFloor(room.Data.FloorID);
                RevealRoom(id);
            }

            m_FocusRoomChanged.Invoke(id);
        }

        public void SetFocusFloor(int floor)
        {
            if (!HasLayout || !Runtime.Floors.ContainsKey(floor) || m_FocusFloor == floor)
            {
                return;
            }

            m_FocusFloor = floor;
            m_FocusFloorChanged.Invoke(floor);
        }

        public bool TryFindRoom(Vector3 world, out int id)
        {
            id = NoRoom;
            return HasLayout && Runtime.TryFind(world, NoRoom, out id);
        }

        public bool TryGetRoomFloor(int roomID, out int floor)
        {
            floor = 0;
            if (!HasLayout || !Runtime.Rooms.TryGetValue(roomID, out var room))
            {
                return false;
            }

            floor = room.Data.FloorID;
            return true;
        }

        public bool TryGetRoomBounds(int roomID, out Rect bounds)
        {
            bounds = default;
            if (!HasLayout || !Runtime.Rooms.TryGetValue(roomID, out var room))
            {
                return false;
            }

            bounds = room.Bounds;
            return true;
        }

        public bool TryGetDoorRooms(int doorID, out int roomA, out int roomB)
        {
            roomA = roomB = NoRoom;
            if (!HasLayout || !Runtime.Doors.TryGetValue(doorID, out var door))
            {
                return false;
            }

            roomA = door.RoomA;
            roomB = door.RoomB;
            return true;
        }

        public bool TryGetFloorBounds(int floor, out Rect bounds)
        {
            bounds = default;
            return HasLayout && Runtime.FloorBounds.TryGetValue(floor, out bounds);
        }

        public MinimapRoomVisibility GetRoomVisibility(int id)
        {
            return m_Visibility.TryGetValue(id, out var visibility) ? visibility : MinimapRoomVisibility.Hidden;
        }

        public MinimapDoorState GetDoorState(int id)
        {
            return m_DoorStates.TryGetValue(id, out var state) ? state : MinimapDoorState.Hidden;
        }

        public void SetRoomVisibility(int id, MinimapRoomVisibility visibility)
        {
            if (!m_Visibility.TryGetValue(id, out var old) || old == visibility)
            {
                return;
            }

            m_Visibility[id] = visibility;
            m_RoomChanged.Invoke(id);
        }

        public void DiscoverRoom(int id)
        {
            if (GetRoomVisibility(id) == MinimapRoomVisibility.Hidden)
            {
                SetRoomVisibility(id, MinimapRoomVisibility.Discovered);
            }
        }

        public void RevealRoom(int id)
        {
            if (!HasLayout || !Runtime.Rooms.TryGetValue(id, out var room))
            {
                return;
            }

            SetRoomVisibility(id, MinimapRoomVisibility.Explored);
            if (!m_DiscoverAdjacentRooms)
            {
                return;
            }

            foreach (int neighbor in room.Neighbors)
            {
                if (m_RespectHiddenDoors)
                {
                    bool hasDoor = false;
                    bool visible = false;

                    foreach (var door in room.Doors)
                    {
                        if (door.RoomA != neighbor && door.RoomB != neighbor)
                        {
                            continue;
                        }

                        hasDoor = true;
                        if (GetDoorState(door.DoorID) != MinimapDoorState.Hidden)
                        {
                            visible = true;
                            break;
                        }
                    }

                    if (hasDoor && !visible)
                    {
                        continue;
                    }
                }

                DiscoverRoom(neighbor);
            }
        }

        public void RevealAll()
        {
            if (!HasLayout)
            {
                return;
            }

            foreach (int id in Runtime.Rooms.Keys)
            {
                SetRoomVisibility(id, MinimapRoomVisibility.Explored);
            }

            foreach (var fog in m_Fog.Values)
            {
                fog.RevealAll();
            }
        }

        public void SetDoorState(int id, MinimapDoorState state)
        {
            if (!m_DoorStates.TryGetValue(id, out var old) || old == state)
            {
                return;
            }

            m_DoorStates[id] = state;
            m_DoorChanged.Invoke(id);

            if (old == MinimapDoorState.Hidden && state != MinimapDoorState.Hidden && m_DiscoverAdjacentRooms)
            {
                var door = Runtime.Doors[id];

                if (GetRoomVisibility(door.RoomA) == MinimapRoomVisibility.Explored)
                {
                    DiscoverRoom(door.RoomB);
                }

                if (GetRoomVisibility(door.RoomB) == MinimapRoomVisibility.Explored)
                {
                    DiscoverRoom(door.RoomA);
                }
            }
        }

        public void RevealArea(int floor, Vector3 position, float radius)
        {
            if (m_Fog.TryGetValue(floor, out var fog))
            {
                fog.Reveal(MinimapCoordinates.Project(position), radius);
            }
        }

        internal MinimapFogFloor GetFog(int floor)
        {
            return m_Fog.TryGetValue(floor, out var fog) ? fog : null;
        }

        public MinimapExplorationData CaptureExploration()
        {
            if (!HasLayout)
            {
                return null;
            }

            var data = new MinimapExplorationData { LayoutSignature = LayoutSignature, Seed = Seed };
            foreach (var pair in m_Visibility)
            {
                data.Rooms.Add(new MinimapExplorationData.RoomEntry { ID = pair.Key, Visibility = pair.Value });
            }

            foreach (var pair in m_DoorStates)
            {
                data.Doors.Add(new MinimapExplorationData.DoorEntry { ID = pair.Key, State = pair.Value });
            }

            foreach (var pair in m_Fog)
            {
                data.Fog.Add(pair.Value.Capture(pair.Key));
            }

            data.Rooms.Sort((a, b) => a.ID.CompareTo(b.ID));
            data.Doors.Sort((a, b) => a.ID.CompareTo(b.ID));
            return data;
        }

        public string CaptureExplorationJson()
        {
            return HasLayout ? JsonUtility.ToJson(CaptureExploration()) : null;
        }

        public bool RestoreExplorationJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return false;
            }

            try
            {
                return RestoreExploration(JsonUtility.FromJson<MinimapExplorationData>(json));
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        public bool RestoreExploration(MinimapExplorationData data)
        {
            if (!HasLayout || data == null || data.Version != 1 || data.Seed != Seed ||
                data.LayoutSignature != LayoutSignature || data.Rooms == null || data.Doors == null)
            {
                return false;
            }

            ResetState();

            foreach (var room in data.Rooms)
            {
                if (m_Visibility.ContainsKey(room.ID) &&
                    Enum.IsDefined(typeof(MinimapRoomVisibility), room.Visibility))
                {
                    m_Visibility[room.ID] = room.Visibility;
                }
            }

            foreach (var door in data.Doors)
            {
                if (m_DoorStates.ContainsKey(door.ID) &&
                    Enum.IsDefined(typeof(MinimapDoorState), door.State))
                {
                    m_DoorStates[door.ID] = door.State;
                }
            }

            if (data.Fog != null)
            {
                foreach (var entry in data.Fog)
                {
                    if (entry != null && m_Fog.TryGetValue(entry.FloorID, out var fog))
                    {
                        fog.Restore(entry);
                    }
                }
            }

            m_ExplorationReset.Invoke();
            return true;
        }

        public void ResetExploration()
        {
            if (!HasLayout)
            {
                return;
            }

            ResetState();
            m_ExplorationReset.Invoke();

            if (m_FocusRoom >= 0)
            {
                RevealRoom(m_FocusRoom);
            }
        }

        private void ResetState()
        {
            foreach (var room in Runtime.Rooms.Values)
            {
                m_Visibility[room.Data.RoomID] = room.Data.InitialVisibility;
            }

            foreach (var door in Runtime.Doors.Values)
            {
                m_DoorStates[door.DoorID] = door.InitialState;
            }

            foreach (var fog in m_Fog.Values)
            {
                fog.Reset();
            }
        }

        private void DisposeFog()
        {
            foreach (var fog in m_Fog.Values)
            {
                fog.Dispose();
            }

            m_Fog.Clear();
        }

        // Preserve existing integrations and serialized UnityEvent method bindings.
        [Obsolete("Use Focus instead.")]
        public Transform Player => Focus;

        [Obsolete("Use FocusRoomID instead. NoRoom denotes no current room.")]
        public int? PlayerRoomID => FocusRoomID == NoRoom ? (int?)null : FocusRoomID;

        [Obsolete("Use FocusFloorID instead.")]
        public int PlayerFloorID => FocusFloorID;

        [Obsolete("Use SetFocus instead.")]
        public void SetPlayer(Transform player) => SetFocus(player);

        [Obsolete("Use RefreshFocusRoom instead.")]
        public void RefreshPlayerRoom() => RefreshFocusRoom();

        [Obsolete("Use SetFocusRoom instead.")]
        public void SetPlayerRoom(int id) => SetFocusRoom(id);

        [Obsolete("Use SetFocusRoom instead.")]
        public void SetPlayerRoom(int? id) => SetFocusRoom(id ?? NoRoom);

        [Obsolete("Use SetFocusFloor instead.")]
        public void SetPlayerFloor(int floor) => SetFocusFloor(floor);
    }
}
