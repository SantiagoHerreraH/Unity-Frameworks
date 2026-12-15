using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ChainedProjectileTypeGenerator", menuName = "SilverPillar/Projectile/ProjectileTypeGenerators/ChainedProjectileTypeGenerator")]
    public class ChainedProjectileTypeGenerator : ProjectileBaseType
    {
        public override GameObject GenerateProjectile()
        {
            throw new System.NotImplementedException();
        }
    }
}
