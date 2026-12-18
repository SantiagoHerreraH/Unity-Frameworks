using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class Respawn_CachedGameAction : ICachedGameAction
    {
        [SerializeField]
        private SelfType m_WhichSpawner;
        [SerializeField, ShowIf(nameof(m_WhichSpawner), SelfType.CustomGameObject)]
        private Spawner m_Spawner;
        private GameObject m_Self;
        public ICachedGameAction Clone()
        {
            return new Respawn_CachedGameAction {
            
                m_WhichSpawner = m_WhichSpawner,
                m_Spawner = m_Spawner,
                m_Self = m_Self

            };
        }

        public void Execute()
        {
            m_Spawner?.Respawn();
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

            if (m_WhichSpawner == SelfType.ThisGameObject)
            {
               return  m_Self.TryGetComponent(out m_Spawner);
            }

            return m_Spawner != null;
        }
    }
}
