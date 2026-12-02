using MoreMountains.Tools;
using MoreMountains.TopDownEngine;
using System.Collections.Generic;
using UnityEngine;
using SilverPillar.Core;

namespace SilverPillar.Integrations.MMTopDown
{
    public class EnhancedDamageOnTouch : DamageOnTouch
    {

        [MMInspectorGroup("Enhanced Features", true, 5)]

        [Header("Knockback Settings")]
        [SerializeField]
        private bool m_ApplyKnockbackToDamageableEvenIfDidntTakeAnyDamage;
        [SerializeField]
        private bool m_ApplyKnockbackToNonDamageableAsWell;

        public ForceApplier ForceApplier;

        private GameObject _colliderGameObject;
        private Rigidbody _colliderRigidbody;
        private Rigidbody2D _colliderRigidbody2D;

        [Header("Debug")]
        [SerializeField]
        private bool m_PrintOnHitDamageable;
        [SerializeField]
        private bool m_PrintOnHitNonDamageable;
        [SerializeField]
        private Color m_PrintColor = Color.coral;

        private readonly HashSet<GameObject> m_ImmuneGameObjects = new();

        public void AddImmune(GameObject gameObj)
        {
            m_ImmuneGameObjects.Add(gameObj);
        }

        public void RemoveImmune(GameObject gameObj)
        {
            m_ImmuneGameObjects.Remove(gameObj);
        }

        public void ClearImmune()
        {
            m_ImmuneGameObjects.Clear();
        }

        /// <summary>
        /// When colliding, we apply the appropriate damage.
        /// </summary>
        protected override void Colliding(GameObject collider)
        {
            if (m_ImmuneGameObjects.Contains(collider))
            {
                return;
            }

            if (!EvaluateAvailability(collider))
            {
                return;
            }

            // Reset collision cache.
            _colliderGameObject = collider;
            _colliderTopDownController = null;
            _colliderRigidbody = null;
            _colliderRigidbody2D = null;
            _colliderHealth = collider.MMGetComponentNoAlloc<Health>();

            if (_colliderHealth != null)
            {
                if (_colliderHealth.CurrentHealth > 0)
                {
                    OnCollideWithDamageable(_colliderHealth);
                }
            }
            else
            {
                if (m_ApplyKnockbackToNonDamageableAsWell)
                {
                    ApplyKnockback(0f, TypedDamages);
                }

                OnCollideWithNonDamageable();

                HitNonDamageableEvent?.Invoke(collider);

                if (m_PrintOnHitNonDamageable)
                {
                    Debug.Log(
                        $"{nameof(EnhancedDamageOnTouch)} hit {collider}: NON DAMAGEABLE"
                        .Color(m_PrintColor));
                }
            }

            OnAnyCollision(collider);
            HitAnythingEvent?.Invoke(collider);
            HitAnythingFeedback?.PlayFeedbacks(transform.position);
        }

        /// <summary>
        /// Describes what happens when colliding with a damageable object.
        /// </summary>
        protected override void OnCollideWithDamageable(Health health)
        {
            _collidingHealth = health;

            if (health.CanTakeDamageThisFrame())
            {
                CacheColliderTopDownController();

                HitDamageableFeedback?.PlayFeedbacks(transform.position);
                HitDamageableEvent?.Invoke(health);

                if (m_PrintOnHitDamageable)
                {
                    Debug.Log(
                        $"{nameof(EnhancedDamageOnTouch)} hit {health.gameObject}: DAMAGEABLE"
                        .Color(m_PrintColor));
                }

                float randomDamage = Random.Range(
                    MinDamageCaused,
                    Mathf.Max(MaxDamageCaused, MinDamageCaused));

                ApplyKnockback(randomDamage, TypedDamages);

                DetermineDamageDirection();

                if (RepeatDamageOverTime)
                {
                    health.DamageOverTime(
                        randomDamage,
                        gameObject,
                        InvincibilityDuration,
                        InvincibilityDuration,
                        _damageDirection,
                        TypedDamages,
                        AmountOfRepeats,
                        DurationBetweenRepeats,
                        DamageOverTimeInterruptible,
                        RepeatedDamageType);
                }
                else
                {
                    health.Damage(
                        randomDamage,
                        gameObject,
                        InvincibilityDuration,
                        InvincibilityDuration,
                        _damageDirection,
                        TypedDamages);
                }
            }
            else if (m_ApplyKnockbackToDamageableEvenIfDidntTakeAnyDamage)
            {
                // Damage was rejected, but knockback is still allowed.
                ApplyKnockback(0f, TypedDamages);
            }

            // Apply self damage.
            float selfDamage = DamageTakenEveryTime + DamageTakenDamageable;

            if (selfDamage > 0f && !health.PreventTakeSelfDamage)
            {
                SelfDamage(selfDamage);
            }
        }

        /// <summary>
        /// Determines whether knockback should be applied.
        /// </summary>
        protected override bool ShouldApplyKnockback(
            float damage,
            List<TypedDamage> typedDamages)
        {
            // Reject disabled knockback before performing expensive checks.
            if (DamageCausedKnockbackType != KnockbackStyles.AddForce
                || DamageCausedKnockbackForce == Vector3.zero)
            {
                return false;
            }

            // Non-damageable objects have no Health-specific restrictions.
            if (_colliderHealth == null)
            {
                return m_ApplyKnockbackToNonDamageableAsWell;
            }

            if (!m_ApplyKnockbackToDamageableEvenIfDidntTakeAnyDamage)
            {
                if (_colliderHealth.Invulnerable)
                {
                    return false;
                }

                if (_colliderHealth.ImmuneToKnockbackIfZeroDamage
                    && _colliderHealth.ComputeDamageOutput(
                        damage, typedDamages, false) == 0f)
                {
                    return false;
                }
            }

            // Explicit knockback immunity is always respected.
            return _colliderHealth.CanGetKnockback(typedDamages);
        }

