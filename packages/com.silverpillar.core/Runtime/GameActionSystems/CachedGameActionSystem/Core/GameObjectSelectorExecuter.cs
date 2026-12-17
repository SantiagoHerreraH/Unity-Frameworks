using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using static SilverPillar.Core.GameObjectSelectorExecuter;

namespace SilverPillar.Core
{
    [Serializable]
    public class Execution
    {
        public enum WhatToTriggerFirst
        {
            Event,
            Action
        }

        [Title("Trigger Settings")]
        [SerializeField]
        private WhatToTriggerFirst m_WhatToTriggerFirst;

        [Title("Event")]
        [SerializeField]
        private UnityEvent<GameObject> m_EventOnCurrent;

        [Title("Actions")]
        [OdinSerialize, ShowInInspector]
        private ICachedGameAction m_ActionOnCurrent;

        [Title("Debug")]
        [SerializeField]
        private bool m_LogWarningIfActionCouldntBeTriggered;

        public void Trigger(GameObject current, UnityEngine.Object context = null)
        {
            bool callAction = false;
            if (m_ActionOnCurrent != null)
            {
                if (m_ActionOnCurrent.SetGameObject(current))
                {
                    callAction = true;
                }
                else if (m_LogWarningIfActionCouldntBeTriggered)
                {
                    string targetName = current != null ? current.name : "null";
                    string contextName = context != null ? context.name : nameof(Execution);
                    Debug.LogWarning($"[{nameof(GameObjectSelectorExecuter)}] Could not set target GameObject '{targetName}' on action '{m_ActionOnCurrent.GetType().Name}' in '{contextName}'.", context);
                }
            }

            switch (m_WhatToTriggerFirst)
            {
                case WhatToTriggerFirst.Event:
                    m_EventOnCurrent?.Invoke(current);

                    if (callAction)
                    {
                        m_ActionOnCurrent?.Execute();
                    }
                    break;

                case WhatToTriggerFirst.Action:
                    if (callAction)
                    {
                        m_ActionOnCurrent?.Execute();
                    }

                    m_EventOnCurrent?.Invoke(current);
                    break;

                default:
                    break;
            }
        }
    }
    public class GameObjectSelectorExecuter : SerializedMonoBehaviour
    {
        private enum WhenToAutoRetrieve
        {
            OnAwake,
            OnEnable,
            OnStart,
            OnBeforeSelect
        }

        [Title("Selector")]
        [SerializeField]
        private bool m_OnlySelectedObjectsAreActive;
        [SerializeField]
        private WhenToAutoRetrieve m_WhenToAutoRetrieveChildGameObjectsForSelection;

        private List<GameObject> m_GameObjects;
        private GameObject m_CurrentGameObject;

        [SerializeField, Min(-1), Tooltip("-1 means no default selection")]
        private int m_DefaultSelection = -1;


        [Title("Select")]
        [OdinSerialize, ShowInInspector]
        private Execution m_OnSelection;

        [Title("Execute")]
        [OdinSerialize, ShowInInspector]
        private Execution m_OnExecute;

        [Title("Debug")]
        [SerializeField]
        private bool m_LogWarningsIfTryToSelectOutOfBounds;

        private void Awake()
        {
            if (m_WhenToAutoRetrieveChildGameObjectsForSelection == WhenToAutoRetrieve.OnAwake)
            {
                RetrieveChildGameObjects();
                TrySelectDefault();
            }
        }

        private void OnEnable()
        {
            if (m_WhenToAutoRetrieveChildGameObjectsForSelection == WhenToAutoRetrieve.OnEnable)
            {
                RetrieveChildGameObjects();
                TrySelectDefault();
            }
        }

        private void Start()
        {
            if (m_WhenToAutoRetrieveChildGameObjectsForSelection == WhenToAutoRetrieve.OnStart)
            {
                RetrieveChildGameObjects();
                TrySelectDefault();
            }
            else if (m_WhenToAutoRetrieveChildGameObjectsForSelection == WhenToAutoRetrieve.OnBeforeSelect && m_CurrentGameObject == null)
            {
                TrySelectDefault();
            }
        }

        private void TrySelectDefault()
        {
            if (m_DefaultSelection >= 0)
            {
                SelectCurrentIndex(m_DefaultSelection);
            }
        }

        [Button]
        public void RetrieveChildGameObjects()
        {
            if (m_GameObjects == null)
            {
                m_GameObjects = new List<GameObject>(transform.childCount);
            }
            else
            {
                m_GameObjects.Clear();
            }

            for (int i = 0; i < transform.childCount; i++)
            {
                m_GameObjects.Add(transform.GetChild(i).gameObject);
            }
        }

        public void SelectCurrentIndex(int index)
        {
            if (m_WhenToAutoRetrieveChildGameObjectsForSelection == WhenToAutoRetrieve.OnBeforeSelect)
            {
                RetrieveChildGameObjects();
            }

            if (m_GameObjects == null || m_GameObjects.Count == 0)
            {
                if (m_LogWarningsIfTryToSelectOutOfBounds)
                {
                    Debug.LogWarning($"[{nameof(GameObjectSelectorExecuter)}] Cannot select index {index} on '{name}': GameObjects list is null or empty.", this);
                }

                return;
            }
            else if (index >= m_GameObjects.Count)
            {
                if (m_LogWarningsIfTryToSelectOutOfBounds)
                {
                    Debug.LogWarning($"[{nameof(GameObjectSelectorExecuter)}] Cannot select index {index} on '{name}': Index is out of bounds (GameObjects count: {m_GameObjects.Count}).", this);
                }

                return;
            }
            else if (index < 0)
            {
                if (m_LogWarningsIfTryToSelectOutOfBounds)
                {
                    Debug.LogWarning($"[{nameof(GameObjectSelectorExecuter)}] Cannot select index {index} on '{name}': Index cannot be negative.", this);
                }

                return;
            }

            m_CurrentGameObject = m_GameObjects[index];

            if (m_OnlySelectedObjectsAreActive)
            {
                for (int i = 0; i < m_GameObjects.Count; i++)
                {
                    if (m_GameObjects[i] != null)
                    {
                        m_GameObjects[i].SetActive(i == index);
                    }
                }
            }

            m_OnSelection?.Trigger(m_CurrentGameObject, this);
        }

        public void SelectCurrentNumber(int number)
        {
            SelectCurrentIndex(number - 1);
        }

        public void TriggerCurrent()
        {
            if (m_CurrentGameObject == null)
            {
                if (m_LogWarningsIfTryToSelectOutOfBounds)
                {
                    Debug.LogWarning($"[{nameof(GameObjectSelectorExecuter)}] Cannot trigger current on '{name}': No GameObject is currently selected.", this);
                }

                return;
            }

            m_OnExecute?.Trigger(m_CurrentGameObject, this);
        }
    }
}
