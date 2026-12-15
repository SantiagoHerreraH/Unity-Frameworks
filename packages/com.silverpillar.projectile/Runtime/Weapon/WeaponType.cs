using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "WeaponType", menuName = "SilverPillar/Projectile/Weapon/WeaponType")]
    public class WeaponType : SaveableScriptableObject
    {
        [Title("Shooting Type")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<ShootingType> m_ShootingTypeToChooseFrom;


        [Title("Retrieve Objects Type")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<RetrieveObjectType> m_RetrieveObjectTypesToChooseFrom;


        [Title("Projectile Type")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<ProjectileBase> m_ProjectilesToChooseFrom;
    }
}
