using MoreMountains.TopDownEngine;
using SilverPillar.Core;
using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    [Serializable]
    public class RedirectProjectile_CachedGameAction : ICachedGameAction
    {
        [Title("Direction")]
        [SerializeField]
        private Space m_SpaceOfDirection;

        [SerializeField]
        private Vector3 m_Direction;

        [SerializeField, ShowIf(nameof(m_SpaceOfDirection), Space.Self)]
        private SelfType m_WhoIsLocalSpaceReference;

        private bool m_ShowReference =>
            m_SpaceOfDirection == Space.Self &&
            m_WhoIsLocalSpaceReference == SelfType.CustomGameObject;

        [SerializeField, ShowIf(nameof(m_ShowReference))]
        private Transform m_SpaceReference;

        [Title("Projectile")]
        [SerializeField]
        private WhereToGetComponentFrom m_WhereToGetProjectileFrom;
        private bool m_ShowIf => m_WhereToGetProjectileFrom == WhereToGetComponentFrom.SelfAndChildren || m_WhereToGetProjectileFrom == WhereToGetComponentFrom.Parent;
        [SerializeField, ShowIf(nameof(m_ShowIf))]
        private bool m_GetEvenIfGameObjectDeactivated;

        [SerializeField, ShowIf(
            nameof(m_WhereToGetProjectileFrom),
            WhereToGetComponentFrom.Custom)]
        private Projectile m_Projectile;

        [Title("Debug")]
        [SerializeField]
        private bool m_PrintErrorIfNoProjectileComponent;

        // Runtime cache
        private GameObject m_Self;

        public ICachedGameAction Clone()
        {
            return new RedirectProjectile_CachedGameAction
            {
                m_SpaceOfDirection = m_SpaceOfDirection,
                m_Direction = m_Direction,
                m_WhoIsLocalSpaceReference = m_WhoIsLocalSpaceReference,
                m_SpaceReference = m_SpaceReference,

                m_WhereToGetProjectileFrom = m_WhereToGetProjectileFrom,
                m_GetEvenIfGameObjectDeactivated = m_GetEvenIfGameObjectDeactivated,
                m_Projectile = m_Projectile,
                m_PrintErrorIfNoProjectileComponent = m_PrintErrorIfNoProjectileComponent,
                m_Self = m_Self
            };
        }

        public void Execute()
        {
            if (m_Projectile == null)
            {
                if (m_PrintErrorIfNoProjectileComponent)
                {
                    Debug.LogError(
                        $"[{nameof(RedirectProjectile_CachedGameAction)}] " +
                        $"Cannot execute because the Projectile reference is null.",
                        m_Self);
                }

                return;
            }

            Vector3 direction = m_Direction;

            if (m_SpaceOfDirection == Space.Self)
            {
                if (m_SpaceReference == null)
                {
                    Debug.LogError(
                        $"[{nameof(RedirectProjectile_CachedGameAction)}] " +
                        $"Cannot resolve the local-space direction because " +
                        $"the space reference is null. " +
                        $"Reference type: {m_WhoIsLocalSpaceReference}.",
                        m_Self);

                    return;
                }

                direction = m_SpaceReference.TransformDirection(direction);
            }

            if (direction.sqrMagnitude <= 0.000001f)
            {
                Debug.LogWarning(
                    $"[{nameof(RedirectProjectile_CachedGameAction)}] " +
                    $"Cannot redirect projectile '{m_Projectile.name}' " +
                    $"because the direction is zero or too small. " +
                    $"Direction: {direction}.",
                    m_Self);

                return;
            }

            direction.Normalize();

            m_Projectile.SetDirection(
                direction,
                Quaternion.LookRotation(direction)
            );
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            if (gameObj == null)
            {
                Debug.LogError(
                    $"[{nameof(RedirectProjectile_CachedGameAction)}] " +
                    $"Cannot initialize the action because the provided " +
                    $"GameObject is null.");

                return false;
            }

            m_Self = gameObj;

            switch (m_WhereToGetProjectileFrom)
            {
                case WhereToGetComponentFrom.Self:
                    m_Projectile = m_Self.GetComponent<Projectile>();
                    break;

                case WhereToGetComponentFrom.SelfAndChildren:
                    m_Projectile = m_Self.GetComponentInChildren<Projectile>(m_GetEvenIfGameObjectDeactivated);
                    break;

                case WhereToGetComponentFrom.Parent:
                    m_Projectile = m_Self.GetComponentInParent<Projectile>(m_GetEvenIfGameObjectDeactivated);
                    break;

                case WhereToGetComponentFrom.Custom:
                    break;

                default:
                    break;
            }

            if (m_Projectile == null)
            {
                if (m_PrintErrorIfNoProjectileComponent)
                {
                    Debug.LogError(
                        $"[{nameof(RedirectProjectile_CachedGameAction)}] " +
                        $"Failed to obtain a Projectile reference for " +
                        $"GameObject '{m_Self.name}'. " +
                        $"Component source: {m_WhereToGetProjectileFrom}.",
                        m_Self);
                }

                return false;
            }

            // World space does not require a reference.
            if (m_SpaceOfDirection == Space.World)
            {
                return true;
            }

            if (m_WhoIsLocalSpaceReference == SelfType.ThisGameObject)
            {
                // Cache local space reference.
                m_SpaceReference = m_Self.transform;
            }

            if (m_SpaceReference == null)
            {
                Debug.LogError(
                    $"[{nameof(RedirectProjectile_CachedGameAction)}] " +
                    $"Failed to obtain a local-space reference for " +
                    $"GameObject '{m_Self.name}'. " +
                    $"Reference type: {m_WhoIsLocalSpaceReference}.",
                    m_Self);

                return false;
            }

            return true;
        }
    }
}