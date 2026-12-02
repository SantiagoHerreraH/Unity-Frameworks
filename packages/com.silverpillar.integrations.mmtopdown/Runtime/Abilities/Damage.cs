using MoreMountains.Tools;
using MoreMountains.TopDownEngine;
using MoreMountains.Feedbacks;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using Sirenix.OdinInspector;
using Sirenix.Serialization;

namespace SilverPillar.Integrations.MMTopDown
{
    public class Damage : SerializedMonoBehaviour
    {
        public enum DamageDirections
        {
            BasedOnOwnerPosition,
            BasedOnScriptDirection
        }

        [Title("Targets")]
        public GameObject Owner;

        [Title("Damage Caused")]
        public float MinDamageCaused = 10f;
        public float MaxDamageCaused = 10f;
        public List<TypedDamage> TypedDamages;

        public DamageDirections DamageDirectionMode =
            DamageDirections.BasedOnOwnerPosition;

        [Title("Invincibility")]
        public float InvincibilityDuration = 0.5f;

        [Title("Damage Over Time")]
        public bool RepeatDamageOverTime;

        [MMCondition(nameof(RepeatDamageOverTime), true)]
        public int AmountOfRepeats = 3;

        [MMCondition(nameof(RepeatDamageOverTime), true)]
        public float DurationBetweenRepeats = 1f;

        [MMCondition(nameof(RepeatDamageOverTime), true)]
        public bool DamageOverTimeInterruptible = true;

        [MMCondition(nameof(RepeatDamageOverTime), true)]
        public DamageType RepeatedDamageType;

        [Title("Damage Taken")]
        [Tooltip("Defaults to the Health component on this GameObject.")]
        public Health DamageTakenHealth;

        public float DamageTakenEveryTime;
        public float DamageTakenDamageable;
        public float DamageTakenNonDamageable;
        public float DamageTakenInvincibilityDuration = 0.5f;

        [Title("Feedbacks")]
        public MMFeedbacks HitDamageableFeedback;
        public MMFeedbacks HitNonDamageableFeedback;
        public MMFeedbacks HitAnythingFeedback;

        [Title("Events")]
        public UnityEvent<Health> HitDamageableEvent;
        public UnityEvent<GameObject> HitNonDamageableEvent;
        public UnityEvent<GameObject> HitAnythingEvent;

        [Title("Ignored")]
        [OdinSerialize, ShowInInspector]
        private HashSet<GameObject> m_IgnoredGameObjects = new();

        private Vector3 m_DamageScriptDirection;
        private bool m_InitializedFeedbacks;

        // ??? Lifecycle ??????????????????????????????????????????????

        protected virtual void Awake()
        {
            Initialization();
        }

        protected virtual void OnDisable()
        {
            ClearIgnoreList();
        }

        public virtual void Initialization()
        {
            if (DamageTakenHealth == null)
            {
                DamageTakenHealth = GetComponent<Health>();
            }

            InitializeFeedbacks();
        }

        public virtual void InitializeFeedbacks()
        {
            if (m_InitializedFeedbacks)
            {
                return;
            }

            HitDamageableFeedback?.Initialization(gameObject);
            HitNonDamageableFeedback?.Initialization(gameObject);
            HitAnythingFeedback?.Initialization(gameObject);

            m_InitializedFeedbacks = true;
        }

        // ??? Public API ?????????????????????????????????????????????

        /// <summary>
        /// Applies the configured damage to the specified GameObject
        /// and the corresponding self-damage to this object.
        /// </summary>
        public virtual void Apply(GameObject other)
        {
            if (!EvaluateAvailability(other))
            {
                return;
            }

            Health health = other.MMGetComponentNoAlloc<Health>();

            if (health != null)
            {
                if (health.CurrentHealth > 0f)
                {
                    OnHitDamageable(health);
                }
            }
            else
            {
                OnHitNonDamageable(other);
            }

            OnHitAnything(other);

            HitAnythingEvent?.Invoke(other);
            HitAnythingFeedback?.PlayFeedbacks(transform.position);
        }

