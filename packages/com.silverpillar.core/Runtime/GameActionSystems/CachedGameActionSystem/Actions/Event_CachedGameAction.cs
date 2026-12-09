using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Core
{
    [Serializable]
    public class Event_CachedGameAction : ICachedGameAction
    {
        private enum GameObjectToForward
        {
            Self,
            Custom,
            GameObjectCalculator
        }

        [Title("Forward")]
        [SerializeField]
        private bool m_ForwardGameObjectInEvent;

        [SerializeField, ShowIf(nameof(m_ForwardGameObjectInEvent))]
        private GameObjectToForward m_GameObjectToForward;

        [SerializeField, ShowIf(nameof(m_ShowCustom))]
        private GameObject m_Custom;

        [OdinSerialize, ShowInInspector, ShowIf(nameof(m_UseCalculator))]
        private IGameObjectCalculator m_GameObjectCalculator;

        private bool m_ShowCustom =>
            m_ForwardGameObjectInEvent &&
            m_GameObjectToForward == GameObjectToForward.Custom;

        private bool m_UseCalculator =>
            m_ForwardGameObjectInEvent &&
            m_GameObjectToForward == GameObjectToForward.GameObjectCalculator;

        private GameObject m_Self;

        [Title("Event")]
        [SerializeField, HideIf(nameof(m_ForwardGameObjectInEvent))]
        private UnityEvent m_Event;

        [SerializeField, ShowIf(nameof(m_ForwardGameObjectInEvent))]
        private UnityEvent<GameObject> m_EventWithGameObjectInput;

        public ICachedGameAction Clone()
        {
            return new Event_CachedGameAction
            {
                m_ForwardGameObjectInEvent = m_ForwardGameObjectInEvent,
                m_GameObjectToForward = m_GameObjectToForward,
                m_Custom = m_Custom,
                m_GameObjectCalculator = m_GameObjectCalculator?.Clone(),

                m_Event = m_Event,
                m_EventWithGameObjectInput = m_EventWithGameObjectInput
            };
        }

        public void Execute()
        {
            if (!m_ForwardGameObjectInEvent)
            {
                m_Event?.Invoke();
                return;
            }

            GameObject gameObjectToForward;

            switch (m_GameObjectToForward)
            {
                case GameObjectToForward.Self:
                    gameObjectToForward = m_Self;
                    break;

                case GameObjectToForward.Custom:
                    gameObjectToForward = m_Custom;
                    break;

                case GameObjectToForward.GameObjectCalculator:
                    gameObjectToForward =
                        m_GameObjectCalculator?.CalculateGameObject();
                    break;

                default:
                    return;
            }

            m_EventWithGameObjectInput?.Invoke(gameObjectToForward);
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            m_Self = gameObj;

            if (m_UseCalculator)
            {
                return m_GameObjectCalculator != null &&
                       m_GameObjectCalculator.SetGameObject(gameObj);
            }

            return true;
        }
    }
}