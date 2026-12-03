using MoreMountains.TopDownEngine;
using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    [Serializable]
    public class HealthPercentageComparison_CachedCondition : ICachedCondition
    {
        private enum PercentageType
        {
            OutOfOne,
            OutOfAHundred
        }

        [Title("References")]
        [SerializeField]
        private SelfType m_WhichHealth;

        [SerializeField, ShowIf(nameof(m_WhichHealth), SelfType.CustomGameObject)]
        private Health m_Health;

        [Title("Comparison")]

        [SerializeField]
        private PercentageType m_IfCurrentHealth;

        [SerializeField]
        private FloatComparison.OperationType m_Is;

        [OdinSerialize, ShowInInspector]
        private ICachedScore m_Than;

        private GameObject m_Self;

        public ICachedCondition Clone()
        {
            return new HealthPercentageComparison_CachedCondition
            {
                m_WhichHealth = m_WhichHealth,
                m_Health = m_Health,
                m_IfCurrentHealth = m_IfCurrentHealth,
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

            float healthValue = m_Health.MaximumHealth == 0 ? 0 : m_Health.CurrentHealth/ m_Health.MaximumHealth;

            if (m_IfCurrentHealth == PercentageType.OutOfAHundred)
            {
                healthValue *= 100;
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