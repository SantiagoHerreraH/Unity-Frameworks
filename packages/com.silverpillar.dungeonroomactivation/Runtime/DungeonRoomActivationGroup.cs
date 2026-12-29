using UnityEngine;

namespace SilverPillar.DungeonRooms
{
    public enum DungeonRoomGroupPolicy
    {
        FollowController,
        CurrentRoomOnly,
        OnceVisited,
        AlwaysActive
    }

    /// <summary>
    /// Explicit opt-in group. Put this on a child container, never the room root.
    /// Its children may be spawned at runtime without additional registration.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DungeonRoomActivationGroup : MonoBehaviour
    {
        [Tooltip(
        "Determines when this group of GameObjects is active.\n\n" +
        "Follow Controller: Follows the activation mode configured in the DungeonRoomActivationController.\n\n" +
        "Current Room Only: Active only while the focus occupies this room, regardless of the controller's activation mode.\n\n" +
        "Once Visited: Remains active after the focus visits this room, until the visited room history is reset.\n\n" +
        "Always Active: Remains active regardless of the current room, exploration state or controller's activation mode."
        )]
        [SerializeField]
        private DungeonRoomGroupPolicy m_Policy = DungeonRoomGroupPolicy.FollowController;

        public DungeonRoomGroupPolicy Policy => m_Policy;

        public void SetPolicy(DungeonRoomGroupPolicy policy)
        {
            m_Policy = policy;
        }
    }
}
