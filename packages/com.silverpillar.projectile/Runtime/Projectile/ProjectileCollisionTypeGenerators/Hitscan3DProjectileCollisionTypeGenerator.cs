using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "Hitscan3DProjectileCollisionTypeGenerator", menuName = "SilverPillar/Projectile/Projectile/CollisionTypeGenerators/Hitscan3DProjectileCollisionTypeGenerator")]
    public class Hitscan3DProjectileCollisionTypeGenerator : ProjectileBaseCollisionTypeGenerator<Hitscan3DProjectileModificationType>
    { }
}
