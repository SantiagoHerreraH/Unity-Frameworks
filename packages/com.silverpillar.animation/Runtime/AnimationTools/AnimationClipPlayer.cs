using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Events;
using UnityEngine.Playables;

namespace SilverPillar.Animation
{
    public enum AnimationSequenceType
    {
        Stop,
        Loop,
        ForwardThenBackward,
        Random
    }
    public enum AnimationClipTimeMode { Scaled, Unscaled, Fixed, UnscaledFixed }

    [Serializable]
    public class AnimationClipData
    {

        [BoxGroup("Clip Settings")]
        public AnimationClip Clip;

        [BoxGroup("Clip Settings"), Min(0)]
        public float TransitionTime = 0.2f;

        [BoxGroup("Clip Settings"), Min(0)]
        public float ClipSpeed = 1f;

        [BoxGroup("Clip Settings"), Min(0)]
        public float Delay = 0f;

        [BoxGroup("Clip Settings")]
        public AnimationClipTimeMode UpdateMode = AnimationClipTimeMode.Scaled;

        [BoxGroup("Clip Settings"), Tooltip("Negative number is infinite. 1 == played once")]
        public int LoopCount = 1;

        [BoxGroup("Clip Settings")]
        public bool PauseOnLastFrame = false;

        [BoxGroup("Clip Settings")]
        [Tooltip("If false, new playback requests are ignored while this clip is playing.")]
        public bool IsInterruptable = true;

        [BoxGroup("Actions"), OdinSerialize, ShowInInspector]
        public IAction Action;

        [BoxGroup("Events")]
        public UnityEvent OnAnimationStart;

        [BoxGroup("Events")]
        public UnityEvent OnAnimationEnd;

        [BoxGroup("Debug")]
        public bool PrintOnStart;

        [BoxGroup("Debug")]
        public bool PrintOnEnd;

        public void PrintStart(GameObject owner)
        {
            if (!PrintOnStart) return;

            Debug.Log(
                $"[Animation START] {(Clip != null ? Clip.name : "NULL CLIP")} | " +
                $"GO: {(owner != null ? owner.name : "NULL")} | " +
                $"Speed: {ClipSpeed} | LoopCount: {LoopCount}",
                owner
            );
        }

        public void PrintEnd(GameObject owner)
        {
            if (!PrintOnEnd) return;

            Debug.Log(
                $"[Animation END] {(Clip != null ? Clip.name : "NULL CLIP")} | " +
                $"GO: {(owner != null ? owner.name : "NULL")}",
                owner
            );
        }
    }

    [RequireComponent(typeof(Animator))]
    public class AnimationClipPlayer : MonoBehaviour
    {
        private const int AnimatorInput = 0;
        private const int ClipInputA = 1;
        private const int ClipInputB = 2;

        // Never sample the exact wrap boundary. A short proportional margin
        // also keeps very short clips playable.
        private const double BaseEndSampleMargin = 0.001d;
        private const double EndSampleMarginFraction = 0.001d;

        private struct ClipClock
        {
            public double Duration;
            public double SampleEnd;
            public double Elapsed;
            public double AppliedSpeed;
            public float RequestedSpeed;
            public bool Held;
        }

        private PlayableGraph m_Graph;
        private AnimationLayerMixerPlayable m_Mixer;
        private AnimatorControllerPlayable m_AnimatorControllerPlayable;
        private Animator m_Animator;
        private bool m_Initialized;

        private Coroutine m_CurrentAnimationRoutine;

        private readonly AnimationClipPlayable[] m_ClipPlayables = new AnimationClipPlayable[2];
        private readonly ClipClock[] m_ClipClocks = new ClipClock[2];

        // A single graph still drives the animator/controller and both clip
        // slots. Its clock follows the most recently started clip's time mode.
        private AnimationClipTimeMode m_GraphTimeMode = AnimationClipTimeMode.Scaled;
        private double m_GraphElapsed;
        private int m_ActiveClipSlot = -1;

        // A held pose can survive releasing the sequence list, so owners
        // can safely reuse pooled AnimationClipData for the next phase.
        private int m_RetainedPoseSlot = -1;

        private WaitForFixedUpdate m_WaitForFixedUpdate;

        private AnimationClipData m_CurrentAnimationData;
        private List<AnimationClipData> m_CurrentSequence;
        private IAction m_CurrentAction;

        private void Awake()
        {
            m_WaitForFixedUpdate = new WaitForFixedUpdate();
            Initialize();
        }

        private void LateUpdate()
        {
            if (!ShouldUseFixedUpdate(m_GraphTimeMode))
                TickGraph(GetDeltaTime(m_GraphTimeMode));
        }

        private void FixedUpdate()
        {
            if (ShouldUseFixedUpdate(m_GraphTimeMode))
                TickGraph(GetDeltaTime(m_GraphTimeMode));
        }

        private void TickGraph(float deltaTime)
        {
            if (!m_Graph.IsValid() || !m_Graph.IsPlaying() ||
                float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) ||
                deltaTime < 0f)
            {
                return;
            }

            // The graph is in Manual mode. Calculate the maximum safe speed
            // for each clip BEFORE evaluating it. Even in a very long frame,
            // a looping asset cannot advance into the next native loop.
            if (deltaTime > 0f)
            {
                PrepareSlotForEvaluation(0, deltaTime);
                PrepareSlotForEvaluation(1, deltaTime);
                m_GraphElapsed += deltaTime;
            }

            // Keep normal graph evaluation instead of seeking every frame.
            // The animator/controller still advances, and Unity retains
            // its native animation evaluation.
            m_Graph.Evaluate(deltaTime);
        }

