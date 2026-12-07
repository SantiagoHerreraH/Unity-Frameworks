
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace SilverPillar.Core
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInput))]
    [DefaultExecutionOrder(100)]
    public class InputActionEventListener : MonoBehaviour
    {
        public enum InputValueType
        {
            None,
            Button,
            Float,
            Integer,
            Double,
            Vector2,
            Vector3,
            Vector4,
            Quaternion,
            CallbackContext
        }

        // ??? Input Action Events ????????????????????????????

        [Serializable]
        private class InputActionEvents
        {
            [SerializeField, Required]
            private InputActionReference m_InputAction;

            [SerializeField]
            private InputValueType m_ValueType;

            // ??? No Parameter ??????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.None)]
            private UnityEvent m_OnStarted = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.None)]
            private UnityEvent m_OnPerformed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.None)]
            private UnityEvent m_OnCanceled = new();

            // ??? Button ????????????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Button)]
            private UnityEvent<bool> m_OnButtonStarted = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Button)]
            private UnityEvent<bool> m_OnButtonPerformed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Button)]
            private UnityEvent<bool> m_OnButtonCanceled = new();

            // ??? Float ?????????????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Float)]
            private UnityEvent<float> m_OnFloatStarted = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Float)]
            private UnityEvent<float> m_OnFloatPerformed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Float)]
            private UnityEvent<float> m_OnFloatCanceled = new();

            // ??? Integer ???????????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Integer)]
            private UnityEvent<int> m_OnIntegerStarted = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Integer)]
            private UnityEvent<int> m_OnIntegerPerformed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Integer)]
            private UnityEvent<int> m_OnIntegerCanceled = new();

            // ??? Double ????????????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Double)]
            private UnityEvent<double> m_OnDoubleStarted = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Double)]
            private UnityEvent<double> m_OnDoublePerformed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Double)]
            private UnityEvent<double> m_OnDoubleCanceled = new();

            // ??? Vector2 ???????????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector2)]
            private UnityEvent<Vector2> m_OnVector2Started = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector2)]
            private UnityEvent<Vector2> m_OnVector2Performed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector2)]
            private UnityEvent<Vector2> m_OnVector2Canceled = new();

            // ??? Vector3 ???????????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector3)]
            private UnityEvent<Vector3> m_OnVector3Started = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector3)]
            private UnityEvent<Vector3> m_OnVector3Performed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector3)]
            private UnityEvent<Vector3> m_OnVector3Canceled = new();

            // ??? Vector4 ???????????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector4)]
            private UnityEvent<Vector4> m_OnVector4Started = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector4)]
            private UnityEvent<Vector4> m_OnVector4Performed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Vector4)]
            private UnityEvent<Vector4> m_OnVector4Canceled = new();

            // ??? Quaternion ????????????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Quaternion)]
            private UnityEvent<Quaternion> m_OnQuaternionStarted = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Quaternion)]
            private UnityEvent<Quaternion> m_OnQuaternionPerformed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.Quaternion)]
            private UnityEvent<Quaternion> m_OnQuaternionCanceled = new();

            // ??? Callback Context ??????????????????????????

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.CallbackContext)]
            private UnityEvent<InputAction.CallbackContext> m_OnContextStarted = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.CallbackContext)]
            private UnityEvent<InputAction.CallbackContext> m_OnContextPerformed = new();

            [SerializeField, ShowIf(nameof(m_ValueType), InputValueType.CallbackContext)]
            private UnityEvent<InputAction.CallbackContext> m_OnContextCanceled = new();

            // ??? Runtime Data ??????????????????????????????

            private InputAction m_RuntimeAction;

            public string ActionName =>
                m_InputAction != null && m_InputAction.action != null
                    ? m_InputAction.action.name
                    : "Unassigned Input Action";

            // ??? Registration ??????????????????????????????

            public void Register(
                PlayerInput playerInput,
                bool printWarnings)
            {
                Unregister();

                if (m_InputAction == null ||
                    m_InputAction.action == null)
                {
                    if (printWarnings)
                    {
                        Debug.LogWarning(
                            $"[{nameof(InputActionEventListener)}] " +
                            "An input action reference is missing.",
                            playerInput);
                    }

                    return;
                }

                // Resolve the action from this player's asset,
                // not directly from the reference's original asset.
                m_RuntimeAction = playerInput.actions.FindAction(
                    m_InputAction.action.id.ToString(),
                    throwIfNotFound: false);

                if (m_RuntimeAction == null)
                {
                    if (printWarnings)
                    {
                        Debug.LogWarning(
                            $"[{nameof(InputActionEventListener)}] " +
                            $"Could not find input action '{ActionName}' " +
                            $"in '{playerInput.name}'.",
                            playerInput);
                    }

                    return;
                }

                m_RuntimeAction.started += OnStarted;
                m_RuntimeAction.performed += OnPerformed;
                m_RuntimeAction.canceled += OnCanceled;
            }

            public void Unregister()
            {
                if (m_RuntimeAction == null)
                {
                    return;
                }

                m_RuntimeAction.started -= OnStarted;
                m_RuntimeAction.performed -= OnPerformed;
                m_RuntimeAction.canceled -= OnCanceled;

                m_RuntimeAction = null;
            }

            // ??? Started ???????????????????????????????????

            private void OnStarted(InputAction.CallbackContext context)
            {
                switch (m_ValueType)
                {
                    case InputValueType.None:
                        m_OnStarted.Invoke();
                        break;

                    case InputValueType.Button:
                        m_OnButtonStarted.Invoke(
                            context.ReadValueAsButton());
                        break;

                    case InputValueType.Float:
                        m_OnFloatStarted.Invoke(
                            context.ReadValue<float>());
                        break;

                    case InputValueType.Integer:
                        m_OnIntegerStarted.Invoke(
                            context.ReadValue<int>());
                        break;

                    case InputValueType.Double:
                        m_OnDoubleStarted.Invoke(
                            context.ReadValue<double>());
                        break;

                    case InputValueType.Vector2:
                        m_OnVector2Started.Invoke(
                            context.ReadValue<Vector2>());
                        break;

                    case InputValueType.Vector3:
                        m_OnVector3Started.Invoke(
                            context.ReadValue<Vector3>());
                        break;

                    case InputValueType.Vector4:
                        m_OnVector4Started.Invoke(
                            context.ReadValue<Vector4>());
                        break;

                    case InputValueType.Quaternion:
                        m_OnQuaternionStarted.Invoke(
                            context.ReadValue<Quaternion>());
                        break;

                    case InputValueType.CallbackContext:
                        m_OnContextStarted.Invoke(context);
                        break;
                }
            }

            // ??? Performed ?????????????????????????????????

            private void OnPerformed(InputAction.CallbackContext context)
            {
                switch (m_ValueType)
                {
                    case InputValueType.None:
                        m_OnPerformed.Invoke();
                        break;

                    case InputValueType.Button:
                        m_OnButtonPerformed.Invoke(
                            context.ReadValueAsButton());
                        break;

                    case InputValueType.Float:
                        m_OnFloatPerformed.Invoke(
                            context.ReadValue<float>());
                        break;

                    case InputValueType.Integer:
                        m_OnIntegerPerformed.Invoke(
                            context.ReadValue<int>());
                        break;

                    case InputValueType.Double:
                        m_OnDoublePerformed.Invoke(
                            context.ReadValue<double>());
                        break;

                    case InputValueType.Vector2:
                        m_OnVector2Performed.Invoke(
                            context.ReadValue<Vector2>());
                        break;

                    case InputValueType.Vector3:
                        m_OnVector3Performed.Invoke(
                            context.ReadValue<Vector3>());
                        break;

                    case InputValueType.Vector4:
                        m_OnVector4Performed.Invoke(
                            context.ReadValue<Vector4>());
                        break;

                    case InputValueType.Quaternion:
                        m_OnQuaternionPerformed.Invoke(
                            context.ReadValue<Quaternion>());
                        break;

                    case InputValueType.CallbackContext:
                        m_OnContextPerformed.Invoke(context);
                        break;
                }
            }

            // ??? Canceled ??????????????????????????????????

            private void OnCanceled(InputAction.CallbackContext context)
            {
                switch (m_ValueType)
                {
                    case InputValueType.None:
                        m_OnCanceled.Invoke();
                        break;

                    case InputValueType.Button:
                        m_OnButtonCanceled.Invoke(
                            context.ReadValueAsButton());
                        break;

                    case InputValueType.Float:
                        m_OnFloatCanceled.Invoke(
                            context.ReadValue<float>());
                        break;

                    case InputValueType.Integer:
                        m_OnIntegerCanceled.Invoke(
                            context.ReadValue<int>());
                        break;

                    case InputValueType.Double:
                        m_OnDoubleCanceled.Invoke(
                            context.ReadValue<double>());
                        break;

                    case InputValueType.Vector2:
                        m_OnVector2Canceled.Invoke(
                            context.ReadValue<Vector2>());
                        break;

                    case InputValueType.Vector3:
                        m_OnVector3Canceled.Invoke(
                            context.ReadValue<Vector3>());
                        break;

                    case InputValueType.Vector4:
                        m_OnVector4Canceled.Invoke(
                            context.ReadValue<Vector4>());
                        break;

                    case InputValueType.Quaternion:
                        m_OnQuaternionCanceled.Invoke(
                            context.ReadValue<Quaternion>());
                        break;

                    case InputValueType.CallbackContext:
                        m_OnContextCanceled.Invoke(context);
                        break;
                }
            }
        }

        // ??? Configuration ????????????????????????????????

        [Title("Player Input")]
        [SerializeField, Required]
        private PlayerInput m_PlayerInput;

        [Title("Input Actions")]
        [SerializeField]
        [ListDrawerSettings(
            ShowIndexLabels = false,
            ListElementLabelName = nameof(InputActionEvents.ActionName))]
        private List<InputActionEvents> m_InputActions = new();

        [Title("Debug")]
        [SerializeField]
        private bool m_PrintWarnings = true;

        // ??? Lifecycle ????????????????????????????????????

        private void Reset()
        {
            m_PlayerInput = GetComponent<PlayerInput>();
        }

        private void Awake()
        {
            if (m_PlayerInput == null)
            {
                m_PlayerInput = GetComponent<PlayerInput>();
            }
        }

        private void OnEnable()
        {
            RegisterInputActions();
        }

        private void OnDisable()
        {
            UnregisterInputActions();
        }

        // ??? Registration ?????????????????????????????????

        private void RegisterInputActions()
        {
            if (m_PlayerInput == null ||
                m_PlayerInput.actions == null)
            {
                if (m_PrintWarnings)
                {
                    Debug.LogWarning(
                        $"[{nameof(InputActionEventListener)}] " +
                        "PlayerInput or its InputActionAsset is missing.",
                        this);
                }

                return;
            }

            for (int i = 0; i < m_InputActions.Count; i++)
            {
                m_InputActions[i]?.Register(
                    m_PlayerInput,
                    m_PrintWarnings);
            }
        }

        private void UnregisterInputActions()
        {
            for (int i = 0; i < m_InputActions.Count; i++)
            {
                m_InputActions[i]?.Unregister();
            }
        }

        // ??? Public Methods ???????????????????????????????

        /// <summary>
        /// Re-registers all configured input action listeners.
        /// Useful when replacing the PlayerInput action asset.
        /// </summary>
        public void RefreshInputActions()
        {
            UnregisterInputActions();

            if (isActiveAndEnabled)
            {
                RegisterInputActions();
            }
        }
    }
}
