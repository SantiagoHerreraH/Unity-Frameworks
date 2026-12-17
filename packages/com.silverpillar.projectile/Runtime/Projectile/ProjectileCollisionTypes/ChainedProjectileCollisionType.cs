using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ChainedProjectileCollisionType", menuName = "SilverPillar/Projectile/Projectile/CollisionTypes/ChainedProjectileCollisionType")]
    public class ChainedProjectileCollisionType : ProjectileBaseCollisionType<ChainedProjectileModificationType, ChainedProjectileModificationData>
    { }

    [Serializable]
    public class ChainedProjectileCollisionData : ProjectileBaseCollisionData<ChainedProjectileModificationData> { }
}
