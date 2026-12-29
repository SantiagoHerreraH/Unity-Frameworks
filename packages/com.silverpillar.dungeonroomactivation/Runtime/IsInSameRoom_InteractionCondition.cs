using SilverPillar.Core;
using System;
using UnityEngine;

namespace SilverPillar.DungeonRooms
{
    [Serializable]
    public class IsInSameRoom_InteractionCondition : IInteractionCondition
    {
        private GameObject m_Self;

        public IInteractionCondition Clone()
        {
            return new IsInSameRoom_InteractionCondition
            {
                m_Self = m_Self
            };
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool IsFulfilled(GameObject target)
        {
            if (m_Self == null || target == null)
            {
                return false;
            }

            DungeonRoomActivationController controller = DungeonRoomActivationController.Instance;

            if (controller == null)
            {
                return false;
            }

            return controller.AreInSameRoom(m_Self, target);
        }

        public bool SetGameObject(GameObject self)
        {
            m_Self = self;

            return m_Self != null;
        }

    }
}