using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class Respawn_CachedGameAction : ICachedGameAction
    {
        [SerializeField]
        private SelfType m_WhichSpawnObject;
        [SerializeField, ShowIf(nameof(m_WhichSpawnObject), SelfType.CustomGameObject)]
        private SpawnObject m_SpawnObject;
        private GameObject m_Self;
        public ICachedGameAction Clone()
        {
            return new Respawn_CachedGameAction {
            
                m_WhichSpawnObject = m_WhichSpawnObject,
                m_SpawnObject = m_SpawnObject,
                m_Self = m_Self

            };
        }

        public void Execute()
        {
            m_SpawnObject?.Respawn();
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

            if (m_WhichSpawnObject == SelfType.ThisGameObject)
            {
               return  m_Self.TryGetComponent(out m_SpawnObject);
            }

            return m_SpawnObject != null;
        }
    }
}
