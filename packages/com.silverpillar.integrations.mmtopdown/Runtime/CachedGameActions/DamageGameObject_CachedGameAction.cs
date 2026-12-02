using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    [Serializable]
    public class DamageGameObject_CachedGameAction : ICachedGameAction
    {
        [Title("Damage")]
        [SerializeField]
        private SelfType m_WhichDamage;
        [SerializeField, ShowIf(nameof(m_WhichDamage), SelfType.CustomGameObject)]
        private Damage m_Damage;

        [Title("Target")]
        [OdinSerialize, ShowInInspector]
        private IGameObjectCalculator m_Target;

        [Title("Debug")]
        [SerializeField]
        private bool m_PrintCurrentTarget;

        private GameObject m_Self;

        public ICachedGameAction Clone()
        {
            return new DamageGameObject_CachedGameAction
            {
                m_WhichDamage = m_WhichDamage,
                m_Damage = m_Damage,
                m_Target = m_Target.Clone(),
                m_PrintCurrentTarget = m_PrintCurrentTarget,
                m_Self = m_Self
            };
        }

        public void Execute()
        {
            if (m_Damage == null)
            {
                Debug.LogError(
                    $"[{nameof(DamageGameObject_CachedGameAction)}] " +
                    $"Cannot execute on '{m_Self?.name ?? "NULL"}': " +
                    $"the Damage component is missing or has been destroyed.",
                    m_Self);

                return;
            }

            var target = m_Target?.CalculateGameObject();

            if (target == null)
            {
                Debug.LogError(
                    $"[{nameof(DamageGameObject_CachedGameAction)}] " +
                    $"Cannot apply damage on behalf of '{m_Self?.name ?? "NULL"}': " +
                    $"the target calculator is missing or returned a null GameObject.",
                    m_Self);

                return;
            }

            if (m_PrintCurrentTarget)
            {
                Debug.Log(
                    $"[{nameof(DamageGameObject_CachedGameAction)}] " +
                    $"'{m_Self?.name ?? "NULL"}' is applying damage to '{target.name}' " +
                    $"using the Damage component on '{m_Damage.gameObject.name}'.",
                    m_Self);
            }

            m_Damage.Apply(target);
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            if (gameObj == null)
            {
                Debug.LogError(
                    $"[{nameof(DamageGameObject_CachedGameAction)}] " +
                    $"Cannot initialize the cached game action: " +
                    $"the provided GameObject is null or has been destroyed.");

                return false;
            }

            m_Self = gameObj;

            if (m_Target == null)
            {
                Debug.LogError(
                    $"[{nameof(DamageGameObject_CachedGameAction)}] " +
                    $"Cannot initialize on '{m_Self.name}': " +
                    $"no target calculator has been assigned.",
                    m_Self);

                return false;
            }

            bool allRight = m_Target.SetGameObject(gameObj);

            if (!allRight)
            {
                Debug.LogError(
                    $"[{nameof(DamageGameObject_CachedGameAction)}] " +
                    $"Cannot initialize on '{m_Self.name}': " +
                    $"the target calculator '{m_Target.GetType().Name}' " +
                    $"failed to initialize.",
                    m_Self);

                return false;
            }

            if (m_WhichDamage == SelfType.ThisGameObject)
            {
                m_Damage = m_Self.GetComponent<Damage>();
            }

            if (m_Damage == null)
            {
                Debug.LogError(
                    $"[{nameof(DamageGameObject_CachedGameAction)}] " +
                    $"Cannot initialize on '{m_Self.name}': " +
                    (m_WhichDamage == SelfType.ThisGameObject
                        ? $"no Damage component was found on the GameObject."
                        : $"the custom Damage component is missing or has been destroyed."),
                    m_Self);

                return false;
            }

            return true;
        }
    }
}