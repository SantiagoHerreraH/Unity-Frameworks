using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "Hitscan3DProjectileCollisionType", menuName = "SilverPillar/Projectile/Projectile/CollisionTypes/Hitscan3DProjectileCollisionType")]
    public class Hitscan3DProjectileCollisionType : ProjectileBaseCollisionType<Hitscan3DProjectileModificationType, Hitscan3DProjectileModificationData>
    { }

    [Serializable]
    public class Hitscan3DProjectileCollisionData : ProjectileBaseCollisionData<Hitscan3DProjectileModificationData> { }
}
