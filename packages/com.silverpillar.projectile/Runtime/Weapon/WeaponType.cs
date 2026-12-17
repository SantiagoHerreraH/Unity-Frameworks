using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Projectile
{
    public enum TriggerMode
    {
        SemiAuto,
        Auto
    }

    public enum InterruptionType
    {
        StopsCurrentUseButContinuesFurtherUses
    }

    [CreateAssetMenu(fileName = "WeaponType", menuName = "SilverPillar/Projectile/Weapon/WeaponType")]
    public class WeaponType : SaveableScriptableObject
    {
        [Title("Activation Type")]

        [SerializeField, Tooltip("Auto can fire various times if the input is held. Semi Auto only fires once when the input is held")]
        private TriggerMode m_TriggerMode;

        [OdinSerialize, Tooltip("If left null, will be zero seconds")]
        private ICachedScore m_DelayBeforeUse;
        [OdinSerialize, Tooltip("whether or not the delay before used can be interrupted by releasing the shoot button (if true, releasing the button will cancel the delayed shot)")]
        private bool m_DelayBeforeUseReleasesInterruption;

        [OdinSerialize, Tooltip("If left null, will be 1 second")]
        private ICachedScore m_TimeBetweenUses;
        [OdinSerialize, Tooltip("whether or not the time between uses can be interrupted by releasing the shoot button (if true, releasing the button will cancel the time between uses)")]
        private bool m_TimeBetweenUsesReleasesInterruption;

        [Title("Interruption")]
        [OdinSerialize, Tooltip("If left null, will be zero seconds")]
        private ICachedCondition m_Interruptable;

        [Title("Shooting Type")]
        [SerializeField]
        private ShootingType m_ShootingType;


        [Title("Retrieve Objects Type")]
        [SerializeField]
        private RetrieveObjectType m_RetrieveObjectType;


        [Title("Projectile Type")]
        [OdinSerialize]
        private IntCachedScore m_NumberOfProjectilesToShootPerShot;

        [OdinSerialize, Tooltip("If left null, will be zero seconds")]
        private ICachedScore m_SecondsBetweenProjectileSpawning;

        [SerializeField, Tooltip("These are the types of projectiles that the weapon type will use. They are prefabs." +
            " If these types exceed the number of projectiles per shot, the number used will be clamped.")]
        private List<ProjectileBase> m_ProjectilesToChooseFrom;
    }

    [Serializable]
    public class WeaponData
    {

    }
}
