using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Animation
{
    public enum ActionAnimationPhase
    {
        PreAction,
        Action,
        PostAction
    }

    public class ActionAnimationClipPlayer : SerializedMonoBehaviour, IChoose
    {
        public enum WhenToAutomaticallyChooseAnimationClips
        {
            OnAwake,
            OnEnable,
            OnStart,
            OnPlayPreAction
        }

        public enum WhatToChooseFrom
        {
            ChooseFromTypes,
            ChooseFromTypeChoosers
        }

        public enum AnimationScalingType
        {
            ScaleAnimationTimeClipToFitTime,
            KeepAnimationClipTimeAsIs
        }

        private enum PlaybackPhase
        {
            PreAction,
            Action,
            PostAction,
            Sequence
        }

        // Value-type configuration: setting or copying a phase's timing
        // does not allocate a managed object.
        internal readonly struct PhaseTimeData
        {
            public readonly bool HasTargetTime;
            public readonly float TargetTime;
            public readonly AnimationScalingType TypeIfTimeLongerThanDefault;
            public readonly AnimationScalingType TypeIfTimeShorterThanDefault;
            public readonly float TransitionTime;

            internal PhaseTimeData(
                float totalTimeToComplete,
                AnimationScalingType typeIfTimeLongerThanDefault,
                AnimationScalingType typeIfTimeShorterThanDefault,
                float transitionTime)
            {
                HasTargetTime =
                    IsFinite(totalTimeToComplete) && totalTimeToComplete >= 0f;

                TargetTime = HasTargetTime ? totalTimeToComplete : 0f;
                TypeIfTimeLongerThanDefault = typeIfTimeLongerThanDefault;
                TypeIfTimeShorterThanDefault = typeIfTimeShorterThanDefault;
                TransitionTime = IsFinite(transitionTime)
                    ? Mathf.Max(0f, transitionTime)
                    : 0f;
            }
        }

        [Serializable]
        public sealed class AnimationData
        {
            [Title("Choosing")]
            [SerializeField]
            internal WhenToAutomaticallyChooseAnimationClips m_WhenToAutomaticallyChooseAnimationClips;

            [SerializeField]
            internal WhatToChooseFrom m_WhatToChooseFrom;

            [OdinSerialize, ShowIf(nameof(m_WhatToChooseFrom), WhatToChooseFrom.ChooseFromTypes)]
            internal ChooseSingleValue<ActionAnimationClipType> m_Types;

            [OdinSerialize, ShowIf(nameof(m_WhatToChooseFrom), WhatToChooseFrom.ChooseFromTypeChoosers)]
            internal ChooseSingleValue<ActionAnimationClipTypeChooser> m_TypeChoosers;

            [Title("Debug")]
            [SerializeField]
            internal bool m_PrintOnStart;

            [SerializeField]
            internal bool m_PrintOnEnd;

            // Runtime state belongs to this action name. Keeping it on the
            // dictionary value avoids a second dictionary lookup or copying
            // and writing a value-type entry back on every state change.
            [NonSerialized] internal ActionAnimationClipType m_CurrentClipType;
            [NonSerialized] internal ActionAnimationClipTypeChooser m_CurrentClipTypeChooser;
            [NonSerialized] internal ActionAnimationClipData m_CurrentClipData;
            [NonSerialized] internal ChooseSingleValue<ActionAnimationClipType> m_InitializedTypes;
            [NonSerialized] internal ChooseSingleValue<ActionAnimationClipTypeChooser> m_InitializedTypeChoosers;
            [NonSerialized] internal bool m_HasAttemptedSelection;
            [NonSerialized] internal bool m_SelectionPending;

            [NonSerialized] internal PhaseTimeData m_PreActionTimeData;
            [NonSerialized] internal PhaseTimeData m_ActionTimeData;
            [NonSerialized] internal PhaseTimeData m_PostActionTimeData;
        }

        [Title("References")]
        [SerializeField, Tooltip("If null will try to get from self")]
        private AnimationClipPlayer m_Player;

        [Title("Clip Settings")]
        [SerializeField]
        private AnimationClipTimeMode m_AnimationClipTimeMode;

        [Title("Default")]
        [SerializeField]
        private ActionAnimationName m_DefaultActionAnimation;

        [Title("Animation Data")]
        [OdinSerialize, DictionaryDrawerSettings(
            DisplayMode = DictionaryDisplayOptions.Foldout,
            KeyLabel = "ActionAnimationName",
            ValueLabel = "AnimationData"), PropertySpace(SpaceAfter = 15)]
        private Dictionary<ActionAnimationName, AnimationData> m_AnimationData = new();

        // All action names share one underlying player. Only the currently
        // owned sequence needs a playback list and a pool of clip data.
        private readonly List<AnimationClipData> m_PlaybackSequence = new();
        private readonly List<AnimationClipData> m_AnimationClipDataPool = new();

        private AnimationClipPlayer m_PlaybackPlayer;
        private ActionAnimationName m_PlaybackAnimationName;

        public ActionAnimationClipType GetClipType(ActionAnimationName actionAnimationName)
        {
            return TryGetAnimationData(actionAnimationName, out AnimationData data)
                ? data.m_CurrentClipType
                : null;
        }

        public ActionAnimationClipType GetDefaultClipType()
        {
            return GetClipType(m_DefaultActionAnimation);
        }

        public ActionAnimationClipTypeChooser GetClipTypeChooser(ActionAnimationName actionAnimationName)
        {
            return TryGetAnimationData(actionAnimationName, out AnimationData data)
                ? data.m_CurrentClipTypeChooser
                : null;
        }

        public ActionAnimationClipTypeChooser GetDefaultClipTypeChooser()
        {
            return GetClipTypeChooser(m_DefaultActionAnimation);
        }

        private void Awake()
        {
            ResolvePlayer();
            ChooseAutomatically(WhenToAutomaticallyChooseAnimationClips.OnAwake);
        }

        private void OnEnable()
        {
            ChooseAutomatically(WhenToAutomaticallyChooseAnimationClips.OnEnable);
        }

        private void Start()
        {
            ChooseAutomatically(WhenToAutomaticallyChooseAnimationClips.OnStart);
        }

        private void OnDisable()
        {
            StopOwnedPlayback();
        }

        private bool TryGetAnimationData(
            ActionAnimationName actionAnimationName,
            out AnimationData data)
        {
            if (actionAnimationName != null &&
                m_AnimationData != null &&
                m_AnimationData.TryGetValue(actionAnimationName, out data) &&
                data != null)
            {
                return true;
            }

            data = null;
            return false;
        }

        private void ChooseAutomatically(WhenToAutomaticallyChooseAnimationClips when)
        {
            if (m_AnimationData == null)
                return;

            foreach (var entry in m_AnimationData)
            {
                AnimationData data = entry.Value;

                if (entry.Key != null &&
                    data != null &&
                    data.m_WhenToAutomaticallyChooseAnimationClips == when)
                {
                    Choose(data);
                }
            }
        }

        private bool ResolvePlayer()
        {
            return m_Player != null || TryGetComponent(out m_Player);
        }

        public void Choose(ActionAnimationName actionAnimationName)
        {
            if (TryGetAnimationData(actionAnimationName, out AnimationData data))
                Choose(data);
        }

        // IChoose has no action-name parameter. Keep its existing contract
        // without exposing a parameterless Choose method on this component.
        void IChoose.Choose()
        {
            if (m_AnimationData == null)
                return;

            foreach (var entry in m_AnimationData)
            {
                if (entry.Key != null && entry.Value != null)
                    Choose(entry.Value);
            }
        }

        private void Choose(AnimationData data)
        {
            switch (data.m_WhatToChooseFrom)
            {
                case WhatToChooseFrom.ChooseFromTypes:
                    SetClipType(
                        data,
                        ChooseAsset(data.m_Types, ref data.m_InitializedTypes));
                    break;

                case WhatToChooseFrom.ChooseFromTypeChoosers:
                    SetClipTypeChooser(
                        data,
                        ChooseAsset(data.m_TypeChoosers, ref data.m_InitializedTypeChoosers));
                    break;

                default:
                    ClearClipType(data);
                    break;
            }
        }

        private T ChooseAsset<T>(
            ChooseSingleValue<T> chooser,
            ref ChooseSingleValue<T> initializedChooser)
            where T : UnityEngine.Object
        {
            if (chooser == null)
            {
                initializedChooser = null;
                return null;
            }

            // Bind each component-owned chooser once, unless replaced.
            if (!ReferenceEquals(initializedChooser, chooser))
            {
                if (!chooser.SetGameObject(gameObject))
                {
                    initializedChooser = null;
                    return null;
                }

                initializedChooser = chooser;
            }

            chooser.Choose();

            return chooser.TryGetChosenValue(out T chosenAsset)
                ? chosenAsset
                : null;
        }

        public void SetActionClipType(
            ActionAnimationName actionAnimationName,
            ActionAnimationClipType actionClipType)
        {
            if (TryGetAnimationData(actionAnimationName, out AnimationData data))
                SetClipType(data, actionClipType);
        }

        public void SetDefaultActionClipType(ActionAnimationClipType actionClipType)
        {
            SetActionClipType(m_DefaultActionAnimation, actionClipType);
        }

        private static void SetClipType(
            AnimationData data,
            ActionAnimationClipType actionClipType)
        {
            if (actionClipType == null)
            {
                ClearClipType(data);
                return;
            }

            // Copy into the buffers owned by this action name. The asset
            // and the active playback remain untouched.
            actionClipType.CopyTo(ref data.m_CurrentClipData);

            data.m_CurrentClipType = actionClipType;
            data.m_CurrentClipTypeChooser = null;

            MarkSelectionPrepared(data);
        }

        public void SetActionClipTypeChooser(
            ActionAnimationName actionAnimationName,
            ActionAnimationClipTypeChooser actionClipTypeChooser)
        {
            if (TryGetAnimationData(actionAnimationName, out AnimationData data))
                SetClipTypeChooser(data, actionClipTypeChooser);
        }

        public void SetDefaultActionClipTypeChooser(ActionAnimationClipTypeChooser actionClipTypeChooser)
        {
            SetActionClipTypeChooser(m_DefaultActionAnimation, actionClipTypeChooser);
        }

        private void SetClipTypeChooser(
            AnimationData data,
            ActionAnimationClipTypeChooser actionClipTypeChooser)
        {
            if (actionClipTypeChooser == null)
            {
                ClearClipType(data);
                return;
            }

            actionClipTypeChooser.CreateData(ref data.m_CurrentClipData, gameObject);

            data.m_CurrentClipType = null;
            data.m_CurrentClipTypeChooser = actionClipTypeChooser;

            MarkSelectionPrepared(data);
        }

        public void ClearActionClipType(ActionAnimationName actionAnimationName)
        {
            if (TryGetAnimationData(actionAnimationName, out AnimationData data))
                ClearClipType(data);
        }

        public void ClearDefaultActionClipType()
        {
            ClearActionClipType(m_DefaultActionAnimation);
        }

        private static void ClearClipType(AnimationData data)
        {
            data.m_CurrentClipType = null;
            data.m_CurrentClipTypeChooser = null;

            // Retain reusable buffers for the next selection.
            data.m_CurrentClipData?.CopyFrom(null);

            MarkSelectionPrepared(data);
        }

        private static void MarkSelectionPrepared(AnimationData data)
        {
            data.m_HasAttemptedSelection = true;
            data.m_SelectionPending = true;
        }

        public void SetPreActionTimeData(
            ActionAnimationName actionAnimationName,
            float totalTimeToComplete,
            AnimationScalingType typeIfTimeLongerThanDefault,
            AnimationScalingType typeIfTimeShorterThanDefault,
            float transitionTime)
        {
            if (!TryGetAnimationData(actionAnimationName, out AnimationData data))
                return;

            data.m_PreActionTimeData = new PhaseTimeData(
                totalTimeToComplete,
                typeIfTimeLongerThanDefault,
                typeIfTimeShorterThanDefault,
                transitionTime);
        }

        public void SetDefaultPreActionTimeData(
            float totalTimeToComplete,
            AnimationScalingType typeIfTimeLongerThanDefault,
            AnimationScalingType typeIfTimeShorterThanDefault,
            float transitionTime)
        {
            SetPreActionTimeData(
                m_DefaultActionAnimation,
                totalTimeToComplete,
                typeIfTimeLongerThanDefault,
                typeIfTimeShorterThanDefault,
                transitionTime);
        }

        public void SetActionTimeData(
            ActionAnimationName actionAnimationName,
            float totalTimeToComplete,
            AnimationScalingType typeIfTimeLongerThanDefault,
            AnimationScalingType typeIfTimeShorterThanDefault,
            float transitionTime)
        {
            if (!TryGetAnimationData(actionAnimationName, out AnimationData data))
                return;

            data.m_ActionTimeData = new PhaseTimeData(
                totalTimeToComplete,
                typeIfTimeLongerThanDefault,
                typeIfTimeShorterThanDefault,
                transitionTime);
        }

        public void SetDefaultActionTimeData(
            float totalTimeToComplete,
            AnimationScalingType typeIfTimeLongerThanDefault,
            AnimationScalingType typeIfTimeShorterThanDefault,
            float transitionTime)
        {
            SetActionTimeData(
                m_DefaultActionAnimation,
                totalTimeToComplete,
                typeIfTimeLongerThanDefault,
                typeIfTimeShorterThanDefault,
                transitionTime);
        }

        public void SetPostActionTimeData(
            ActionAnimationName actionAnimationName,
            float totalTimeToComplete,
            AnimationScalingType typeIfTimeLongerThanDefault,
            AnimationScalingType typeIfTimeShorterThanDefault,
            float transitionTime)
        {
            if (!TryGetAnimationData(actionAnimationName, out AnimationData data))
                return;

            data.m_PostActionTimeData = new PhaseTimeData(
                totalTimeToComplete,
                typeIfTimeLongerThanDefault,
                typeIfTimeShorterThanDefault,
                transitionTime);
        }

        public void SetDefaultPostActionTimeData(
            float totalTimeToComplete,
            AnimationScalingType typeIfTimeLongerThanDefault,
            AnimationScalingType typeIfTimeShorterThanDefault,
            float transitionTime)
        {
            SetPostActionTimeData(
                m_DefaultActionAnimation,
                totalTimeToComplete,
                typeIfTimeLongerThanDefault,
                typeIfTimeShorterThanDefault,
                transitionTime);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private void PrepareSelection(AnimationData data, PlaybackPhase phase)
        {
            bool beginsAction = phase == PlaybackPhase.PreAction ||
                                phase == PlaybackPhase.Sequence;

            // OnPlayPreAction chooses at the start of a new pre-action or
            // complete sequence. Action and post-action reuse that selection.
            // If playback starts with a later phase before any selection has
            // been attempted, choose once as a fallback.
            // An explicit choice takes precedence over the next automatic one.
            if (!data.m_HasAttemptedSelection ||
                (data.m_WhenToAutomaticallyChooseAnimationClips ==
                    WhenToAutomaticallyChooseAnimationClips.OnPlayPreAction &&
                 beginsAction &&
                 !data.m_SelectionPending))
            {
                Choose(data);
            }

            data.m_SelectionPending = false;
        }

        private static int GetPhasePlaybackData(
            List<AnimationClip> clips,
            in PhaseTimeData timeData,
            out float clipSpeed)
        {
            clipSpeed = 1f;

            float totalDefaultTime = 0f;
            int clipCount = 0;

            for (int i = 0; i < clips.Count; i++)
            {
                AnimationClip clip = clips[i];

                if (clip == null)
                    continue;

                // Match the player's minimum clip duration.
                totalDefaultTime += Mathf.Max(0.001f, clip.length);
                clipCount++;
            }

            if (clipCount == 0 || !timeData.HasTargetTime)
                return clipCount;

            AnimationScalingType scalingType =
                timeData.TargetTime > totalDefaultTime
                    ? timeData.TypeIfTimeLongerThanDefault
                    : timeData.TypeIfTimeShorterThanDefault;

            if (scalingType == AnimationScalingType.KeepAnimationClipTimeAsIs ||
                timeData.TargetTime == totalDefaultTime)
            {
                return clipCount;
            }

            // A zero-duration phase is skipped when scaling is requested.
            if (timeData.TargetTime == 0f)
                return 0;

            float targetTime = Mathf.Max(0.001f, timeData.TargetTime);
            float calculatedSpeed = totalDefaultTime / targetTime;

            if (IsFinite(calculatedSpeed) && calculatedSpeed > 0f)
                clipSpeed = calculatedSpeed;

            return clipCount;
        }

        private void InitializeAnimationClipData(
            AnimationClipData data,
            AnimationClip clip,
            float speed,
            float transitionTime,
            AnimationData animationData)
        {
            data.Clip = clip;
            data.UpdateMode = m_AnimationClipTimeMode;
            data.TransitionTime = transitionTime;
            data.ClipSpeed = speed;
            data.LoopCount = 1;
            data.IsInterruptable = true;
            data.Delay = 0f;
            data.PauseOnLastFrame = false;
            data.Action = null;
            data.OnAnimationStart = null;
            data.OnAnimationEnd = null;
            data.PrintOnStart = animationData.m_PrintOnStart;
            data.PrintOnEnd = animationData.m_PrintOnEnd;
        }

        private void AppendClips(
            List<AnimationClip> clips,
            float speed,
            float initialTransitionTime,
            AnimationData animationData)
        {
            int firstPhaseClipIndex = m_PlaybackSequence.Count;

            for (int i = 0; i < clips.Count; i++)
            {
                AnimationClip clip = clips[i];

                if (clip == null)
                    continue;

                int index = m_PlaybackSequence.Count;

                if (index == m_AnimationClipDataPool.Count)
                    m_AnimationClipDataPool.Add(new AnimationClipData());

                AnimationClipData data = m_AnimationClipDataPool[index];

                // Fade into the first valid clip of each phase. The player
                // begins this fade after the previous clip has completed.
                float transitionTime = index == firstPhaseClipIndex
                    ? Mathf.Min(initialTransitionTime, Mathf.Max(0.001f, clip.length) / speed)
                    : 0f;

                InitializeAnimationClipData(data, clip, speed, transitionTime, animationData);
                m_PlaybackSequence.Add(data);
            }
        }

        private void Play(ActionAnimationName actionAnimationName, PlaybackPhase phase)
        {
            if (!Application.isPlaying || !isActiveAndEnabled ||
                !ResolvePlayer() || !m_Player.isActiveAndEnabled ||
                !TryGetAnimationData(actionAnimationName, out AnimationData data))
            {
                return;
            }

            PrepareSelection(data, phase);

            if (data.m_CurrentClipData == null ||
                (data.m_CurrentClipType == null && data.m_CurrentClipTypeChooser == null))
            {
                return;
            }

            bool includePreAction = phase == PlaybackPhase.PreAction ||
                                    phase == PlaybackPhase.Sequence;

            bool includeAction = phase == PlaybackPhase.Action ||
                                 phase == PlaybackPhase.Sequence;

            bool includePostAction = phase == PlaybackPhase.PostAction ||
                                     phase == PlaybackPhase.Sequence;

            float preActionSpeed = 1f;
            float actionSpeed = 1f;
            float postActionSpeed = 1f;

            int preActionCount = includePreAction
                ? GetPhasePlaybackData(
                    data.m_CurrentClipData.PreActionClips,
                    in data.m_PreActionTimeData,
                    out preActionSpeed)
                : 0;

            int actionCount = includeAction
                ? GetPhasePlaybackData(
                    data.m_CurrentClipData.ActionClips,
                    in data.m_ActionTimeData,
                    out actionSpeed)
                : 0;

            int postActionCount = includePostAction
                ? GetPhasePlaybackData(
                    data.m_CurrentClipData.PostActionClips,
                    in data.m_PostActionTimeData,
                    out postActionSpeed)
                : 0;

            int clipCount = preActionCount + actionCount + postActionCount;

            // Empty phases do not destroy the currently held animation pose.
            if (clipCount == 0)
                return;

            // A custom chooser may have disabled the component or its player.
            if (!isActiveAndEnabled || !ResolvePlayer() || !m_Player.isActiveAndEnabled)
                return;

            // Release the old sequence before reusing its list and data.
            // Retain its visible pose without keeping references to pooled
            // data, so the next phase fades directly from it.
            AnimationClipPlayer retainedPosePlayer = null;

            if (m_PlaybackPlayer != null &&
                m_PlaybackPlayer == m_Player &&
                m_PlaybackPlayer.TryRetainSequencePose(m_PlaybackSequence))
            {
                retainedPosePlayer = m_PlaybackPlayer;
                m_PlaybackPlayer = null;
                m_PlaybackAnimationName = null;
            }
            else
            {
                StopOwnedPlayback();
            }

            int previousClipCount = m_PlaybackSequence.Count;
            m_PlaybackSequence.Clear();

            if (m_PlaybackSequence.Capacity < clipCount)
                m_PlaybackSequence.Capacity = Mathf.Max(clipCount, m_PlaybackSequence.Capacity * 2);

            if (m_AnimationClipDataPool.Capacity < clipCount)
                m_AnimationClipDataPool.Capacity = Mathf.Max(clipCount, m_AnimationClipDataPool.Capacity * 2);

            if (preActionCount > 0)
            {
                AppendClips(
                    data.m_CurrentClipData.PreActionClips,
                    preActionSpeed,
                    data.m_PreActionTimeData.TransitionTime,
                    data);
            }

            if (actionCount > 0)
            {
                AppendClips(
                    data.m_CurrentClipData.ActionClips,
                    actionSpeed,
                    data.m_ActionTimeData.TransitionTime,
                    data);
            }

            if (postActionCount > 0)
            {
                AppendClips(
                    data.m_CurrentClipData.PostActionClips,
                    postActionSpeed,
                    data.m_PostActionTimeData.TransitionTime,
                    data);
            }

            // Keep the pooled objects, but release references to unused clips.
            for (int i = m_PlaybackSequence.Count; i < previousClipCount; i++)
                m_AnimationClipDataPool[i].Clip = null;

            // Null/destroyed clips are skipped, even if a selection was valid earlier.
            if (m_PlaybackSequence.Count == 0)
            {
                if (retainedPosePlayer != null)
                    retainedPosePlayer.DiscardRetainedPose();

                return;
            }

            // The player ends a sequence immediately at a paused clip, so
            // only the final clip may hold its last frame.
            m_PlaybackSequence[m_PlaybackSequence.Count - 1].PauseOnLastFrame = true;

            m_PlaybackAnimationName = actionAnimationName;
            m_PlaybackPlayer = m_Player;
            m_Player.PlaySequence(
                m_PlaybackSequence,
                AnimationSequenceType.Stop,
                1,
                blendBeforeClipEnd: false);
        }

        public void SetDefaultAction(ActionAnimationName actionAnimationName)
        {
            m_DefaultActionAnimation = actionAnimationName;
        }


        [FoldoutGroup("Default Buttons")]
        [Button, PropertySpace(10, 10)]
        public void PlayDefaultAction()
        {
            if (m_DefaultActionAnimation != null)
            {
                PlayAction(m_DefaultActionAnimation);
            }
        }

        [FoldoutGroup("Default Buttons")]
        [Button, PropertySpace(10, 10)]
        public void PlayDefaultPostAction()
        {
            if (m_DefaultActionAnimation != null)
            {
                PlayPostAction(m_DefaultActionAnimation);
            }
        }

        [FoldoutGroup("Default Buttons")]
        [Button, PropertySpace(10, 10)]
        public void PlayDefaultPreAction()
        {
            if (m_DefaultActionAnimation != null)
            {
                PlayPreAction(m_DefaultActionAnimation);
            }
        }

        [FoldoutGroup("Default Buttons")]
        [Button, PropertySpace(10, 10)]
        public void PlayDefaultActionSequence()
        {
            if (m_DefaultActionAnimation != null)
            {
                PlayActionSequence(m_DefaultActionAnimation);
            }
        }

        [FoldoutGroup("Default Buttons")]
        [Button, PropertySpace(10, 10)]
        public void StopDefault()
        {
            Stop(m_DefaultActionAnimation);
        }

        [FoldoutGroup("Buttons")]
        [Button, PropertySpace(10, 10)]
        public void PlayAction(ActionAnimationName actionAnimationName)
        {
            Play(actionAnimationName, PlaybackPhase.Action);
        }

        [FoldoutGroup("Buttons")]
        [Button, PropertySpace(10, 10)]
        public void PlayPostAction(ActionAnimationName actionAnimationName)
        {
            Play(actionAnimationName, PlaybackPhase.PostAction);
        }

        [FoldoutGroup("Buttons")]
        [Button, PropertySpace(10, 10)]
        public void PlayPreAction(ActionAnimationName actionAnimationName)
        {
            Play(actionAnimationName, PlaybackPhase.PreAction);
        }

        [FoldoutGroup("Buttons")]
        [Button, PropertySpace(10, 10)]
        public void PlayActionSequence(ActionAnimationName actionAnimationName)
        {
            Play(actionAnimationName, PlaybackPhase.Sequence);
        }

        private void StopOwnedPlayback()
        {
            if (m_PlaybackPlayer != null)
                m_PlaybackPlayer.StopSequence(m_PlaybackSequence);

            m_PlaybackPlayer = null;
            m_PlaybackAnimationName = null;
        }

        [FoldoutGroup("Buttons")]
        [Button, PropertySpace(10, 10)]
        public void Stop(ActionAnimationName actionAnimationName)
        {
            // Stopping one name must never stop another name's playback.
            if (actionAnimationName != null && m_PlaybackAnimationName == actionAnimationName)
                StopOwnedPlayback();
        }
    }
}
