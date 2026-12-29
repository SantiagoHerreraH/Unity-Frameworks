using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using SilverPillar.Core;

namespace SilverPillar.DungeonRooms
{
    public enum DungeonRoomActivationMode
    {
        CurrentRoomOnly,
        CurrentRoomAndNeighbours,
        GraphDistance,
        PreviouslyVisitedRooms,
        AllRooms
    }

    public enum DungeonRoomUnknownRoomPolicy
    {
        KeepLastOrActivateAll,
        ActivateAll,
        DeactivateAll
    }

    /// <summary>
    /// Controls opt-in child groups using the generated or authored room graph.
    /// No Edgar, minimap, physics, or navigation dependency.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class DungeonRoomActivationController : SingletonComponent<DungeonRoomActivationController>
    {
        private enum FocusSource
        {
            RegisteredFocus,
            ManualTransform,
            ExternalRoom
        }

        private sealed class GroupState
        {
            public DungeonRoomActivationGroup Group;
            public bool OriginalActive;
        }

        private sealed class RoomState
        {
            public DungeonRoom Room;
            public readonly List<DungeonRoom> Neighbours = new List<DungeonRoom>();
            public readonly List<GroupState> Groups = new List<GroupState>();
        }

        private struct GraphNode
        {
            public DungeonRoom Room;
            public int Distance;

            public GraphNode(DungeonRoom room, int distance)
            {
                Room = room;
                Distance = distance;
            }
        }

        [Header("Activation")]
        [SerializeField]
        private DungeonRoomActivationMode m_ActivationMode = DungeonRoomActivationMode.CurrentRoomAndNeighbours;

        [SerializeField, Min(0)]
        private int m_GraphDistance = 1;

        [SerializeField]
        private DungeonRoomUnknownRoomPolicy m_UnknownRoomPolicy = DungeonRoomUnknownRoomPolicy.KeepLastOrActivateAll;

        [Tooltip("Keep corridor groups that follow the controller active, regardless of graph distance.")]
        [SerializeField]
        private bool m_KeepCorridorsActive;

        [Header("Tracking")]
        [Tooltip("Zero checks every frame. Uses unscaled time so room transitions also work while paused.")]
        [SerializeField, Min(0)]
        private float m_TrackingInterval = 0.1f;

        [Header("Authored Dungeon (Optional)")]
        [Tooltip("Leave empty for a procedural dungeon. Assign rooms here for manually authored levels.")]
        [SerializeField]
        private DungeonRoom[] m_InitialRooms = Array.Empty<DungeonRoom>();

        [Header("Events")]
        [SerializeField]
        private UnityEvent<DungeonRoom> m_CurrentRoomChanged = new UnityEvent<DungeonRoom>();

        [SerializeField]
        private UnityEvent<DungeonRoom, bool> m_RoomActivationChanged = new UnityEvent<DungeonRoom, bool>();

        [SerializeField]
        private UnityEvent m_RoomsChanged = new UnityEvent();

        private readonly Dictionary<DungeonRoom, RoomState> m_RoomStates =
            new Dictionary<DungeonRoom, RoomState>();
        private readonly List<DungeonRoom> m_Rooms = new List<DungeonRoom>();
        private readonly HashSet<DungeonRoom> m_Visited = new HashSet<DungeonRoom>();
        private readonly HashSet<DungeonRoom> m_ActiveRooms = new HashSet<DungeonRoom>();
        private readonly HashSet<DungeonRoom> m_NextActiveRooms = new HashSet<DungeonRoom>();
        private readonly Queue<GraphNode> m_GraphQueue = new Queue<GraphNode>();
        private readonly List<KeyValuePair<DungeonRoom, bool>> m_ChangedRooms =
            new List<KeyValuePair<DungeonRoom, bool>>();

        private List<DungeonRoom> m_PendingRooms;
        private FocusSource m_FocusSource;
        private Transform m_Focus;
        private DungeonRoom m_RequestedRoom;
        private DungeonRoom m_CurrentRoom;
        private double m_NextTrackingTime;
        private bool m_Dirty = true;
        private bool m_Refreshing;
        private bool m_HasApplied;
        private bool m_Initialized;
        private bool m_ForceClearCurrent;

        public DungeonRoom CurrentRoom => m_CurrentRoom;
        public Transform Focus => m_Focus;
        public IReadOnlyList<DungeonRoom> Rooms => m_Rooms;
        public int ActiveRoomCount => m_ActiveRooms.Count;
        public DungeonRoomActivationMode ActivationMode => m_ActivationMode;
        public int GraphDistance => m_GraphDistance;
        public UnityEvent<DungeonRoom> CurrentRoomChanged => m_CurrentRoomChanged;
        public UnityEvent<DungeonRoom, bool> RoomActivationChanged => m_RoomActivationChanged;
        public UnityEvent RoomsChanged => m_RoomsChanged;

        protected override void OnAwake()
        {
            if (!m_Initialized && m_PendingRooms == null && m_InitialRooms != null)
            {
                SetRooms(m_InitialRooms);
            }
        }

        protected override void OnShutdown()
        {
        }


        private void OnEnable()
        {
            DungeonRoomFocus.Changed += OnRegisteredFocusChanged;
            if (m_FocusSource == FocusSource.RegisteredFocus)
            {
                OnRegisteredFocusChanged(DungeonRoomFocus.Current);
            }

            m_Dirty = true;
            m_NextTrackingTime = 0;
        }

        private void OnDisable()
        {
            DungeonRoomFocus.Changed -= OnRegisteredFocusChanged;
            if (!m_Refreshing)
            {
                RestoreOriginalGroups();
            }

            m_ActiveRooms.Clear();
            m_HasApplied = false;
            m_Dirty = true;
        }

        private void OnValidate()
        {
            m_Dirty = true;
        }

        private void LateUpdate()
        {
            if (m_Dirty || m_PendingRooms != null ||
                (m_FocusSource != FocusSource.ExternalRoom && Time.unscaledTimeAsDouble >= m_NextTrackingTime))
            {
                Refresh(false);
            }
        }
        public bool AreInSameRoom(GameObject first, GameObject second)
        {
            if (first == null || second == null)
            {
                return false;
            }

            DungeonRoom room = GetRoomAtPosition(first.transform.position);

            return room != null && room.Contains(second.transform.position);
        }
        public DungeonRoom GetRoomAtPosition(Vector3 position)
        {
            // Prioritize the current room.
            if (m_CurrentRoom != null && m_CurrentRoom.Contains(position))
            {
                return m_CurrentRoom;
            }

            for (int i = 0; i < m_Rooms.Count; i++)
            {
                DungeonRoom room = m_Rooms[i];

                if (room != null && room.Contains(position))
                {
                    return room;
                }
            }

            return null;
        }

        public DungeonRoom GetRoom(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return null;
            }

            return GetRoomAtPosition(gameObject.transform.position);
        }

