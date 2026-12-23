using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    public class CombatRangeChooser : SerializedMonoBehaviour
    {
        private enum HowToCalculateMaxLongRange
        {
            GetFromLongRangeValue,
            AddLongRangeValueToShortRange
        }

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

        [Title("When To Calculate Values")]
        [SerializeField, Tooltip("When to choose range options and calculate the permitted attack ranges.")]
        private WhenToCalculateValues m_WhenToCalculateValues;

        [Title("Range Options")]
        [OdinSerialize, ShowInInspector]
        private ChooseSingleValue<RangeOptions> m_RangeOptions = new();

        [Title("Short Range")]
        [OdinSerialize, ShowInInspector]
        [Tooltip("Maximum short-range attack distance. Also used when long range is calculated by adding to short range.")]
        private ICachedScore m_MaxShortRange;

        [Title("Long Range Calculation Options")]
        [OdinSerialize, ShowInInspector]
        private ChooseSingleValue<HowToCalculateMaxLongRange> m_HowToCalculateMaxLongRange = new();

        [Title("Long Range")]
        [OdinSerialize, ShowInInspector]
        [Tooltip("The absolute maximum long-range attack distance.")]
        private ICachedScore m_LongRangeValueToBeSet;

        [OdinSerialize, ShowInInspector]
        [Tooltip("The amount to add to the maximum short-range distance when calculating long range.")]
        private ICachedScore m_LongRangeValueToBeAdded;

        private float m_MaxShortRangeValue;
        private float m_MaxLongRange;

        private bool m_AllowShortRange;
        private bool m_AllowLongRange;
        private bool m_HasValidShortRange;
        private bool m_HasValidLongRange;

        private GameObject m_Target;

        // Bind each score and chooser only when it is first needed, or if
        // its configured instance changes. Recalculation does not reset
        // their internal choosing lifecycles.
        private ChooseSingleValue<RangeOptions> m_InitializedRangeOptions;
        private ChooseSingleValue<HowToCalculateMaxLongRange> m_InitializedLongRangeCalculation;
        private ICachedScore m_InitializedShortRangeScore;
        private ICachedScore m_InitializedLongRangeSetScore;
        private ICachedScore m_InitializedLongRangeAddedScore;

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
            // Clear previous results so a failed calculation cannot leave
            // an outdated permission or attack distance active.
            m_AllowShortRange = false;
            m_AllowLongRange = false;
            m_HasValidShortRange = false;
            m_HasValidLongRange = false;
            m_MaxShortRangeValue = 0f;
            m_MaxLongRange = 0f;

            if (!TryChooseValue(
                    m_RangeOptions,
                    ref m_InitializedRangeOptions,
                    nameof(m_RangeOptions),
                    out RangeOptions rangeOptions))
            {
                return;
            }

            switch (rangeOptions)
            {
                case RangeOptions.PermitShortRangeOnly:
                    m_AllowShortRange = true;
                    break;

                case RangeOptions.PermitLongRangeOnly:
                    m_AllowLongRange = true;
                    break;

                case RangeOptions.PermitBoth:
                    m_AllowShortRange = true;
                    m_AllowLongRange = true;
                    break;

                default:
                    Debug.LogError(
                        $"[{nameof(CombatRangeChooser)}] Invalid range option on {gameObject.name}.",
                        this);
                    return;
            }

            HowToCalculateMaxLongRange longRangeCalculation = default;
            bool hasLongRangeCalculation = m_AllowLongRange &&
                TryChooseValue(
                    m_HowToCalculateMaxLongRange,
                    ref m_InitializedLongRangeCalculation,
                    nameof(m_HowToCalculateMaxLongRange),
                    out longRangeCalculation);

            // Long-only mode may still require a short-range value as its base.
            bool needsShortRangeValue = m_AllowShortRange ||
                (hasLongRangeCalculation &&
                 longRangeCalculation == HowToCalculateMaxLongRange.AddLongRangeValueToShortRange);

            if (needsShortRangeValue &&
                TryCalculateScore(
                    m_MaxShortRange,
                    ref m_InitializedShortRangeScore,
                    nameof(m_MaxShortRange),
                    out float shortRange))
            {
                m_MaxShortRangeValue = Mathf.Max(0f, shortRange);
                m_HasValidShortRange = true;
            }

            if (!hasLongRangeCalculation)
                return;

            switch (longRangeCalculation)
            {
                case HowToCalculateMaxLongRange.GetFromLongRangeValue:
                    if (TryCalculateScore(
                            m_LongRangeValueToBeSet,
                            ref m_InitializedLongRangeSetScore,
                            nameof(m_LongRangeValueToBeSet),
                            out float longRange))
                    {
                        m_MaxLongRange = Mathf.Max(0f, longRange);
                        m_HasValidLongRange = true;
                    }
                    break;

                case HowToCalculateMaxLongRange.AddLongRangeValueToShortRange:
                    if (!m_HasValidShortRange)
                        return;

                    if (TryCalculateScore(
                            m_LongRangeValueToBeAdded,
                            ref m_InitializedLongRangeAddedScore,
                            nameof(m_LongRangeValueToBeAdded),
                            out float valueToAdd))
                    {
                        float combinedRange = m_MaxShortRangeValue + valueToAdd;

                        if (float.IsInfinity(combinedRange) || float.IsNaN(combinedRange))
                        {
                            Debug.LogError(
                                $"[{nameof(CombatRangeChooser)}] Combined long range is not finite on {gameObject.name}.",
                                this);
                            return;
                        }

                        m_MaxLongRange = Mathf.Max(0f, combinedRange);
                        m_HasValidLongRange = true;
                    }
                    break;

                default:
                    Debug.LogError(
                        $"[{nameof(CombatRangeChooser)}] Invalid long-range calculation option on {gameObject.name}.",
                        this);
                    break;
            }
        }

        private bool TryChooseValue<T>(
            ChooseSingleValue<T> chooser,
            ref ChooseSingleValue<T> initializedChooser,
            string fieldName,
            out T value)
        {
            value = default;

            if (chooser == null)
            {
                initializedChooser = null;
                Debug.LogError(
                    $"[{nameof(CombatRangeChooser)}] {fieldName} is not configured on {gameObject.name}.",
                    this);
                return false;
            }

            if (!ReferenceEquals(chooser, initializedChooser))
            {
                initializedChooser = null;

                if (!chooser.SetGameObject(gameObject))
                {
                    Debug.LogError(
                        $"[{nameof(CombatRangeChooser)}] Failed to set GameObject for {fieldName} on {gameObject.name}.",
                        this);
                    return false;
                }

                initializedChooser = chooser;
            }

            chooser.Choose();

            if (!chooser.TryGetChosenValue(out value))
            {
                Debug.LogError(
                    $"[{nameof(CombatRangeChooser)}] {fieldName} did not choose a value on {gameObject.name}.",
                    this);
                return false;
            }

            return true;
        }

        private bool TryCalculateScore(
            ICachedScore score,
            ref ICachedScore initializedScore,
            string fieldName,
            out float value)
        {
            value = 0f;

            if (score == null)
            {
                initializedScore = null;
                Debug.LogError(
                    $"[{nameof(CombatRangeChooser)}] {fieldName} is not configured on {gameObject.name}.",
                    this);
                return false;
            }

            if (!ReferenceEquals(score, initializedScore))
            {
                initializedScore = null;

                if (!score.SetGameObject(gameObject))
                {
                    Debug.LogError(
                        $"[{nameof(CombatRangeChooser)}] Failed to set GameObject for {fieldName} on {gameObject.name}.",
                        this);
                    return false;
                }

                initializedScore = score;
            }

            float calculatedScore = score.CalculateScore();

            if (float.IsNaN(calculatedScore) || float.IsInfinity(calculatedScore))
            {
                Debug.LogError(
                    $"[{nameof(CombatRangeChooser)}] {fieldName} returned a non-finite score on {gameObject.name}.",
                    this);
                return false;
            }

            value = calculatedScore;
            return true;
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

        public bool IsPermittedToAttackShortRange()
        {
            return m_AllowShortRange;
        }

        public bool IsPermittedToAttackLongRange()
        {
            return m_AllowLongRange;
        }

        public bool CanAttackShortRange()
        {
            return m_AllowShortRange &&
                m_HasValidShortRange &&
                IsTargetWithinRange(m_MaxShortRangeValue);
        }

        public bool CanAttackLongRange()
        {
            if (m_AllowShortRange && m_HasValidShortRange)
            {
                return m_AllowLongRange &&
                    m_HasValidLongRange &&
                    IsTargetWithinRange(m_MaxLongRange) &&
                    !IsTargetWithinRange(m_MaxShortRangeValue);

            }

            return m_AllowLongRange &&
                m_HasValidLongRange &&
                IsTargetWithinRange(m_MaxLongRange);
        }

        private bool IsTargetWithinRange(float range)
        {
            if (m_Target == null)
                return false;

            Vector3 position = transform.position;
            Vector3 targetPosition = m_Target.transform.position;

            // Compare squared distances without a square root. Double
            // intermediates avoid overflow for unusually large float values.
            double dx = (double)targetPosition.x - position.x;
            double dy = (double)targetPosition.y - position.y;
            double dz = (double)targetPosition.z - position.z;

            double sqrDistance = dx * dx + dy * dy + dz * dz;
            double sqrRange = (double)range * range;

            return sqrDistance <= sqrRange;
        }
    }
}
