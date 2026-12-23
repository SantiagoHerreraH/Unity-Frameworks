using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class ValuesOfGameObjectCalculator<T> : IValue<T>
    {
        private enum WhenToCalculateGameObject
        {
            OnSetGameObject,
            OnSetValue
        }

        [SerializeField]
        private WhenToCalculateGameObject m_WhenToCalculateGameObject;

        [OdinSerialize, ShowInInspector]
        private IGameObjectCalculator m_GameObjectCalculator;

        [OdinSerialize, ShowInInspector]
        private List<IValue<T>> m_Values;

        [NonSerialized]
        private GameObject m_Self;

        [NonSerialized]
        private GameObject m_CalculatedGameObject;

        [NonSerialized]
        private List<IValue<T>> m_BoundValues;

        [NonSerialized]
        private bool m_AllValuesBound;

        public IValue<T> Clone()
        {
            return new ValuesOfGameObjectCalculator<T>
            {
                m_WhenToCalculateGameObject = m_WhenToCalculateGameObject,
                m_GameObjectCalculator = IsMissing(m_GameObjectCalculator)
                    ? null
                    : m_GameObjectCalculator.Clone(),
                m_Values = m_Values == null
                    ? null
                    : (List<IValue<T>>)SerializationUtility.CreateCopy(m_Values)
            };
        }

        public T Get()
        {
            if (m_Self == null ||
                m_CalculatedGameObject == null ||
                m_BoundValues == null)
            {
                return default;
            }

            // This wrapper broadcasts writes, but Get() returns a single value.
            for (int i = 0; i < m_BoundValues.Count; i++)
            {
                IValue<T> value = m_BoundValues[i];

                if (!IsMissing(value))
                {
                    return value.Get();
                }
            }

            return default;
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool Set(T value)
        {
            if (m_Self == null)
            {
                return false;
            }

            if (m_WhenToCalculateGameObject == WhenToCalculateGameObject.OnSetValue)
            {
                CalculateAndBindGameObject();
            }

            if (m_CalculatedGameObject == null ||
                m_BoundValues == null ||
                m_BoundValues.Count == 0)
            {
                return false;
            }

            bool allGood = m_AllValuesBound;

            for (int i = 0; i < m_BoundValues.Count; i++)
            {
                IValue<T> targetValue = m_BoundValues[i];

                if (IsMissing(targetValue))
                {
                    allGood = false;
                    continue;
                }

                allGood &= targetValue.Set(value);
            }

            return allGood;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            // Clear previous runtime bindings so a failed reassignment
            // cannot continue modifying the previous target.
            m_Self = null;
            ClearValueBindings();

            if (gameObj == null ||
                IsMissing(m_GameObjectCalculator) ||
                m_Values == null ||
                m_Values.Count == 0)
            {
                return false;
            }

            if (!m_GameObjectCalculator.SetGameObject(gameObj))
            {
                return false;
            }

            m_Self = gameObj;

            switch (m_WhenToCalculateGameObject)
            {
                case WhenToCalculateGameObject.OnSetGameObject:
                    return CalculateAndBindGameObject();

                case WhenToCalculateGameObject.OnSetValue:
                    return true;

                default:
                    m_Self = null;
                    return false;
            }
        }

        private bool CalculateAndBindGameObject()
        {
            ClearValueBindings();

            if (m_Self == null ||
                IsMissing(m_GameObjectCalculator) ||
                m_Values == null ||
                m_Values.Count == 0)
            {
                return false;
            }

            m_CalculatedGameObject = m_GameObjectCalculator.CalculateGameObject();

            if (m_CalculatedGameObject == null)
            {
                return false;
            }

            m_BoundValues ??= new List<IValue<T>>(m_Values.Count);

            bool allGood = true;

            for (int i = 0; i < m_Values.Count; i++)
            {
                IValue<T> value = m_Values[i];

                if (IsMissing(value) ||
                    !value.SetGameObject(m_CalculatedGameObject))
                {
                    allGood = false;
                    continue;
                }

                m_BoundValues.Add(value);
            }

            m_AllValuesBound = allGood;
            return allGood;
        }

        private void ClearValueBindings()
        {
            m_CalculatedGameObject = null;
            m_AllValuesBound = false;
            m_BoundValues?.Clear();
        }

        private static bool IsMissing(object value)
        {
            return value == null ||
                   (value is UnityEngine.Object unityObject &&
                    unityObject == null);
        }
    }
}
