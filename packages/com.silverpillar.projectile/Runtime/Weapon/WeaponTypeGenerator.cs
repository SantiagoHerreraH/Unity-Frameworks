using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "WeaponTypeGenerator", menuName = "SilverPillar/Projectile/Weapon/WeaponTypeGenerator")]
    public class WeaponTypeGenerator : SaveableScriptableObject
    {
        [Title("Shooting Type")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<ShootingType> m_ShootingTypeToChooseFrom;


        [Title("Retrieve Objects Type")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<RetrieveObjectType> m_RetrieveObjectTypesToChooseFrom;


        [Title("Projectile Type")]

        [OdinSerialize, ShowInInspector]
        private ChooseValue<CachedScore> m_NumberOfProjectilesToShootPerShot;

        [OdinSerialize, ShowInInspector]
        private ChooseValue<ProjectileBase> m_ProjectilesToChooseFrom;
    }

}
