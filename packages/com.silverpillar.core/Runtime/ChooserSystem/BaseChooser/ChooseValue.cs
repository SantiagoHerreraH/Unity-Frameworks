using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;
using System;
using System.Collections.Generic;

namespace SilverPillar.Core
{
    [Serializable]
    public class ChooseValue<T> : IChoose
    {
        

        [Title("Settings")]

        [OdinSerialize]
        private List<T> m_ValuesToAlwaysChoose = new();



        [Title("Chooser")]
        [OdinSerialize, ShowInInspector]
        private IChooseData<T> m_Chooser;

        public IChooseData<T> Chooser => m_Chooser;

        private DataFromChoosing<T> m_DataFromChoosing;

        public ChooseValue() { }

        public ChooseValue(ChooseValue<T> other)
        {
            m_Chooser = other.Chooser.Clone();

            m_DataFromChoosing.Clear();
            m_DataFromChoosing.Append(other.m_DataFromChoosing);

            if (other.m_ValuesToAlwaysChoose != null)
            {
                m_ValuesToAlwaysChoose =
                    new List<T>(other.m_ValuesToAlwaysChoose);
            }
        }

        public void Choose()
        {
            m_DataFromChoosing = m_Chooser.ChooseData();

            if (m_ValuesToAlwaysChoose == null ||
                m_ValuesToAlwaysChoose.Count == 0)
            {
                return;
            }

            List<T> chosenData = m_DataFromChoosing.ChosenData;
            List<T> notChosenData = m_DataFromChoosing.NotChosenData;

            for (int i = 0; i < m_ValuesToAlwaysChoose.Count; i++)
            {
                T value = m_ValuesToAlwaysChoose[i];

                if (!chosenData.Contains(value))
                {
                    chosenData.Add(value);
                }

                notChosenData.Remove(value);
            }
        }

        public ChooseValue<T> Clone()
        {
            return new ChooseValue<T>(this);
        }

        public List<T> GetChosenValues()
        {
            return m_DataFromChoosing.ChosenData;
        }

        public List<T> GetNotChosenValues()
        {
            return m_DataFromChoosing.NotChosenData;
        }

        public List<T> AllValues()
        {
            return m_DataFromChoosing.AllData();
        }
    }
}