using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class ConditionalCachedGameActions : ICachedGameAction
    {
        [Serializable]
        private struct ConditionData
        {
            [OdinSerialize, ShowInInspector, Tooltip("If null, will return true")]
            public ICachedCondition Condition;
            [OdinSerialize, ShowInInspector]
            public ICachedGameAction Action;
        }

        public enum ExecutionType
        {
            ExecuteOnlyFirstToReturnTrue,
            ExecuteAllIfTrue
        }

        public enum QueryOrder
        {
            TopToBottom,
            BottomToTop,
            AlternateDirection,
            Random
        }

        [Title("Settings")]
        [SerializeField]
        private QueryOrder m_QueryOrder;

        [SerializeField, ShowIf(nameof(m_QueryOrder), QueryOrder.Random)]
        [Range(0, 1)]
        [Tooltip("0 always starts from the top. 1 always starts from the bottom.")]
        private float m_StartTopToStartBottomPercentage;

        [SerializeField]
        private ExecutionType m_ExecutionType;

        [Title("Conditions")]
        [OdinSerialize, ShowInInspector]
        private List<ConditionData> m_Conditions = new List<ConditionData>();

        [OdinSerialize, ShowInInspector]
        [Tooltip("Will be executed if all else return false.")]
        private ICachedGameAction m_ElseAction;

        private GameObject m_Self;

        private bool m_NextQueryStartsFromBottom = false;

        public ConditionalCachedGameActions() { }

        public ConditionalCachedGameActions(ConditionalCachedGameActions other)
        {
            m_QueryOrder = other.m_QueryOrder;
            m_StartTopToStartBottomPercentage = other.m_StartTopToStartBottomPercentage;
            m_ExecutionType = other.m_ExecutionType;
            m_NextQueryStartsFromBottom = other.m_NextQueryStartsFromBottom;
            m_Self = other.m_Self;

            if (other.m_Conditions != null)
            {
                m_Conditions = new List<ConditionData>(other.m_Conditions.Count);
                for (int i = 0; i < other.m_Conditions.Count; i++)
                {
                    m_Conditions.Add(new ConditionData
                    {
                        Condition = other.m_Conditions[i].Condition?.Clone(),
                        Action = other.m_Conditions[i].Action?.Clone()
                    });
                }
            }

            m_ElseAction = other.m_ElseAction?.Clone();
        }

        public ICachedGameAction Clone()
        {
            return new ConditionalCachedGameActions(this);
        }

        public void Execute()
        {
            bool anyConditionFulfilled = false;

            if (m_Conditions != null && m_Conditions.Count > 0)
            {
                bool startFromBottom = ShouldStartFromBottom();
                int count = m_Conditions.Count;

                for (int i = 0; i < count; i++)
                {
                    int index = startFromBottom ? (count - 1 - i) : i;
                    ConditionData data = m_Conditions[index];

                    bool isFulfilled = data.Condition == null || data.Condition.IsFulfilled();

                    if (isFulfilled)
                    {
                        anyConditionFulfilled = true;
                        data.Action?.Execute();

                        if (m_ExecutionType == ExecutionType.ExecuteOnlyFirstToReturnTrue)
                        {
                            break;
                        }
                    }
                }
            }

            if (!anyConditionFulfilled && m_ElseAction != null)
            {
                m_ElseAction.Execute();
            }
        }

        private bool ShouldStartFromBottom()
        {
            switch (m_QueryOrder)
            {
                case QueryOrder.TopToBottom:
                    return false;

                case QueryOrder.BottomToTop:
                    return true;

                case QueryOrder.AlternateDirection:
                    bool current = m_NextQueryStartsFromBottom;
                    m_NextQueryStartsFromBottom = !m_NextQueryStartsFromBottom;
                    return current;

                case QueryOrder.Random:
                    return UnityEngine.Random.value < m_StartTopToStartBottomPercentage;

                default:
                    return false;
            }
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            if (gameObj == null)
            {
                Debug.LogError($"[{nameof(ConditionalCachedGameActions)}] Cannot set GameObject because {nameof(gameObj)} is null.");
                return false;
            }

            m_Self = gameObj;
            bool allGood = true;

            if (m_Conditions != null)
            {
                for (int i = 0; i < m_Conditions.Count; i++)
                {
                    ConditionData data = m_Conditions[i];

                    if (data.Condition != null && !data.Condition.SetGameObject(gameObj))
                    {
                        Debug.LogError($"[{nameof(ConditionalCachedGameActions)}] Condition at index {i} failed to set GameObject on {m_Self.name}.", m_Self);
                        allGood = false;
                    }

                    if (data.Action != null)
                    {
                        if (!data.Action.SetGameObject(gameObj))
                        {
                            Debug.LogError($"[{nameof(ConditionalCachedGameActions)}] Action at index {i} failed to set GameObject on {m_Self.name}.", m_Self);
                            allGood = false;
                        }
                    }
                    else
                    {
                        Debug.LogError($"[{nameof(ConditionalCachedGameActions)}] Action at index {i} is null on {m_Self.name}.", m_Self);
                        allGood = false;
                    }
                }
            }

            if (m_ElseAction != null && !m_ElseAction.SetGameObject(gameObj))
            {
                Debug.LogError($"[{nameof(ConditionalCachedGameActions)}] ElseAction failed to set GameObject on {m_Self.name}.", m_Self);
                allGood = false;
            }

            return allGood;
        }
    }
}