        private void PrepareSlotForEvaluation(int slot, float deltaTime)
        {
            if (!IsSlotValid(slot))
                return;

            ref ClipClock clock = ref m_ClipClocks[slot];

            if (clock.Held || clock.RequestedSpeed <= 0f)
            {
                SetAppliedSpeed(slot, 0d);
                return;
            }

            // This is the single authoritative clip clock. It advances only
            // when the graph is about to be evaluated, including for clips
            // with zero mixer weight or no keyframes. Coroutines never add
            // their own frame delta to this time.
            clock.Elapsed = Math.Min(
                clock.Duration,
                clock.Elapsed + deltaTime * (double)clock.RequestedSpeed);

            double targetSample = Math.Min(clock.Elapsed, clock.SampleEnd);
            double sampleTime = m_ClipPlayables[slot].GetTime();

            if (double.IsNaN(sampleTime) || double.IsInfinity(sampleTime) ||
                sampleTime < 0d || sampleTime > targetSample)
            {
                // Unexpected external/native time corrections must never
                // permit an evaluation outside the safe sampling window.
                m_ClipPlayables[slot].SetTime(targetSample);
                SetAppliedSpeed(slot, 0d);
                return;
            }

            // Use the actual playable time to calculate the remaining step.
            // If Unity skipped a zero-weight evaluation or a SetTime override,
            // this also catches the native clip up to the authoritative clock.
            // The resulting native evaluation can advance at most to target.
            double appliedSpeed = (targetSample - sampleTime) / deltaTime;
            SetAppliedSpeed(slot, appliedSpeed);
        }

        private static float SanitizeSpeed(float speed)
        {
            return float.IsNaN(speed) || float.IsInfinity(speed)
                ? 0f
                : Mathf.Max(0f, speed);
        }

        private void SetAppliedSpeed(int slot, double speed)
        {
            ref ClipClock clock = ref m_ClipClocks[slot];

            if (clock.AppliedSpeed == speed)
                return;

            m_ClipPlayables[slot].SetSpeed(speed);
            clock.AppliedSpeed = speed;
        }

        private void InitializeSlotClock(int slot, AnimationClipData data, float startTime)
        {
            double length = Math.Max(0d, data.Clip.length);
            double duration = Math.Max((double)0.001f, length);
            // Non-looping clips can sample their true final frame. Imported
            // looping clips must stay slightly inside the wrap boundary.
            // Use OnAnimationEnd rather than a native AnimationEvent placed
            // exactly at the loop boundary. The logical duration is unchanged.
            bool canWrap = data.Clip.isLooping ||
                           data.Clip.wrapMode == WrapMode.Loop ||
                           data.Clip.wrapMode == WrapMode.PingPong;

            double margin = canWrap
                ? Math.Min(
                    length * EndSampleMarginFraction,
                    Math.Max(BaseEndSampleMargin, length * 0.000001d))
                : 0d;
            double sampleEnd = Math.Max(0d, length - margin);
            double elapsed = Math.Min(duration, Math.Max(0d, startTime));

            m_ClipClocks[slot] = new ClipClock
            {
                Duration = duration,
                SampleEnd = sampleEnd,
                Elapsed = elapsed,
                RequestedSpeed = SanitizeSpeed(data.ClipSpeed),
                AppliedSpeed = 0d
            };

            // Pause native advancement until the next bounded evaluation.
            // The clip plays at its requested rate until the safe endpoint,
            // while its logical duration stays equal to the full clip length.
            m_ClipPlayables[slot].SetSpeed(0d);
            m_ClipPlayables[slot].SetTime(Math.Min(sampleEnd, elapsed));
        }

        private float GetSlotDuration(int slot)
        {
            return (float)m_ClipClocks[slot].Duration;
        }

        private float GetSlotElapsed(int slot)
        {
            return IsSlotValid(slot) ? (float)m_ClipClocks[slot].Elapsed : 0f;
        }

        private void RestartSlot(int slot)
        {
            if (!IsSlotValid(slot))
                return;

            ref ClipClock clock = ref m_ClipClocks[slot];
            clock.Held = false;
            clock.Elapsed = 0d;

            SetAppliedSpeed(slot, 0d);
            m_ClipPlayables[slot].SetTime(0d);
        }

        private void HoldSlot(int slot)
        {
            if (!IsSlotValid(slot))
                return;

            m_ClipClocks[slot].Held = true;
            SetAppliedSpeed(slot, 0d);
        }

        private void HoldSlotAtEnd(int slot)
        {
            if (!IsSlotValid(slot))
                return;

            HoldSlot(slot);

            ref ClipClock clock = ref m_ClipClocks[slot];
            clock.Elapsed = clock.Duration;

            // For a looping asset this is deliberately just inside the
            // last frame, never the first frame of another native loop.
            if (m_ClipPlayables[slot].GetTime() != clock.SampleEnd)
                m_ClipPlayables[slot].SetTime(clock.SampleEnd);
        }

        public void Pause()
        {
            if (m_Graph.IsValid())
                m_Graph.Stop();
        }

        public void Resume()
        {
            if (m_Graph.IsValid())
                m_Graph.Play();
        }

        public bool IsPaused()
        {
            return m_Graph.IsValid() && !m_Graph.IsPlaying();
        }

        public void SetCurrentClipSpeed(float speed)
        {
            if (IsSlotValid(m_ActiveClipSlot))
                m_ClipClocks[m_ActiveClipSlot].RequestedSpeed = SanitizeSpeed(speed);
        }

        public float GetCurrentClipSpeed()
        {
            if (!IsSlotValid(m_ActiveClipSlot))
                return 1f;

            ref ClipClock clock = ref m_ClipClocks[m_ActiveClipSlot];

            return clock.Held ? 0f : clock.RequestedSpeed;
        }

        public void PlayClip(AnimationClip clip, float transitionTime, int loopCount)
        {
            PlayClip(new AnimationClipData
            {
                Clip = clip,
                TransitionTime = transitionTime,
                LoopCount = loopCount
            });
        }

