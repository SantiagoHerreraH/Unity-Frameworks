using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    public class ProjectileBaseCollisionType<ProjectileType, ProjectileData> : SaveableScriptableObject where ProjectileType : ProjectileBaseModificationType where ProjectileData : ProjectileBaseModificationData
    {
        [SerializeField]
        private LayerMask m_LayerMask;

        [Title("Redirection")]
        [SerializeField]
        private WhenToChooseConditions m_WhenToChooseConditions;

        [SerializeField, ShowIf(nameof(m_WhenToChooseConditions), WhenToChooseConditions.OnProjectileCreation)]
        private CachedCondition m_ConditionToBeRedirectedOnCreation;

        [SerializeField, ShowIf(nameof(m_WhenToChooseConditions), WhenToChooseConditions.OnProjectileCollision)]
        private InteractionCondition m_ConditionToBeRedirectedOnCollision;

        [SerializeField]
        private RedirectionType m_RedirectionType;

        [Title("Projectile Modification")]
        [SerializeField]
        private ProjectileType m_ProjectileModificationType;


        [Title("Weapon Spawn")]
        [SerializeField]
        private WhenToChooseConditions m_WhenToChooseToChangeWeapon;

        [SerializeField, ShowIf(nameof(m_WhenToChooseToChangeWeapon), WhenToChooseConditions.OnProjectileCreation)]
        private CachedCondition m_ConditionToChangeWeaponOnCreation;

        [SerializeField, ShowIf(nameof(m_WhenToChooseToChangeWeapon), WhenToChooseConditions.OnProjectileCollision)]
        private InteractionCondition m_ConditionToChangeWeaponOnCollision;

        [SerializeField]
        private WeaponType m_WeaponType;

        public ProjectileBaseCollisionData<ProjectileData> CloneData()
        {
            return new ProjectileBaseCollisionData<ProjectileData> { };//complete this
        }
    }

    [Serializable]
    public class ProjectileBaseCollisionData<T>
    {
        [OdinSerialize, ShowInInspector]
        private LayerMask m_LayerMask;

        [Title("Redirection")]
        [OdinSerialize, ShowInInspector]
        private WhenToChooseConditions m_WhenToChooseConditions;

        [OdinSerialize, ShowIf(nameof(m_WhenToChooseConditions), WhenToChooseConditions.OnProjectileCreation)]
        private ICachedCondition m_ConditionToBeRedirectedOnCreation;

        [OdinSerialize, ShowIf(nameof(m_WhenToChooseConditions), WhenToChooseConditions.OnProjectileCollision)]
        private IInteractionCondition m_ConditionToBeRedirectedOnCollision;

        [OdinSerialize, ShowInInspector]
        private RedirectionType m_RedirectionType;

        [Title("Projectile Modification")]
        [OdinSerialize, ShowInInspector]
        private T m_ProjectileModificationData;


        [Title("Weapon Spawn")]
        [SerializeField]
        private WhenToChooseConditions m_WhenToChooseToChangeWeapon;

        [OdinSerialize, ShowIf(nameof(m_WhenToChooseToChangeWeapon), WhenToChooseConditions.OnProjectileCreation)]
        private ICachedCondition m_ConditionToChangeWeaponOnCreation;

        [OdinSerialize, ShowIf(nameof(m_WhenToChooseToChangeWeapon), WhenToChooseConditions.OnProjectileCollision)]
        private IInteractionCondition m_ConditionToChangeWeaponOnCollision;

        [OdinSerialize]
        private WeaponData m_WeaponType;
    }
}
