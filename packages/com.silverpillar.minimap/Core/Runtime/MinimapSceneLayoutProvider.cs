using UnityEngine;

namespace SilverPillar.Minimap
{
    // Independent authored or procedural provider. No Edgar dependency.
    public sealed class MinimapSceneLayoutProvider : MonoBehaviour,IMinimapLayoutProvider
    {
        [SerializeField] private Transform m_RoomRoot;
        [SerializeField] private string m_LayoutKey="Scene";
        [SerializeField] private int m_Seed;
        [SerializeField] private bool m_IncludeInactive=true;
        [SerializeField] private MinimapController m_Controller;
        public MinimapLayoutData BuildLayout()
        {
            var root=m_RoomRoot!=null?m_RoomRoot:transform;
            var layout=new MinimapLayoutData{LayoutKey=m_LayoutKey,Seed=m_Seed};
            foreach(var room in root.GetComponentsInChildren<MinimapRoomDefinition>(m_IncludeInactive))
                layout.Rooms.Add(room.BuildRoom());
            foreach(var door in root.GetComponentsInChildren<MinimapDoorDefinition>(m_IncludeInactive))
                layout.Doors.Add(door.BuildDoor());
            return layout;
        }
        [ContextMenu("Build minimap")]
        public void Publish()
        {
            if(m_Controller==null){Debug.LogError("Assign the minimap controller.",this);return;}
            m_Controller.SetLayout(BuildLayout());
        }
    }
}
