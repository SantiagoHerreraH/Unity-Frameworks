using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class SpawnCount_CachedScore : ICachedScore
    {
        private enum WhichSpawnCount
        {
            SpawnPoolNumber,
            NeverSpawnedNumber,
            CurrentlySpawnedNumber,
            DespawnedNumber
        }

        [SerializeField]
        private SelfType m_WhichSpawnPool;

        [SerializeField, ShowIf(nameof(m_WhichSpawnPool), SelfType.CustomGameObject)]
        private SpawnPool m_SpawnPool;

        [SerializeField]
        private WhichSpawnCount m_WhichSpawnCount;

        private GameObject m_Self;

        public float CalculateScore()
        {
            if (m_SpawnPool == null)
                return 0f;

            return m_WhichSpawnCount switch
            {
                WhichSpawnCount.SpawnPoolNumber =>
                    m_SpawnPool.SpawnPoolNumber(),

                WhichSpawnCount.NeverSpawnedNumber =>
                    m_SpawnPool.NeverSpawnedNumber(),

                WhichSpawnCount.CurrentlySpawnedNumber =>
                    m_SpawnPool.CurrentlySpawnedNumber(),

                WhichSpawnCount.DespawnedNumber =>
                    m_SpawnPool.DespawnedNumber(),

                _ => 0f
            };
        }

        public ICachedScore Clone()
        {
            return new SpawnCount_CachedScore
            {
                m_WhichSpawnPool = m_WhichSpawnPool,
                m_SpawnPool = m_SpawnPool,
                m_WhichSpawnCount = m_WhichSpawnCount,
                m_Self = m_Self
            };
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject self)
        {
            m_Self = self;

            if (self == null)
                return false;

            switch (m_WhichSpawnPool)
            {
                case SelfType.ThisGameObject:
                    return self.TryGetComponent(out m_SpawnPool);

                case SelfType.CustomGameObject:
                    return m_SpawnPool != null;

                default:
                    return false;
            }
        }
    }
}