        public void PlayClip(AnimationClipData data)
        {
            if (data == null || data.Clip == null)
                return;

            if (IsPlayingNonInterruptableClip())
                return;

            m_CurrentSequence = null;

            bool isPausedOnLastFrame =
                m_CurrentAnimationRoutine == null &&
                m_CurrentAnimationData != null &&
                m_CurrentAnimationData.PauseOnLastFrame &&
                m_ActiveClipSlot >= 0 &&
                IsSlotValid(m_ActiveClipSlot);

            bool canBlendFromCurrent =
                (m_CurrentAnimationRoutine != null || isPausedOnLastFrame) &&
                m_ActiveClipSlot >= 0 &&
                IsSlotValid(m_ActiveClipSlot);

            if (canBlendFromCurrent)
            {
                Coroutine routineToStop = m_CurrentAnimationRoutine;
                m_CurrentAnimationRoutine = StartCoroutine(BlendFromCurrentClipToNewClip(data, routineToStop));
            }
            else
            {
                StopCurrentAnimationRoutine();
                DestroyAllClipInputs();
                PlayAnimationImmediately(data);
            }
        }

        public void CancelCurrentClip(float transitionTime)
        {
            if (m_CurrentAnimationData == null)
                return;

            if (m_ActiveClipSlot < 0 || !IsSlotValid(m_ActiveClipSlot))
                return;

            Coroutine routineToStop = m_CurrentAnimationRoutine;
            m_CurrentAnimationRoutine = StartCoroutine(FadeCurrentClipToAnimator(transitionTime, routineToStop));
        }

        public void CancelClip(AnimationClip clip, float transitionTime)
        {
            if (clip == null)
                return;

            if (m_CurrentAnimationData == null ||
                m_CurrentAnimationData.Clip.GetInstanceID() != clip.GetInstanceID())
                return;

            if (m_ActiveClipSlot < 0 || !IsSlotValid(m_ActiveClipSlot))
                return;

            Coroutine routineToStop = m_CurrentAnimationRoutine;
            m_CurrentAnimationRoutine = StartCoroutine(FadeCurrentClipToAnimator(transitionTime, routineToStop));
        }

        private bool IsPlayingNonInterruptableClip()
        {
            return m_CurrentAnimationRoutine != null &&
                   m_CurrentAnimationData != null &&
                   !m_CurrentAnimationData.IsInterruptable;
        }

        private void PlayAnimationImmediately(AnimationClipData data)
        {
            m_CurrentSequence = null;
            m_CurrentAnimationData = data;
            m_CurrentAnimationRoutine = StartCoroutine(ExecuteAnimationData(data));
        }

        public void PlaySequence(List<AnimationClipData> sequence, AnimationSequenceType type, int loopCount)
        {
            PlaySequence(sequence, type, loopCount, true);
        }

        internal void PlaySequence(
            List<AnimationClipData> sequence,
            AnimationSequenceType type,
            int loopCount,
            bool blendBeforeClipEnd)
        {
            if (sequence == null || sequence.Count == 0)
                return;

            if (IsPlayingNonInterruptableClip())
                return;

            // Starting a new sequence from a retained or completed pose
            // should blend directly from it, not flash the animator controller
            // while the first clip is being initialized.
            int retainedSlot = IsSlotValid(m_RetainedPoseSlot)
                ? m_RetainedPoseSlot
                : IsHoldingCompletedPose() ? m_ActiveClipSlot : -1;

            m_RetainedPoseSlot = -1;

            StopCurrentAnimationRoutine();

            if (IsSlotValid(retainedSlot))
            {
                HoldSlot(retainedSlot);
                DestroySlot(retainedSlot == 0 ? 1 : 0);
                SetOnlyClipWeight(retainedSlot, 1f);
            }
            else
            {
                retainedSlot = -1;
                DestroyAllClipInputs();
            }

            m_CurrentSequence = sequence;
            m_CurrentAnimationData = null;
            m_CurrentAction = null;

            m_CurrentAnimationRoutine = StartCoroutine(
                ExecuteSequenceRoutine(sequence, type, loopCount, blendBeforeClipEnd, retainedSlot));
        }

        private bool IsHoldingCompletedPose()
        {
            return m_CurrentAnimationRoutine == null &&
                   m_CurrentAnimationData != null &&
                   m_CurrentAnimationData.PauseOnLastFrame &&
                   IsSlotValid(m_ActiveClipSlot);
        }

        // Release all references to the old sequence/data while leaving its
        // visible pose connected. This is safe even if the owner immediately
        // reuses every AnimationClipData object in the old list.
        //
        // A phase request can arrive before its final coroutine resumes,
        // so retain an in-flight pose as well as an already completed pose.
        internal bool TryRetainSequencePose(List<AnimationClipData> sequence)
        {
            if (sequence == null ||
                !ReferenceEquals(m_CurrentSequence, sequence))
            {
                return false;
            }

            bool slot0Valid = IsSlotValid(0);
            bool slot1Valid = IsSlotValid(1);

            if (!slot0Valid && !slot1Valid)
                return false;

            // When replacing an in-progress two-clip blend, retaining the
            // dominant input avoids briefly showing the nearly invisible
            // incoming clip's opening pose.
            int slot;

            if (slot0Valid && slot1Valid)
            {
                float weight0 = m_Mixer.GetInputWeight(ClipInputA);
                float weight1 = m_Mixer.GetInputWeight(ClipInputB);

                slot = weight0 == weight1
                    ? m_ActiveClipSlot
                    : weight0 > weight1 ? 0 : 1;

                if (!IsSlotValid(slot))
                    slot = 0;
            }
            else
            {
                slot = slot0Valid ? 0 : 1;
            }

            bool wasPlaying = m_CurrentAnimationRoutine != null;
            AnimationClipData previousData = m_CurrentAnimationData;

            StopCurrentAnimationRoutine();

            // Do not jump an in-progress clip to the last frame. Keep the
            // sampled pose, unless that clip's bounded clock has completed.
            if (GetSlotElapsed(slot) >= GetSlotDuration(slot))
                HoldSlotAtEnd(slot);
            else
                HoldSlot(slot);

            DestroySlot(slot == 0 ? 1 : 0);
            SetOnlyClipWeight(slot, 1f);

            m_ActiveClipSlot = slot;
            m_RetainedPoseSlot = slot;
            CompleteAnimation();

            // Match StopSequence's existing interruption semantics. These
            // owner-controlled sequences may reuse their data immediately.
            if (wasPlaying)
                previousData?.PrintEnd(gameObject);

            return true;
        }

