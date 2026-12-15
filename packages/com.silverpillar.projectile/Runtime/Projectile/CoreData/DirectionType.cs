using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "DirectionType", menuName = "SilverPillar/Projectile/Projectile/Core/DirectionType")]
    public class DirectionType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private DirectionData m_DirectionData;

        public DirectionData CreateData()
        {
            return m_DirectionData.Clone();
        }
    }

    [Serializable]
    public struct DirectionData
    {
        public enum ChangeDirectionType // all of the addition happens in local space
        {
            AddFromInitialDirection,
            AddFromPreviousDirection,
            AddFromDirectionToTarget
        }

        [SerializeField]
        private ChangeDirectionType m_ChangeDirectionType;
        [OdinSerialize, ShowIf(nameof(m_ChangeDirectionType), ChangeDirectionType.AddFromDirectionToTarget)]
        private TargetData m_TargetType;
        [SerializeField, ShowIf(nameof(m_ChangeDirectionType), ChangeDirectionType.AddFromDirectionToTarget)]
        private WhenToCalculateProjectileTarget m_WhenToCalculateTarget;
        private bool m_ShowHowOften =>
            m_ChangeDirectionType == ChangeDirectionType.AddFromDirectionToTarget &&
            m_WhenToCalculateTarget == WhenToCalculateProjectileTarget.OnMove;
        [SerializeField, ShowIf(nameof(m_ShowHowOften))]
        private float m_HowOftenToCalculateTargetOnMove;

        [InfoBox("The axis are in local space")]
        [OdinSerialize, ShowInInspector, Tooltip("If null == 0")]
        private ICachedScore m_XAxis;
        [OdinSerialize, ShowInInspector, Tooltip("If null == 0")]
        private ICachedScore m_YAxis;

        public DirectionData Clone()
        {
            return new DirectionData
            {
                //Complete this
            };
        }
    }
}
