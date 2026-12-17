using UnityEngine;

namespace SilverPillar.Minimap
{
    // Optional bridge for room triggers or existing room systems. No physics required.
    public sealed class MinimapRoomRelay : MonoBehaviour
    {
        [SerializeField] private MinimapController m_Controller;
        [SerializeField] private int m_RoomID;
        public int RoomID=>m_RoomID;
        public void Initialize(MinimapController controller,int id){m_Controller=controller;m_RoomID=id;}
        public void Enter(){if(m_Controller!=null)m_Controller.SetPlayerRoom(m_RoomID);}
        public void Reveal(){if(m_Controller!=null)m_Controller.RevealRoom(m_RoomID);}
        public void Discover(){if(m_Controller!=null)m_Controller.DiscoverRoom(m_RoomID);}
        public void Hide(){if(m_Controller!=null)m_Controller.SetRoomVisibility(m_RoomID,MinimapRoomVisibility.Hidden);}
    }
}
