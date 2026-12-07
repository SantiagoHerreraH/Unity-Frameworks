using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Core
{
    public class CachedGameActionExecuter : SerializedMonoBehaviour
    {
        [Serializable]
        public struct ActionData
        {
            [OdinSerialize, ShowInInspector]
            public ICachedGameAction GameAction;

            [HideInInspector]
            public int PriorityNumber;

            public ActionData(ICachedGameAction action, int priority = 0)
            {
                GameAction = action;
                PriorityNumber = priority;
            }
        }

        public enum WhenToAutoCallActions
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

        [Title("Auto Call Settings")]
        [SerializeField]
        private WhenToAutoCallActions m_WhenToAutoCallActions = WhenToAutoCallActions.DontAutoCall;

        private bool m_ShowUseIntervals => 
            m_WhenToAutoCallActions == WhenToAutoCallActions.OnUpdate ||
            m_WhenToAutoCallActions == WhenToAutoCallActions.OnFixedUpdate ||
            m_WhenToAutoCallActions == WhenToAutoCallActions.OnLateUpdate;

        private bool m_ShowInterval => m_ShowUseIntervals && m_UseIntervals;

        [SerializeField, ShowIf(nameof(m_ShowUseIntervals))]
        private bool m_UseIntervals = false;
        [OdinSerialize, ShowInInspector, ShowIf(nameof(m_ShowInterval))]
        private ICachedScore m_Interval;
        [SerializeField, Tooltip("Whether to call when timer is zero, or wait for current time to reach the interval."), ShowIf(nameof(m_ShowInterval))]
        private bool m_CallOnTimeZero = true;
        private float m_CurrentInterval = 0;
        private float m_CurrentTime = 0;


        [Title("Block Call Settings")]
        [SerializeField]
        private bool m_BlockCallIfGameObjectDeactivated;
        [SerializeField]
        private bool m_BlockCallIfComponentIsDisabled;

        private bool m_ShowIfPrint => m_BlockCallIfGameObjectDeactivated || m_BlockCallIfComponentIsDisabled;
        [SerializeField, ShowIf(nameof(m_ShowIfPrint))]
        private bool m_PrintIfCallBlocked;
        private bool m_ShowLogType => m_ShowIfPrint && m_PrintIfCallBlocked;
        [SerializeField, ShowIf(nameof(m_ShowLogType))]
        private LogType m_LogType;

        [Title("Debug")]
        [SerializeField]
        private bool m_DrawDebug = false;

        [Title("Actions")]
        [SerializeField]
        private SelfType m_ExecuteOnWho;

        [SerializeField, ShowIf(nameof(m_ExecuteOnWho), SelfType.CustomGameObject), Tooltip("If this is null will get self")]
        private GameObject m_ChosenGameObject;

        [OdinSerialize, ShowInInspector]
        private List<ActionData> m_Actions = new List<ActionData>();

        public List<ActionData> Actions => m_Actions;

        private bool m_Initialized = false;

        private void Awake()
        {
            Initialize();

            if (m_WhenToAutoCallActions == WhenToAutoCallActions.OnAwake)
                Execute();
        }

        private void Start()
        {
            if (m_WhenToAutoCallActions == WhenToAutoCallActions.OnStart)
                Execute();
        }

        private void OnEnable()
        {
            if (m_WhenToAutoCallActions == WhenToAutoCallActions.OnEnable)
                Execute();
        }

        private void OnDisable()
        {
            if (m_WhenToAutoCallActions == WhenToAutoCallActions.OnDisable)
                Execute();
        }

        private void OnDestroy()
        {
            if (m_WhenToAutoCallActions == WhenToAutoCallActions.OnDestroy)
                Execute();
        }

        private void Update()
        {
            if (m_WhenToAutoCallActions == WhenToAutoCallActions.OnUpdate)
            {
                if (m_UseIntervals)
                {
                    Initialize();
                    m_CurrentTime += Time.deltaTime;
                    if (m_CurrentTime >= m_CurrentInterval)
                    {
                        m_CurrentInterval = m_Interval.CalculateScore();
                        m_CurrentTime = 0;
                        Execute();
                    }

                }
                else
                {
                    Execute();
                }
            }
        }

        private void FixedUpdate()
        {
            if (m_WhenToAutoCallActions == WhenToAutoCallActions.OnFixedUpdate)
            {
                if (m_UseIntervals)
                {
                    Initialize();
                    m_CurrentTime += Time.fixedDeltaTime;
                    if (m_CurrentTime >= m_CurrentInterval)
                    {
                        m_CurrentInterval = m_Interval.CalculateScore();
                        m_CurrentTime = 0;
                        Execute();
                    }

                }
                else
                {
                    Execute();
                }
            }
        }

        private void LateUpdate()
        {
            if (m_WhenToAutoCallActions == WhenToAutoCallActions.OnLateUpdate)
            {
                if (m_UseIntervals)
                {
                    Initialize();
                    m_CurrentTime += Time.deltaTime;
                    if (m_CurrentTime >= m_CurrentInterval)
                    {
                        m_CurrentInterval = m_Interval.CalculateScore();
                        m_CurrentTime = 0;
                        Execute();
                    }

                }
                else
                {
                    Execute();
                }
            }
        }

        private void OnDrawGizmos()
        {
            if (!m_DrawDebug)
            {
                return;
            }

            if (m_Actions == null || m_Actions.Count == 0)
            {
                return;
            }

            if (m_ExecuteOnWho == SelfType.ThisGameObject || m_ChosenGameObject == null)
                m_ChosenGameObject = gameObject;

            foreach (var item in m_Actions)
            {
                var debugDraw = item.GameAction as IDebugDraw;

                if (debugDraw != null)
                {
                    if (item.GameAction.SetGameObject(m_ChosenGameObject))
                    {
                        debugDraw.DebugDraw(WhereToDraw.OnDrawGizmos);
                    }
                }
            }
        }
        private void Initialize()
        {
            if (m_Initialized)
                return;

            if (m_ExecuteOnWho == SelfType.ThisGameObject || m_ChosenGameObject == null)
                m_ChosenGameObject = gameObject;

            SortActionsByPriority();

            SetGameObject(m_ChosenGameObject);

            if (m_UseIntervals)
            {
                m_Interval.SetGameObject(m_ChosenGameObject);

                if (m_CallOnTimeZero)
                {
                    m_CurrentInterval = m_Interval.CalculateScore();
                }
            }

            m_Initialized = true;
        }

        public void SetGameObject(GameObject gameObj)
        {
            m_ChosenGameObject = gameObj;

            bool allGood = m_ChosenGameObject != null;

            for (int i = 0; i < m_Actions.Count; i++)
            {
                if (m_Actions[i].GameAction != null)
                    allGood &= m_Actions[i].GameAction.SetGameObject(m_ChosenGameObject);
                else
                    allGood = false;
            }

            if (!allGood)
            {
                string gameObjName = gameObj != null ? gameObj.name : "NULL";
                Debug.LogError($"Problem setting {gameObjName} Gameobject in {nameof(CachedGameActionExecuter)} component found in {gameObject.name} game object.");
            }
        }

        public GameObject GetGameObject()
        {
            return m_ChosenGameObject;
        }

        public void AddGameAction(ICachedGameAction gameAction, int priorityNumber = 0)
        {
            if (gameAction == null)
                return;

            Initialize();

            gameAction.SetGameObject(m_ChosenGameObject);

            m_Actions.Add(new ActionData(gameAction, priorityNumber));
            SortActionsByPriority();
        }

        public void RemoveGameAction(ICachedGameAction gameAction)
        {
            if (gameAction == null)
                return;

            m_Actions.RemoveAll(x => x.GameAction == gameAction);
        }

        public void ClearGameActions()
        {
            m_Actions.Clear();
        }

        public ICachedGameAction CloneGameAction(ICachedGameAction gameAction, int priorityNumber = 0)
        {
            if (gameAction == null)
                return null;

            Initialize();

            ICachedGameAction clone = gameAction.Clone();

            if (clone == null)
                return null;

            clone.SetGameObject(m_ChosenGameObject);

            m_Actions.Add(new ActionData(clone, priorityNumber));
            SortActionsByPriority();

            return clone;
        }

        [Button, Title("Manual Execution")]
        public void Execute()
        {
            if ((m_BlockCallIfGameObjectDeactivated && !gameObject.activeInHierarchy) || 
                (m_BlockCallIfComponentIsDisabled && !enabled))
            {
                if (m_PrintIfCallBlocked)
                {
                    DebugTools.Log($"Call Blocked in component {nameof(CachedGameActionExecuter)} because gameobject {gameObject.name} is disabled.", m_LogType);
                }

                return;
            }

            Initialize();

            SortActionsByPriority();

            for (int i = 0; i < m_Actions.Count; i++)
            {
                m_Actions[i].GameAction?.Execute();
            }
        }

        public void Execute(GameObject gameObject)
        {
            m_ExecuteOnWho = SelfType.CustomGameObject;
            SetGameObject(gameObject);
            Execute();
        }

        private void SortActionsByPriority()
        {
            m_Actions.Sort((a, b) => a.PriorityNumber.CompareTo(b.PriorityNumber));
        }
    }
}