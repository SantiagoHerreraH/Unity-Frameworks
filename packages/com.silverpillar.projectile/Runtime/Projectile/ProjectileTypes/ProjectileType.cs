using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ProjectileType", menuName = "SilverPillar/Projectile/ProjectileTypes/ProjectileType")]
    public class ProjectileType : ProjectileBaseType
    {
        [Title("Speed")]
        [SerializeField]
        private SpeedType m_SpeedType;
        [Title("Movement Direction")]
        [SerializeField]
        private DirectionType m_DirectionType;
        [Title("Rotation")]
        [SerializeField]
        private RotationType m_RotationTypesToChooseFrom;

        public override GameObject GenerateProjectile()
        {
            throw new NotImplementedException();
        }
    }
}
