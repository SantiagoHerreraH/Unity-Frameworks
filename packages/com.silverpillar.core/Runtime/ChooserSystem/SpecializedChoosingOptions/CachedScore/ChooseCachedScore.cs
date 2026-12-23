using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Core
{
    public enum ChoosingType
    {
        ChooseOnceOnSetGameObject,
        ChooseOnceOnCalculateScore,
        ChooseNTimesOnCalculateScore,
        AlwaysChooseOnCalculateScore
    }

    [Serializable]
    public class ChooseCachedScore : ICachedScore, IChoose
    {
        [Title("Choosing Type")]
        [SerializeField]
        private ChoosingType m_ChoosingType = ChoosingType.ChooseOnceOnSetGameObject;

        [OdinSerialize, ShowIf(nameof(m_ChoosingType), ChoosingType.ChooseNTimesOnCalculateScore),
         Tooltip("Calculated once on the first CalculateScore call after SetGameObject.")]
        private IntCachedScore m_HowManyTimesToChoose;

        private int? m_TimesToChoose;
        private bool m_HasChosenOnCalculateScore;

        [Title("Data")]
        [SerializeField]
        private HowToCalculateScore m_HowToCalculateScore = HowToCalculateScore.ChooseFirst;

        [OdinSerialize, ShowInInspector]
        private IChooseData<ICachedScore> m_Chooser;

        public IChooseData<ICachedScore> Chooser => m_Chooser;

        private DataFromChoosing<ICachedScore> m_DataFromChoosing = new();
        private List<ICachedScore> m_InitializedChosenScores = new();
        private List<float> m_Scores = new();

        private GameObject m_Self;
        private bool m_InitializedCorrectly;

        public ChooseCachedScore() { }

        public ChooseCachedScore(ChooseCachedScore other)
        {
            if (other == null)
                throw new ArgumentNullException(nameof(other));

            m_ChoosingType = other.m_ChoosingType;
            m_HowManyTimesToChoose = other.m_HowManyTimesToChoose?.Clone() as IntCachedScore;
            m_HowToCalculateScore = other.m_HowToCalculateScore;
            m_Chooser = other.m_Chooser?.Clone();

            m_TimesToChoose = other.m_TimesToChoose;
            m_HasChosenOnCalculateScore = other.m_HasChosenOnCalculateScore;
            m_Self = other.m_Self;

            m_DataFromChoosing.Clear();

            List<ICachedScore> chosenData = other.m_DataFromChoosing.ChosenData;
            List<ICachedScore> notChosenData = other.m_DataFromChoosing.NotChosenData;

            if (chosenData != null)
            {
                for (int i = 0; i < chosenData.Count; i++)
                {
                    m_DataFromChoosing.AddChosen(chosenData[i]?.Clone());
                }
            }

            if (notChosenData != null)
            {
                for (int i = 0; i < notChosenData.Count; i++)
                {
                    m_DataFromChoosing.AddNotChosen(notChosenData[i]?.Clone());
                }
            }

            // Do not call this object's SetGameObject, which would reset the
            // copied choosing state and might select new scores.
            m_InitializedCorrectly = other.m_InitializedCorrectly &&
                BindConfiguration(preserveExistingBinding: true);

            if (m_InitializedCorrectly)
            {
                BindChosenScores(preserveExistingBinding: true);
            }
        }

        public void Choose()
        {
            TryChoose();
        }

        private bool TryChoose()
        {
            if (!m_InitializedCorrectly || m_Self == null || m_Chooser == null)
                return false;

            // Keep an independent result buffer instead of aliasing the
            // chooser's potentially reusable selection lists.
            m_DataFromChoosing.Clear();
            m_DataFromChoosing.Append(m_Chooser.ChooseData());

            return BindChosenScores();
        }

        public ICachedScore Clone()
        {
            return new ChooseCachedScore(this);
        }

        public float CalculateScore()
        {
            if (!m_InitializedCorrectly || m_Self == null)
                return 0f;

            switch (m_ChoosingType)
            {
                case ChoosingType.ChooseOnceOnSetGameObject:
                    break;

                case ChoosingType.ChooseOnceOnCalculateScore:
                    if (!m_HasChosenOnCalculateScore)
                    {
                        Choose();
                        m_HasChosenOnCalculateScore = true;
                    }
                    break;

                case ChoosingType.ChooseNTimesOnCalculateScore:
                    ChooseWithinBudget();
                    break;

                case ChoosingType.AlwaysChooseOnCalculateScore:
                    Choose();
                    break;
            }

            m_Scores.Clear();

            if (m_InitializedChosenScores.Count == 0)
                return 0f;

            for (int i = 0; i < m_InitializedChosenScores.Count; i++)
            {
                m_Scores.Add(m_InitializedChosenScores[i].CalculateScore());
            }

            return ScoreTools.CalculateScore(m_HowToCalculateScore, m_Scores);
        }

        private void ChooseWithinBudget()
        {
            if (!m_TimesToChoose.HasValue)
            {
                if (m_HowManyTimesToChoose == null)
                {
                    Debug.LogError(
                        $"{nameof(ChooseCachedScore)} on '{m_Self.name}' uses " +
                        $"{ChoosingType.ChooseNTimesOnCalculateScore}, but no " +
                        "number-of-choices score has been configured.", m_Self);

                    // Cache zero so the error is only logged once per binding.
                    m_TimesToChoose = 0;
                }
                else
                {
                    m_TimesToChoose = Mathf.Max(0, m_HowManyTimesToChoose.CalculateScoreAsInt());
                }
            }

            if (m_TimesToChoose.Value <= 0)
                return;

            Choose();
            m_TimesToChoose = m_TimesToChoose.Value - 1;
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            m_Self = gameObj;
            m_InitializedCorrectly = false;

            // Each binding starts a new automatic choosing lifetime.
            m_TimesToChoose = null;
            m_HasChosenOnCalculateScore = false;

            m_InitializedChosenScores ??= new();
            m_Scores ??= new();


            m_DataFromChoosing.Clear();
            m_InitializedChosenScores.Clear();
            m_Scores.Clear();

            m_InitializedCorrectly = BindConfiguration();

            if (!m_InitializedCorrectly)
                return false;

            if (m_ChoosingType == ChoosingType.ChooseOnceOnSetGameObject)
                return TryChoose();

            return true;
        }

        private bool BindConfiguration(bool preserveExistingBinding = false)
        {
            if (m_Self == null || m_Chooser == null)
                return false;

            bool initializedSuccessfully =
                (preserveExistingBinding && m_Chooser.GetGameObject() == m_Self) ||
                m_Chooser.SetGameObject(m_Self);

            if (m_ChoosingType == ChoosingType.ChooseNTimesOnCalculateScore &&
                m_HowManyTimesToChoose != null)
            {
                initializedSuccessfully &=
                    (preserveExistingBinding && m_HowManyTimesToChoose.GetGameObject() == m_Self) ||
                    m_HowManyTimesToChoose.SetGameObject(m_Self);
            }

            return initializedSuccessfully;
        }

        private bool BindChosenScores(bool preserveExistingBinding = false)
        {
            if (!m_InitializedCorrectly)
            {
                return false;
            }

            m_InitializedChosenScores.Clear();

            List<ICachedScore> chosenData = m_DataFromChoosing.ChosenData;
            int chosenCount = chosenData.Count;

            if (m_InitializedChosenScores.Capacity < chosenCount)
                m_InitializedChosenScores.Capacity = chosenCount;

            if (m_Scores.Capacity < chosenCount)
                m_Scores.Capacity = chosenCount;

            for (int i = 0; i < chosenCount; i++)
            {
                m_InitializedChosenScores.Add(chosenData[i]);
            }

            return true;
        }
    }
}