        /// <summary>
        /// Replaces the complete dungeon atomically at the next refresh (normally LateUpdate).
        /// Calling repeatedly before refresh retains only the newest generation.
        /// </summary>
        public void SetRooms(IEnumerable<DungeonRoom> rooms)
        {
            var unique = new HashSet<DungeonRoom>();
            var result = new List<DungeonRoom>();
            if (rooms != null)
            {
                foreach (DungeonRoom room in rooms)
                {
                    if (room != null && unique.Add(room))
                    {
                        result.Add(room);
                    }
                }
            }

            m_PendingRooms = result;
            m_Dirty = true;
        }

        public void ClearRooms()
        {
            SetRooms(null);
        }

        public void SetActivationMode(DungeonRoomActivationMode mode)
        {
            m_ActivationMode = mode;
            m_Dirty = true;
        }

        public void SetGraphDistance(int distance)
        {
            m_GraphDistance = Mathf.Max(0, distance);
            m_Dirty = true;
        }

        public void SetUnknownRoomPolicy(DungeonRoomUnknownRoomPolicy policy)
        {
            m_UnknownRoomPolicy = policy;
            m_Dirty = true;
        }

        public void SetKeepCorridorsActive(bool keepActive)
        {
            m_KeepCorridorsActive = keepActive;
            m_Dirty = true;
        }

        public void ResetVisitedRooms()
        {
            m_Visited.Clear();
            m_Dirty = true;
        }

        public bool IsRoomActive(DungeonRoom room)
        {
            return room != null && m_ActiveRooms.Contains(room);
        }

        public bool HasVisited(DungeonRoom room)
        {
            return room != null && m_Visited.Contains(room);
        }

