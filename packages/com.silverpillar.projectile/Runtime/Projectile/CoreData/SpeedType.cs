using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "SpeedType", menuName = "SilverPillar/Projectile/Projectile/Core/SpeedType")]
    public class SpeedType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private SpeedData m_SpeedData;

        public SpeedData CreateData()
        {
            return m_SpeedData.Clone();
        }
    }

    [Serializable]
    public struct SpeedData
    {
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_Speed;
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_Acceleration;

        public SpeedData Clone()
        {
            return new SpeedData
            {
                m_Speed = this.m_Speed.Clone(),
                m_Acceleration = this.m_Acceleration.Clone()
            };
        }
    }
}
