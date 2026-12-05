using SilverPillar.Core;
using Sirenix.OdinInspector;
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace SilverPillar.Input
{
    [Serializable]
    public class NumberInputEvent_CachedGameAction : ICachedGameAction
    {
        [SerializeField, PropertyRange(0, "@m_To")]
        private int m_From = 0;

        [SerializeField, PropertyRange("@m_From", 9)]
        private int m_To = 9;

        [SerializeField]
        private bool m_IncludeNumpad = true;

        [SerializeField]
        private UnityEvent<int> m_OnTriggerNumber;

        private GameObject m_GameObject;

        private static readonly Key[] s_DigitKeys =
        {
            Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };

        private static readonly Key[] s_NumpadKeys =
        {
            Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9
        };

        public ICachedGameAction Clone()
        {
            return new NumberInputEvent_CachedGameAction
            {
                m_From = m_From,
                m_To = m_To,
                m_IncludeNumpad = m_IncludeNumpad,
                m_OnTriggerNumber = m_OnTriggerNumber,
                m_GameObject = m_GameObject
            };
        }

        public void Execute()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            int min = Mathf.Clamp(m_From, 0, 9);
            int max = Mathf.Clamp(m_To, min, 9);

            for (int i = min; i <= max; i++)
            {
                bool pressed = keyboard[s_DigitKeys[i]].wasPressedThisFrame
                    || (m_IncludeNumpad && keyboard[s_NumpadKeys[i]].wasPressedThisFrame);

                if (pressed)
                {
                    m_OnTriggerNumber?.Invoke(i);
                }
            }
        }

        public GameObject GetGameObject()
        {
            return m_GameObject;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            m_GameObject = gameObj;
            return true;
        }
    }
}
