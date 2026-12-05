using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class SpawnInDefault_CachedGameAction : ICachedGameAction
    {
        [SerializeField]
        private SelfType m_WhichSimpleSpawnPool;

        [SerializeField, ShowIf(nameof(m_WhichSimpleSpawnPool), SelfType.CustomGameObject)]
        private SimpleSpawnPool m_SimpleSpawnPool;

        private GameObject m_Self;
        public ICachedGameAction Clone()
        {
            return new SpawnInDefault_CachedGameAction
            {
                m_WhichSimpleSpawnPool = m_WhichSimpleSpawnPool,
                m_SimpleSpawnPool = m_SimpleSpawnPool
            };
        }

        public void Execute()
        {
            m_SimpleSpawnPool?.SpawnInDefault();
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            if (gameObj == null)
            {
                return false;
            }

            m_Self = gameObj;

            if (m_WhichSimpleSpawnPool == SelfType.CustomGameObject)
            {
                return m_SimpleSpawnPool != null;
            }

            return gameObj.TryGetComponent(out m_SimpleSpawnPool);
        }
    }
}
