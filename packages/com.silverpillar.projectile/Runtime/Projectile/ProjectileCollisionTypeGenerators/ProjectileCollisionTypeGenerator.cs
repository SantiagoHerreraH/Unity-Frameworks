using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ProjectileCollisionTypeGenerator", menuName = "SilverPillar/Projectile/Projectile/CollisionTypeGenerators/ProjectileCollisionTypeGenerator")]
    public class ProjectileCollisionTypeGenerator : ProjectileBaseCollisionTypeGenerator<ProjectileModificationType>
    {}
}
