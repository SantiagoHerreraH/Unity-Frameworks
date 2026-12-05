using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class Probability_CachedCondition : ICachedCondition
    {
        private enum ProbabilityOf
        {
            OfReturningTrue,
            OfReturningFalse
        }

        private enum RandomType
        {
            RandomController,
            UnityRandom
        }

        [Title("Settings")]

        [SerializeField]
        private RandomType m_RandomType;

        [SerializeField]
        private ProbabilityOf m_ProbabilityOfWhat;

        [OdinSerialize, ShowInInspector, Tooltip("From 0 to 100")]
        private ICachedScore m_Percentage;


        [Title("Debug")]
        [SerializeField]
        private bool m_PrintResult;

        private GameObject m_Self;

        public ICachedCondition Clone()
        {
            return new Probability_CachedCondition
            {
                m_ProbabilityOfWhat = m_ProbabilityOfWhat,
                m_Percentage = m_Percentage?.Clone(),
                m_Self = m_Self
            };
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool IsFulfilled()
        {
            if (m_Percentage == null)
            {
                Debug.LogError(
                    $"{nameof(Probability_InteractionCondition)} " +
                    "could not evaluate its condition because " +
                    "no percentage score has been assigned.",
                    m_Self);

                return false;
            }

            float percentage = m_Percentage.CalculateScore();

            bool roll;

            if (percentage <= 0f)
            {
                roll = false;
            }
            else if (percentage >= 100f)
            {
                roll = true;
            }
            else
            {
                switch (m_RandomType)
                {
                    case RandomType.RandomController:
                        roll = (RandomController.Instance.GetRandomFloat() * 100f) < percentage;
                        break;
                    case RandomType.UnityRandom:
                        roll = (UnityEngine.Random.value * 100f) < percentage;
                        break;
                    default:
                        roll = false;
                        break;
                }

            }

            bool finalResult = m_ProbabilityOfWhat == ProbabilityOf.OfReturningTrue
            ? roll
            : !roll;

            if (m_PrintResult)
            {
                string targetName = m_Self != null ? m_Self.name : "null";
                Debug.Log($"{nameof(Probability_CachedCondition)} in {targetName} returned {(finalResult ? "TRUE" : "FALSE")}", m_Self);
            }

            return finalResult;
        }

        public bool SetGameObject(GameObject self)
        {
            m_Self = self;

            if (self == null)
            {
                Debug.LogError(
                    $"{nameof(Probability_InteractionCondition)} " +
                    "could not initialize because the provided " +
                    "GameObject is null.");

                return false;
            }

            if (m_Percentage == null)
            {
                Debug.LogError(
                    $"{nameof(Probability_InteractionCondition)} " +
                    $"on '{self.name}' could not initialize because " +
                    "no percentage score has been assigned.",
                    self);

                return false;
            }

            return m_Percentage.SetGameObject(self);
        }
    }
}