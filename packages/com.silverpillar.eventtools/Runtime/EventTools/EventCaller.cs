using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.EventTools
{
    public class EventCaller : SerializedMonoBehaviour
    {
        public enum WhenToAutoCallEvent
        {
            DontAutoCall,
            OnAwake,
            OnStart,
            OnEnable,
            OnUpdate,
            OnFixedUpdate,
            OnLateUpdate,
            OnDisable,
            OnDestroy
        }

        [Title("Auto Call")]
        [SerializeField]
        private WhenToAutoCallEvent m_WhenToAutoCall =
            WhenToAutoCallEvent.DontAutoCall;

        [Title("Block Call")]
        [SerializeField]
        private bool m_BlockCallIfComponentDeactivated;

        [SerializeField]
        private bool m_BlockCallIfGameObjectDeactivated;

        private bool m_ShowPrint =>
            m_BlockCallIfComponentDeactivated ||
            m_BlockCallIfGameObjectDeactivated;

        [SerializeField, ShowIf(nameof(m_ShowPrint))]
        private bool m_PrintWarningIfCalledWhenDeactivated;

        [Title("Number Of Calls per Trigger")]
        [SerializeField]
        private bool m_CallOnce = true;

        [OdinSerialize, ShowInInspector, HideIf(nameof(m_CallOnce))]
        [Tooltip("If null, the event will be called once per trigger.")]
        private ICachedScore m_EventCallNumberPerTrigger;

        [Title("Event")]
        [SerializeField]
        private UnityEvent m_Event;

        [Title("Limit Trigger Number")]
        [SerializeField]
        private bool m_LimitTriggerNumber = false;

        [OdinSerialize, ShowInInspector, ShowIf(nameof(m_LimitTriggerNumber))]
        [Tooltip("Maximum number of accepted triggers. If null, defaults to one.")]
        private ICachedScore m_EventMaxTriggerNumber;

        [Title("On First Trigger")]
        [SerializeField, ShowIf(nameof(m_LimitTriggerNumber))]
        private bool m_CallNormalEventOnFirstTrigger = true;

        [SerializeField, ShowIf(nameof(m_LimitTriggerNumber))]
        private UnityEvent m_OnFirstTrigger;

        [Title("On Last Trigger")]
        [SerializeField, ShowIf(nameof(m_LimitTriggerNumber))]
        private bool m_CallNormalEventOnLastTrigger = true;

        [SerializeField, ShowIf(nameof(m_LimitTriggerNumber))]
        private UnityEvent m_OnLastTrigger;

        private enum LimitSideCases
        {
            CallFirstTriggerNormalEventAndLastTrigger,
            CallFirstTriggerAndNormalEvent,
            CallNormalEventAndLastTrigger,
            CallFirstTriggerOnly,
            CallNormalEventOnly,
            CallLastTriggerOnly
        }
        [Title("Limit Sidecases")]
        [SerializeField, ShowIf(nameof(m_LimitTriggerNumber))]
        private LimitSideCases m_WhatToCallIfLimitIsOne;

        private int m_CallNumberPerTrigger = 1;
        private int m_MaxTriggerNumber = 1;
        private int m_CurrentTriggerNumber;

        private bool m_Initialized;

        private void Awake()
        {
            if (m_WhenToAutoCall == WhenToAutoCallEvent.OnAwake)
            {
                ExecuteEvent();
            }
        }

        private void Start()
        {
            if (m_WhenToAutoCall == WhenToAutoCallEvent.OnStart)
            {
                ExecuteEvent();
            }
        }

        private void OnEnable()
        {
            if (m_WhenToAutoCall == WhenToAutoCallEvent.OnEnable)
            {
                ExecuteEvent();
            }
        }

        private void Update()
        {
            if (m_WhenToAutoCall == WhenToAutoCallEvent.OnUpdate)
            {
                ExecuteEvent();
            }
        }

        private void FixedUpdate()
        {
            if (m_WhenToAutoCall == WhenToAutoCallEvent.OnFixedUpdate)
            {
                ExecuteEvent();
            }
        }

        private void LateUpdate()
        {
            if (m_WhenToAutoCall == WhenToAutoCallEvent.OnLateUpdate)
            {
                ExecuteEvent();
            }
        }

        private void OnDisable()
        {
            if (m_WhenToAutoCall == WhenToAutoCallEvent.OnDisable)
            {
                ExecuteEvent();
            }
        }

        private void OnDestroy()
        {
            if (m_WhenToAutoCall == WhenToAutoCallEvent.OnDestroy)
            {
                ExecuteEvent();
            }
        }

        public void ExecuteEvent()
        {
            if ((m_BlockCallIfComponentDeactivated && !enabled) ||
                (m_BlockCallIfGameObjectDeactivated && !gameObject.activeInHierarchy))
            {
                if (m_PrintWarningIfCalledWhenDeactivated)
                {
                    Debug.LogWarning(
                        $"{nameof(ExecuteEvent)} called in {nameof(EventCaller)} " +
                        $"in GameObject {gameObject.name}, but the component or " +
                        $"GameObject is disabled and execution is blocked.",
                        this);
                }

                return;
            }

            // Fast path when neither feature requires initialization.
            if (m_CallOnce && !m_LimitTriggerNumber)
            {
                m_Event?.Invoke();
                return;
            }

            Initialize();

            if (!m_LimitTriggerNumber)
            {
                InvokeNormalEvent();
                return;
            }

            if (m_CurrentTriggerNumber >= m_MaxTriggerNumber)
            {
                return;
            }

            // Consume the trigger before invoking events to prevent
            // recursive calls from exceeding the trigger limit.
            m_CurrentTriggerNumber++;

            bool isFirstTrigger = m_CurrentTriggerNumber == 1;
            bool isLastTrigger = m_CurrentTriggerNumber == m_MaxTriggerNumber;

            bool callNormalEvent = true ;

            if (isFirstTrigger && isLastTrigger)
            {
                switch (m_WhatToCallIfLimitIsOne)
                {
                    case LimitSideCases.CallFirstTriggerNormalEventAndLastTrigger:
                        
                        break;
                    case LimitSideCases.CallFirstTriggerAndNormalEvent:
                        isLastTrigger = false;
                        break;
                    case LimitSideCases.CallNormalEventAndLastTrigger:
                        isFirstTrigger = false;
                        break;
                    case LimitSideCases.CallFirstTriggerOnly:
                        callNormalEvent = false;
                        isLastTrigger = false;
                        break;
                    case LimitSideCases.CallNormalEventOnly:
                        isLastTrigger = false;
                        isFirstTrigger = false;
                        break;
                    case LimitSideCases.CallLastTriggerOnly:
                        callNormalEvent = false;
                        isFirstTrigger = false;
                        break;
                    default:
                        break;
                }
            }
            else if (isFirstTrigger)
            {
                callNormalEvent = m_CallNormalEventOnFirstTrigger;
            }
            else if (isLastTrigger)
            {
                callNormalEvent = m_CallNormalEventOnLastTrigger;
            }

            if (isFirstTrigger)
            {
                m_OnFirstTrigger?.Invoke();
            }

            if (callNormalEvent)
            {
                InvokeNormalEvent();
            }

            if (isLastTrigger)
            {
                m_OnLastTrigger?.Invoke();
            }
        }

        private void InvokeNormalEvent()
        {
            if (m_CallOnce)
            {
                m_Event?.Invoke();
                return;
            }

            for (int i = 0; i < m_CallNumberPerTrigger; i++)
            {
                m_Event?.Invoke();
            }
        }

        private void Initialize()
        {
            if (m_Initialized)
            {
                return;
            }

            if (!m_CallOnce)
            {
                m_CallNumberPerTrigger =
                    InitializeAndCalculateScore(m_EventCallNumberPerTrigger);
            }

            if (m_LimitTriggerNumber)
            {
                m_MaxTriggerNumber =
                    InitializeAndCalculateScore(m_EventMaxTriggerNumber);
            }

            m_Initialized = true;
        }

        private int InitializeAndCalculateScore(ICachedScore score)
        {
            if (score == null)
            {
                return 1;
            }

            score.SetGameObject(gameObject);

            float value = score.CalculateScore();

            if (float.IsNaN(value) ||
                float.IsInfinity(value) ||
                value <= 0f)
            {
                return 0;
            }

            if (value >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return Mathf.CeilToInt(value);
        }
    }
}