using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    public class CombatRange : SerializedMonoBehaviour
    {
        private enum RangeOptions
        {
            PermitShortRangeOnly,
            PermitLongRangeOnly,
            PermitBoth
        }

        private enum WhenToCalculateValues
        {
            OnAwake,
            OnStart,
            OnEnable
        }
        [Title("Distance Calculations")]
        [SerializeField, Tooltip("What axes to consider when calculating distance.")]
        private AxisFilter m_DistanceAxisFilter;

        [Title("When To Calculate Values")]
        [SerializeField, Tooltip(
            "When to choose range options and calculate the permitted attack ranges.")]
        private WhenToCalculateValues m_WhenToCalculateValues;

        [Title("Range Options")]
        [SerializeField, ShowInInspector]
        private RangeOptions m_RangeOptions;

        [Title("Short Range")]
        [OdinSerialize, ShowIf(nameof(m_AllowShortRange))]
        [Tooltip("Maximum short-range attack distance.")]
        private ICachedScore m_ShortRange;

        [OdinSerialize, ShowIf(nameof(m_RangeOptions), RangeOptions.PermitBoth)]
        [Tooltip("The distance where short range is preferred over long range. " +
            "If the value is less than short range, said value will be added " +
            "to short range to compute the true threshold.")]
        private ICachedScore m_Threshold;

        [Title("Long Range")]
        [OdinSerialize, ShowIf(nameof(m_AllowLongRange))]
        [Tooltip("The maximum long-range attack distance. If the value is less " +
            "than threshold, said value will be added to threshold to compute " +
            "the true long range.")]
        private ICachedScore m_LongRange;

        [Title("Calculated Values")]
        [ShowInInspector, ReadOnly, ShowIf(nameof(m_AllowShortRange))]
        private float m_MaxShortRangeValue;

        [ShowInInspector, ReadOnly, ShowIf(nameof(m_RangeOptions), RangeOptions.PermitBoth)]
        private float m_ThresholdValue;

        [ShowInInspector, ReadOnly, ShowIf(nameof(m_AllowLongRange))]
        private float m_MaxLongRange;

        private bool m_HasValidShortRange;
        private bool m_HasValidLongRange;

        private bool m_AllowShortRange =>
            m_RangeOptions != RangeOptions.PermitLongRangeOnly;

        private bool m_AllowLongRange =>
            m_RangeOptions != RangeOptions.PermitShortRangeOnly;

        private GameObject m_Target;

        private void Awake()
        {
            if (m_WhenToCalculateValues == WhenToCalculateValues.OnAwake)
                RecalculateValues();
        }

        private void Start()
        {
            if (m_WhenToCalculateValues == WhenToCalculateValues.OnStart)
                RecalculateValues();
        }

        private void OnEnable()
        {
            if (m_WhenToCalculateValues == WhenToCalculateValues.OnEnable)
                RecalculateValues();
        }

        public void RecalculateValues()
        {
            m_MaxShortRangeValue = 0f;
            m_ThresholdValue = 0f;
            m_MaxLongRange = 0f;

            m_HasValidShortRange = false;
            m_HasValidLongRange = false;

            // Calculate short range.
            if (m_AllowShortRange)
            {
                m_HasValidShortRange = TryCalculateValue(
                    m_ShortRange,
                    out m_MaxShortRangeValue);
            }

            // Calculate the threshold.
            if (m_HasValidShortRange)
            {
                m_ThresholdValue = m_MaxShortRangeValue;

                if (m_RangeOptions == RangeOptions.PermitBoth &&
                    TryCalculateValue(m_Threshold, out float threshold))
                {
                    if (threshold < m_MaxShortRangeValue)
                        threshold += m_MaxShortRangeValue;

                    if (IsValidRange(threshold))
                        m_ThresholdValue = threshold;
                }
            }

            // Calculate long range.
            if (m_AllowLongRange &&
                TryCalculateValue(m_LongRange, out float longRange))
            {
                if (m_HasValidShortRange &&
                    longRange < m_ThresholdValue)
                {
                    longRange += m_ThresholdValue;
                }

                if (IsValidRange(longRange))
                {
                    m_MaxLongRange = longRange;
                    m_HasValidLongRange = true;
                }
            }
        }

        private bool TryCalculateValue(
            ICachedScore score,
            out float value)
        {
            value = 0f;

            if (score == null || !score.SetGameObject(gameObject))
                return false;

            float calculatedValue = score.CalculateScore();

            if (!IsValidRange(calculatedValue))
                return false;

            value = calculatedValue;
            return true;
        }

        private static bool IsValidRange(float value)
        {
            return value >= 0f &&
                !float.IsNaN(value) &&
                !float.IsInfinity(value);
        }

        public GameObject GetTarget()
        {
            return m_Target;
        }

        public void NullTarget()
        {
            m_Target = null;
        }

        public void SetTarget(GameObject target)
        {
            m_Target = target;
        }

        public float GetMaxShortRange()
        {
            return m_MaxShortRangeValue;
        }

        public float GetThreshold()
        {
            return m_ThresholdValue;
        }

        public float GetMaxLongRange()
        {
            return m_MaxLongRange;
        }

        public bool IsPermittedToAttackShortRange()
        {
            return m_AllowShortRange;
        }

        public bool IsPermittedToAttackLongRange()
        {
            return m_AllowLongRange;
        }

        public bool IsShortRangePreferred()
        {
            return m_AllowShortRange &&
                m_HasValidShortRange &&
                IsTargetWithinRange(m_ThresholdValue);
        }

        public bool CanAttackShortRange()
        {
            return m_AllowShortRange &&
                m_HasValidShortRange &&
                IsTargetWithinRange(m_MaxShortRangeValue);
        }

        public bool CanAttackLongRange()
        {
            return m_AllowLongRange &&
                m_HasValidLongRange &&
                IsTargetWithinRange(m_MaxLongRange) &&
                !IsShortRangePreferred();
        }

        private bool IsTargetWithinRange(float range)
        {
            if (m_Target == null)
                return false;

            Vector3 position = transform.position;
            Vector3 targetPosition = m_Target.transform.position;

            

            double sqrDistance = AxisFilterTools.CalculateSquareDistance(m_DistanceAxisFilter, position, targetPosition);
            double sqrRange = (double)range * range;

            return sqrDistance <= sqrRange;
        }
    }
}