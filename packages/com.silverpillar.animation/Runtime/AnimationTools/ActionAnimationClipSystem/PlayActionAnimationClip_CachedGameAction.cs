using SilverPillar.Core;
using Sirenix.OdinInspector;
using System;
using UnityEngine;

namespace SilverPillar.Animation
{
    [Serializable]
    public class PlayActionAnimationClip_CachedGameAction : ICachedGameAction
    {
        public enum WhatToPlay
        {
            PreAction,
            Action,
            PostAction,
            CompleteSequence
        }

        [Title("References")]
        [SerializeField]
        private SelfType m_WhichActionAnimationClipChooser;

        [SerializeField, ShowIf(nameof(m_WhichActionAnimationClipChooser), SelfType.CustomGameObject)]
        private ActionAnimationClipPlayer m_Player;

        [Title("Data")]
        [SerializeField]
        private WhichActionAnimationName m_WhichActionAnimationName;
        [SerializeField, ShowIf(nameof(m_WhichActionAnimationName), WhichActionAnimationName.Specific)]
        private ActionAnimationName m_ActionAnimationName;

        [SerializeField]
        private WhatToPlay m_WhatToPlay;

        [NonSerialized]
        private GameObject m_Self;

        [NonSerialized]
        private ActionAnimationClipPlayer m_CachedPlayer;

        public ICachedGameAction Clone()
        {
            return new PlayActionAnimationClip_CachedGameAction
            {
                m_WhichActionAnimationClipChooser = m_WhichActionAnimationClipChooser,
                m_Player = m_Player,
                m_WhichActionAnimationName = m_WhichActionAnimationName,
                m_ActionAnimationName = m_ActionAnimationName,
                m_WhatToPlay = m_WhatToPlay,
                m_Self = m_Self,
                m_CachedPlayer = m_CachedPlayer,
            };
        }

        public void Execute()
        {
            if (m_CachedPlayer == null)
                return;

            switch (m_WhichActionAnimationName)
            {
                case WhichActionAnimationName.Specific:
                    PlaySpecific();
                    break;
                case WhichActionAnimationName.Default:
                    PlayDefault();
                    break;
                default:
                    break;
            }
        }

        private void PlayDefault()
        {
            switch (m_WhatToPlay)
            {
                case WhatToPlay.PreAction:
                    m_CachedPlayer.PlayDefaultPreAction();
                    break;

                case WhatToPlay.Action:
                    m_CachedPlayer.PlayDefaultAction();
                    break;

                case WhatToPlay.PostAction:
                    m_CachedPlayer.PlayDefaultPostAction();
                    break;

                case WhatToPlay.CompleteSequence:
                    m_CachedPlayer.PlayDefaultActionSequence();
                    break;
            }
        }
        private void PlaySpecific()
        {
            if (m_ActionAnimationName == null)
            {
                Debug.LogError($"Action Animation name is NULL in {nameof(PlayActionAnimationClip_CachedGameAction)} in {m_Self.name}");
                return;
            }
            switch (m_WhatToPlay)
            {
                case WhatToPlay.PreAction:
                    m_CachedPlayer.PlayPreAction(m_ActionAnimationName);
                    break;

                case WhatToPlay.Action:
                    m_CachedPlayer.PlayAction(m_ActionAnimationName);
                    break;

                case WhatToPlay.PostAction:
                    m_CachedPlayer.PlayPostAction(m_ActionAnimationName);
                    break;

                case WhatToPlay.CompleteSequence:
                    m_CachedPlayer.PlayActionSequence(m_ActionAnimationName);
                    break;
            }
        }

        public GameObject GetGameObject()
        {
            return m_Self;
        }

        public bool SetGameObject(GameObject gameObj)
        {
            m_Self = gameObj;
            m_CachedPlayer = null;

            if (m_WhichActionAnimationClipChooser == SelfType.CustomGameObject)
            {
                m_CachedPlayer = m_Player;
                return m_CachedPlayer != null;
            }

            return gameObj != null &&
                   gameObj.TryGetComponent(out m_CachedPlayer);
        }
    }
}
