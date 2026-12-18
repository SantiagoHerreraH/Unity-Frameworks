using UnityEngine;

namespace SilverPillar.Minimap
{
    // Optional bridge for room triggers or existing room systems. No physics required.
    public sealed class MinimapRoomRelay : MonoBehaviour
    {
        private bool m_Initialized;
        private MinimapController Controller = MinimapController.ActiveController;
        [SerializeField]
        private int m_RoomID;
        public int RoomID => m_RoomID;
        public void Initialize(int id)
        {
            m_Initialized = true;
            m_RoomID = id;
        }

        public void Enter()
        {
            var controller = Controller;
            if (controller != null)
            {
                controller.SetFocusRoom(m_RoomID);
            }
        }

        public void Reveal()
        {
            var controller = Controller;
            if (controller != null)
            {
                controller.RevealRoom(m_RoomID);
            }
        }

        public void Discover()
        {
            var controller = Controller;
            if (controller != null)
            {
                controller.DiscoverRoom(m_RoomID);
            }
        }

        public void Hide()
        {
            var controller = Controller;
            if (controller != null)
            {
                controller.SetRoomVisibility(m_RoomID, MinimapRoomVisibility.Hidden);
            }
        }
    }
}
