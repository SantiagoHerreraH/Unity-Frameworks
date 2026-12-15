using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "RetrieveObjectType", menuName = "SilverPillar/Projectile/Weapon/Core/RetrieveObjectType")]
    public class RetrieveObjectType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private RetrieveObjectData m_RetrieveObjectData;

        public RetrieveObjectData CreateData()
        {
            return m_RetrieveObjectData.Clone();
        }
    }

    [Serializable]
    public struct RetrieveObjectData
    {
        public enum WhereToRetrieveObjectsToSpawnFrom
        {
            RetrieveChildren,
            RetrieveThemFromOtherWeaponsInScene,
        }
        public enum WhenToRetrieveTheObjects
        {
            OnceOnStart,
            OnceOnFirstShoot,
            OnEveryShoot
        }

        [SerializeField]
        private WhereToRetrieveObjectsToSpawnFrom m_WhereToRetrieveObjectsToSpawnFrom;

        [SerializeField]
        private WhenToRetrieveTheObjects m_WhenToRetrieveTheObjects;

        [OdinSerialize]
        private IInteractionCondition m_ConditionToRetrieveObjects;

        public RetrieveObjectData Clone()
        {
            return new RetrieveObjectData { }; //complete this
        }
    }
}
