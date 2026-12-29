using System;
using System.Collections.Generic;
using global::Edgar.Unity;
using UnityEngine;

namespace SilverPillar.DungeonRooms.Edgar
{
    /// <summary>
    /// Converts the Grid3D output into the standalone room graph.
    /// Place this after geometry, NavMesh baking, and other custom post-processing.
    /// </summary>
    [RequireComponent(typeof(DungeonGeneratorGrid3D))]
    [DisallowMultipleComponent]
    public sealed class EdgarGrid3DRoomActivationPostProcess : DungeonGeneratorPostProcessingComponentGrid3D
    {
        [SerializeField]
        private DungeonRoomActivationController m_Controller;
        [SerializeField]
        private bool m_RegisterAutomatically = true;

        [Header("Generated Room Detection")]
        [SerializeField, Min(0)]
        private float m_BelowRoom = 0.5f;
        [SerializeField, Min(0.01f)]
        private float m_AboveRoom = 3f;

        public DungeonGeneratorLevelGrid3D LatestLevel { get; private set; }

        public override void Run(DungeonGeneratorLevelGrid3D level)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            LatestLevel = level;
            if (m_RegisterAutomatically)
            {
                RegisterGeneratedLevel(level);
            }
        }

        public void SetController(DungeonRoomActivationController controller)
        {
            m_Controller = controller;
        }

        /// <summary>
        /// Register after any asynchronous bake or generation pipeline has finished.
        /// </summary>
        public void RegisterLatestLevel()
        {
            if (LatestLevel == null)
            {
                Debug.LogWarning("No Grid3D level is available to register.", this);
                return;
            }

            RegisterGeneratedLevel(LatestLevel);
        }

        public void RegisterGeneratedLevel(DungeonGeneratorLevelGrid3D level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            LatestLevel = level;
            DungeonRoomActivationController controller = m_Controller != null
                ? m_Controller
                : GetComponent<DungeonRoomActivationController>();

            if (controller == null)
            {
                Debug.LogError("Assign a DungeonRoomActivationController or put it on the generator GameObject.", this);
                return;
            }

            if (level.RootGameObject == null || level.GeneratorSettings == null)
            {
                Debug.LogError("The generated Grid3D level or generator settings are missing.", this);
                return;
            }

            var mapping = new Dictionary<RoomInstanceGrid3D, DungeonRoom>();
            var rooms = new List<DungeonRoom>(level.RoomInstances.Count);

            foreach (RoomInstanceGrid3D instance in level.RoomInstances)
            {
                if (instance == null || instance.RoomTemplateInstance == null || mapping.ContainsKey(instance))
                {
                    continue;
                }

                GameObject root = instance.RoomTemplateInstance;
                DungeonRoom room = root.GetComponent<DungeonRoom>();
                if (room == null)
                {
                    room = root.AddComponent<DungeonRoom>();
                }

                room.SetIsCorridor(instance.IsCorridor);
                if (!room.OverrideGeneratedVolume)
                {
                    room.SetLocalPolygon(GetLocalOutline(instance, level.GeneratorSettings),
                        -Mathf.Max(0, m_BelowRoom), Mathf.Max(0.01f, m_AboveRoom));
                }

                mapping.Add(instance, room);
                rooms.Add(room);
            }

            var neighbours = new List<DungeonRoom>();
            foreach (var pair in mapping)
            {
                neighbours.Clear();
                List<DoorInstanceGrid3D> doors = pair.Key.Doors;
                if (doors != null)
                {
                    foreach (DoorInstanceGrid3D door in doors)
                    {
                        if (door != null && door.ConnectedRoomInstance != null &&
                            mapping.TryGetValue(door.ConnectedRoomInstance, out DungeonRoom connected))
                        {
                            neighbours.Add(connected);
                        }
                    }
                }

                pair.Value.SetNeighbours(neighbours);
            }

            // Queued replacement: the controller applies the new graph in LateUpdate.
            // Old graph and visited state are released automatically.
            controller.SetRooms(rooms);
        }

        /// <summary>
        /// Edgar stores the outline after solver rotation and translation, in grid units.
        /// Recover the original room-local outline before converting to local Unity units.
        /// </summary>
        public static Vector2[] GetLocalOutline(RoomInstanceGrid3D room, GeneratorSettingsGrid3D settings)
        {
            var corners = room.OutlinePolygon.GetCornerPoints();
            Transform instance = room.RoomTemplateInstance.transform;

            Quaternion prefabRotation = room.RoomTemplatePrefab != null
                ? room.RoomTemplatePrefab.transform.rotation
                : Quaternion.identity;
            float relativeYaw = (Quaternion.Inverse(prefabRotation) * instance.localRotation).eulerAngles.y;
            float solverYaw = Mathf.Round(relativeYaw / 90f) * 90f;
            Quaternion inverse = Quaternion.Euler(0, -solverYaw, 0);

            var result = new Vector2[corners.Count];
            for (int i = 0; i < corners.Count; i++)
            {
                var point = corners[i];
                Vector3 grid = inverse * new Vector3(point.x - room.Position.x, 0, point.y - room.Position.z);
                Vector3 local = settings.CellToLocal(new Vector3(Mathf.Round(grid.x), 0, Mathf.Round(grid.z)));
                result[i] = new Vector2(local.x, local.z);
            }

            return result;
        }
    }
}
