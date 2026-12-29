using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using SilverPillar.Core;
using Sirenix.OdinInspector;
using System;
using Sirenix.Serialization;

namespace SilverPillar.Variables
{
    public class ComplexVariableController : SerializedMonoBehaviour, IVariableController
    {
        [Serializable]
        public struct CachedScoreAndScore
        {
            [OdinSerialize, ShowInInspector]
            private ICachedScore m_ScoreCalculator;
            private float? m_CachedScore;

            public bool SetGameObject(GameObject gameObj)
            {
                return m_ScoreCalculator.SetGameObject(gameObj);
            }

            public float GetCalculatedScore()
            {
                if (m_CachedScore == null)
                {
                    m_CachedScore = m_ScoreCalculator.CalculateScore();
                }

                return m_CachedScore.Value;
            }

            public float CalculateScore()
            {
                m_CachedScore = m_ScoreCalculator.CalculateScore();

                return m_CachedScore.Value;
            }
            
        }
        [OdinSerialize, ShowInInspector]
        private Dictionary<Variable, CachedScoreAndScore> m_Variable_To_Value = new();

        private bool m_Initialized = false;

        private void Awake()
        {
            CheckInitialized();
        }

        public float GetCalculatedValue(Variable variable)
        {
            CheckInitialized();

            if (m_Variable_To_Value.ContainsKey(variable))
            {
                return m_Variable_To_Value[variable].GetCalculatedScore();
            }

            return 0;
        }

        private void CheckInitialized()
        {
            if (!m_Initialized)
            {
                Initialize();
                m_Initialized = true;
            }
        }

        private void Initialize()
        {
            foreach (var item in m_Variable_To_Value)
            {
                item.Value.SetGameObject(gameObject);
            }
        }

        public bool HasVariable(Variable variable)
        {
            return m_Variable_To_Value.ContainsKey(variable);
        }

        public float CalculateValue(Variable variable)
        {
            CheckInitialized();

            if (m_Variable_To_Value.ContainsKey(variable))
            {
                return m_Variable_To_Value[variable].CalculateScore();
            }

            return 0;
        }
    }
}
