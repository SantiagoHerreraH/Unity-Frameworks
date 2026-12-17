using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    public class IntRounding
    {
        public enum HowToRoundVariable
        {
            Floor,
            Ceil,
            StandardMathRounding
        }

        public static int Round(HowToRoundVariable howToRoundVariable, float value)
        {
            switch (howToRoundVariable)
            {
                case HowToRoundVariable.Floor:
                    return Mathf.FloorToInt(value);

                case HowToRoundVariable.Ceil:
                    return Mathf.CeilToInt(value);

                case HowToRoundVariable.StandardMathRounding:
                    return Mathf.RoundToInt(value);

                default:
                    return (int)value;
            }
        }
    }
    

    [Serializable]
    public class IntCachedScore : ICachedScore
    {

        [OdinSerialize, ShowInInspector]
        private ICachedScore m_Score;

        [SerializeField]
        private IntRounding.HowToRoundVariable m_HowToRoundVariable;

        public bool SetGameObject(GameObject gameObj)
        {
            return m_Score.SetGameObject(gameObj);
        }

        public GameObject GetGameObject()
        {
            return m_Score.GetGameObject();
        }

        public float CalculateScore()
        {
            return CalculateScoreAsInt();   
        }

        public int CalculateScoreAsInt()
        {
            if (m_Score == null) return 0;

            float rawScore = m_Score.CalculateScore();

            return IntRounding.Round(m_HowToRoundVariable, rawScore);
            
        }

        public ICachedScore Clone()
        {
            return new IntCachedScore
            {
                m_Score = m_Score?.Clone(),
                m_HowToRoundVariable = m_HowToRoundVariable
            };
        }
    }
}
