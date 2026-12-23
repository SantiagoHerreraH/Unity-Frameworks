using SilverPillar.Core;
using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Animation
{
    public enum WhichActionAnimationName
    {
        Specific,
        Default
    }
    [Serializable]
    public class ActionAnimationClipTime_Value : IValue<float>
    {
        [Title("References")]
        [SerializeField]
        private SelfType m_WhichActionAnimationClipChooser; 
        [SerializeField, ShowIf(nameof(m_WhichActionAnimationClipChooser), SelfType.CustomGameObject)]
        private ActionAnimationClipPlayer m_ActionClipPlayer;

        [Title("Data")]
        [SerializeField]
        private WhichActionAnimationName m_WhichActionAnimationName;
        [SerializeField, ShowIf(nameof(m_WhichActionAnimationName), WhichActionAnimationName.Specific)]
        private ActionAnimationName m_Name;
        [SerializeField]
        private ActionAnimationPhase m_WhichPhaseData;
        [SerializeField]
        private ActionAnimationClipPlayer.AnimationScalingType m_ScalingTypeIfTimeLongerThanDefault;
        [SerializeField]
        private ActionAnimationClipPlayer.AnimationScalingType m_ScalingTypeIfTimeShorterThanDefault;

        [SerializeField, Range(0,0.5f), Tooltip("This is not the actual transition time. This value times the clip time will be the actual transition time")]
        private float m_TransitionTimeComparedToTotalTime;
        private float m_CachedValue;
        private GameObject m_Self;

        public IValue<float> Clone()
        {
            return new ActionAnimationClipTime_Value
            {
                m_WhichActionAnimationClipChooser = this.m_WhichActionAnimationClipChooser,
                m_ActionClipPlayer = this.m_ActionClipPlayer,
                m_WhichPhaseData = this.m_WhichPhaseData,
                m_ScalingTypeIfTimeLongerThanDefault = this.m_ScalingTypeIfTimeLongerThanDefault,
                m_ScalingTypeIfTimeShorterThanDefault = this.m_ScalingTypeIfTimeShorterThanDefault,
                m_TransitionTimeComparedToTotalTime = this.m_TransitionTimeComparedToTotalTime,
                m_CachedValue = this.m_CachedValue,
                m_Self = this.m_Self
            };
        }

        public float Get()
        {
            return m_CachedValue;
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool Set(float value)
        {
            if (m_ActionClipPlayer == null)
            {
                return false;
            }
            m_CachedValue = value;

            switch (m_WhichActionAnimationName)
            {
                case WhichActionAnimationName.Specific:
                    SetSpecific();
                    break;
                case WhichActionAnimationName.Default:
                    SetDefault();
                    break;
                default:
                    break;
            }

            return true;
        }

        private void SetDefault()
        {

            switch (m_WhichPhaseData)
            {
                case ActionAnimationPhase.PreAction:
                    m_ActionClipPlayer.SetDefaultPreActionTimeData(
                        m_CachedValue,
                        m_ScalingTypeIfTimeLongerThanDefault,
                        m_ScalingTypeIfTimeShorterThanDefault,
                        m_TransitionTimeComparedToTotalTime * m_CachedValue);
                    break;
                case ActionAnimationPhase.Action:
                    m_ActionClipPlayer.SetDefaultActionTimeData(
                        m_CachedValue,
                        m_ScalingTypeIfTimeLongerThanDefault,
                        m_ScalingTypeIfTimeShorterThanDefault,
                        m_TransitionTimeComparedToTotalTime * m_CachedValue);
                    break;
                case ActionAnimationPhase.PostAction:
                    m_ActionClipPlayer.SetDefaultPostActionTimeData(
                        m_CachedValue,
                        m_ScalingTypeIfTimeLongerThanDefault,
                        m_ScalingTypeIfTimeShorterThanDefault,
                        m_TransitionTimeComparedToTotalTime * m_CachedValue);
                    break;
                default:
                    break;
            }
        }

        private void SetSpecific()
        {

            switch (m_WhichPhaseData)
            {
                case ActionAnimationPhase.PreAction:
                    m_ActionClipPlayer.SetPreActionTimeData(
                        m_Name,
                        m_CachedValue,
                        m_ScalingTypeIfTimeLongerThanDefault,
                        m_ScalingTypeIfTimeShorterThanDefault,
                        m_TransitionTimeComparedToTotalTime * m_CachedValue);
                    break;
                case ActionAnimationPhase.Action:
                    m_ActionClipPlayer.SetActionTimeData(
                        m_Name,
                        m_CachedValue,
                        m_ScalingTypeIfTimeLongerThanDefault,
                        m_ScalingTypeIfTimeShorterThanDefault,
                        m_TransitionTimeComparedToTotalTime * m_CachedValue);
                    break;
                case ActionAnimationPhase.PostAction:
                    m_ActionClipPlayer.SetPostActionTimeData(
                        m_Name,
                        m_CachedValue,
                        m_ScalingTypeIfTimeLongerThanDefault,
                        m_ScalingTypeIfTimeShorterThanDefault,
                        m_TransitionTimeComparedToTotalTime * m_CachedValue);
                    break;
                default:
                    break;
            }
        }

        public bool SetGameObject(GameObject gameObj)
        {
            m_Self = gameObj;

            if (m_WhichActionAnimationClipChooser == SelfType.ThisGameObject)
            {
                m_ActionClipPlayer = gameObj.GetComponent<ActionAnimationClipPlayer>();
            }

            return m_Self != null && m_ActionClipPlayer != null;
        }
    }
}
