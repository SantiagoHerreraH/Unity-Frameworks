using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ProjectileTypeGenerator", menuName = "SilverPillar/Projectile/ProjectileTypeGenerators/ProjectileTypeGenerator")]
    public class ProjectileTypeGenerator : ProjectileBaseType
    {
        [Title("Speed")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<SpeedType> m_SpeedTypesToChooseFrom;
        [Title("Movement Direction")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<DirectionType> m_DirectionTypesToChooseFrom;
        [Title("Rotation")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<RotationType> m_RotationTypesToChooseFrom;

        public override GameObject GenerateProjectile()
        {
            throw new NotImplementedException();
        }
    }
}
