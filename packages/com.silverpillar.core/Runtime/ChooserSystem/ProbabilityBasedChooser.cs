using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Core
{
    [Serializable]
    public class ProbabilityBasedChooser<TOption> : IChooseData<TOption>
    {
        [Serializable]
        public struct ProbabilityData<ValueType>
        {
            [OdinSerialize, ShowInInspector]
            [Tooltip("Relative probability weight. If null, 1. Zero or negative means this option cannot be selected.")]
            public IntCachedScore ProbabilityScore;

            [OdinSerialize, ShowInInspector]
            public ChoosingOption<ValueType> Data;
        }

        [Title("Random Settings")]
        [SerializeField]
        private RandomType m_RandomType;

        [Title("Data")]
        [OdinSerialize, ShowInInspector]
        private List<ProbabilityData<TOption>> m_Data = new();

        private GameObject m_GameObject;

        private DataFromChoosing<TOption> m_DataFromChoosing = new();
        private List<TOption> m_RawData;
        private List<int> m_Weights;

        public List<TOption> AllData()
        {
            m_RawData ??= new();
            m_RawData.Clear();

            if (m_Data == null)
                return m_RawData;

            for (int i = 0; i < m_Data.Count; i++)
            {
                ChoosingOption<TOption> option = m_Data[i].Data;

                if (option != null)
                    m_RawData.Add(option.Value);
            }

            return m_RawData;
        }

        public DataFromChoosing<TOption> ChooseData()
        {
            m_DataFromChoosing.Clear();

            if (m_Data == null || m_Data.Count == 0)
                return m_DataFromChoosing;

            int selectedIndex = ChooseWeightedIndex();

            for (int i = 0; i < m_Data.Count; i++)
            {
                ChoosingOption<TOption> option = m_Data[i].Data;

                if (option == null)
                    continue;

                if (i == selectedIndex)
                    m_DataFromChoosing.ChosenData.Add(option.Value);
                else
                    m_DataFromChoosing.NotChosenData.Add(option.Value);
            }

            return m_DataFromChoosing;
        }

        private int ChooseWeightedIndex()
        {
            m_Weights ??= new();
            m_Weights.Clear();

            long totalWeight = 0;
            int lastEligibleIndex = -1;
            int eligibleCount = 0;

            for (int i = 0; i < m_Data.Count; i++)
            {
                ProbabilityData<TOption> option = m_Data[i];

                int weight = option.Data == null
                    ? 0
                    : Mathf.Max(0, option.ProbabilityScore?.CalculateScoreAsInt() ?? 1);

                m_Weights.Add(weight);

                if (weight == 0)
                    continue;

                totalWeight += weight;
                lastEligibleIndex = i;
                eligibleCount++;
            }

            if (eligibleCount == 0)
                return -1;

            if (eligibleCount == 1)
                return lastEligibleIndex;

            long roll = NextWeightedRoll(totalWeight);

            for (int i = 0; i < m_Weights.Count; i++)
            {
                int weight = m_Weights[i];

                if (roll < weight)
                    return i;

                roll -= weight;
            }

            return -1;
        }

        private long NextWeightedRoll(long maxExclusive)
        {
            if (maxExclusive <= int.MaxValue)
                return NextRandomInt((int)maxExclusive);

            // Generate a uniform 62-bit integer and reject the incomplete
            // final interval. This avoids overflow and modulo bias.
            const long sampleSpace = 1L << 62;
            long acceptanceLimit = sampleSpace - sampleSpace % maxExclusive;
            long sample;

            do
            {
                sample = ((long)NextRandomInt(4) << 60)
                    | ((long)NextRandomInt(1 << 30) << 30)
                    | (uint)NextRandomInt(1 << 30);
            }
            while (sample >= acceptanceLimit);

            return sample % maxExclusive;
        }

        private int NextRandomInt(int maxExclusive)
        {
            return m_RandomType == RandomType.RandomController
                ? RandomController.Instance.Range(0, maxExclusive)
                : UnityEngine.Random.Range(0, maxExclusive);
        }

        public List<TOption> GetChosenData()
        {
            return m_DataFromChoosing.ChosenData;
        }

        public List<TOption> GetNotChosenData()
        {
            return m_DataFromChoosing.NotChosenData;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            m_GameObject = gameObj;

            if (m_Data == null)
                return true;

            bool initializedSuccessfully = true;

            for (int i = 0; i < m_Data.Count; i++)
            {
                ProbabilityData<TOption> option = m_Data[i];

                option.ProbabilityScore?.SetGameObject(gameObj);

                if (option.Data != null && !option.Data.Initialize(gameObj))
                    initializedSuccessfully = false;
            }

            return initializedSuccessfully;
        }

        public GameObject GetGameObject()
        {
            return m_GameObject;
        }

        public IChooseData<TOption> Clone()
        {
            ProbabilityBasedChooser<TOption> clone = new()
            {
                m_RandomType = m_RandomType,
                m_Data = new List<ProbabilityData<TOption>>(m_Data?.Count ?? 0)
            };

            if (m_Data != null)
            {
                for (int i = 0; i < m_Data.Count; i++)
                {
                    ProbabilityData<TOption> option = m_Data[i];

                    clone.m_Data.Add(new ProbabilityData<TOption>
                    {
                        ProbabilityScore = option.ProbabilityScore?.Clone() as IntCachedScore,
                        Data = option.Data?.Clone()
                    });
                }
            }

            clone.SetGameObject(m_GameObject);

            return clone;
        }
    }
}
