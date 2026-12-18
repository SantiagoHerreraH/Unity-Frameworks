using UnityEngine;

namespace SilverPillar.Minimap
{
    public sealed class MinimapDoorRelay : MonoBehaviour
    {
        [SerializeField]
        private MinimapController m_Controller;
        private bool m_Initialized;
        private MinimapController Controller => m_Controller != null || m_Initialized
            ? m_Controller
            : MinimapController.ActiveController;
        [SerializeField]
        private int m_DoorID;
        public void Initialize(MinimapController controller, int id)
        {
            m_Controller = controller;
            m_Initialized = true;
            m_DoorID = id;
        }

        public void Open() => SetState(MinimapDoorState.Open);
        public void Close() => SetState(MinimapDoorState.Closed);
        public void Lock() => SetState(MinimapDoorState.Locked);
        public void Hide() => SetState(MinimapDoorState.Hidden);
        public void SetState(MinimapDoorState state)
        {
            var controller = Controller;
            if (controller != null)
            {
                controller.SetDoorState(m_DoorID, state);
            }
        }
    }
}
