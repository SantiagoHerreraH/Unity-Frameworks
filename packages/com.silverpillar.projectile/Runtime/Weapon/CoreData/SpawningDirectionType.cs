using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "SpawningDirectionType", menuName = "SilverPillar/Projectile/Weapon/Core/SpawningDirectionType")]
    public class SpawningDirectionType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private SpawningDirectionData m_SpawningDirectionData;

        public DirectionData Clone()
        {
            return m_SpawningDirectionData.Clone();
        }
    }


    [Serializable]
    public struct SpawningDirectionData
    {
        public enum InitialDirection
        {
            LocalDirection,
            WorldDirection,
            TowardsTarget,
            AwayFromTarget,
        }

        public enum WhenToCalculateSpawningDirectionTarget
        {
            OnStart,
            OnShoot,
        }
        private bool m_ShowTargetParams =>
            m_InitialDirection == InitialDirection.TowardsTarget ||
            m_InitialDirection == InitialDirection.AwayFromTarget;
        [SerializeField]
        private InitialDirection m_InitialDirection;
        [OdinSerialize, ShowIf(nameof(m_ShowTargetParams))]
        private TargetData m_TargetType;
        [SerializeField, ShowIf(nameof(m_ShowTargetParams))]
        private WhenToCalculateSpawningDirectionTarget m_WhenToCalculateTarget;

        [Title("Euler Degrees")]// when applying them, apply them in a way to avoid gimbal lock
        [InfoBox("If initial direction is towards target or away from target, these are interpreted as offsets.")]
        [OdinSerialize, ShowInInspector, Tooltip("If null == 0")]
        private ICachedScore m_XAxis;
        [OdinSerialize, ShowInInspector, Tooltip("If null == 0")]
        private ICachedScore m_YAxis;
        [OdinSerialize, ShowInInspector, Tooltip("If null == 0")]
        private ICachedScore m_ZAxis;

        public DirectionData Clone()
        {
            return new DirectionData
            {
                //Complete this
            };
        }
    }
}