        public void UseRegisteredFocus()
        {
            m_FocusSource = FocusSource.RegisteredFocus;
            m_RequestedRoom = null;
            OnRegisteredFocusChanged(DungeonRoomFocus.Current);
        }

        /// <summary>
        /// Manually supplies a focus transform instead of using DungeonRoomFocus registration.
        /// </summary>
        public void SetFocus(Transform focus)
        {
            m_FocusSource = FocusSource.ManualTransform;
            m_RequestedRoom = null;
            m_Focus = focus;
            m_Dirty = true;
        }

        /// <summary>
        /// Switches to external room detection. Pass the tracked transform as well so
        /// an accidentally nested focus object cannot be deactivated by its own room.
        /// </summary>
        public void SetExternalRoom(DungeonRoom room, Transform focus)
        {
            m_FocusSource = FocusSource.ExternalRoom;
            m_RequestedRoom = room;
            m_Focus = focus;
            m_Dirty = true;
        }

        /// <summary>
        /// Explicit invalidation on the next refresh, including when KeepLastOrActivateAll
        /// would retain a room. Automatic tracking can select a new room afterward.
        /// </summary>
        public void ClearCurrentRoom()
        {
            m_RequestedRoom = null;
            m_ForceClearCurrent = true;
            m_Dirty = true;
        }

        /// <summary>
        /// Re-resolves and reapplies activation immediately. Also use after changing group policies.
        /// </summary>
        public void RefreshNow()
        {
            Refresh(true);
        }

        private void OnRegisteredFocusChanged(DungeonRoomFocus focus)
        {
            if (m_FocusSource == FocusSource.RegisteredFocus)
            {
                m_Focus = focus != null ? focus.transform : null;
                m_Dirty = true;
            }
        }

        private void Refresh(bool force)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (m_Refreshing)
            {
                m_Dirty = true;
                return;
            }

