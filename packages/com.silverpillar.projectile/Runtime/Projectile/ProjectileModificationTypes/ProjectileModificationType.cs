using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ProjectileModificationType", menuName = "SilverPillar/Projectile/ProjectileModificationTypes/ProjectileModificationType")]
    public class ProjectileModificationType : ProjectileBaseModificationType
    {
        [Title("Speed")]
        [SerializeField]
        private DataOperationType m_DataOperationForSpeedType;
        [SerializeField, HideIf(nameof(m_DataOperationForSpeedType), DataOperationType.DontChangeData)]
        private SpeedType m_SpeedType;

        [Title("Movement Direction")]
        [SerializeField]
        private DataOperationType m_DataOperationForMovementDirectionType;
        [SerializeField, HideIf(nameof(m_DataOperationForMovementDirectionType), DataOperationType.DontChangeData)]
        private DirectionType m_MovementDirectionType;

        [Title("Rotation")]
        [SerializeField]
        private DataOperationType m_DataOperationForRotationType;
        [SerializeField, HideIf(nameof(m_DataOperationForRotationType), DataOperationType.DontChangeData)]
        private RotationType m_RotationType;
    }

    public class ProjectileModificationData : ProjectileBaseModificationData
    {
        [Title("Speed")]
        [SerializeField]
        private DataOperationType m_DataOperationForSpeedType;
        [SerializeField, HideIf(nameof(m_DataOperationForSpeedType), DataOperationType.DontChangeData)]
        private SpeedData m_SpeedData;

        [Title("Movement Direction")]
        [SerializeField]
        private DataOperationType m_DataOperationForMovementDirectionType;
        [SerializeField, HideIf(nameof(m_DataOperationForMovementDirectionType), DataOperationType.DontChangeData)]
        private DirectionData m_MovementDirectionData;

        [Title("Rotation")]
        [SerializeField]
        private DataOperationType m_DataOperationForRotationType;
        [SerializeField, HideIf(nameof(m_DataOperationForRotationType), DataOperationType.DontChangeData)]
        private RotationData m_RotationData;
    }
}