        // Only used if the replacement turned out to contain no valid clips.
        internal void DiscardRetainedPose()
        {
            if (m_RetainedPoseSlot < 0)
                return;

            DestroySlot(m_RetainedPoseSlot);
            SetAnimatorOnly();
        }

        // Immediate cancellation for an owned sequence, even before its first clip
        // has started or after its final pose is held. Does not stop unrelated playback.
        internal bool StopSequence(List<AnimationClipData> sequence)
        {
            if (sequence == null || !ReferenceEquals(m_CurrentSequence, sequence))
                return false;

            bool wasPlaying = m_CurrentAnimationRoutine != null &&
                              IsSlotValid(m_ActiveClipSlot);

            AnimationClipData previousData = m_CurrentAnimationData;

            StopCurrentAnimationRoutine();
            DestroyAllClipInputs();

            m_CurrentSequence = null;
            m_CurrentAnimationData = null;
            m_CurrentAction = null;

            if (wasPlaying)
                previousData?.PrintEnd(gameObject);

            return true;
        }

        private void StopCurrentAnimationRoutine()
        {
            if (m_CurrentAnimationRoutine != null)
            {
                StopCoroutine(m_CurrentAnimationRoutine);
                m_CurrentAnimationRoutine = null;
            }
        }

        private IEnumerator ExecuteAnimationData(AnimationClipData data)
        {
            if (data == null || data.Clip == null)
                yield break;

            Initialize();

            yield return WaitDelay(data);

            IAction action = StartClipOnSlot(data, 0, 0f);
            float transitionTime = Mathf.Max(0f, data.TransitionTime);

            int currentLoop = 0;
            float clipDuration = GetSlotDuration(0);

            while (data.LoopCount < 0 || currentLoop < data.LoopCount)
            {
                if (currentLoop > 0)
                    RestartSlot(0);

                while (IsSlotValid(0))
                {
                    float elapsed = GetSlotElapsed(0);

                    if (elapsed >= clipDuration)
                        break;

                    float weight = 1f;

                    if (transitionTime > 0f && currentLoop == 0 && elapsed < transitionTime)
                    {
                        weight = elapsed / transitionTime;
                    }
                    else if (transitionTime > 0f &&
                             !data.PauseOnLastFrame &&
                             data.LoopCount > 0 &&
                             currentLoop == data.LoopCount - 1 &&
                             elapsed > clipDuration - transitionTime)
                    {
                        weight = (clipDuration - elapsed) / transitionTime;
                    }

                    SetAnimatorToClipWeights(0, Mathf.Clamp01(weight));

                    if (!IsPaused())
                        action?.UpdateAction();

                    yield return ShouldUseFixedUpdate(data.UpdateMode)
                        ? m_WaitForFixedUpdate
                        : null;
                }

                if (!IsSlotValid(0))
                    yield break;

                currentLoop++;
            }

            if (data.PauseOnLastFrame)
            {
                CompleteHeldClip(0, action, data);
            }
            else
            {
                FinishAnimation(action, data);
            }
        }