            m_Refreshing = true;
            bool rebuild = m_PendingRooms != null;
            bool apply = force || m_Dirty || rebuild || !m_HasApplied;
            m_Dirty = false;
            try
            {
                DungeonRoom previous = m_CurrentRoom;
                if (rebuild)
                {
                    List<DungeonRoom> pending = m_PendingRooms;
                    m_PendingRooms = null;
                    InstallRooms(pending);
                    m_RoomsChanged.Invoke();
                }

                DungeonRoom candidate = m_ForceClearCurrent ? null : ResolveCurrentRoom();
                if (candidate == null && !m_ForceClearCurrent &&
                    m_UnknownRoomPolicy == DungeonRoomUnknownRoomPolicy.KeepLastOrActivateAll &&
                    IsRegistered(m_CurrentRoom))
                {
                    candidate = m_CurrentRoom;
                }

                m_ForceClearCurrent = false;
                m_CurrentRoom = candidate;
                bool roomChanged = !ReferenceEquals(previous, m_CurrentRoom);

                if (m_CurrentRoom != null)
                {
                    apply |= m_Visited.Add(m_CurrentRoom);
                }

                m_NextTrackingTime = Time.unscaledTimeAsDouble + Mathf.Max(0, m_TrackingInterval);
                if (apply || roomChanged)
                {
                    ComputeActiveRooms();
                    ApplyActiveRooms();
                }

                if (roomChanged && isActiveAndEnabled)
                {
                    m_CurrentRoomChanged.Invoke(m_CurrentRoom);
                }
            }
            finally
            {
                m_Refreshing = false;
                if (!isActiveAndEnabled)
                {
                    RestoreOriginalGroups();
                    m_ActiveRooms.Clear();
                    m_HasApplied = false;
                }
            }
        }

        private void InstallRooms(List<DungeonRoom> rooms)
        {
            RestoreOriginalGroups();
            m_RoomStates.Clear();
            m_Rooms.Clear();
            m_Visited.Clear();
            m_ActiveRooms.Clear();
            m_NextActiveRooms.Clear();
            m_CurrentRoom = null;
            m_HasApplied = false;
            m_Initialized = true;

            foreach (DungeonRoom room in rooms)
            {
                if (room == null)
                {
                    continue;
                }

                var state = new RoomState { Room = room };
                m_Rooms.Add(room);
                m_RoomStates.Add(room, state);
                CacheGroups(state);
            }

            // Treat connected doorways as undirected for activation, even if the gameplay
            // graph is directed. The occupied room should still preload both sides.
            foreach (DungeonRoom room in m_Rooms)
            {
                RoomState state = m_RoomStates[room];
                foreach (DungeonRoom neighbour in room.Neighbours)
                {
                    if (neighbour != null && neighbour != room &&
                        m_RoomStates.TryGetValue(neighbour, out RoomState other))
                    {
                        if (!state.Neighbours.Contains(neighbour))
                        {
                            state.Neighbours.Add(neighbour);
                        }

                        if (!other.Neighbours.Contains(room))
                        {
                            other.Neighbours.Add(room);
                        }
                    }
                }
            }
        }

        private void CacheGroups(RoomState state)
        {
            DungeonRoom room = state.Room;
            foreach (DungeonRoomActivationGroup group in room.GetComponentsInChildren<DungeonRoomActivationGroup>(true))
            {
                // A nested room owns its own groups.
                if (group.GetComponentInParent<DungeonRoom>(true) != room)
                {
                    continue;
                }

                if (group.transform == room.transform ||
                    group.GetComponentsInChildren<DungeonRoom>(true).Length > 0 ||
                    transform.IsChildOf(group.transform) ||
                    HasManagedAncestor(group.transform, room.transform))
                {
                    Debug.LogWarning($"Ignoring invalid room activation group '{group.name}'. " +
                        "Groups must be non-nested child containers and must not contain room roots or their controller.", group);
                    continue;
                }

                state.Groups.Add(new GroupState
                {
                    Group = group,
                    OriginalActive = group.gameObject.activeSelf
                });
            }
        }

        private static bool HasManagedAncestor(Transform child, Transform room)
        {
            for (Transform parent = child.parent; parent != null && parent != room; parent = parent.parent)
            {
                if (parent.GetComponent<DungeonRoomActivationGroup>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsRegistered(DungeonRoom room)
        {
            return room != null && room.gameObject.activeInHierarchy && m_RoomStates.ContainsKey(room);
        }

        private DungeonRoom ResolveCurrentRoom()
        {
            if (m_FocusSource == FocusSource.ExternalRoom)
            {
                return IsRegistered(m_RequestedRoom) ? m_RequestedRoom : null;
            }

            if (m_Focus == null || !m_Focus.gameObject.activeInHierarchy)
            {
                return null;
            }

            Vector3 position = m_Focus.position;

            // Prefer the current room on shared boundaries; normally this is the only test.
            if (IsRegistered(m_CurrentRoom) && m_CurrentRoom.Contains(position))
            {
                return m_CurrentRoom;
            }

            // A regular doorway transition usually leads to an immediate neighbour.
            if (IsRegistered(m_CurrentRoom))
            {
                foreach (DungeonRoom neighbour in m_RoomStates[m_CurrentRoom].Neighbours)
                {
                    if (neighbour != null && neighbour.Contains(position))
                    {
                        return neighbour;
                    }
                }
            }

            // Teleports, initial spawning and non-door transitions.
            foreach (DungeonRoom room in m_Rooms)
            {
                if (room != null && room.Contains(position))
                {
                    return room;
                }
            }

            return null;
        }

        private void ComputeActiveRooms()
        {
            m_NextActiveRooms.Clear();

            if (m_ActivationMode == DungeonRoomActivationMode.AllRooms)
            {
                AddAllRooms();
                return;
            }

            if (m_CurrentRoom == null)
            {
                if (m_UnknownRoomPolicy != DungeonRoomUnknownRoomPolicy.DeactivateAll)
                {
                    AddAllRooms();
                }

                return;
            }

            switch (m_ActivationMode)
            {
                case DungeonRoomActivationMode.CurrentRoomOnly:
                    m_NextActiveRooms.Add(m_CurrentRoom);
                    break;

                case DungeonRoomActivationMode.CurrentRoomAndNeighbours:
                    AddRoomsWithinDistance(1);
                    break;

                case DungeonRoomActivationMode.GraphDistance:
                    AddRoomsWithinDistance(Mathf.Max(0, m_GraphDistance));
                    break;

                case DungeonRoomActivationMode.PreviouslyVisitedRooms:
                    foreach (DungeonRoom room in m_Visited)
                    {
                        if (IsRegistered(room))
                        {
                            m_NextActiveRooms.Add(room);
                        }
                    }
                    break;
            }

            if (m_KeepCorridorsActive)
            {
                foreach (DungeonRoom room in m_Rooms)
                {
                    if (IsRegistered(room) && room.IsCorridor)
                    {
                        m_NextActiveRooms.Add(room);
                    }
                }
            }
        }

        private void AddAllRooms()
        {
            foreach (DungeonRoom room in m_Rooms)
            {
                if (IsRegistered(room))
                {
                    m_NextActiveRooms.Add(room);
                }
            }
        }

        private void AddRoomsWithinDistance(int maxDistance)
        {
            m_GraphQueue.Clear();
            m_NextActiveRooms.Add(m_CurrentRoom);
            m_GraphQueue.Enqueue(new GraphNode(m_CurrentRoom, 0));

            while (m_GraphQueue.Count > 0)
            {
                GraphNode node = m_GraphQueue.Dequeue();
                if (node.Distance >= maxDistance)
                {
                    continue;
                }

                foreach (DungeonRoom neighbour in m_RoomStates[node.Room].Neighbours)
                {
                    if (IsRegistered(neighbour) && m_NextActiveRooms.Add(neighbour))
                    {
                        m_GraphQueue.Enqueue(new GraphNode(neighbour, node.Distance + 1));
                    }
                }
            }
        }

        private void ApplyActiveRooms()
        {
            // Publish the new selection before callbacks from SetActive or UnityEvents.
            // Reuse both sets; there are no per-transition collection allocations.
            m_ChangedRooms.Clear();
            foreach (DungeonRoom room in m_Rooms)
            {
                if (room == null)
                {
                    continue;
                }

                bool active = m_NextActiveRooms.Contains(room);
                if (!m_HasApplied || m_ActiveRooms.Contains(room) != active)
                {
                    m_ChangedRooms.Add(new KeyValuePair<DungeonRoom, bool>(room, active));
                }
            }

            m_ActiveRooms.Clear();
            m_ActiveRooms.UnionWith(m_NextActiveRooms);
            m_HasApplied = true;

            // Activation first: never briefly switch off both sides of a transition.
            ApplyGroups(true);
            ApplyGroups(false);

            foreach (var change in m_ChangedRooms)
            {
                if (!isActiveAndEnabled)
                {
                    break;
                }

                if (change.Key != null)
                {
                    m_RoomActivationChanged.Invoke(change.Key, change.Value);
                }
            }
        }

        private void ApplyGroups(bool activating)
        {
            foreach (DungeonRoom room in m_Rooms)
            {
                if (!isActiveAndEnabled)
                {
                    return;
                }

                if (room == null)
                {
                    continue;
                }

                RoomState state = m_RoomStates[room];
                foreach (GroupState entry in state.Groups)
                {
                    if (!isActiveAndEnabled)
                    {
                        return;
                    }

                    if (entry.Group == null)
                    {
                        continue;
                    }

                    bool desired = ShouldActivateGroup(room, entry.Group);
                    if (desired == activating && entry.Group.gameObject.activeSelf != desired)
                    {
                        entry.Group.gameObject.SetActive(desired);
                    }
                }
            }
        }

        private bool ShouldActivateGroup(DungeonRoom room, DungeonRoomActivationGroup group)
        {
            // Safety net. Player, tracking, global managers and permanent colliders should
            // never be parented under a controlled container in the first place.
            if (m_Focus != null && m_Focus.IsChildOf(group.transform))
            {
                return true;
            }

            switch (group.Policy)
            {
                case DungeonRoomGroupPolicy.CurrentRoomOnly:
                    return room == m_CurrentRoom;
                case DungeonRoomGroupPolicy.OnceVisited:
                    return m_Visited.Contains(room);
                case DungeonRoomGroupPolicy.AlwaysActive:
                    return true;
                default:
                    return m_ActiveRooms.Contains(room);
            }
        }

        private void RestoreOriginalGroups()
        {
            foreach (RoomState state in m_RoomStates.Values)
            {
                foreach (GroupState entry in state.Groups)
                {
                    if (entry.Group != null && entry.Group.gameObject.activeSelf != entry.OriginalActive)
                    {
                        entry.Group.gameObject.SetActive(entry.OriginalActive);
                    }
                }
            }
        }

        
    }
}
