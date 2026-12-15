using SilverPillar.Core;
using UnityEngine;

namespace SilverPillar.Projectile
{
    public abstract class ProjectileBaseType : SaveableScriptableObject
    {
        public abstract GameObject GenerateProjectile();
    }
}
