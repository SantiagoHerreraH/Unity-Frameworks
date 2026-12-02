using MoreMountains.TopDownEngine;
using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Integrations.MMTopDown
{
    [Serializable]
    public class SetIgnoreInDamageOnTouch_CachedGameAction : ICachedGameAction
    {
        private enum FunctionToCall
        {
            ClearIgnoreList,
            Ignore,
            StopIgnoring
        }
        [Title("Damage On Touch")]
        [SerializeField]
        private SelfType m_WhichDamageOnTouch;
        [SerializeField, ShowIf(nameof(m_WhichDamageOnTouch), SelfType.CustomGameObject)]
        private DamageOnTouch m_DamageOnTouch;

        [Title("Function")]
        [SerializeField]
        private FunctionToCall m_IgnoringFunctionToCall;
        [SerializeField, HideIf(nameof(m_IgnoringFunctionToCall), FunctionToCall.ClearIgnoreList)]
        private SelfType m_WhoToIgnore;

        private bool m_UseCalculator => m_WhoToIgnore == SelfType.CustomGameObject && m_IgnoringFunctionToCall != FunctionToCall.ClearIgnoreList;
        [OdinSerialize, ShowIf(nameof(m_UseCalculator))]
        private IGameObjectCalculator m_GameObjectCalculator;

        [Title("Debug")]
        [SerializeField]
        private bool m_LogErrorIfDaageOnTouchIsNull;
        [SerializeField, ShowIf(nameof(m_UseCalculator))]
        private bool m_LogErrorIfGameObjectCalculatorDidNotSetGameObjectCorrectly;

        private GameObject m_Self;

        public ICachedGameAction Clone()
        {
            return new SetIgnoreInDamageOnTouch_CachedGameAction 
            {
                m_WhichDamageOnTouch = m_WhichDamageOnTouch,
                m_DamageOnTouch = m_DamageOnTouch,
                m_IgnoringFunctionToCall = m_IgnoringFunctionToCall,
                m_WhoToIgnore = m_WhoToIgnore,
                m_GameObjectCalculator = m_GameObjectCalculator.Clone(),
                m_LogErrorIfDaageOnTouchIsNull = m_LogErrorIfDaageOnTouchIsNull,
                m_LogErrorIfGameObjectCalculatorDidNotSetGameObjectCorrectly = m_LogErrorIfGameObjectCalculatorDidNotSetGameObjectCorrectly,
                m_Self = m_Self
            };
        }

        public void Execute()
        {
            if (m_DamageOnTouch == null)
            {
                if (m_LogErrorIfDaageOnTouchIsNull)
                {
                    Debug.LogError("");
                }
                return;
            }

            GameObject gameObj = null;

            switch (m_IgnoringFunctionToCall)
            {
                case FunctionToCall.ClearIgnoreList:

                    m_DamageOnTouch.ClearIgnoreList();

                    break;
                case FunctionToCall.Ignore:

                    switch (m_WhoToIgnore)
                    {
                        case SelfType.ThisGameObject:
                            gameObj = m_Self;
                            break;
                        case SelfType.CustomGameObject:

                            if (m_GameObjectCalculator == null)
                            {
                                Debug.LogError("");
                                return;
                            }

                            gameObj = m_GameObjectCalculator.CalculateGameObject();
                            break;
                        default:
                            break;
                    }

                    m_DamageOnTouch.IgnoreGameObject(gameObj);
                    break;
                case FunctionToCall.StopIgnoring:

                    switch (m_WhoToIgnore)
                    {
                        case SelfType.ThisGameObject:
                            gameObj = m_Self;
                            break;
                        case SelfType.CustomGameObject:

                            if (m_GameObjectCalculator == null)
                            {
                                Debug.LogError("");
                                return;
                            }

                            gameObj = m_GameObjectCalculator.CalculateGameObject();
                            break;
                        default:
                            break;
                    }

                    m_DamageOnTouch.ClearIgnoreList();
                    break;
                default:
                    break;
            }
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            if (gameObj == null)
            {
                Debug.LogError("");
                return false;
            }

            m_Self = gameObj;

            if (m_UseCalculator)
            {
                if (m_GameObjectCalculator == null)
                {
                    Debug.LogError("");
                    return false;
                }

                if (!m_GameObjectCalculator.SetGameObject(m_Self))
                {
                    if (m_LogErrorIfGameObjectCalculatorDidNotSetGameObjectCorrectly)
                    {
                        Debug.LogError("");
                    }
                    return false;
                }
            }

            if (m_WhichDamageOnTouch == SelfType.ThisGameObject)
            {
                m_DamageOnTouch = m_Self.GetComponent<DamageOnTouch>();
            }

            if (m_DamageOnTouch == null)
            {
                if (m_LogErrorIfDaageOnTouchIsNull)
                {
                    Debug.LogError("");
                }
                return false;
            }

            return true;

        }
    }
}