        /// <summary>
        /// Sets the direction passed to the target's Health component
        /// when using BasedOnScriptDirection.
        /// </summary>
        public virtual void SetDamageScriptDirection(Vector3 direction)
        {
            m_DamageScriptDirection = direction.normalized;
        }

        public virtual void IgnoreGameObject(GameObject other)
        {
            if (other != null)
            {
                m_IgnoredGameObjects.Add(other);
            }
        }

        public virtual void StopIgnoringObject(GameObject other)
        {
            m_IgnoredGameObjects.Remove(other);
        }

        public virtual void ClearIgnoreList()
        {
            m_IgnoredGameObjects.Clear();
        }

        // ??? Target Validation ??????????????????????????????????????

        protected virtual bool EvaluateAvailability(GameObject other)
        {
            return other != null
                && isActiveAndEnabled
                && !m_IgnoredGameObjects.Contains(other);
        }

        // ??? Damage ?????????????????????????????????????????????????

        /// <summary>
        /// Handles damage and self-damage when targeting
        /// a living object with a Health component.
        /// </summary>
        protected virtual void OnHitDamageable(Health health)
        {
            if (health.CanTakeDamageThisFrame())
            {
                HitDamageableFeedback?.PlayFeedbacks(transform.position);
                HitDamageableEvent?.Invoke(health);

                if (health != null)
                {
                    ApplyDamageToHealth(health);
                }
            }

            float selfDamage =
                DamageTakenEveryTime + DamageTakenDamageable;

            if (selfDamage > 0f
                && health != null
                && !health.PreventTakeSelfDamage)
            {
                SelfDamage(selfDamage);
            }
        }

        /// <summary>
        /// Applies the configured damage to the target Health.
        /// </summary>
        protected virtual void ApplyDamageToHealth(Health health)
        {
            float damage = Random.Range(
                MinDamageCaused,
                Mathf.Max(MaxDamageCaused, MinDamageCaused));

            Vector3 damageDirection = DetermineDamageDirection(health);

            if (RepeatDamageOverTime)
            {
                health.DamageOverTime(
                    damage,
                    gameObject,
                    InvincibilityDuration,
                    InvincibilityDuration,
                    damageDirection,
                    TypedDamages,
                    AmountOfRepeats,
                    DurationBetweenRepeats,
                    DamageOverTimeInterruptible,
                    RepeatedDamageType);
            }
            else
            {
                health.Damage(
                    damage,
                    gameObject,
                    InvincibilityDuration,
                    InvincibilityDuration,
                    damageDirection,
                    TypedDamages);
            }
        }

        /// <summary>
        /// Handles self-damage when targeting an object
        /// without a Health component.
        /// </summary>
        protected virtual void OnHitNonDamageable(GameObject other)
        {
            float selfDamage =
                DamageTakenEveryTime + DamageTakenNonDamageable;

            if (selfDamage > 0f)
            {
                SelfDamage(selfDamage);
            }

            HitNonDamageableFeedback?.PlayFeedbacks(transform.position);
            HitNonDamageableEvent?.Invoke(other);
        }

        /// <summary>
        /// Called after processing any valid target.
        /// </summary>
        protected virtual void OnHitAnything(GameObject other)
        {
        }

        /// <summary>
        /// Applies damage to the configured self Health component.
        /// </summary>
        protected virtual void SelfDamage(float damage)
        {
            if (DamageTakenHealth == null || damage <= 0f)
            {
                return;
            }

            DamageTakenHealth.Damage(
                damage,
                gameObject,
                0f,
                DamageTakenInvincibilityDuration,
                Vector3.up);
        }

        // ??? Damage Direction ???????????????????????????????????????

        protected virtual Vector3 DetermineDamageDirection(Health health)
        {
            switch (DamageDirectionMode)
            {
                case DamageDirections.BasedOnOwnerPosition:
                    {
                        Vector3 origin = Owner != null
                            ? Owner.transform.position
                            : transform.position;

                        return (health.transform.position - origin).normalized;
                    }

                case DamageDirections.BasedOnScriptDirection:
                    {
                        return m_DamageScriptDirection;
                    }

                default:
                    {
                        return Vector3.zero;
                    }
            }
        }
    }
}