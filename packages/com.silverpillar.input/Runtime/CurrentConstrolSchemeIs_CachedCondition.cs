using SilverPillar.Core;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SilverPillar.Input
{
    [Serializable]
    public class CurrentConstrolSchemeIs_CachedCondition : ICachedCondition
    {
        [SerializeField]
        private SelfType m_WhichPlayerInput;

        [SerializeField, ShowIf(nameof(m_WhichPlayerInput), SelfType.CustomGameObject)]
        private PlayerInput m_PlayerInput;

        [SerializeField, HideIf(nameof(HasCustomPlayerInputActions))]
        [Tooltip("Optional: Assign your InputActionAsset to populate the control scheme dropdown in the Inspector.")]
        private InputActionAsset m_ControlSchemeSourceAsset;

        [SerializeField, ValueDropdown(nameof(GetAvailableControlSchemes))]
        private string m_ControlSchemeName;

        [SerializeField]
        private bool m_IgnoreCase = true;

        private bool HasCustomPlayerInputActions =>
            m_WhichPlayerInput == SelfType.CustomGameObject &&
            m_PlayerInput != null &&
            m_PlayerInput.actions != null;

        private IEnumerable<string> GetAvailableControlSchemes()
        {
            InputActionAsset asset = HasCustomPlayerInputActions
                ? m_PlayerInput.actions
                : m_ControlSchemeSourceAsset;

            if (asset == null)
            {
                yield break;
            }

            foreach (InputControlScheme scheme in asset.controlSchemes)
            {
                yield return scheme.name;
            }
        }

        public ICachedCondition Clone()
        {
            return new CurrentConstrolSchemeIs_CachedCondition
            {
                m_WhichPlayerInput = m_WhichPlayerInput,
                m_PlayerInput = m_PlayerInput,
                m_ControlSchemeSourceAsset = m_ControlSchemeSourceAsset,
                m_ControlSchemeName = m_ControlSchemeName,
                m_IgnoreCase = m_IgnoreCase
            };
        }

        public GameObject GetGameObject()
        {
            return m_PlayerInput != null ? m_PlayerInput.gameObject : null;
        }

        public bool IsFulfilled()
        {
            if (m_PlayerInput == null || string.IsNullOrEmpty(m_PlayerInput.currentControlScheme))
            {
                return false;
            }

            StringComparison comparison = m_IgnoreCase
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            return string.Equals(m_PlayerInput.currentControlScheme, m_ControlSchemeName, comparison);
        }

        public bool SetGameObject(GameObject gameObj)
        {
            if (m_WhichPlayerInput == SelfType.CustomGameObject)
            {
                return m_PlayerInput != null;
            }

            if (gameObj == null)
            {
                m_PlayerInput = null;
                return false;
            }

            return gameObj.TryGetComponent(out m_PlayerInput);
        }
    }
}
