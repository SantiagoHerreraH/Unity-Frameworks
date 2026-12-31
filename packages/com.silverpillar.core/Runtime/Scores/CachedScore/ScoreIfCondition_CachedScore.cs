using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class ScoreIfCondition_CachedScore : ICachedScore
    {
        [OdinSerialize, ShowInInspector]
        private ICachedCondition m_Condition;

        [SerializeField]
        private ICachedScore m_ScoreIfFalse;

        [SerializeField]
        private ICachedScore m_ScoreIfTrue;

        public ScoreIfCondition_CachedScore() { }
        public ScoreIfCondition_CachedScore(ScoreIfCondition_CachedScore other)
        {
            m_Condition = other.m_Condition.Clone();
            m_ScoreIfFalse = other.m_ScoreIfFalse.Clone();
            m_ScoreIfTrue = other.m_ScoreIfTrue.Clone();
        }

        public float CalculateScore()
        {
            if (m_Condition.IsFulfilled())
            {
                return m_ScoreIfTrue.CalculateScore();
            }

            return m_ScoreIfFalse.CalculateScore();
        }

        public ICachedScore Clone()
        {
            return new ScoreIfCondition_CachedScore(this);
        }

        public GameObject GetGameObject()
        {
            return m_Condition.GetGameObject();
        }

        public bool SetGameObject(GameObject self)
        {
            bool allGood = true;
            allGood &= m_ScoreIfFalse.SetGameObject(self);
            allGood &= m_ScoreIfTrue.SetGameObject(self);
            allGood &= m_Condition.SetGameObject(self);
            return allGood;
        }
    }
}