        private IEnumerator ExecuteSequenceRoutine(
            List<AnimationClipData> sequence,
            AnimationSequenceType type,
            int loopCount,
            bool blendBeforeClipEnd,
            int retainedSlot)
        {
            int totalSequenceLoops = 0;
            bool isInfiniteSequence = loopCount < 0;

            AnimationClipData currentData = null;
            IAction currentAction = null;
            int currentSlot = retainedSlot == 0 ? 1 : 0;
            int currentClipCompletedLoops = 0;
            int lastRandomIndex = -1;

            while (isInfiniteSequence || totalSequenceLoops < loopCount)
            {
                List<int> order = BuildSequenceOrder(sequence, type, ref lastRandomIndex);

                for (int orderIndex = 0; orderIndex < order.Count; orderIndex++)
                {
                    bool isLastClipInPass = orderIndex == order.Count - 1;
                    bool isLastPass = !isInfiniteSequence && totalSequenceLoops >= loopCount - 1;
                    bool isFinalClipInSequence = isLastClipInPass && isLastPass;

                    if (type == AnimationSequenceType.Stop)
                        isFinalClipInSequence = isLastClipInPass;

                    if (currentData == null)
                    {
                        currentData = sequence[order[orderIndex]];
                        // Keep the selected clip's interruption policy during its delay.
                        m_CurrentAnimationData = currentData;
                        yield return WaitDelay(currentData);

                        currentAction = StartClipOnSlot(currentData, currentSlot, 0f);
                        currentClipCompletedLoops = 0;

                        if (IsSlotValid(retainedSlot))
                        {
                            yield return FadeFromRetainedPoseIntoClip(
                                currentData, currentAction, retainedSlot, currentSlot);

                            if (!IsSlotValid(currentSlot))
                                yield break;

                            DestroySlot(retainedSlot);
                            retainedSlot = -1;
                        }
                        else
                        {
                            retainedSlot = -1;
                            yield return FadeFromAnimatorIntoClip(
                                currentData, currentAction, currentSlot);
                        }
                    }

                    float currentDuration = GetSlotDuration(currentSlot);
                    float currentTransition = blendBeforeClipEnd
                        ? Mathf.Max(0f, currentData.TransitionTime)
                        : 0f;

                    while (ShouldRepeatCurrentClip(currentData, currentClipCompletedLoops))
                    {
                        yield return PlayClipLoopUntilEnd(currentData, currentAction, currentSlot);

                        if (!IsSlotValid(currentSlot))
                            yield break;

                        currentClipCompletedLoops++;

                        RestartSlot(currentSlot);
                        SetOnlyClipWeight(currentSlot, 1f);
                    }

                    if (isFinalClipInSequence || currentData.PauseOnLastFrame)
                    {
                        yield return PlayClipUntilFinalFade(currentData, currentAction, currentSlot);

                        if (!IsSlotValid(currentSlot))
                            yield break;

                        if (currentData.PauseOnLastFrame)
                        {
                            CompleteHeldClip(currentSlot, currentAction, currentData);
                        }
                        else
                        {
                            FinishAnimation(currentAction, currentData);
                        }

                        yield break;
                    }

                    int nextOrderIndex = orderIndex + 1;

                    if (nextOrderIndex >= order.Count)
                        nextOrderIndex = 0;

                    AnimationClipData nextData = sequence[order[nextOrderIndex]];

                    float blendStartTime = currentTransition <= 0f
                        ? currentDuration
                        : Mathf.Max(0f, currentDuration - currentTransition);

                    while (GetSlotElapsed(currentSlot) < blendStartTime)
                    {
                        if (!IsSlotValid(currentSlot))
                            yield break;

                        SetOnlyClipWeight(currentSlot, 1f);
                        if (!IsPaused())
                            currentAction?.UpdateAction();

                        yield return ShouldUseFixedUpdate(currentData.UpdateMode)
                            ? m_WaitForFixedUpdate
                            : null;
                    }

                    SetOnlyClipWeight(currentSlot, 1f);

                    if (!IsSlotValid(currentSlot))
                        yield break;

                    if (!blendBeforeClipEnd)
                    {
                        // The outgoing clip has completed its duration. Hold
                        // its last pose during the incoming clip's transition.
                        HoldSlotAtEnd(currentSlot);
                    }

                    yield return WaitDelay(nextData);

                    if (!IsSlotValid(currentSlot))
                        yield break;

                    int nextSlot = currentSlot == 0 ? 1 : 0;
                    IAction nextAction = StartClipOnSlot(nextData, nextSlot, 0f);

                    // In additive mode, the next clip's transition is part of
                    // its own playback time, not the outgoing clip's duration.
                    float blendDuration = blendBeforeClipEnd
                        ? Mathf.Min(currentTransition, currentDuration)
                        : Mathf.Max(0f, nextData.TransitionTime);

                    if (blendDuration <= 0f)
                    {
                        SetClipToClipWeights(currentSlot, nextSlot, 1f);

                        if (IsSlotValid(nextSlot))
                        {
                            // The next clip already starts at time zero. Its
                            // speed will be bounded before each graph tick.
                            RestartSlot(nextSlot);
                        }

                        if (m_Graph.IsValid())
                            m_Graph.Evaluate(0f);

                        currentAction?.EndAction();
                        currentData.OnAnimationEnd?.Invoke();
                        currentData.PrintEnd(gameObject);

                        DestroySlot(currentSlot);

                        currentData = nextData;
                        currentAction = nextAction;
                        currentSlot = nextSlot;
                        currentClipCompletedLoops = 0;

                        m_ActiveClipSlot = currentSlot;
                        m_CurrentAnimationData = currentData;
                        m_CurrentAction = currentAction;

                        if (nextOrderIndex == 0)
                            break;

                        continue;
                    }

                    double blendStartedAt = m_GraphElapsed;
                    bool frozeOutgoingClip = !blendBeforeClipEnd;

                    while (m_GraphElapsed - blendStartedAt < blendDuration)
                    {
                        if (!IsSlotValid(currentSlot) || !IsSlotValid(nextSlot))
                            yield break;

                        if (!frozeOutgoingClip)
                        {
                            HoldSlot(currentSlot);
                            frozeOutgoingClip = true;
                        }

                        float t = Mathf.Clamp01(
                            (float)((m_GraphElapsed - blendStartedAt) / blendDuration));

                        SetClipToClipWeights(currentSlot, nextSlot, t);

                        if (!IsPaused())
                        {
                            currentAction?.UpdateAction();
                            nextAction?.UpdateAction();
                        }

                        yield return ShouldUseFixedUpdate(nextData.UpdateMode)
                            ? m_WaitForFixedUpdate
                            : null;
                    }

                    if (!IsSlotValid(currentSlot) || !IsSlotValid(nextSlot))
                        yield break;

                    SetClipToClipWeights(currentSlot, nextSlot, 1f);

                    currentAction?.EndAction();
                    currentData.OnAnimationEnd?.Invoke();
                    currentData.PrintEnd(gameObject);

                    DestroySlot(currentSlot);

                    currentData = nextData;
                    currentAction = nextAction;
                    currentSlot = nextSlot;
                    currentClipCompletedLoops = 0;

                    m_ActiveClipSlot = currentSlot;
                    m_CurrentAnimationData = currentData;
                    m_CurrentAction = currentAction;

                    if (nextOrderIndex == 0)
                        break;
                }

                totalSequenceLoops++;

                if (type == AnimationSequenceType.Stop)
                    break;
            }

            if (IsSlotValid(retainedSlot))
            {
                DestroySlot(retainedSlot);
                SetAnimatorOnly();
            }

            CompleteAnimation();
        }

        private bool ShouldRepeatCurrentClip(AnimationClipData data, int completedLoops)
        {
            if (data == null)
                return false;

            if (data.LoopCount < 0)
                return true;

            int targetLoops = Mathf.Max(1, data.LoopCount);

            return completedLoops < targetLoops - 1;
        }

