using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class HasInteraction_CachedCondition : ICachedCondition
    {
        private enum QueryType
        {
            HasInteraction,
            HasActiveInteraction
        }

        [Title("Interaction Machine")]
        [SerializeField]
        private SelfType m_WhichInteractionMachine;

        [SerializeField, ShowIf(nameof(m_WhichInteractionMachine), SelfType.CustomGameObject)]
        private InteractionMachine m_InteractionMachine;

        [Title("Interaction")]
        [SerializeField]
        private QueryType m_QueryType;

        [SerializeField]
        private InteractionName m_InteractionName;

        [Title("Side Cases")]
        [SerializeField]
        private bool m_ReturnValueIfNoInteractionMachine;

        [Title("Debug")]
        [SerializeField]
        private bool m_LogIfNoInteractionMachine;

        [SerializeField, ShowIf(nameof(m_LogIfNoInteractionMachine))]
        private LogType m_LogType;

        private GameObject m_Self;

        public ICachedCondition Clone()
        {
            return new HasInteraction_CachedCondition
            {
                m_WhichInteractionMachine = m_WhichInteractionMachine,
                m_InteractionMachine = m_InteractionMachine,
                m_QueryType = m_QueryType,
                m_InteractionName = m_InteractionName,
                m_ReturnValueIfNoInteractionMachine = m_ReturnValueIfNoInteractionMachine,
                m_LogIfNoInteractionMachine = m_LogIfNoInteractionMachine,
                m_LogType = m_LogType,
                m_Self = m_Self
            };
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool IsFulfilled()
        {
            if (m_InteractionName == null)
            {
                Debug.LogError($"[{nameof(HasInteraction_CachedCondition)}] InteractionName is null.", m_Self);
                return false;
            }

            if (m_InteractionMachine == null)
            {
                if (m_LogIfNoInteractionMachine)
                {
                    DebugTools.Log($"[{nameof(HasInteraction_CachedCondition)}] InteractionMachine is missing on {(m_Self != null ? m_Self.name : "null")}.", m_LogType);
                }

                return m_ReturnValueIfNoInteractionMachine;
            }

            switch (m_QueryType)
            {
                case QueryType.HasInteraction:
                    return m_InteractionMachine.HasInteraction(m_InteractionName);

                case QueryType.HasActiveInteraction:
                    return m_InteractionMachine.HasActiveInteraction(m_InteractionName);

                default:
                    return false;
            }
        }

        public bool SetGameObject(GameObject gameObj)
        {
            if (gameObj == null)
            {
                Debug.LogError($"[{nameof(HasInteraction_CachedCondition)}] Cannot set GameObject because {nameof(gameObj)} is null.");
                return false;
            }

            m_Self = gameObj;

            if (m_WhichInteractionMachine == SelfType.ThisGameObject)
            {
                m_InteractionMachine = gameObj.GetComponent<InteractionMachine>();
            }

            if (m_InteractionMachine == null)
            {
                Debug.LogError($"[{nameof(HasInteraction_CachedCondition)}] InteractionMachine is missing on {m_Self.name} ({m_WhichInteractionMachine}).", m_Self);
            }

            return m_InteractionMachine != null;
        }
    }
}
