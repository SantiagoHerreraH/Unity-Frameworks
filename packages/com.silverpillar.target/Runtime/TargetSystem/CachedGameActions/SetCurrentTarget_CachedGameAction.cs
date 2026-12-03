using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using UnityEngine;

namespace SilverPillar.Target
{
    [Serializable]
    public class SetCurrentTarget_CachedGameAction : ICachedGameAction
    {
        private enum WhichTarget
        {
            CustomReference,
            Self,
            GameObjectCalculator
        }

        [SerializeField]
        private SelfType m_WhichTargetSystemToUse;
        [SerializeField, ShowIf(nameof(m_WhichTargetSystemToUse), SelfType.CustomGameObject)]
        private TargetSystem m_TargetSystem;

        [SerializeField]
        private WhichTarget m_WhichTargetToSet = WhichTarget.CustomReference;
        [SerializeField, ShowIf(nameof(m_WhichTargetToSet), WhichTarget.CustomReference)]
        private GameObject m_Target;
        [OdinSerialize, ShowInInspector, ShowIf(nameof(m_WhichTargetToSet), WhichTarget.GameObjectCalculator)]
        private IGameObjectCalculator m_GameObjectCalculator;

        private GameObject m_Self;

        public SetCurrentTarget_CachedGameAction()
        {

        }

        public SetCurrentTarget_CachedGameAction(SetCurrentTarget_CachedGameAction other)
        {
            m_WhichTargetSystemToUse = other.m_WhichTargetSystemToUse;
            m_Target = other.m_Target;
            m_Self = other.m_Self;
            m_TargetSystem = other.m_TargetSystem;
        }

        public ICachedGameAction Clone()
        {
            return new SetCurrentTarget_CachedGameAction(this);
        }

        public void Execute()
        {
            var target = GetTarget();
            if (m_TargetSystem != null && target != null)
            {
                m_TargetSystem.ChangeCurrentTarget(target);
            }
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        private GameObject GetTarget()
        {
            switch (m_WhichTargetToSet)
            {
                case WhichTarget.CustomReference:
                case WhichTarget.Self:
                    return m_Target;
                case WhichTarget.GameObjectCalculator:
                    if (m_GameObjectCalculator == null)
                    {
                        return null;
                    }
                    return m_GameObjectCalculator.CalculateGameObject();
                default:
                    break;
            }

            return null;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            if (gameObj == null)
            {
                Debug.LogError($"[{nameof(SetCurrentTarget_CachedGameAction)}] Cannot set GameObject because {nameof(gameObj)} is null.");
                return false;
            }

            m_Self = gameObj;

            if (m_WhichTargetSystemToUse == SelfType.ThisGameObject)
            {
                m_TargetSystem = gameObj.GetComponent<TargetSystem>();
            }

            switch (m_WhichTargetToSet)
            {
                case WhichTarget.CustomReference:
                    break;
                case WhichTarget.Self:
                    m_Target = m_Self;
                    break;
                case WhichTarget.GameObjectCalculator:
                    if (m_GameObjectCalculator == null || !m_GameObjectCalculator.SetGameObject(m_Self))
                    {
                        Debug.LogError($"[{nameof(SetCurrentTarget_CachedGameAction)}] GameObjectCalculator is null or failed to initialize on {m_Self.name}.", m_Self);
                        return false;
                    }
                    break;
                default:
                    break;
            }

            return m_Self != null && m_TargetSystem != null;
        }
    }
}
