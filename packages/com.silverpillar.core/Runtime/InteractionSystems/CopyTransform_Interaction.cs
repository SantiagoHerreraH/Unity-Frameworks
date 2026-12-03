using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class CopyTransform_Interaction : IInteraction
    {
        [Serializable]
        private struct OffsetData
        {
            public Space SpaceOfOffset;
            public Vector3 Offset;
        }

        private enum CopyDirection
        {
            FromSelfToOther,
            FromOtherToSelf,
        }

        [Title("Copy Settings")]
        [SerializeField]
        private CopyDirection m_CopyDirection;

        [Title("Position")]
        [SerializeField]
        private bool m_CopyPosition;
        [SerializeField, ShowIf(nameof(m_CopyPosition))]
        private OffsetData m_PositionOffsetData;

        [Title("Rotation")]
        [SerializeField]
        private bool m_CopyRotation;
        [SerializeField, ShowIf(nameof(m_CopyRotation)), Tooltip("Offset is interpreted as euler angle offset in rotation")]
        private OffsetData m_RotationOffsetData;

        [Title("Scale")]
        [SerializeField]
        private bool m_CopyScale;
        [SerializeField, ShowIf(nameof(m_CopyScale))]
        private OffsetData m_ScaleOffsetData;

        private GameObject m_Self;

        public CopyTransform_Interaction()
        {
        }

        public CopyTransform_Interaction(CopyTransform_Interaction other)
        {
            m_CopyDirection = other.m_CopyDirection;
            m_CopyPosition = other.m_CopyPosition;
            m_PositionOffsetData = other.m_PositionOffsetData;
            m_CopyRotation = other.m_CopyRotation;
            m_RotationOffsetData = other.m_RotationOffsetData;
            m_CopyScale = other.m_CopyScale;
            m_ScaleOffsetData = other.m_ScaleOffsetData;
            m_Self = other.m_Self;
        }

        public IInteraction Clone()
        {
            return new CopyTransform_Interaction(this);
        }

        public GameObject GetSelf()
        {
            return m_Self;
        }

        public void Interact(GameObject target)
        {
            if (m_Self == null)
            {
                Debug.LogError($"[{nameof(CopyTransform_Interaction)}] Self is null.");
                return;
            }

            if (target == null)
            {
                Debug.LogError($"[{nameof(CopyTransform_Interaction)}] Target is null.", m_Self);
                return;
            }

            Transform sourceTransform = m_CopyDirection == CopyDirection.FromSelfToOther ? m_Self.transform : target.transform;
            Transform destinationTransform = m_CopyDirection == CopyDirection.FromSelfToOther ? target.transform : m_Self.transform;

            if (m_CopyPosition)
            {
                CopyPosition(sourceTransform, destinationTransform);
            }

            if (m_CopyRotation)
            {
                CopyRotation(sourceTransform, destinationTransform);
            }

            if (m_CopyScale)
            {
                CopyScale(sourceTransform, destinationTransform);
            }
        }

        private void CopyPosition(Transform source, Transform destination)
        {
            if (m_PositionOffsetData.SpaceOfOffset == Space.Self)
            {
                destination.position = source.TransformPoint(m_PositionOffsetData.Offset);
            }
            else
            {
                destination.position = source.position + m_PositionOffsetData.Offset;
            }
        }

        private void CopyRotation(Transform source, Transform destination)
        {
            Quaternion offsetRotation = Quaternion.Euler(m_RotationOffsetData.Offset);

            if (m_RotationOffsetData.SpaceOfOffset == Space.Self)
            {
                destination.rotation = source.rotation * offsetRotation;
            }
            else
            {
                destination.rotation = offsetRotation * source.rotation;
            }
        }

        private void CopyScale(Transform source, Transform destination)
        {
            if (m_ScaleOffsetData.SpaceOfOffset == Space.Self)
            {
                destination.localScale = source.localScale + m_ScaleOffsetData.Offset;
            }
            else
            {
                Vector3 targetLossyScale = source.lossyScale + m_ScaleOffsetData.Offset;
                if (destination.parent != null)
                {
                    Vector3 parentLossyScale = destination.parent.lossyScale;
                    destination.localScale = new Vector3(
                        parentLossyScale.x != 0f ? targetLossyScale.x / parentLossyScale.x : destination.localScale.x,
                        parentLossyScale.y != 0f ? targetLossyScale.y / parentLossyScale.y : destination.localScale.y,
                        parentLossyScale.z != 0f ? targetLossyScale.z / parentLossyScale.z : destination.localScale.z
                    );
                }
                else
                {
                    destination.localScale = targetLossyScale;
                }
            }
        }

        public bool SetSelf(GameObject self)
        {
            if (self == null)
            {
                Debug.LogError($"[{nameof(CopyTransform_Interaction)}] Cannot set self because {nameof(self)} is null.");
                return false;
            }

            m_Self = self;
            return true;
        }
    }
}
