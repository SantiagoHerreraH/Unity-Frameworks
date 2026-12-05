using SilverPillar.Core;
using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.State
{
    [Serializable]
    public class HasState_CachedCondition : ICachedCondition
    {
        [Title("Data")]
        [SerializeField] private SelfType m_WhichStateMachine;
        [SerializeField, ShowIf(nameof(m_WhichStateMachine), SelfType.CustomGameObject)] private StateMachine m_StateMachine;

        [Title("State")]
        [SerializeField]
        private StateTag m_StateTag;

        [Title("Debug")]
        [SerializeField]
        private bool m_LogErrorIfNoStateMachine;

        private GameObject m_Self;

        public ICachedCondition Clone()
        {
            var clone = new HasState_CachedCondition
            {
                m_WhichStateMachine = m_WhichStateMachine,
                m_StateMachine = m_StateMachine,
                m_StateTag = m_StateTag,
                m_LogErrorIfNoStateMachine = m_LogErrorIfNoStateMachine,
                m_Self = m_Self
            };

            return clone;
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            m_Self = gameObj;

            if (m_Self == null)
            {
                Debug.LogError(
                    $"{nameof(HasState_CachedCondition)} " +
                    "could not initialize because the provided GameObject is null.");
                return false;
            }

            if (m_WhichStateMachine == SelfType.ThisGameObject)
            {
                m_StateMachine = m_Self.GetComponent<StateMachine>();
            }

            if (m_StateMachine == null)
            {
                if (m_LogErrorIfNoStateMachine)
                {
                    string sourceDetail = m_WhichStateMachine == SelfType.ThisGameObject
                        ? $"no {nameof(StateMachine)} component was found on '{m_Self.name}'."
                        : $"no custom {nameof(StateMachine)} was assigned on '{m_Self.name}'.";

                    Debug.LogError(
                        $"{nameof(HasState_CachedCondition)} could not initialize because {sourceDetail}",
                        m_Self);
                }
                return false;
            }

            return true;
        }

        public bool IsFulfilled()
        {
            string targetName = m_Self != null ? $"'{m_Self.name}'" : "a null GameObject";

            if (m_StateMachine == null)
            {
                if (m_LogErrorIfNoStateMachine)
                {
                    Debug.LogError(
                        $"{nameof(HasState_CachedCondition)} on {targetName} " +
                        $"could not evaluate its condition because its {nameof(StateMachine)} reference is missing.",
                        m_Self);
                }
                return false;
            }
            else if (m_StateTag == null)
            {
                Debug.LogError(
                    $"{nameof(HasState_CachedCondition)} on {targetName} " +
                    $"could not evaluate its condition because no {nameof(StateTag)} has been assigned.",
                    m_Self);
                return false;
            }

            return m_StateMachine.HasState(m_StateTag);
        }
    }
}
