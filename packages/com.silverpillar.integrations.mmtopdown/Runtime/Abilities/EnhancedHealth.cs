using MoreMountains.Tools;
using MoreMountains.TopDownEngine;
using SilverPillar.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Integrations.MMTopDown
{
    public class EnhancedHealth : Health
    {
        [Serializable]
        private struct HealthConditions
        {
            [SerializeField]
            private ConditionType m_ConditionType;

            [SerializeField]
            private List<InteractionCondition> m_InteractionConditions;

            private List<IInteractionCondition> m_ConditionInstances;
            private bool m_InitializedSuccessfully;

            public void Initialize(GameObject self)
            {
                m_InitializedSuccessfully = true;

                m_ConditionInstances?.Clear();

                if (m_InteractionConditions == null ||
                    m_InteractionConditions.Count == 0)
                {
                    return;
                }

                m_ConditionInstances ??=
                    new List<IInteractionCondition>(
                        m_InteractionConditions.Count);

                for (int i = 0; i < m_InteractionConditions.Count; i++)
                {
                    var item = m_InteractionConditions[i];

                    if (item == null)
                    {
                        Debug.LogError(
                            $"{nameof(EnhancedHealth)} on '{self.name}' " +
                            $"contains a null damage condition at index {i}.",
                            self);

                        m_InitializedSuccessfully = false;
                        continue;
                    }

                    var clone = item.Clone();

                    if (clone == null)
                    {
                        Debug.LogError(
                            $"{nameof(EnhancedHealth)} on '{self.name}' " +
                            $"could not clone the damage condition at index {i}.",
                            self);

                        m_InitializedSuccessfully = false;
                        continue;
                    }

                    if (!clone.SetGameObject(self))
                    {
                        Debug.LogError(
                            $"{nameof(EnhancedHealth)} on '{self.name}' " +
                            $"could not initialize damage condition " +
                            $"'{clone.GetType().Name}' at index {i}.",
                            self);

                        m_InitializedSuccessfully = false;
                        continue;
                    }

                    m_ConditionInstances.Add(clone);
                }
            }

            public bool IsFulfilled(GameObject target)
            {
                if (!m_InitializedSuccessfully)
                {
                    return false;
                }

                if (m_ConditionInstances == null ||
                    m_ConditionInstances.Count == 0)
                {
                    return true;
                }

                return InteractionConditions.IsFulfilled(
                    m_ConditionType,
                    m_ConditionInstances,
                    target);
            }
        }

        [MMInspectorGroup("Damage Conditions", true, 34)]
        [SerializeField]
        private HealthConditions m_CanDamageIf;

        [MMInspectorGroup("Health Change Events", true, 38)]
        [SerializeField, Tooltip("Input is current health value.")]
        private UnityEvent<float> m_OnCurrentHealthChange = new();

        [SerializeField, Tooltip("Input is current health divided by maximum health, clamped between 0 and 1.")]
        private UnityEvent<float> m_OnCurrentHealthChangeUnitPercentage = new();

        [MMInspectorGroup("On Damaged Events", true, 36)]
        [SerializeField]
        private UnityEvent<GameObject> m_OnDamaged = new();

        [MMInspectorGroup("On Not Damaged Events", true, 37)]
        [SerializeField]
        private UnityEvent<GameObject> m_OnNotDamaged = new();

        [MMInspectorGroup("Death Events", true, 35)]
        [SerializeField]
        private UnityEvent m_OnZeroHealth = new();

        private bool m_DeathProcessed;

        private bool m_HealthEventsInitialized;
        private float m_LastReportedHealth;
        private float m_LastReportedHealthUnitPercentage;

        private bool m_IsInvokingHealthChangeEvents;

        public override void Initialization()
        {
            m_CanDamageIf.Initialize(gameObject);

            // Avoid duplicate subscriptions when reinitializing.
            OnDeath -= HandleDeath;
            OnDeath += HandleDeath;

            base.Initialization();
        }

        public override void InitializeCurrentHealth()
        {
            m_DeathProcessed = false;

            base.InitializeCurrentHealth();
        }

        public virtual bool CanTakeDamageFrom(GameObject instigator)
        {
            if (m_DeathProcessed || !CanTakeDamageThisFrame())
            {
                return false;
            }

            return m_CanDamageIf.IsFulfilled(instigator);
        }

        public override void Damage(
            float damage,
            GameObject instigator,
            float flickerDuration,
            float invincibilityDuration,
            Vector3 damageDirection,
            List<TypedDamage> typedDamages = null)
        {
            if (!CanTakeDamageFrom(instigator))
            {
                m_OnNotDamaged?.Invoke(instigator);
                return;
            }

            // Execute all original TopDown Engine damage logic.
            base.Damage(
                damage,
                instigator,
                flickerDuration,
                invincibilityDuration,
                damageDirection,
                typedDamages);

            // LastDamage contains the final damage after
            // processing damage resistances and typed damage.
            if (LastDamage > 0f)
            {
                m_OnDamaged?.Invoke(instigator);
            }
            else
            {
                m_OnNotDamaged?.Invoke(instigator);
            }
        }

        #region Health Change Events

        public override void SetHealth(float newValue)
        {
            // Prevent lethal damage from temporarily reporting
            // negative health before the base class calls Kill().
            base.SetHealth(Mathf.Max(0f, newValue));

            RefreshHealthChangeEvents();
        }

        /// <summary>
        /// Returns current health as a normalized value between 0 and 1.
        /// Returns zero if maximum health is zero or negative.
        /// </summary>
        public float GetHealthUnitPercentage()
        {
            if (MaximumHealth <= 0f)
            {
                return 0f;
            }

            return Mathf.Clamp01(CurrentHealth / MaximumHealth);
        }

        /// <summary>
        /// Refreshes the health change events.
        /// Each event is only invoked if its corresponding value
        /// has changed since its last invocation.
        /// </summary>
        public void RefreshHealthChangeEvents()
        {
            // Prevent recursive event dispatch if a listener
            // modifies health from inside a health change event.
            if (m_IsInvokingHealthChangeEvents)
            {
                return;
            }

            m_IsInvokingHealthChangeEvents = true;

            try
            {
                bool forceNotification = !m_HealthEventsInitialized;

                m_HealthEventsInitialized = true;

                while (true)
                {
                    float currentHealth = CurrentHealth;

                    bool healthChanged =
                        forceNotification ||
                        !m_LastReportedHealth.Equals(currentHealth);

                    if (healthChanged)
                    {
                        // Cache before invoking to prevent duplicates.
                        m_LastReportedHealth = currentHealth;

                        m_OnCurrentHealthChange?.Invoke(currentHealth);
                    }

                    // Recalculate after invoking the previous event,
                    // since a listener may have modified either health value.
                    float healthUnitPercentage =
                        GetHealthUnitPercentage();

                    bool percentageChanged =
                        forceNotification ||
                        !m_LastReportedHealthUnitPercentage.Equals(
                            healthUnitPercentage);

                    if (percentageChanged)
                    {
                        m_LastReportedHealthUnitPercentage =
                            healthUnitPercentage;

                        m_OnCurrentHealthChangeUnitPercentage?.Invoke(
                            healthUnitPercentage);
                    }

                    forceNotification = false;

                    // If a listener modified health, process its latest
                    // value without recursively invoking this function.
                    if (m_LastReportedHealth.Equals(CurrentHealth) &&
                        m_LastReportedHealthUnitPercentage.Equals(
                            GetHealthUnitPercentage()))
                    {
                        break;
                    }
                }
            }
            finally
            {
                m_IsInvokingHealthChangeEvents = false;
            }
        }

        #endregion

        public override void Kill()
        {
            // Preserve the original immunity behaviour and
            // prevent death from being processed multiple times.
            if (ImmuneToDamage || m_DeathProcessed)
            {
                return;
            }

            // Set before calling the base function to prevent
            // recursive Kill calls originating from death events.
            m_DeathProcessed = true;

            base.Kill();
        }

        private void HandleDeath()
        {
            m_OnZeroHealth?.Invoke();
        }
    }
}