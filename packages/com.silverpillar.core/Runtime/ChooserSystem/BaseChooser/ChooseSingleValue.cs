using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Core
{

    public enum ValueOrChooser
    {
        Value,
        Chooser
    }
    [Serializable]
    public class ChooseSingleValue<T> : IChoose
    {
        public enum WhatToDoIfMultipleValuesChosen
        {
            ChooseFirst,
            ChooseLast,
            ChooseRandom
        }

        [SerializeField]
        private ValueOrChooser m_ValueOrChooser;

        [SerializeField, ShowIf(nameof(m_ValueOrChooser), ValueOrChooser.Value)]
        private T m_Value;

        [SerializeField, ShowIf(nameof(m_ValueOrChooser), ValueOrChooser.Chooser)]
        private WhatToDoIfMultipleValuesChosen m_WhatToDoIfMultipleValuesChosen;

        [OdinSerialize, ShowIf(nameof(m_ValueOrChooser), ValueOrChooser.Chooser)]
        private ChooseValue<T> m_Chooser;

        private T m_ChosenValue;
        private bool m_HasChosenValue;

        public bool SetGameObject(GameObject gameObj)
        {
            m_ChosenValue = default;
            m_HasChosenValue = false;

            if (m_ValueOrChooser == ValueOrChooser.Value)
                return true;

            return m_Chooser?.Chooser?.SetGameObject(gameObj) == true;
        }

        public void Choose()
        {
            m_ChosenValue = default;
            m_HasChosenValue = false;

            if (m_ValueOrChooser != ValueOrChooser.Chooser ||
                m_Chooser?.Chooser == null)
            {
                return;
            }

            m_Chooser.Choose();

            List<T> chosenValues = m_Chooser.GetChosenValues();

            if (chosenValues == null || chosenValues.Count == 0)
                return;

            int index = 0;

            if (chosenValues.Count > 1)
            {
                switch (m_WhatToDoIfMultipleValuesChosen)
                {
                    case WhatToDoIfMultipleValuesChosen.ChooseLast:
                        index = chosenValues.Count - 1;
                        break;

                    case WhatToDoIfMultipleValuesChosen.ChooseRandom:
                        index = UnityEngine.Random.Range(0, chosenValues.Count);
                        break;

                    case WhatToDoIfMultipleValuesChosen.ChooseFirst:
                    default:
                        break;
                }
            }

            m_ChosenValue = chosenValues[index];
            m_HasChosenValue = true;
        }

        public T ChosenValue()
        {
            return TryGetChosenValue(out T value) ? value : default;
        }

        public bool TryGetChosenValue(out T value)
        {
            switch (m_ValueOrChooser)
            {
                case ValueOrChooser.Value:
                    value = m_Value;
                    return true;

                case ValueOrChooser.Chooser:
                    if (m_HasChosenValue)
                    {
                        value = m_ChosenValue;
                        return true;
                    }
                    break;
            }

            value = default;
            return false;
        }
    }
}
