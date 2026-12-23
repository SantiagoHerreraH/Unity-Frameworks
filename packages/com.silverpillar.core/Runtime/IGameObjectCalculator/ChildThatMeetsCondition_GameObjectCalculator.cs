using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class ChildThatMeetsCondition_GameObjectCalculator : IGameObjectCalculator
    {
        private enum WhetToRetrieveChild
        {
            OnSetGameObject,
            OnCalculateGameObject
        }

        [InfoBox("Child from self.")]
        [SerializeField]
        private WhetToRetrieveChild m_WhetToRetrieveChild;

        [OdinSerialize, ShowInInspector]
        private ICachedCondition m_Condition;

        [NonSerialized]
        private GameObject m_Self;

        [NonSerialized]
        private GameObject m_CachedChild;

        public GameObject CalculateGameObject()
        {
            if (m_Self == null)
            {
                return null;
            }

            switch (m_WhetToRetrieveChild)
            {
                case WhetToRetrieveChild.OnSetGameObject:
                    return m_CachedChild != null ? m_CachedChild : null;

                case WhetToRetrieveChild.OnCalculateGameObject:
                    return FindChildThatMeetsCondition();

                default:
                    return null;
            }
        }

        public IGameObjectCalculator Clone()
        {
            return new ChildThatMeetsCondition_GameObjectCalculator
            {
                m_WhetToRetrieveChild = m_WhetToRetrieveChild,
                m_Condition = HasCondition() ? m_Condition.Clone() : null,
                m_Self = m_Self,
                m_CachedChild = m_CachedChild,
            };
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObject)
        {
            m_Self = null;
            m_CachedChild = null;

            if (gameObject == null || !HasCondition())
            {
                return false;
            }

            m_Self = gameObject;

            switch (m_WhetToRetrieveChild)
            {
                case WhetToRetrieveChild.OnSetGameObject:
                    m_CachedChild = FindChildThatMeetsCondition();
                    return m_CachedChild != null;

                case WhetToRetrieveChild.OnCalculateGameObject:
                    return true;

                default:
                    m_Self = null;
                    return false;
            }
        }

        private GameObject FindChildThatMeetsCondition()
        {
            if (m_Self == null || !HasCondition())
            {
                return null;
            }

            Transform parent = m_Self.transform;

            for (int i = 0; i < parent.childCount; i++)
            {
                GameObject child = parent.GetChild(i).gameObject;

                if (!m_Condition.SetGameObject(child))
                {
                    continue;
                }

                if (m_Condition.IsFulfilled() && child != null)
                {
                    return child;
                }
            }

            return null;
        }

        private bool HasCondition()
        {
            return m_Condition != null &&
                   (!(m_Condition is UnityEngine.Object unityObject) ||
                    unityObject != null);
        }
    }
}