        /// <summary>
        /// Applies knockback to damageable or non-damageable objects.
        /// </summary>
        protected override void ApplyKnockback(
            float damage,
            List<TypedDamage> typedDamages)
        {
            if (!ShouldApplyKnockback(damage, typedDamages))
            {
                return;
            }

            _knockbackForce = DamageCausedKnockbackForce;

            // Only damageable objects have Health-specific modifiers.
            if (_colliderHealth != null)
            {
                _knockbackForce *= _colliderHealth.KnockbackForceMultiplier;

                _knockbackForce = _colliderHealth.ComputeKnockbackForce(
                    _knockbackForce,
                    typedDamages);
            }

            if (_knockbackForce == Vector3.zero)
            {
                return;
            }

            if (_twoD)
            {
                ApplyKnockback2D();
            }
            else
            {
                ApplyKnockback3D();
            }

            if (_knockbackForce == Vector3.zero)
            {
                return;
            }

            ForceApplier.SetGameObject(_colliderGameObject);
            ForceApplier.ApplyForce(_knockbackForce);
        }

        /// <summary>
        /// Applies knockback direction in a 3D context.
        /// </summary>
        protected override void ApplyKnockback3D()
        {
            switch (DamageCausedKnockbackDirection)
            {
                case KnockbackDirections.BasedOnSpeed:
                    {
                        Vector3 totalVelocity = GetColliderSpeed() + _velocity;

                        _knockbackForce *= totalVelocity.magnitude;
                        break;
                    }

                case KnockbackDirections.BasedOnOwnerPosition:
                    {
                        if (Owner == null)
                        {
                            Owner = gameObject;
                        }

                        _relativePosition = (
                            _colliderGameObject.transform.position
                            - Owner.transform.position).normalized;

                        if (_relativePosition != Vector3.zero)
                        {
                            _knockbackForce =
                                Quaternion.LookRotation(_relativePosition)
                                * _knockbackForce;
                        }

                        break;
                    }

                case KnockbackDirections.BasedOnDirection:
                    {
                        Vector3 direction =
                            transform.position - _positionLastFrame;

                        _knockbackForce =
                            direction.normalized * _knockbackForce.magnitude;

                        break;
                    }

                case KnockbackDirections.BasedOnScriptDirection:
                    {
                        _knockbackForce =
                            _knockbackScriptDirection.normalized
                            * _knockbackForce.magnitude;

                        break;
                    }
            }
        }

        /// <summary>
        /// Applies knockback direction in a 2D context without requiring
        /// the target to have a TopDownController.
        /// </summary>
        protected override void ApplyKnockback2D()
        {
            switch (DamageCausedKnockbackDirection)
            {
                case KnockbackDirections.BasedOnSpeed:
                    {
                        Vector3 totalVelocity = GetColliderSpeed() + _velocity;

                        _knockbackForce = Vector3.RotateTowards(
                            _knockbackForce,
                            totalVelocity.normalized,
                            10f,
                            0f);

                        break;
                    }

                case KnockbackDirections.BasedOnOwnerPosition:
                    {
                        if (Owner == null)
                        {
                            Owner = gameObject;
                        }

                        Vector3 targetPosition =
                            _colliderTopDownController != null
                                ? _colliderTopDownController.transform.position
                                : _colliderGameObject.transform.position;

                        _relativePosition =
                            targetPosition - Owner.transform.position;

                        _knockbackForce = Vector3.RotateTowards(
                            _knockbackForce,
                            _relativePosition.normalized,
                            10f,
                            0f);

                        break;
                    }

                case KnockbackDirections.BasedOnDirection:
                    {
                        Vector3 direction =
                            transform.position - _positionLastFrame;

                        _knockbackForce =
                            direction.normalized * _knockbackForce.magnitude;

                        break;
                    }

                case KnockbackDirections.BasedOnScriptDirection:
                    {
                        _knockbackForce =
                            _knockbackScriptDirection.normalized
                            * _knockbackForce.magnitude;

                        break;
                    }
            }
        }

        /// <summary>
        /// Resolves the collided object's TopDownController.
        /// </summary>
        private void CacheColliderTopDownController()
        {
            if (_colliderTopDownController != null)
            {
                return;
            }

            _colliderTopDownController =
                _colliderGameObject.MMGetComponentNoAlloc<TopDownController>();

            if (_colliderTopDownController == null)
            {
                _colliderTopDownController =
                    _colliderGameObject.GetComponentInParent<TopDownController>();
            }
        }

        /// <summary>
        /// Resolves the collided object's velocity.
        /// Components are retrieved only when required.
        /// </summary>
        private Vector3 GetColliderSpeed()
        {
            CacheColliderTopDownController();

            if (_colliderTopDownController != null)
            {
                return _colliderTopDownController.Speed;
            }

            if (_twoD)
            {
                _colliderRigidbody2D =
                    _colliderGameObject.MMGetComponentNoAlloc<Rigidbody2D>();

                if (_colliderRigidbody2D != null)
                {
                    return _colliderRigidbody2D.linearVelocity;
                }
            }
            else
            {
                _colliderRigidbody =
                    _colliderGameObject.MMGetComponentNoAlloc<Rigidbody>();

                if (_colliderRigidbody != null)
                {
                    return _colliderRigidbody.linearVelocity;
                }
            }

            return Vector3.zero;
        }
    }
}