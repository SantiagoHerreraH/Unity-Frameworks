using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Projectile
{
    public enum WhenToShootChained
    {
        OnSpawn,
        OnAllFinishedSpawning
    }

    [CreateAssetMenu(fileName = "ChainedProjectileType", menuName = "SilverPillar/Projectile/ProjectileTypes/ChainedProjectileType")]
    public class ChainedProjectileType : ProjectileBaseType
    {
        [Title("Spawning")]

        [SerializeField]
        private ChainedSpawningType m_ChainedSpawningType;

        [SerializeField]
        private DirectionType m_SpawningDirectionType;

        [SerializeField]
        private RotationType m_SpawningRotationType;

        [SerializeField]
        private ScaleType m_SpawningScaleType;

        [Title("Shooting")]
        [SerializeField]
        private WhenToShootChained m_WhenToShootChained;
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_DelayToShoot;

        [SerializeField, Tooltip("Values apply when shot and in air")]
        private DirectionType m_DirectionType;

        [SerializeField, Tooltip("Values apply when shot and in air")]
        private RotationType m_RotationType;

        [SerializeField, Tooltip("Values apply when shot and in air")]
        private ScaleType m_ScaleType;

        [Title("Collision Types")]
        [SerializeField]
        private List<ChainedProjectileCollisionType> m_CollisionTypes;

    }

    [Serializable]
    public class ChainedProjectileData
    {
        [Title("Spawning")]

        [SerializeField]
        private ChainedSpawningData m_ChainedSpawningType;

        [SerializeField]
        private DirectionData m_SpawningDirectionType;

        [SerializeField]
        private RotationData m_SpawningRotationType;

        [SerializeField]
        private ScaleData m_SpawningScaleType;

        [Title("Shooting")]
        [SerializeField]
        private WhenToShootChained m_WhenToShootChained;
        [OdinSerialize, ShowInInspector]
        private ICachedScore m_DelayToShoot;

        [SerializeField, Tooltip("Values apply when shot and in air")]
        private DirectionData m_DirectionType;

        [SerializeField, Tooltip("Values apply when shot and in air")]
        private RotationData m_RotationType;

        [SerializeField, Tooltip("Values apply when shot and in air")]
        private ScaleData m_ScaleType;

        [Title("Collision Types")]
        [SerializeField]
        private List<ChainedProjectileCollisionData> m_CollisionTypes;
    }
}
