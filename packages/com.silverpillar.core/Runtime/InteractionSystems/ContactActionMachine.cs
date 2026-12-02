using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Core
{
    public class ContactActionMachine : SerializedMonoBehaviour
    {
        [Flags]
        private enum WhenToRegister
        {
            None = 0,
            OnTriggerEnter = 1 << 0,
            OnTriggerEnter2D = 1 << 1,
            OnCollisionEnter = 1 << 2,
            OnCollisionEnter2D = 1 << 3,

            All = OnTriggerEnter
                | OnTriggerEnter2D
                | OnCollisionEnter
                | OnCollisionEnter2D
        }

        [Flags]
        private enum WhenToUnregister
        {
            None = 0,
            OnTriggerExit = 1 << 0,
            OnTriggerExit2D = 1 << 1,
            OnCollisionExit = 1 << 2,
            OnCollisionExit2D = 1 << 3,

            All = OnTriggerExit
                | OnTriggerExit2D
                | OnCollisionExit
                | OnCollisionExit2D
        }

        private enum WhenToActOnRegistered
        {
            DontActAutomatically,
            OnRegister,
            OnUnregister
        }

        private enum ProtocolOnTryToRegisterNewAndNoSpaceLeft
        {
            DontRegisterNew,
            UnregisterOldestAndRegisterNew
        }


        [Header("Registration Conditions")]

        [SerializeField]
        private LayerMask m_CollisionLayerMask;

        [OdinSerialize, ShowInInspector]
        private ICachedCondition m_ConditionToRegister;


        [Header("Registration Triggers")]
        [SerializeField]
        private WhenToRegister m_WhenToRegister = WhenToRegister.All;

        [SerializeField]
        private WhenToUnregister m_WhenToUnregister = WhenToUnregister.All;


        [Header("Registration Limits")]

        [SerializeField, Min(0), Tooltip("Zero means infinite")]
        private int m_MaxGameObjectsToRegister = 1;

        [SerializeField, ShowIf("@m_MaxGameObjectsToRegister > 0")]
        private ProtocolOnTryToRegisterNewAndNoSpaceLeft
            m_ProtocolOnTryToRegisterNewAndNoSpaceLeft;

        [Header("Side Cases")]

        [SerializeField]
        private bool m_KeepObjectsRegisteredIfRegisteredObjectsDeactivated;

        [Title("Action")]

        [SerializeField]
        private WhenToActOnRegistered m_WhenToActOnRegistered;

        [SerializeField]
        private UnityEvent<GameObject> m_ActOnRegistered;


        [Title("Debug")]

        [ReadOnly, SerializeField]
        private List<GameObject> m_RegisteredGameObjects = new();


        public IReadOnlyList<GameObject> RegisteredGameObjects
        {
            get { return m_RegisteredGameObjects; }
        }

        public int RegisteredGameObjectCount
        {
            get { return m_RegisteredGameObjects.Count; }
        }

        public bool RegisterGameObject(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return false;
            }

            if (!m_KeepObjectsRegisteredIfRegisteredObjectsDeactivated)
            {
                if (!gameObject.activeInHierarchy)
                {
                    return false;
                }

                UnregisterDeactivatedGameObjects();
            }

            bool isFull = m_MaxGameObjectsToRegister > 0
                && m_RegisteredGameObjects.Count >= m_MaxGameObjectsToRegister;

            if (isFull &&
                m_ProtocolOnTryToRegisterNewAndNoSpaceLeft ==
                ProtocolOnTryToRegisterNewAndNoSpaceLeft.DontRegisterNew)
            {
                return false;
            }

            if (m_RegisteredGameObjects.Contains(gameObject))
            {
                return false;
            }

            if (m_ConditionToRegister != null &&
                m_ConditionToRegister.SetGameObject(gameObject) &&
                !m_ConditionToRegister.IsFulfilled())
            {
                return false;
            }

            if (!m_CollisionLayerMask.Contains(gameObject.layer))
            {
                return false;
            }

            if (isFull)
            {
                UnregisterGameObjectAt(0);
            }

            m_RegisteredGameObjects.Add(gameObject);

            if (m_WhenToActOnRegistered == WhenToActOnRegistered.OnRegister)
            {
                ActOnRegistered(gameObject);
            }

            return true;
        }

        public bool UnregisterGameObject(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return false;
            }

            int index = m_RegisteredGameObjects.IndexOf(gameObject);

            if (index < 0)
            {
                return false;
            }

            UnregisterGameObjectAt(index);

            return true;
        }

        private void UnregisterDeactivatedGameObjects()
        {
            for (int i = m_RegisteredGameObjects.Count - 1; i >= 0; i--)
            {
                GameObject registeredGameObject = m_RegisteredGameObjects[i];

                if (registeredGameObject == null ||
                    !registeredGameObject.activeInHierarchy)
                {
                    UnregisterGameObjectAt(i);
                }
            }
        }

        private void UnregisterGameObjectAt(int index)
        {
            GameObject registeredGameObject = m_RegisteredGameObjects[index];

            m_RegisteredGameObjects.RemoveAt(index);

            if (m_WhenToActOnRegistered == WhenToActOnRegistered.OnUnregister)
            {
                ActOnRegistered(registeredGameObject);
            }
        }

        public void ActOnRegistered(GameObject gameObject)
        {
            if (gameObject == null)
            {
                return;
            }

            m_ActOnRegistered?.Invoke(gameObject);
        }

        public void ActOnAllRegistered()
        {
            for (int i = 0; i < m_RegisteredGameObjects.Count; i++)
            {
                GameObject registeredGameObject = m_RegisteredGameObjects[i];

                if (registeredGameObject != null)
                {
                    ActOnRegistered(registeredGameObject);
                }
            }
        }

        public void ClearRegisteredGameObjects()
        {
            m_RegisteredGameObjects.Clear();
        }

        public bool IsRegistered(GameObject gameObject)
        {
            return gameObject != null
                && m_RegisteredGameObjects.Contains(gameObject);
        }


        private bool ShouldRegister(WhenToRegister registrationType)
        {
            return (m_WhenToRegister & registrationType) != 0;
        }

        private bool ShouldUnregister(WhenToUnregister deRegistrationType)
        {
            return (m_WhenToUnregister & deRegistrationType) != 0;
        }


        private void OnTriggerEnter(Collider other)
        {
            if (!ShouldRegister(WhenToRegister.OnTriggerEnter))
            {
                return;
            }

            RegisterGameObject(other.gameObject);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (!ShouldRegister(WhenToRegister.OnTriggerEnter2D))
            {
                return;
            }

            RegisterGameObject(collision.gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!ShouldRegister(WhenToRegister.OnCollisionEnter))
            {
                return;
            }

            RegisterGameObject(collision.gameObject);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!ShouldRegister(WhenToRegister.OnCollisionEnter2D))
            {
                return;
            }

            RegisterGameObject(collision.gameObject);
        }


        private void OnCollisionExit(Collision collision)
        {
            if (!ShouldUnregister(WhenToUnregister.OnCollisionExit))
            {
                return;
            }

            UnregisterGameObject(collision.gameObject);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (!ShouldUnregister(WhenToUnregister.OnCollisionExit2D))
            {
                return;
            }

            UnregisterGameObject(collision.gameObject);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!ShouldUnregister(WhenToUnregister.OnTriggerExit))
            {
                return;
            }

            UnregisterGameObject(other.gameObject);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!ShouldUnregister(WhenToUnregister.OnTriggerExit2D))
            {
                return;
            }

            UnregisterGameObject(other.gameObject);
        }
    }
}