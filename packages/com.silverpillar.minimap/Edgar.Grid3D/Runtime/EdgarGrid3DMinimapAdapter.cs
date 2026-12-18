using System;
using System.Collections.Generic;
using global::Edgar.Unity;
using Sirenix.OdinInspector;
using UnityEngine;

namespace SilverPillar.Minimap.Edgar
{
    public enum EdgarMinimapFloorMode
    {
        GridElevation,
        SingleFloor,
        WorldHeightBands
    }

    // Attach to the same GameObject as DungeonGeneratorGrid3D; Edgar discovers this component
    // through GetComponents<DungeonGeneratorPostProcessingComponentGrid3D>().
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DungeonGeneratorGrid3D))]
    public sealed class EdgarGrid3DMinimapAdapter : DungeonGeneratorPostProcessingComponentGrid3D, IMinimapLayoutProvider
    {
        [Title("Layout Key")]
        [SerializeField]
        private string m_LayoutKey = "EdgarGrid3D";


        [Title("Floor Settings")]
        [SerializeField]
        private EdgarMinimapFloorMode m_FloorMode = EdgarMinimapFloorMode.GridElevation;
        [SerializeField, Min(0.1f)]
        private float m_FloorBandHeight = 4;
        [SerializeField]
        private float m_FloorBandOrigin;


        [Title("Room Settings")]
        [SerializeField, Min(0)]
        private float m_BelowRoom = 0.5f;
        [SerializeField, Min(0.01f)]
        private float m_AboveRoom = 3;
        [SerializeField]
        private bool m_AddRoomRelays = true;
        [SerializeField]
        private bool m_AddDoorRelays = true;
        private DungeonGeneratorLevelGrid3D m_Level;
        private DungeonGeneratorLevelGrid3D m_PendingLevel;
        private MinimapController m_PublishedController;

        private readonly Dictionary<RoomInstanceGrid3D, int> m_RoomIDs = new Dictionary<RoomInstanceGrid3D, int>();
        private readonly Dictionary<DoorHandlerGrid3D, int?> m_HandlerIDs = new Dictionary<DoorHandlerGrid3D, int?>();
        private readonly Dictionary<DoorInstanceGrid3D, int> m_DoorIDs = new Dictionary<DoorInstanceGrid3D, int>();
        public DungeonGeneratorLevelGrid3D Level => m_Level;

        // A handler may represent repeated openings; only return an ID when unambiguous.
        public bool TryGetDoorID(DoorHandlerGrid3D handler, out int id)
        {
            id = 0;
            if (handler == null || !m_HandlerIDs.TryGetValue(handler, out var found) || !found.HasValue)
            {
                return false;
            }
            id = found.Value;
            return true;
        }

        public bool TryGetRoomID(RoomInstanceGrid3D room, out int id)
        {
            if (room != null && m_RoomIDs.TryGetValue(room, out id))
            {
                return true;
            }

            id = MinimapController.NoRoom;
            return false;
        }

        public bool TryGetDoorID(DoorInstanceGrid3D door, out int id)
        {
            id = 0;
            return door != null && m_DoorIDs.TryGetValue(door, out id);
        }

        public override void Run(DungeonGeneratorLevelGrid3D level)
        {
            // Edgar registers Run() in its after-all list, after its built-in CenterLevel and
            // connector/blocker processing. Place this component last among custom components.
            if (!isActiveAndEnabled)
            {
                return;
            }
            Publish(level);
        }

        public void Publish(DungeonGeneratorLevelGrid3D level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }
            var controller = MinimapController.Instance;
            if (controller == null)
            {
                // Latest generation wins if a controller is instantiated after the dungeon.
                m_PendingLevel = level;
                m_PublishedController = null;
                MinimapController.ActiveControllerChanged -= OnControllerChanged;
                MinimapController.ActiveControllerChanged += OnControllerChanged;
                return;
            }
            MinimapController.ActiveControllerChanged -= OnControllerChanged;
            m_PendingLevel = null;
            m_PublishedController = null;
            m_Level = level;
            MinimapLayoutData layout = BuildLayout();
            controller.SetLayout(layout);
            m_PublishedController = controller;
            if (m_AddDoorRelays)
            {
                foreach (var pair in m_HandlerIDs)
                {
                    // Relays on repeated-door handlers would be ambiguous.
                    if (!pair.Value.HasValue)
                    {
                        continue;
                    }
                    var relay = pair.Key.GetComponent<MinimapDoorRelay>();
                    if (relay == null)
                    {
                        relay = pair.Key.gameObject.AddComponent<MinimapDoorRelay>();
                    }
                    relay.Initialize(controller, pair.Value.Value);
                }
            }
            if (m_AddRoomRelays)
            {
                foreach (var pair in m_RoomIDs)
                {
                    var obj = pair.Key.RoomTemplateInstance;
                    var relay = obj.GetComponent<MinimapRoomRelay>();
                    if (relay == null)
                    {
                        relay = obj.AddComponent<MinimapRoomRelay>();
                    }
                    relay.Initialize(pair.Value);
                }
            }
        }

        private void OnControllerChanged(MinimapController controller)
        {
            if (controller != null && m_PendingLevel != null)
            {
                Publish(m_PendingLevel);
            }
        }

        private void OnDestroy()
        {
            MinimapController.ActiveControllerChanged -= OnControllerChanged;
            m_PendingLevel = null;
        }

        // Call after all custom spatial mutations when operating the generator yourself:
        // adapter.Publish(((DungeonGeneratorPayloadGrid3D)generator.Generate()).GeneratedLevel);
        public MinimapLayoutData BuildLayout()
        {
            if (m_Level == null)
            {
                throw new InvalidOperationException("No generated Edgar Grid3D level.");
            }
            var settings = m_Level.GeneratorSettings;
            if (settings == null)
            {
                throw new InvalidOperationException("Edgar generator settings are missing.");
            }
            var layout = new MinimapLayoutData
            {
                LayoutKey = m_LayoutKey,
                Seed = m_Level.Seed
            };
            var sorted = new List<RoomInstanceGrid3D>(m_Level.RoomInstances);
            // Grid3D uses a 2D layout, then fixes elevation. Spatial order produces stable IDs
            // for the same generated layout independent of dictionary enumeration order.
            sorted.Sort(CompareRooms);
            m_RoomIDs.Clear();
            m_DoorIDs.Clear();
            m_HandlerIDs.Clear();
            for (int i = 0; i < sorted.Count; i++)
            {
                m_RoomIDs.Add(sorted[i], i);
            }
            foreach (var room in sorted)
            {
                var instance = room.RoomTemplateInstance;
                if (instance == null)
                {
                    throw new InvalidOperationException("Generated Edgar room instance is missing.");
                }
                var definition = instance.GetComponent<MinimapRoomDefinition>();
                var t = instance.transform;
                float elevation = t.position.y, min = elevation - m_BelowRoom, max = elevation + m_AboveRoom;
                if (definition != null && definition.OverrideGeneratedHeight)
                {
                    definition.GetWorldHeight(out elevation, out min, out max);
                }
                int floor = m_FloorMode == EdgarMinimapFloorMode.SingleFloor ? 0 :
                    m_FloorMode == EdgarMinimapFloorMode.WorldHeightBands ? Mathf.RoundToInt((elevation - m_FloorBandOrigin) / Mathf.Max(0.1f,
                    m_FloorBandHeight)) : room.Position.y;
                if (definition != null && definition.OverrideGeneratedFloor)
                {
                    floor = definition.FloorID;
                }
                Vector2[] footprint = definition != null && definition.OverrideGeneratedFootprint ?
                    definition.GetWorldFootprint() : GetWorldOutline(room, settings);
                var type = room.IsCorridor ? MinimapRoomType.Corridor : MinimapRoomType.Normal;
                if (definition != null && (definition.OverrideGeneratedRoomType || definition.RoomType != MinimapRoomType.Normal))
                {
                    type = definition.RoomType;
                }
                layout.Rooms.Add(new MinimapRoomData
                {
                    RoomID = m_RoomIDs[room],
                    FloorID = floor,
                    Name = instance.name,
                    RoomType = type,
                    Footprint = footprint,
                    Elevation = elevation,
                    MinY = min,
                    MaxY = max,
                    Source = t,
                    InitialVisibility = definition != null ? definition.InitialVisibility : MinimapRoomVisibility.Hidden
                });
            }
            foreach (var room in sorted)
            {
                if (room.Doors == null)
                {
                    continue;
                }
                int a = m_RoomIDs[room];
                var doors = new List<DoorInstanceGrid3D>(room.Doors);
                doors.Sort(CompareDoors);
                foreach (var door in doors)
                {
                    var other = door.ConnectedRoomInstance;
                    if (other == null || !m_RoomIDs.TryGetValue(other, out int b) || a >= b)
                    {
                        continue;
                    }
                    DoorInstanceGrid3D reciprocal = null;
                    // Grid3D's FixElevation requires a single door per room pair.
                    if (other.Doors != null)
                    {
                        foreach (var candidate in other.Doors)
                        {
                            if (candidate.ConnectedRoomInstance == room)
                            {
                                reciprocal = candidate;
                                break;
                            }
                        }
                    }
                    GetWorldDoor(room, door, settings, out var aStart, out var aEnd);
                    Vector2 bStart = aStart, bEnd = aEnd;
                    if (reciprocal != null)
                    {
                        GetWorldDoor(other, reciprocal, settings, out bStart, out bEnd);
                    }
                    int id = layout.Doors.Count;
                    layout.Doors.Add(new MinimapDoorData
                    {
                        DoorID = id,
                        RoomA = a,
                        RoomB = b,
                        AStart = aStart,
                        AEnd = aEnd,
                        BStart = bStart,
                        BEnd = bEnd,
                        InitialState = InitialDoorState(door, reciprocal)
                    });
                    m_DoorIDs.Add(door, id);
                    RegisterHandler(door.DoorHandler, id);
                    if (reciprocal != null)
                    {
                        m_DoorIDs.Add(reciprocal, id);
                        RegisterHandler(reciprocal.DoorHandler, id);
                    }
                }
            }
            return layout;
        }

        private void RegisterHandler(DoorHandlerGrid3D handler, int id)
        {
            if (handler == null)
            {
                return;
            }
            if (!m_HandlerIDs.TryGetValue(handler, out var old))
            {
                m_HandlerIDs.Add(handler, id);
            }
            else if (old != id)
            {
                m_HandlerIDs[handler] = null;
            }
        }

        private static MinimapDoorState InitialDoorState(DoorInstanceGrid3D a, DoorInstanceGrid3D b)
        {
            var ma = a?.DoorHandler != null ? a.DoorHandler.GetComponent<MinimapDoorMetadata>() : null;
            var mb = b?.DoorHandler != null ? b.DoorHandler.GetComponent<MinimapDoorMetadata>() : null;
            var stateA = ma != null ? ma.InitialState : MinimapDoorState.Open;
            var stateB = mb != null ? mb.InitialState : MinimapDoorState.Open;
            return (MinimapDoorState)Mathf.Max((int)stateA, (int)stateB);
        }

        private static int CompareRooms(RoomInstanceGrid3D a, RoomInstanceGrid3D b)
        {
            int c = a.Position.x.CompareTo(b.Position.x);
            if (c != 0)
            {
                return c;
            }
            c = a.Position.z.CompareTo(b.Position.z);
            if (c != 0)
            {
                return c;
            }
            c = a.Position.y.CompareTo(b.Position.y);
            if (c != 0)
            {
                return c;
            }
            return string.CompareOrdinal(a.RoomTemplateInstance.name, b.RoomTemplateInstance.name);
        }

        private int CompareDoors(DoorInstanceGrid3D a, DoorInstanceGrid3D b)
        {
            int ai = a.ConnectedRoomInstance != null && m_RoomIDs.TryGetValue(a.ConnectedRoomInstance, out int x) ? x : int.MaxValue;
            int bi = b.ConnectedRoomInstance != null && m_RoomIDs.TryGetValue(b.ConnectedRoomInstance, out int y) ? y : int.MaxValue;
            return ai.CompareTo(bi);
        }

        public static Vector2[] GetWorldOutline(RoomInstanceGrid3D room, GeneratorSettingsGrid3D settings)
        {
            // OutlinePolygon already contains the solver rotation and translation, in GRID units.
            // Undo those to recover the original room-local grid polygon, scale by the cell size,
            // then use the instantiated template transform. This includes Edgar's CenterLevel
            // offset and also subsequent transforms of the common rooms parent.
            var corners = room.OutlinePolygon.GetCornerPoints();
            var instance = room.RoomTemplateInstance.transform;
            Quaternion prefabRotation = room.RoomTemplatePrefab != null ? room.RoomTemplatePrefab.transform.rotation : Quaternion.identity;
            float relativeYaw = (Quaternion.Inverse(prefabRotation) * instance.localRotation).eulerAngles.y;
            float solverYaw = Mathf.Round(relativeYaw / 90f) * 90f;
            Quaternion inverse = Quaternion.Euler(0, -solverYaw, 0);
            var result = new Vector2[corners.Count];
            for (int i = 0; i < corners.Count; i++)
            {
                var p = corners[i];
                Vector3 local = inverse * new Vector3(p.x - room.Position.x, 0, p.y - room.Position.z);
                local = new Vector3(Mathf.Round(local.x), 0, Mathf.Round(local.z));
                result[i] = MinimapCoordinates.Project(instance.TransformPoint(settings.CellToLocal(local)));
            }
            return result;
        }

        public static void GetWorldDoor(RoomInstanceGrid3D room, DoorInstanceGrid3D door, GeneratorSettingsGrid3D settings,
            out Vector2 start, out Vector2 end)
        {
            // DoorLine is inclusive TILE coordinates in the ORIGINAL room's local orientation,
            // not the transformed layout-point coordinates. Undo Edgar's ToTiles offsets
            // and extend the last tile by one cell to get the boundary endpoints.
            var from = door.DoorLine.From;
            var to = door.DoorLine.To;
            Vector3Int direction = door.DoorHandler != null ? door.DoorHandler.DirectionVector : door.DoorLine.Direction;
            if (direction == Vector3Int.zero)
            {
                direction = Vector3Int.right;
            }
            Vector3Int offset = Vector3Int.zero;
            if (direction.z < 0)
            {
                offset = new Vector3Int(1, 0, 1);
            }
            else if (direction.x > 0)
            {
                offset = new Vector3Int(0, 0, 1);
            }
            else if (direction.x < 0)
            {
                offset = new Vector3Int(1, 0, 0);
            }
            var t = room.RoomTemplateInstance.transform;
            start = MinimapCoordinates.Project(t.TransformPoint(settings.CellToLocal(from + offset)));
            end = MinimapCoordinates.Project(t.TransformPoint(settings.CellToLocal(to + offset + direction)));
        }

        public bool SetDoorState(DoorInstanceGrid3D door, MinimapDoorState state)
        {
            if (m_PublishedController == null || !TryGetDoorID(door, out int id))
            {
                return false;
            }
            m_PublishedController.SetDoorState(id, state);
            return true;
        }

        public bool SetFocusRoom(RoomInstanceGrid3D room)
        {
            if (m_PublishedController == null || !TryGetRoomID(room, out int id))
            {
                return false;
            }
            m_PublishedController.SetFocusRoom(id);
            return true;
        }

        [Obsolete("Use SetFocusRoom instead.")]
        public bool SetPlayerRoom(RoomInstanceGrid3D room) => SetFocusRoom(room);
    }
}
