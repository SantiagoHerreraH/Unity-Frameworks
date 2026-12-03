using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class InteractionGroup : IInteraction
    {
        [OdinSerialize, ShowInInspector]
        private List<IInteraction> m_Interactions = new List<IInteraction>();

        private GameObject m_Self;

        public InteractionGroup()
        {
        }

        public InteractionGroup(InteractionGroup other)
        {
            m_Self = other.m_Self;

            if (other.m_Interactions != null)
            {
                m_Interactions = new List<IInteraction>(other.m_Interactions.Count);
                foreach (var interaction in other.m_Interactions)
                {
                    m_Interactions.Add(interaction?.Clone());
                }
            }
        }

        public IInteraction Clone()
        {
            return new InteractionGroup(this);
        }

        public GameObject GetSelf()
        {
            return m_Self;
        }

        public void Interact(GameObject target)
        {
            if (m_Interactions == null)
            {
                Debug.LogError($"[{nameof(InteractionGroup)}] Interactions list is null.", m_Self);
                return;
            }

            for (int i = 0; i < m_Interactions.Count; i++)
            {
                if (m_Interactions[i] == null)
                {
                    Debug.LogError($"[{nameof(InteractionGroup)}] Interaction at index {i} is null.", m_Self);
                    continue;
                }

                m_Interactions[i].Interact(target);
            }
        }

        public bool SetSelf(GameObject self)
        {
            if (self == null)
            {
                Debug.LogError($"[{nameof(InteractionGroup)}] Cannot set self because {nameof(self)} is null.");
                return false;
            }

            m_Self = self;

            if (m_Interactions == null)
            {
                Debug.LogError($"[{nameof(InteractionGroup)}] Interactions list is null on {m_Self.name}.", m_Self);
                return false;
            }

            bool allSucceeded = true;

            for (int i = 0; i < m_Interactions.Count; i++)
            {
                if (m_Interactions[i] == null)
                {
                    Debug.LogError($"[{nameof(InteractionGroup)}] Interaction at index {i} is null on {m_Self.name}.", m_Self);
                    allSucceeded = false;
                    continue;
                }

                if (!m_Interactions[i].SetSelf(self))
                {
                    allSucceeded = false;
                }
            }

            return allSucceeded;
        }
    }
}
