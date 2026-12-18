using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Minimap
{
    public enum MinimapMarkerVisibility
    {
        Always,
        WhenRoomDiscovered,
        WhenRoomExplored,
        WhenWithinRange,
        ManuallyControlled
    }
    public enum MinimapMarkerFloorMode
    {
        Automatic,
        Explicit,
        AllFloors
    }
    [DisallowMultipleComponent]
    public sealed class MinimapMarker : MonoBehaviour
    {
        private MinimapController m_Controller;
        [SerializeField]
        private Transform m_Target;
        [SerializeField]
        private Sprite m_Icon;
        [SerializeField]
        private Color m_Color = UnityEngine.Color.white;
        [SerializeField]
        private Vector2 m_Size = new Vector2(18, 18);
        [SerializeField]
        private MinimapMarkerVisibility m_Visibility = MinimapMarkerVisibility.WhenRoomExplored;
        [SerializeField]
        private MinimapMarkerFloorMode m_FloorMode = MinimapMarkerFloorMode.Automatic;
        [SerializeField]
        private int m_Floor;
        [SerializeField]
        private bool m_UseExplicitRoom;
        [SerializeField]
        private int m_RoomID;
        [SerializeField]
        private bool m_IsStatic;
        [SerializeField, Min(0)]
        private float m_UpdatesPerSecond = 15;
        [SerializeField, Min(0)]
        private float m_Range = 15;
        [SerializeField]
        private int m_Priority;
        [SerializeField]
        private bool m_FollowRotation;
        [SerializeField]
        private bool m_ClampToEdge;
        [SerializeField]
        private bool m_Visible = true;
        internal static readonly List<MinimapMarker> Active = new List<MinimapMarker>();
        internal static event Action<MinimapMarker> Registered, Unregistered, Changed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            Active.Clear();
            Registered = null;
            Unregistered = null;
            Changed = null;
        }

        public MinimapController Controller => m_Controller != null ? m_Controller : MinimapController.ActiveController;
        public Transform Target => m_Target != null ? m_Target : transform;
        public Sprite Icon => m_Icon;
        public Color Color => m_Color;
        public Vector2 Size => m_Size;
        public MinimapMarkerVisibility Visibility => m_Visibility;
        public MinimapMarkerFloorMode FloorMode => m_FloorMode;
        public int Floor => m_Floor;
        public int? ExplicitRoom => m_UseExplicitRoom && m_RoomID >= 0 ? (int?)m_RoomID : null;
        public bool IsStatic => m_IsStatic;
        public float UpdatesPerSecond => m_UpdatesPerSecond;
        public float Range => m_Range;
        public int Priority => m_Priority;
        public bool FollowRotation => m_FollowRotation;
        public bool ClampToEdge => m_ClampToEdge;
        public bool Visible => m_Visible;
        private void OnEnable()
        {
            if (!Active.Contains(this))
            {
                Active.Add(this);
                Registered?.Invoke(this);
            }
        }

        private void OnDisable()
        {
            if (Active.Remove(this))
            {
                Unregistered?.Invoke(this);
            }
        }

        public void SetVisible(bool visible)
        {
            if (m_Visible == visible)
            {
                return;
            }
            m_Visible = visible;
            NotifyChanged();
        }

        public void SetIcon(Sprite icon, Color color)
        {
            m_Icon = icon;
            m_Color = color;
            NotifyChanged();
        }

        public void SetController(MinimapController controller)
        {
            m_Controller = controller;
            NotifyChanged();
        }

        public void SetTarget(Transform target)
        {
            m_Target = target;
            NotifyChanged();
        }

        public void SetRoom(int? id)
        {
            m_UseExplicitRoom = id.HasValue && id.Value >= 0;
            m_RoomID = m_UseExplicitRoom ? id.Value : MinimapController.NoRoom;
            NotifyChanged();
        }

        public void SetFloor(MinimapMarkerFloorMode mode, int floor = 0)
        {
            m_FloorMode = mode;
            m_Floor = floor;
            NotifyChanged();
        }

        public void SetPriority(int priority)
        {
            m_Priority = priority;
            NotifyChanged();
        }

        public void NotifyChanged()
        {
            if (isActiveAndEnabled)
            {
                Changed?.Invoke(this);
            }
        }

        private void OnValidate()
        {
            m_Size = Vector2.Max(Vector2.one, m_Size);
            if (Application.isPlaying)
            {
                NotifyChanged();
            }
        }
    }
}
