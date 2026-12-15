using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ChainedProjectileType", menuName = "SilverPillar/Projectile/ProjectileTypes/ChainedProjectileType")]
    public class ChainedProjectileType : ProjectileBaseType
    {
        public override GameObject GenerateProjectile()
        {
            throw new System.NotImplementedException();
        }
    }
}
