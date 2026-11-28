using MoreMountains.TopDownEngine;
using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    [Serializable]
    public class HealthValueComparison_CachedCondition : ICachedCondition
    {
        private enum WhichHealthValueToCompare
        {
            CurrentHealth,
            MaxHealth
        }

        [Title("References")]
        [SerializeField]
        private SelfType m_WhichHealth;

        [SerializeField, ShowIf(nameof(m_WhichHealth), SelfType.CustomGameObject)]
        private Health m_Health;

        [Title("Comparison")]
        [SerializeField]
        private WhichHealthValueToCompare m_If;

        [SerializeField]
        private FloatComparison.OperationType m_Is;

        [OdinSerialize, ShowInInspector]
        private ICachedScore m_Than;

        private GameObject m_Self;

        public ICachedCondition Clone()
        {
            return new HealthValueComparison_CachedCondition
            {
                m_WhichHealth = m_WhichHealth,
                m_Health = m_Health,
                m_If = m_If,
                m_Is = m_Is,
                m_Than = m_Than?.Clone()
            };
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool IsFulfilled()
        {
            if (m_Health == null || m_Than == null)
            {
                return false;
            }

            float healthValue;

            switch (m_If)
            {
                case WhichHealthValueToCompare.CurrentHealth:
                    healthValue = m_Health.CurrentHealth;
                    break;

                case WhichHealthValueToCompare.MaxHealth:
                    healthValue = m_Health.MaximumHealth;
                    break;

                default:
                    return false;
            }

            return FloatComparison.Compare(
                healthValue,
                m_Is,
                m_Than.CalculateScore());
        }

        public bool SetGameObject(GameObject gameObj)
        {
            m_Self = null;

            if (gameObj == null)
            {
                Debug.LogError(
                    $"[{nameof(HealthValueComparison_CachedCondition)}] " +
                    "Cannot initialize with a null GameObject.");

                return false;
            }

            if (m_WhichHealth == SelfType.ThisGameObject)
            {
                m_Health = gameObj.GetComponent<Health>();
            }

            if (m_Health == null)
            {
                Debug.LogError(
                    $"[{nameof(HealthValueComparison_CachedCondition)}] " +
                    $"Could not resolve a Health component. " +
                    $"Reference type: {m_WhichHealth}.",
                    gameObj);

                return false;
            }

            if (m_Than == null)
            {
                Debug.LogError(
                    $"[{nameof(HealthValueComparison_CachedCondition)}] " +
                    "No comparison score has been assigned.",
                    gameObj);

                return false;
            }

            if (!m_Than.SetGameObject(gameObj))
            {
                Debug.LogError(
                    $"[{nameof(HealthValueComparison_CachedCondition)}] " +
                    "Failed to initialize the comparison score.",
                    gameObj);

                return false;
            }

            m_Self = gameObj;

            return true;
        }
    }
}