using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{

    public enum WhenToChooseConditions
    {
        OnProjectileCreation,
        OnProjectileCollision
    }

    public class ProjectileBaseCollisionTypeGenerator<T> : SaveableScriptableObject where T : ProjectileBaseModificationType
    {
        [OdinSerialize, ShowInInspector]
        private ChooseValue<LayerMask> m_LayerMasksToChooseFrom;

        [FoldoutGroup("Redirection")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<WhenToChooseConditions> m_WhenToChooseIfRedirected;

        [FoldoutGroup("Redirection/If Choose Redirected On Creation")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<CachedCondition> m_ChooseBeRedirectedOnCreation;

        [FoldoutGroup("Redirection/If Choose Redirected On Collision")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<InteractionCondition> m_ChooseBeRedirectedOnCollision;

        [FoldoutGroup("Redirection/If Redirected")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<RedirectionType> m_RedirectionTypesToChooseFrom;

        [FoldoutGroup("Projectile Transformation")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<T> m_ProjectileModificationType;


        [FoldoutGroup("Weapon Spawn")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<WhenToChooseConditions> m_WhenToChooseToChangeWeapon;

        [FoldoutGroup("Weapon Spawn/If Choose Redirected On Creation")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<CachedCondition> m_ChooseToChangeWeaponOnCreation;

        [FoldoutGroup("Weapon Spawn/If Choose Redirected On Collision")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<InteractionCondition> m_ChooseToChangeWeaponOnCollision;

        [FoldoutGroup("Weapon Spawn/If Choose Redirected On Collision")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<WeaponType> m_WeaponTypeToChoose;
    }

    

    
}
