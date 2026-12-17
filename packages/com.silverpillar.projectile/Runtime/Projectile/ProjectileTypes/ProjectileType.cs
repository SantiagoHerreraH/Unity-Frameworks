using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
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
        [Title("Collision Types")]
        [SerializeField]
        private List<ProjectileCollisionType> m_ProjectileCollisionTypes;

        public ProjectData CreateData()
        {
            return new ProjectData { };//complete this
        }

    }

    [Serializable]
    public class ProjectData
    {
        [Title("Speed")]
        [OdinSerialize, ShowInInspector]
        private SpeedData m_SpeedType;

        [Title("Movement Direction")]
        [OdinSerialize, ShowInInspector]
        private DirectionData m_DirectionType;

        [Title("Rotation")]
        [OdinSerialize, ShowInInspector]
        private RotationData m_RotationTypesToChooseFrom;

        [Title("Collision Types")]
        [OdinSerialize, ShowInInspector]
        private List<ProjectileCollisionData> m_ProjectileCollisionTypes;
    }
}
