using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "RotationType", menuName = "SilverPillar/Projectile/Projectile/Core/RotationType")]
    public class RotationType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private RotationData m_RotationData;

        public RotationData CreateData()
        {
            return m_RotationData.Clone();
        }
    }


    [Serializable]
    public struct RotationData
    {
        public enum ChangeRotationType
        {
            AddFromRotationDecidedByDirection,
            AddFromInitialRotation,
            AddFromPreviousRotation,
            AddFromRotationToTarget,
            SetLocalRotation,
            SetWorldRotation
        }

        [SerializeField]
        private ChangeRotationType m_ChangeRotationType;
        [OdinSerialize, ShowIf(nameof(m_ChangeRotationType), ChangeRotationType.AddFromRotationToTarget)]
        private TargetData m_TargetType;
        [SerializeField, ShowIf(nameof(m_ChangeRotationType), ChangeRotationType.AddFromRotationToTarget)]
        private WhenToCalculateProjectileTarget m_WhenToCalculateTarget;
        private bool m_ShowHowOften =>
            m_ChangeRotationType == ChangeRotationType.AddFromRotationToTarget &&
            m_WhenToCalculateTarget == WhenToCalculateProjectileTarget.OnMove;
        [SerializeField, ShowIf(nameof(m_ShowHowOften))]
        private float m_HowOftenToCalculateTargetOnMove;

        [OdinSerialize, ShowInInspector, Tooltip("If null, the value is 0")]
        private ICachedScore m_XAxisRotation;

        [OdinSerialize, ShowInInspector, Tooltip("If null, the value is 0")]
        private ICachedScore m_YAxisRotation;

        [OdinSerialize, ShowInInspector, Tooltip("If null, the value is 0")]
        private ICachedScore m_ZAxisRotation;

        public RotationData Clone()
        {
            return new RotationData
            {
                //Complete this
            };
        }
    }
}