        private IEnumerator PlayClipLoopUntilEnd(AnimationClipData data, IAction action, int slot)
        {
            float duration = GetSlotDuration(slot);

            while (IsSlotValid(slot) && GetSlotElapsed(slot) < duration)
            {
                SetOnlyClipWeight(slot, 1f);

                if (!IsPaused())
                    action?.UpdateAction();

                yield return ShouldUseFixedUpdate(data.UpdateMode)
                    ? m_WaitForFixedUpdate
                    : null;
            }
        }

        private IEnumerator BlendFromCurrentClipToNewClip(AnimationClipData newData, Coroutine routineToStop)
        {
            if (newData == null || newData.Clip == null)
                yield break;

            Initialize();

            int fromSlot = m_ActiveClipSlot;
            int toSlot = fromSlot == 0 ? 1 : 0;

            IAction previousAction = m_CurrentAction;
            AnimationClipData previousData = m_CurrentAnimationData;

            if (!IsSlotValid(fromSlot))
            {
                if (routineToStop != null)
                    StopCoroutine(routineToStop);

                DestroyAllClipInputs();
                PlayAnimationImmediately(newData);
                yield break;
            }

            SetOnlyClipWeight(fromSlot, 1f);

            if (routineToStop != null)
                StopCoroutine(routineToStop);

            yield return WaitDelay(newData);

            if (!IsSlotValid(fromSlot))
                yield break;

            SetOnlyClipWeight(fromSlot, 1f);

            IAction newAction = StartClipOnSlot(newData, toSlot, 0f);

            float blendDuration = Mathf.Max(0f, newData.TransitionTime);

            if (blendDuration <= 0f)
            {
                SetClipToClipWeights(fromSlot, toSlot, 1f);

                if (m_Graph.IsValid())
                    m_Graph.Evaluate(0f);

                previousAction?.EndAction();
                previousData?.OnAnimationEnd?.Invoke();
                previousData?.PrintEnd(gameObject);

                DestroySlot(fromSlot);

                m_ActiveClipSlot = toSlot;
                m_CurrentAnimationData = newData;
                m_CurrentAction = newAction;

                yield return ContinueSingleClipAfterInterrupt(newData, newAction, toSlot);
                yield break;
            }

            double blendStartedAt = m_GraphElapsed;

            while (m_GraphElapsed - blendStartedAt < blendDuration)
            {
                if (!IsSlotValid(fromSlot) || !IsSlotValid(toSlot))
                    yield break;

                float t = Mathf.Clamp01(
                    (float)((m_GraphElapsed - blendStartedAt) / blendDuration));

                SetClipToClipWeights(fromSlot, toSlot, t);

                if (!IsPaused())
                {
                    previousAction?.UpdateAction();
                    newAction?.UpdateAction();
                }

                yield return ShouldUseFixedUpdate(newData.UpdateMode)
                    ? m_WaitForFixedUpdate
                    : null;
            }

            if (!IsSlotValid(fromSlot) || !IsSlotValid(toSlot))
                yield break;

            SetClipToClipWeights(fromSlot, toSlot, 1f);

            previousAction?.EndAction();
            previousData?.OnAnimationEnd?.Invoke();
            previousData?.PrintEnd(gameObject);

            DestroySlot(fromSlot);

            m_ActiveClipSlot = toSlot;
            m_CurrentAnimationData = newData;
            m_CurrentAction = newAction;

            yield return ContinueSingleClipAfterInterrupt(newData, newAction, toSlot);
        }

        private IEnumerator ContinueSingleClipAfterInterrupt(AnimationClipData data, IAction action, int slot)
        {
            float clipDuration = GetSlotDuration(slot);
            float transitionTime = Mathf.Max(0f, data.TransitionTime);

            int currentLoop = 0;

            while (data.LoopCount < 0 || currentLoop < data.LoopCount)
            {
                if (!IsSlotValid(slot))
                    yield break;

                if (currentLoop > 0)
                    RestartSlot(slot);

                // Do not reset the first loop's elapsed time here. The clip
                // has already advanced during the preceding crossfade.
                while (IsSlotValid(slot))
                {
                    float elapsed = GetSlotElapsed(slot);

                    if (elapsed >= clipDuration)
                        break;

                    float weight = 1f;

                    if (transitionTime > 0f &&
                        !data.PauseOnLastFrame &&
                        data.LoopCount > 0 &&
                        currentLoop == data.LoopCount - 1 &&
                        elapsed > clipDuration - transitionTime)
                    {
                        weight = (clipDuration - elapsed) / transitionTime;
                    }

                    SetAnimatorToClipWeights(slot, Mathf.Clamp01(weight));

                    if (!IsPaused())
                        action?.UpdateAction();

                    yield return ShouldUseFixedUpdate(data.UpdateMode)
                        ? m_WaitForFixedUpdate
                        : null;
                }

                if (!IsSlotValid(slot))
                    yield break;

                currentLoop++;
            }

            if (data.PauseOnLastFrame)
            {
                CompleteHeldClip(slot, action, data);
            }
            else
            {
                FinishAnimation(action, data);
            }
        }

        private IEnumerator FadeCurrentClipToAnimator(float transitionTime, Coroutine routineToStop)
        {
            int slot = m_ActiveClipSlot;

            IAction action = m_CurrentAction;
            AnimationClipData data = m_CurrentAnimationData;

            if (!IsSlotValid(slot))
                yield break;

            SetOnlyClipWeight(slot, 1f);

            if (routineToStop != null)
                StopCoroutine(routineToStop);

            float duration = Mathf.Max(0f, transitionTime);

            if (duration <= 0f)
            {
                FinishAnimation(action, data);
                yield break;
            }

            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (!IsSlotValid(slot))
                    yield break;

                float dt = IsPaused() ? 0f : Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                SetAnimatorToClipWeights(slot, 1f - t);

                if (!IsPaused())
                    action?.UpdateAction();

                elapsed += dt;
                yield return null;
            }

