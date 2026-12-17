using UnityEngine;

namespace SilverPillar.Minimap
{
    public sealed class MinimapDoorRelay : MonoBehaviour
    {
        [SerializeField] private MinimapController m_Controller;
        [SerializeField] private int m_DoorID;
        public void Initialize(MinimapController controller,int id){m_Controller=controller;m_DoorID=id;}
        public void Open()=>SetState(MinimapDoorState.Open);
        public void Close()=>SetState(MinimapDoorState.Closed);
        public void Lock()=>SetState(MinimapDoorState.Locked);
        public void Hide()=>SetState(MinimapDoorState.Hidden);
        public void SetState(MinimapDoorState state){if(m_Controller!=null)m_Controller.SetDoorState(m_DoorID,state);}
    }
}
