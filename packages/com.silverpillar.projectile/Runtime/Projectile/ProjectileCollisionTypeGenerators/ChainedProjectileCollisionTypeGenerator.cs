using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ChainedProjectileCollisionTypeGenerator", menuName = "SilverPillar/Projectile/Projectile/CollisionTypeGenerators/ChainedProjectileCollisionTypeGenerator")]
    public class ChainedProjectileCollisionTypeGenerator : ProjectileBaseCollisionTypeGenerator<ChainedProjectileModificationType>
    { }
}
