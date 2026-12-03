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
        [SerializeField, ShowIf(nameof(m_UseCalculator))]
        private bool m_LogErrorIfGameObjectCalculatorCalculatedNull;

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
                    Debug.LogError(
                        $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                        $"Cannot execute '{m_IgnoringFunctionToCall}' because the DamageOnTouch reference is null. " +
                        $"Component source: {m_WhichDamageOnTouch}.",
                        m_Self);
                }
                return;
            }

            GameObject gameObj = null;
            EnhancedDamageOnTouch enhancedDamageOnTouch = m_DamageOnTouch as EnhancedDamageOnTouch;

            switch (m_IgnoringFunctionToCall)
            {
                case FunctionToCall.ClearIgnoreList:

                    m_DamageOnTouch.ClearIgnoreList();

                    if (enhancedDamageOnTouch != null)
                    {
                        enhancedDamageOnTouch.ClearImmune();
                    }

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
                                Debug.LogError(
                                    $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                                    $"Cannot execute '{FunctionToCall.Ignore}' on DamageOnTouch '{m_DamageOnTouch.name}' " +
                                    $"because CustomGameObject is selected but no GameObject calculator has been assigned.",
                                    m_Self);
                                return;
                            }

                            gameObj = m_GameObjectCalculator.CalculateGameObject();
                            break;
                        default:
                            break;
                    }

                    if (gameObj == null)
                    {
                        if (m_LogErrorIfGameObjectCalculatorCalculatedNull)
                        {
                            Debug.LogError(
                                $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                                $"Cannot add a GameObject to the ignore list of DamageOnTouch '{m_DamageOnTouch.name}' " +
                                $"because the resolved GameObject is null. " +
                                $"GameObject source: {m_WhoToIgnore}.",
                                m_Self);
                        }
                        return;
                    }


                    m_DamageOnTouch.IgnoreGameObject(gameObj);

                    if (enhancedDamageOnTouch != null)
                    {
                        enhancedDamageOnTouch.AddImmune(gameObj);
                    }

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
                                Debug.LogError(
                                    $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                                    $"Cannot execute '{FunctionToCall.StopIgnoring}' on DamageOnTouch '{m_DamageOnTouch.name}' " +
                                    $"because CustomGameObject is selected but no GameObject calculator has been assigned.",
                                    m_Self);
                                return;
                            }

                            gameObj = m_GameObjectCalculator.CalculateGameObject();
                            break;
                        default:
                            break;
                    }

                    if (gameObj == null)
                    {
                        if (m_LogErrorIfGameObjectCalculatorCalculatedNull)
                        {
                            Debug.LogError(
                                $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                                $"Cannot remove a GameObject from the ignore list of DamageOnTouch '{m_DamageOnTouch.name}' " +
                                $"because the resolved GameObject is null. " +
                                $"GameObject source: {m_WhoToIgnore}.",
                                m_Self);
                        }
                        return;
                    }


                    m_DamageOnTouch.StopIgnoringObject(gameObj);

                    if (enhancedDamageOnTouch != null)
                    {
                        enhancedDamageOnTouch.RemoveImmune(gameObj);
                    }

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
                Debug.LogError(
                    $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                    $"Cannot initialize the cached game action because the GameObject provided to SetGameObject is null.");
                return false;
            }

            m_Self = gameObj;

            if (m_UseCalculator)
            {
                if (m_GameObjectCalculator == null)
                {
                    Debug.LogError(
                        $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                        $"Cannot initialize the cached game action for GameObject '{m_Self.name}' " +
                        $"because '{m_IgnoringFunctionToCall}' requires a GameObject calculator, but none has been assigned.",
                        m_Self);
                    return false;
                }

                if (!m_GameObjectCalculator.SetGameObject(m_Self))
                {
                    if (m_LogErrorIfGameObjectCalculatorDidNotSetGameObjectCorrectly)
                    {
                        Debug.LogError(
                            $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                            $"GameObject calculator '{m_GameObjectCalculator.GetType().Name}' " +
                            $"failed to initialize with GameObject '{m_Self.name}'.",
                            m_Self);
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
                    Debug.LogError(
                        $"[{nameof(SetIgnoreInDamageOnTouch_CachedGameAction)}] " +
                        $"Failed to obtain a DamageOnTouch reference while initializing " +
                        $"the cached game action for GameObject '{m_Self.name}'. " +
                        $"Component source: {m_WhichDamageOnTouch}.",
                        m_Self);
                }
                return false;
            }

            return true;

        }
    }
}