            FinishAnimation(action, data);
        }

        private IEnumerator FadeFromRetainedPoseIntoClip(
            AnimationClipData data,
            IAction action,
            int fromSlot,
            int toSlot)
        {
            float duration = Mathf.Max(0f, data.TransitionTime);
            double startedAt = m_GraphElapsed;

            while (duration > 0f && m_GraphElapsed - startedAt < duration)
            {
                if (!IsSlotValid(fromSlot) || !IsSlotValid(toSlot))
                    yield break;

                float t = Mathf.Clamp01(
                    (float)((m_GraphElapsed - startedAt) / duration));

                SetClipToClipWeights(fromSlot, toSlot, t);

                if (!IsPaused())
                    action?.UpdateAction();

                yield return ShouldUseFixedUpdate(data.UpdateMode)
                    ? m_WaitForFixedUpdate
                    : null;
            }

            if (IsSlotValid(toSlot))
                SetClipToClipWeights(fromSlot, toSlot, 1f);
        }

        private IEnumerator FadeFromAnimatorIntoClip(
            AnimationClipData data,
            IAction action,
            int slot)
        {
            float transitionTime = Mathf.Min(
                Mathf.Max(0f, data.TransitionTime),
                GetSlotDuration(slot));

            if (transitionTime <= 0f)
            {
                SetAnimatorToClipWeights(slot, 1f);
                yield break;
            }

            while (IsSlotValid(slot))
            {
                float elapsed = GetSlotElapsed(slot);

                if (elapsed >= transitionTime)
                    break;

                SetAnimatorToClipWeights(slot, Mathf.Clamp01(elapsed / transitionTime));

                if (!IsPaused())
                    action?.UpdateAction();

                yield return ShouldUseFixedUpdate(data.UpdateMode)
                    ? m_WaitForFixedUpdate
                    : null;
            }

            if (IsSlotValid(slot))
                SetAnimatorToClipWeights(slot, 1f);
        }

        private IEnumerator PlayClipUntilFinalFade(AnimationClipData data, IAction action, int slot)
        {
            float duration = GetSlotDuration(slot);
            float transition = Mathf.Max(0f, data.TransitionTime);

            while (IsSlotValid(slot))
            {
                float elapsed = GetSlotElapsed(slot);

                if (elapsed >= duration)
                    break;

                float weight = 1f;

                if (transition > 0f &&
                    !data.PauseOnLastFrame &&
                    elapsed > duration - transition)
                {
                    weight = (duration - elapsed) / transition;
                }

                SetAnimatorToClipWeights(slot, Mathf.Clamp01(weight));

                if (!IsPaused())
                    action?.UpdateAction();

                yield return ShouldUseFixedUpdate(data.UpdateMode)
                    ? m_WaitForFixedUpdate
                    : null;
            }
        }

        private IAction StartClipOnSlot(AnimationClipData data, int slot, float startTime)
        {
            Initialize();

            m_GraphTimeMode = data.UpdateMode;

            DestroySlot(slot);

            m_ClipPlayables[slot] = AnimationClipPlayable.Create(m_Graph, data.Clip);
            InitializeSlotClock(slot, data, startTime);

            int input = GetClipInput(slot);
            m_Graph.Connect(m_ClipPlayables[slot], 0, m_Mixer, input);
            m_Mixer.SetInputWeight(input, 0f);

            m_ActiveClipSlot = slot;
            m_CurrentAnimationData = data;

            IAction action = data.Action?.Clone();
            action?.SetGameObject(gameObject);

            data.OnAnimationStart?.Invoke();
            action?.StartAction();
            data.PrintStart(gameObject);

            m_CurrentAction = action;

            return action;
        }

        private List<int> BuildSequenceOrder(List<AnimationClipData> sequence, AnimationSequenceType type, ref int lastRandomIndex)
        {
            List<int> order = new();

            switch (type)
            {
                case AnimationSequenceType.Random:
                    for (int i = 0; i < sequence.Count; i++)
                    {
                        int randomIndex = lastRandomIndex;

                        if (sequence.Count > 1)
                        {
                            while (randomIndex == lastRandomIndex)
                                randomIndex = UnityEngine.Random.Range(0, sequence.Count);
                        }
                        else
                        {
                            randomIndex = 0;
                        }

                        lastRandomIndex = randomIndex;
                        order.Add(randomIndex);
                    }

                    break;

                case AnimationSequenceType.ForwardThenBackward:
                    for (int i = 0; i < sequence.Count; i++)
                        order.Add(i);

                    for (int i = sequence.Count - 2; i >= 1; i--)
                        order.Add(i);

                    break;

                case AnimationSequenceType.Loop:
                case AnimationSequenceType.Stop:
                    for (int i = 0; i < sequence.Count; i++)
                        order.Add(i);

                    break;
            }

            return order;
        }

        private IEnumerator WaitDelay(AnimationClipData data)
        {
            float delayRemaining = data.Delay;

            while (delayRemaining > 0f)
            {
                if (!IsPaused())
                    delayRemaining -= GetDeltaTime(data.UpdateMode);

                yield return ShouldUseFixedUpdate(data.UpdateMode)
                    ? m_WaitForFixedUpdate
                    : null;
            }
        }

        private void CompleteHeldClip(int slot, IAction action, AnimationClipData data)
        {
            if (!IsSlotValid(slot))
                return;

            HoldSlotAtEnd(slot);
            SetAnimatorToClipWeights(slot, 1f);

            m_ActiveClipSlot = slot;

            m_CurrentAnimationRoutine = null;
            m_CurrentAnimationData = data;
            m_CurrentAction = null;

            // Apply the held pose at zero delta before notifying the caller.
            // No native clip time advances during this evaluation.
            if (m_Graph.IsValid() && m_Graph.IsPlaying())
                m_Graph.Evaluate(0f);

            // Keep the owning sequence reference so StopSequence can still
            // cancel a held last frame.
            action?.EndAction();
            data.OnAnimationEnd?.Invoke();
            data.PrintEnd(gameObject);
        }

        private void FinishAnimation(IAction action, AnimationClipData data)
        {
            SetAnimatorOnly();
            DestroyAllClipInputs();
            CompleteAnimation();

            action?.EndAction();
            data?.OnAnimationEnd?.Invoke();
            data?.PrintEnd(gameObject);
        }

        private void CompleteAnimation()
        {
            m_CurrentSequence = null;
            m_CurrentAnimationRoutine = null;
            m_CurrentAnimationData = null;
            m_CurrentAction = null;
        }

        private void SetAnimatorOnly()
        {
            if (!m_Mixer.IsValid())
                return;

            m_Mixer.SetInputWeight(AnimatorInput, m_AnimatorControllerPlayable.IsValid() ? 1f : 0f);
            m_Mixer.SetInputWeight(ClipInputA, 0f);
            m_Mixer.SetInputWeight(ClipInputB, 0f);
        }

        private void SetAnimatorToClipWeights(int slot, float clipWeight)
        {
            if (!m_Mixer.IsValid())
                return;

            int input = GetClipInput(slot);
            float animatorWeight = m_AnimatorControllerPlayable.IsValid() ? 1f - clipWeight : 0f;

            m_Mixer.SetInputWeight(AnimatorInput, animatorWeight);
            m_Mixer.SetInputWeight(input, clipWeight);
            m_Mixer.SetInputWeight(GetOtherClipInput(slot), 0f);
        }

        private void SetOnlyClipWeight(int slot, float weight)
        {
            if (!m_Mixer.IsValid())
                return;

            int input = GetClipInput(slot);

            m_Mixer.SetInputWeight(AnimatorInput, 0f);
            m_Mixer.SetInputWeight(input, weight);
            m_Mixer.SetInputWeight(GetOtherClipInput(slot), 0f);
        }

        private void SetClipToClipWeights(int fromSlot, int toSlot, float t)
        {
            if (!m_Mixer.IsValid())
                return;

            m_Mixer.SetInputWeight(AnimatorInput, 0f);
            m_Mixer.SetInputWeight(GetClipInput(fromSlot), 1f - t);
            m_Mixer.SetInputWeight(GetClipInput(toSlot), t);
        }

        private int GetClipInput(int slot)
        {
            return slot == 0 ? ClipInputA : ClipInputB;
        }

        private int GetOtherClipInput(int slot)
        {
            return slot == 0 ? ClipInputB : ClipInputA;
        }

        private bool IsSlotValid(int slot)
        {
            return slot >= 0 &&
                   slot < m_ClipPlayables.Length &&
                   m_ClipPlayables[slot].IsValid();
        }

        private void DestroySlot(int slot)
        {
            if (slot < 0 || slot >= m_ClipPlayables.Length)
                return;

            int input = GetClipInput(slot);

            if (m_Mixer.IsValid())
            {
                m_Mixer.SetInputWeight(input, 0f);

                if (m_Mixer.GetInput(input).IsValid())
                    m_Graph.Disconnect(m_Mixer, input);
            }

            if (m_ClipPlayables[slot].IsValid())
                m_ClipPlayables[slot].Destroy();

            m_ClipPlayables[slot] = default;
            m_ClipClocks[slot] = default;

            if (m_RetainedPoseSlot == slot)
                m_RetainedPoseSlot = -1;

            if (m_ActiveClipSlot == slot)
            {
                m_ActiveClipSlot = -1;
            }
        }

        private void DestroyAllClipInputs()
        {
            DestroySlot(0);
            DestroySlot(1);
            SetAnimatorOnly();
        }

        private float GetDeltaTime(AnimationClipTimeMode mode)
        {
            return mode switch
            {
                AnimationClipTimeMode.Unscaled => Time.unscaledDeltaTime,
                AnimationClipTimeMode.Fixed => Time.fixedDeltaTime,
                AnimationClipTimeMode.UnscaledFixed => Time.fixedUnscaledDeltaTime,
                _ => Time.deltaTime
            };
        }

        private bool ShouldUseFixedUpdate(AnimationClipTimeMode mode)
        {
            return mode is AnimationClipTimeMode.Fixed or AnimationClipTimeMode.UnscaledFixed;
        }

        private void Initialize()
        {
            if (m_Initialized)
                return;

            m_Animator = GetComponent<Animator>();

            m_Graph = PlayableGraph.Create("AnimationClipPlayerGraph");
            m_Graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);

            m_Mixer = AnimationLayerMixerPlayable.Create(m_Graph, 3);

            if (m_Animator.runtimeAnimatorController != null)
            {
                m_AnimatorControllerPlayable = AnimatorControllerPlayable.Create(
                    m_Graph,
                    m_Animator.runtimeAnimatorController
                );

                m_Graph.Connect(m_AnimatorControllerPlayable, 0, m_Mixer, AnimatorInput);
            }

            AnimationPlayableOutput output = AnimationPlayableOutput.Create(m_Graph, "AnimationOutput", m_Animator);
            output.SetSourcePlayable(m_Mixer);

            m_Mixer.SetInputWeight(AnimatorInput, m_AnimatorControllerPlayable.IsValid() ? 1f : 0f);
            m_Mixer.SetInputWeight(ClipInputA, 0f);
            m_Mixer.SetInputWeight(ClipInputB, 0f);

            m_Graph.Play();

            m_Initialized = true;
        }

        private void OnDestroy()
        {
            StopCurrentAnimationRoutine();
            DestroyAllClipInputs();

            if (m_Graph.IsValid())
                m_Graph.Destroy();
        }
    }
}