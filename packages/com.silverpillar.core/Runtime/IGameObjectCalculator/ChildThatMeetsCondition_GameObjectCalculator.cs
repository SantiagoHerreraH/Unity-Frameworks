using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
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

        [SerializeField, Min(0), Tooltip("1 means to just search for the children, 2 children and grandchildren, etc. 0 is to search the full children hierarchy")]
        private int m_SearchDepth = 0;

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
                m_SearchDepth = m_SearchDepth,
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

            int maxDepth = m_SearchDepth <= 0 ? int.MaxValue : m_SearchDepth;
            Queue<Transform> pendingParents = null;

            // Check direct children first, without allocating a queue
            // unless there are deeper descendants to search.
            GameObject match = FindMatchingDirectChild(
                m_Self.transform,
                maxDepth > 1,
                ref pendingParents);

            if (match != null || pendingParents == null)
            {
                return match;
            }

            int depth = 2;

            while (pendingParents.Count > 0)
            {
                int parentCount = pendingParents.Count;
                bool searchDeeper = depth < maxDepth;

                // Finish the entire current depth before searching the next.
                for (int i = 0; i < parentCount; i++)
                {
                    Transform parent = pendingParents.Dequeue();

                    match = FindMatchingDirectChild(
                        parent,
                        searchDeeper,
                        ref pendingParents);

                    if (match != null)
                    {
                        return match;
                    }
                }

                depth++;
            }

            return null;
        }

        private GameObject FindMatchingDirectChild(
            Transform parent,
            bool searchDeeper,
            ref Queue<Transform> pendingParents)
        {
            if (parent == null)
            {
                return null;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform childTransform = parent.GetChild(i);
                GameObject child = childTransform.gameObject;

                if (m_Condition.SetGameObject(child) &&
                    m_Condition.IsFulfilled() &&
                    child != null)
                {
                    return child;
                }

                // A failed condition does not prevent searching its descendants.
                if (searchDeeper &&
                    childTransform != null &&
                    childTransform.childCount > 0)
                {
                    if (pendingParents == null)
                    {
                        pendingParents = new Queue<Transform>();
                    }

                    pendingParents.Enqueue(childTransform);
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
