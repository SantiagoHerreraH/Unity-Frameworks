using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "Hitscan3DProjectileTypeGenerator", menuName = "SilverPillar/Projectile/ProjectileTypeGenerators/Hitscan3DProjectileTypeGenerator")]
    public class Hitscan3DProjectileTypeGenerator : ProjectileBaseType
    {
        [OdinSerialize, ShowInInspector]
        private ChooseValue<Hitscan3DProjectileType> m_SpeedTypesToChooseFrom;
        public override GameObject GenerateProjectile()
        {
            throw new System.NotImplementedException();
        }
    }
}
