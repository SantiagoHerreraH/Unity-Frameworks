using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ProjectileModificationTypeGenerator", menuName = "SilverPillar/Projectile/ProjectileModificationGenerators/ProjectileModificationTypeGenerator")]
    public class ProjectileModificationTypeGenerator : ProjectileBaseModificationType
    {
        [Title("Speed")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<DataOperationType> m_DataOperationForSpeedType;
        [OdinSerialize, ShowInInspector]
        private ChooseValue<SpeedType> m_ReplaceSpeedTypes;
        [OdinSerialize, ShowInInspector]
        private ChooseValue<SpeedType> m_AddSpeedTypes;
        [Title("Movement Direction")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<DataOperationType> m_DataOperationForDirectionType;
        [OdinSerialize, ShowInInspector]
        private ChooseValue<DirectionType> m_ReplaceDirectionTypes;
        [OdinSerialize, ShowInInspector]
        private ChooseValue<DirectionType> m_AddDirectionTypes;
        [Title("Rotation")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<DataOperationType> m_DataOperationForRotationType;
        [OdinSerialize, ShowInInspector]
        private ChooseValue<RotationType> m_ReplaceRotationTypes;
        [OdinSerialize, ShowInInspector]
        private ChooseValue<RotationType> m_AddRotationTypes;
    }
}
