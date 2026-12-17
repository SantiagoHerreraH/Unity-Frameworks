using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ProjectileCollisionType", menuName = "SilverPillar/Projectile/Projectile/CollisionTypes/ProjectileCollisionType")]
    public class ProjectileCollisionType : ProjectileBaseCollisionType<ProjectileModificationType, ProjectileModificationData>
    { }

    [Serializable]
    public class ProjectileCollisionData : ProjectileBaseCollisionData<ProjectileModificationData> { }
}
