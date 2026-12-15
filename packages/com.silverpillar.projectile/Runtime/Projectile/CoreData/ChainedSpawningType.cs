using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Projectile
{
    [CreateAssetMenu(fileName = "ChainedSpawningType", menuName = "SilverPillar/Projectile/Projectile/Core/ChainedSpawningType")]
    public class ChainedSpawningType : SaveableScriptableObject
    {
        [OdinSerialize, ShowInInspector]
        private ChainedSpawningData m_ChainedSpawningData;

        public ChainedSpawningData CreateData()
        {
            return m_ChainedSpawningData.Clone();
        }

    }

    //all of them at once, delay of x seconds between each
    // spawn in place or raycast towards local or world direction and spawn on hit with layer mask

    [Serializable]
    public struct ChainedSpawningData
    {
        public enum WhereToSpawn
        {
            SpawnInPlace,
            SpwnInRaycastHitFromPlace
        }

        [OdinSerialize, ShowInInspector]
        public ICachedScore DistanceBetweenProjectiles;
        [OdinSerialize, ShowInInspector]
        public IntCachedScore MaxProjectileNumber;
        [SerializeField]
        private WhereToSpawn m_WhereToSpawn;
        [SerializeField, ShowIf(nameof(m_WhereToSpawn), WhereToSpawn.SpwnInRaycastHitFromPlace), Tooltip("Self means weapon space")]
        private Space m_RaycastDirectionSpace; // self means weapon space
        [SerializeField, ShowIf(nameof(m_WhereToSpawn), WhereToSpawn.SpwnInRaycastHitFromPlace)]
        private Vector3 m_RaycastDirection;
        [SerializeField, ShowIf(nameof(m_WhereToSpawn), WhereToSpawn.SpwnInRaycastHitFromPlace)]
        private float m_RaycastLength;

        public ChainedSpawningData Clone()
        {
            return new ChainedSpawningData { };//finish this
        }

    }
}
