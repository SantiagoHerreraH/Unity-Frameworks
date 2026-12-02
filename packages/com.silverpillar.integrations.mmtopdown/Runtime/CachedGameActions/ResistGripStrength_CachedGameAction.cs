using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    [Serializable]
    public class ResistGripStrength_CachedGameAction : ICachedGameAction
    {
        [Title("Data")]
        [SerializeField]
        private WhereToGetComponentFrom m_WhereToGetCharacterGrabComponentFrom;

        private bool m_ShowBool => m_WhereToGetCharacterGrabComponentFrom == WhereToGetComponentFrom.SelfAndChildren || m_WhereToGetCharacterGrabComponentFrom == WhereToGetComponentFrom.Parent;
        [SerializeField, ShowIf(nameof(m_ShowBool))]
        private bool m_GetComponentEvenIfGameObjectIsDisabled = true;

        [SerializeField, ShowIf(nameof(m_WhereToGetCharacterGrabComponentFrom), WhereToGetComponentFrom.Custom)]
        private CharacterGrabCarryAndThrow m_CharacterGrabCarryAndThrow;

        [OdinSerialize, ShowInInspector, Tooltip("If negative, will add to the current grip strength.")]
        private ICachedScore m_ResistValue;

        [Title("Debug")]
        [SerializeField]
        private bool m_PrintWarningIfCharacterGrabIsNull;

        private GameObject m_Self;

        public ICachedGameAction Clone()
        {
            return new ResistGripStrength_CachedGameAction
            {
                m_WhereToGetCharacterGrabComponentFrom = m_WhereToGetCharacterGrabComponentFrom,
                m_GetComponentEvenIfGameObjectIsDisabled = m_GetComponentEvenIfGameObjectIsDisabled,
                m_CharacterGrabCarryAndThrow = m_CharacterGrabCarryAndThrow,
                m_ResistValue = m_ResistValue?.Clone(),
                m_PrintWarningIfCharacterGrabIsNull = m_PrintWarningIfCharacterGrabIsNull,
                m_Self = m_Self
            };
        }

        public void Execute()
        {
            if (m_CharacterGrabCarryAndThrow == null)
            {
                if (m_PrintWarningIfCharacterGrabIsNull)
                {
                    Debug.LogWarning(
                        $"[{nameof(ResistGripStrength_CachedGameAction)}] " +
                        $"Cannot resist grip strength on '{(m_Self != null ? m_Self.name : "NULL")}': " +
                        $"the CharacterGrabCarryAndThrow component is missing or has been destroyed.",
                        m_Self);
                }

                return;
            }

            if (m_ResistValue == null)
            {
                Debug.LogError(
                    $"[{nameof(ResistGripStrength_CachedGameAction)}] " +
                    $"Cannot resist grip strength on '{(m_Self != null ? m_Self.name : "NULL")}': " +
                    $"no resist value calculator has been assigned.",
                    m_Self);

                return;
            }

            m_CharacterGrabCarryAndThrow.ResistGripStrength(
                m_ResistValue.CalculateScore());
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
                    $"[{nameof(ResistGripStrength_CachedGameAction)}] " +
                    $"Cannot initialize: the provided GameObject is null or has been destroyed.");

                return false;
            }

            m_Self = gameObj;

            if (m_ResistValue == null)
            {
                Debug.LogError(
                    $"[{nameof(ResistGripStrength_CachedGameAction)}] " +
                    $"Cannot initialize on '{m_Self.name}': " +
                    $"no resist value calculator has been assigned.",
                    m_Self);

                return false;
            }

            if (!m_ResistValue.SetGameObject(m_Self))
            {
                Debug.LogError(
                    $"[{nameof(ResistGripStrength_CachedGameAction)}] " +
                    $"Cannot initialize on '{m_Self.name}': " +
                    $"the resist value calculator '{m_ResistValue.GetType().Name}' " +
                    $"failed to initialize.",
                    m_Self);

                return false;
            }

            switch (m_WhereToGetCharacterGrabComponentFrom)
            {
                case WhereToGetComponentFrom.Self:
                    m_CharacterGrabCarryAndThrow =
                        m_Self.GetComponent<CharacterGrabCarryAndThrow>();
                    break;
                case WhereToGetComponentFrom.SelfAndChildren:
                    m_CharacterGrabCarryAndThrow =
                        m_Self.GetComponentInChildren<CharacterGrabCarryAndThrow>(m_GetComponentEvenIfGameObjectIsDisabled);
                    break;
                case WhereToGetComponentFrom.Parent:
                    m_CharacterGrabCarryAndThrow =
                        m_Self.GetComponentInParent<CharacterGrabCarryAndThrow>(m_GetComponentEvenIfGameObjectIsDisabled);
                    break;
                case WhereToGetComponentFrom.Custom:
                    break;
                default:
                    break;
            }


            if (m_CharacterGrabCarryAndThrow == null)
            {
                if (m_PrintWarningIfCharacterGrabIsNull)
                {
                    Debug.LogWarning(
                        $"[{nameof(ResistGripStrength_CachedGameAction)}] " +
                        $"Cannot initialize on '{m_Self.name}': " +
                        $"no CharacterGrabCarryAndThrow component could be resolved " +
                        $"using '{m_WhereToGetCharacterGrabComponentFrom}'.",
                        m_Self);
                }

                return false;
            }

            return true;
        }
    }
}