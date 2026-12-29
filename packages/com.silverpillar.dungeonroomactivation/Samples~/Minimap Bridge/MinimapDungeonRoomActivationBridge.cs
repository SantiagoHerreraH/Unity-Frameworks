using System.Collections.Generic;
using SilverPillar.Minimap;
using UnityEngine;

namespace SilverPillar.DungeonRooms.Minimap
{
    /// <summary>
    /// Optional bridge for the focus-based SilverPillar.Minimap package.
    /// Reuses its current-room detection; no second positional tracker runs.
    /// </summary>
    [DefaultExecutionOrder(90)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DungeonRoomActivationController))]
    public sealed class MinimapDungeonRoomActivationBridge : MonoBehaviour
    {
        [SerializeField]
        private DungeonRoomActivationController m_ActivationController;

        [Tooltip("Leave empty to follow the runtime-active MinimapController.")]
        [SerializeField]
        private MinimapController m_MinimapController;

        private readonly Dictionary<int, DungeonRoom> m_RoomsByID = new Dictionary<int, DungeonRoom>();
        private MinimapController m_BoundController;
        private bool m_RebuildMap;
        private bool m_Sync;

        private void OnEnable()
        {
            if (m_ActivationController == null)
            {
                m_ActivationController = GetComponent<DungeonRoomActivationController>();
            }

            m_ActivationController.RoomsChanged.AddListener(OnRoomsChanged);
            m_ActivationController.SetExternalRoom(null, null);
            MinimapController.ActiveControllerChanged += OnActiveControllerChanged;
            Bind(m_MinimapController != null ? m_MinimapController : MinimapController.ActiveController);
        }

        private void OnDisable()
        {
            MinimapController.ActiveControllerChanged -= OnActiveControllerChanged;
            Bind(null);

            if (m_ActivationController != null)
            {
                m_ActivationController.RoomsChanged.RemoveListener(OnRoomsChanged);
                m_ActivationController.UseRegisteredFocus();
                m_ActivationController.ClearCurrentRoom();
            }
        }

        private void OnActiveControllerChanged(MinimapController controller)
        {
            Bind(m_MinimapController != null ? m_MinimapController : controller);
        }

        private void Bind(MinimapController controller)
        {
            if (m_BoundController != null)
            {
                m_BoundController.LayoutChanged.RemoveListener(OnLayoutChanged);
                m_BoundController.FocusRoomChanged.RemoveListener(OnFocusRoomChanged);
                m_BoundController.FocusChanged.RemoveListener(OnFocusChanged);
            }

            m_BoundController = controller;
            if (m_BoundController != null)
            {
                m_BoundController.LayoutChanged.AddListener(OnLayoutChanged);
                m_BoundController.FocusRoomChanged.AddListener(OnFocusRoomChanged);
                m_BoundController.FocusChanged.AddListener(OnFocusChanged);
            }

            m_RebuildMap = true;
            m_Sync = true;
        }

        private void OnLayoutChanged()
        {
            // Edgar's minimap adapter initializes its room relays immediately AFTER
            // publishing the layout. Wait until LateUpdate before reading relay IDs.
            m_RebuildMap = true;
            m_Sync = true;
        }

        private void OnFocusRoomChanged(int roomID)
        {
            m_Sync = true;
        }

        private void OnFocusChanged(Transform focus)
        {
            m_Sync = true;
        }

        private void OnRoomsChanged()
        {
            // The controller just installed new room roots. Sync before it computes activation.
            m_RebuildMap = true;
            m_Sync = true;
            Sync();
        }

        private void LateUpdate()
        {
            if (m_Sync)
            {
                Sync();
            }
        }

        private void Sync()
        {
            if (!isActiveAndEnabled || m_ActivationController == null)
            {
                return;
            }

            m_Sync = false;
            if (m_RebuildMap)
            {
                m_RebuildMap = false;
                m_RoomsByID.Clear();
                if (m_BoundController != null && m_BoundController.HasLayout)
                {
                    foreach (DungeonRoom room in m_ActivationController.Rooms)
                    {
                        if (room != null && room.TryGetComponent(out MinimapRoomRelay relay))
                        {
                            if (m_RoomsByID.ContainsKey(relay.RoomID))
                            {
                                Debug.LogWarning($"Duplicate minimap room ID {relay.RoomID}. Check room relays.", room);
                                continue;
                            }

                            m_RoomsByID.Add(relay.RoomID, room);
                        }
                    }
                }
            }

            DungeonRoom current = null;
            Transform focus = null;
            if (m_BoundController != null)
            {
                focus = m_BoundController.Focus;
                if (m_BoundController.HasLayout && m_BoundController.FocusRoomID != MinimapController.NoRoom)
                {
                    m_RoomsByID.TryGetValue(m_BoundController.FocusRoomID, out current);
                }
            }

            m_ActivationController.SetExternalRoom(current, focus);
        }
    }
}
