using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Core
{
    public enum WhenToStartTimeline
    {
        DontStartAutomatically,
        OnAwake,
        OnStart,
        OnEnable
    }

    public enum WhenToStopTimeline
    {
        DontStopAutomatically,
        OnDisable
    }

    public enum WhatHappensIfCallStartWhileTimelinePlaying
    {
        StartAgain,
        IgnoreCall // Which means that it can only start if its not playing
    }

    public class ActionTimelineController : SerializedMonoBehaviour
    {
        [Serializable]
        public class ActionTimelineScriptableObjectData
        {
            [Title("Settings")]
            public WhenToStartTimeline WhenToStartTimeline;
            public WhenToStopTimeline WhenToStopTimeline;
            public WhatHappensIfCallStartWhileTimelinePlaying WhatHappensIfCallStartWhileTimelinePlaying;

            [Title("Name")]
            public TimerName TimelineName;

            [Title("Data")]
            [SerializeField, Min(0), Tooltip("Zero == Infinite until called stop")]
            private int m_NumberOfTimesToPlay = 1;
            public ActionTimelineCreatorScriptableObject.SegmentType ActionTimelineType;
            [SerializeField, ShowIf(nameof(ActionTimelineType), ActionTimelineCreatorScriptableObject.SegmentType.ActionTimeline)]
            [PropertySpace(SpaceAfter = 10)]
            private ActionTimelineScriptableObject m_ActionTimeline;
            [SerializeField, ShowIf(nameof(ActionTimelineType), ActionTimelineCreatorScriptableObject.SegmentType.ActionTimelineCreator)]
            [PropertySpace(SpaceAfter = 10)]
            private ActionTimelineCreatorScriptableObject m_ActionTimelineCreatorScriptableObject;

            [Title("Events")]
            [SerializeField, Tooltip("Invoked once at the beginning of each loop, including the first.")]
            private UnityEvent m_OnLoopStart;
            [SerializeField, Tooltip("Invoked when each started loop ends, including when interrupted by StopTimeline.")]
            private UnityEvent m_OnLoopEnd;
            [SerializeField, Tooltip("Invoked once when a new playback session starts.")]
            private UnityEvent m_OnTimelineStart;
            [SerializeField, Tooltip("Invoked once when all loops finish or the playback session is stopped.")]
            private UnityEvent m_OnTimelineEnd;

            internal int NumberOfTimesToPlay => Mathf.Max(0, m_NumberOfTimesToPlay);
            internal UnityEvent OnLoopStart => m_OnLoopStart;
            internal UnityEvent OnLoopEnd => m_OnLoopEnd;
            internal UnityEvent OnTimelineStart => m_OnTimelineStart;
            internal UnityEvent OnTimelineEnd => m_OnTimelineEnd;

            public ActionTimeline Clone()
            {
                ActionTimeline actionTimeline = null;
                switch (ActionTimelineType)
                {
                    case ActionTimelineCreatorScriptableObject.SegmentType.ActionTimeline:
                        if (m_ActionTimeline != null)
                        {
                            actionTimeline = m_ActionTimeline.Clone();
                        }
                        break;
                    case ActionTimelineCreatorScriptableObject.SegmentType.ActionTimelineCreator:
                        if (m_ActionTimelineCreatorScriptableObject != null)
                        {
                            actionTimeline = m_ActionTimelineCreatorScriptableObject.Clone();
                        }
                        break;
                    default:
                        break;
                }

                return actionTimeline;
            }
        }

        [Serializable]
        public class ActionTimelineData
        {
            [Title("Settings")]
            public WhenToStartTimeline WhenToStartTimeline;
            public WhenToStopTimeline WhenToStopTimeline;
            public WhatHappensIfCallStartWhileTimelinePlaying WhatHappensIfCallStartWhileTimelinePlaying;

            [Title("Name")]
            public TimerName TimelineName;

            [Title("Data")]
            [SerializeField, Min(0), Tooltip("Zero == Infinite until called stop")]
            private int m_NumberOfTimesToPlay = 1;
            [OdinSerialize]
            public ActionTimeline ActionTimeline;


            [Title("Events")]
            [SerializeField, Tooltip("Invoked once at the beginning of each loop, including the first.")]
            private UnityEvent m_OnLoopStart;
            [SerializeField, Tooltip("Invoked when each started loop ends, including when interrupted by StopTimeline.")]
            private UnityEvent m_OnLoopEnd;
            [SerializeField, Tooltip("Invoked once when a new playback session starts.")]
            private UnityEvent m_OnTimelineStart;
            [SerializeField, Tooltip("Invoked once when all loops finish or the playback session is stopped.")]
            private UnityEvent m_OnTimelineEnd;

            internal int NumberOfTimesToPlay => Mathf.Max(0, m_NumberOfTimesToPlay);
            internal UnityEvent OnLoopStart => m_OnLoopStart;
            internal UnityEvent OnLoopEnd => m_OnLoopEnd;
            internal UnityEvent OnTimelineStart => m_OnTimelineStart;
            internal UnityEvent OnTimelineEnd => m_OnTimelineEnd;
        }

        private enum TimelineCommand
        {
            Start,
            Stop,
            Play,
            Pause,
            Update,
            Replace,
            Remove
        }

        private struct PendingTimelineCommand
        {
            public TimelineCommand Command;
            public ActionTimeline Replacement;
        }

        private class RuntimeTimelineData
        {
            public WhenToStartTimeline WhenToStartTimeline;
            public WhenToStopTimeline WhenToStopTimeline;
            public WhatHappensIfCallStartWhileTimelinePlaying WhatHappensIfCallStartWhileTimelinePlaying;
            public TimerName TimelineName;
            public ActionTimeline ActionTimeline;

            public int NumberOfTimesToPlay = 1;
            public int RemainingPlays;

            public UnityEvent OnLoopStart;
            public UnityEvent OnLoopEnd;
            public UnityEvent OnTimelineStart;
            public UnityEvent OnTimelineEnd;

            // IsStarted describes the entire playback session, not a single loop.
            public bool IsStarted;
            public bool IsPlaying;
            public bool IsLoopStarted;
            public bool HasActionStarted;

            // Allocate a queue only if a callback re-enters this timeline.
            public bool IsProcessing;
            public bool StopRequestedOnDisable;
            public Queue<PendingTimelineCommand> PendingCommands;
            public ulong LastUpdateVersion;

            /// <summary>
            /// Current position inside m_AllTimelineActions.
            /// Allows O(1) reordering when activating/deactivating.
            /// </summary>
            public int ListIndex;
        }


        [Title("Scriptable Object")]
        [OdinSerialize, ShowInInspector]
        private List<ActionTimelineScriptableObjectData> m_ScriptableTimeLineActions =
            new List<ActionTimelineScriptableObjectData>();

        [Title("Non Scriptable Object")]
        [OdinSerialize, ShowInInspector]
        private List<ActionTimelineData> m_TimeLineActions =
            new List<ActionTimelineData>();

        [Title("Events On All Timelines")]
        [SerializeField, Tooltip("Invoked once at the beginning of each loop, including the first.")]
        private UnityEvent m_OnLoopStart;
        [SerializeField, Tooltip("Invoked when each started loop ends, including when interrupted by StopTimeline.")]
        private UnityEvent m_OnLoopEnd;
        [SerializeField, Tooltip("Invoked once when a new playback session starts.")]
        private UnityEvent m_OnTimelineStart;
        [SerializeField, Tooltip("Invoked once when all loops finish or the playback session is stopped.")]
        private UnityEvent m_OnTimelineEnd;


        /// <summary>
        /// [0, m_ActiveTimelineCount) = currently playing timelines.
        /// [m_ActiveTimelineCount, Count) = paused/stopped timelines.
        /// </summary>
        private readonly List<RuntimeTimelineData> m_AllTimelineActions =
            new List<RuntimeTimelineData>();

        private readonly Dictionary<TimerName, RuntimeTimelineData> m_TimelineLookup =
            new Dictionary<TimerName, RuntimeTimelineData>();

        private int m_ActiveTimelineCount;

        private bool m_Initialized;
        private bool m_IsDisabling;
        private bool m_IsDestroying;
        private ulong m_UpdateVersion;
        private int m_ProcessingCommandCount;


        private void Awake()
        {
            Initialize();

            StartAutomaticTimelines(WhenToStartTimeline.OnAwake);
        }

        private void Start()
        {
            StartAutomaticTimelines(WhenToStartTimeline.OnStart);
        }

        private void OnEnable()
        {
            Initialize();

            StartAutomaticTimelines(WhenToStartTimeline.OnEnable);
        }

        private void Update()
        {
            unchecked { m_UpdateVersion++; }

            int i = 0;
            while (i < m_ActiveTimelineCount)
            {
                RuntimeTimelineData data = m_AllTimelineActions[i];

                // Callbacks can reorder the active region. Never update the
                // same timeline twice in one frame, even after a restart.
                if (data.LastUpdateVersion != m_UpdateVersion)
                {
                    data.LastUpdateVersion = m_UpdateVersion;
                    ExecuteCommand(data, TimelineCommand.Update);
                }

                if (i < m_ActiveTimelineCount &&
                    ReferenceEquals(m_AllTimelineActions[i], data))
                {
                    i++;
                }
            }
        }

        private void OnDisable()
        {
            if (!m_Initialized)
                return;

            m_IsDisabling = true;
            try
            {
                // Stop callbacks may remove or reorder other timelines.
                // Snapshot only on this lifecycle event, never in Update.
                var candidates = new List<RuntimeTimelineData>();
                for (int i = 0; i < m_AllTimelineActions.Count; i++)
                {
                    RuntimeTimelineData data = m_AllTimelineActions[i];
                    if (data.IsStarted &&
                        data.WhenToStopTimeline == WhenToStopTimeline.OnDisable)
                    {
                        candidates.Add(data);
                    }
                }

                for (int i = 0; i < candidates.Count; i++)
                {
                    RuntimeTimelineData data = candidates[i];
                    if (data.IsProcessing)
                        data.StopRequestedOnDisable = true;
                    StopTimeline(data);
                }
            }
            finally
            {
                m_IsDisabling = false;
            }
        }

        private void OnDestroy()
        {
            if (!m_Initialized)
                return;

            m_IsDestroying = true;

            // Start/Play/Add/Set cannot create new playback during destruction.
            var candidates = new List<RuntimeTimelineData>(m_AllTimelineActions);
            m_ProcessingCommandCount++;
            try
            {
                for (int i = 0; i < candidates.Count; i++)
                    StopTimeline(candidates[i]);
            }
            finally
            {
                if (--m_ProcessingCommandCount == 0)
                    ClearDestroyedController();
            }
        }

        private void ClearDestroyedController()
        {
            for (int i = 0; i < m_AllTimelineActions.Count; i++)
                m_AllTimelineActions[i].ListIndex = -1;

            m_AllTimelineActions.Clear();
            m_TimelineLookup.Clear();
            m_ActiveTimelineCount = 0;
            m_Initialized = false;
        }

        public void SetTimeline(TimerName timelineName, ActionTimeline actionTimeline)
        {
            if (m_IsDestroying)
                return;

            Initialize();

            if (timelineName == null)
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"Cannot set a timeline with a null {nameof(TimerName)}.",
                    this);

                return;
            }

            if (actionTimeline == null)
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"Cannot set timeline '{timelineName}' because its " +
                    $"{nameof(ActionTimeline)} is null.",
                    this);

                return;
            }

            if (!m_TimelineLookup.TryGetValue(
                timelineName,
                out RuntimeTimelineData data))
            {
                AddTimeline(timelineName, actionTimeline);
                return;
            }

            ExecuteCommand(data, TimelineCommand.Replace, actionTimeline);
        }

        private void ReplaceTimelineCore(RuntimeTimelineData data, ActionTimeline actionTimeline)
        {
            StopTimelineCore(data);
            if (m_IsDestroying)
                return;

            if (!actionTimeline.SetGameObject(gameObject))
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"One or more actions in timeline '{data.TimelineName}' " +
                    $"failed to initialize with GameObject '{gameObject.name}'.",
                    this);
            }

            // Preserve the registered name, loop count, events and settings.
            data.ActionTimeline = actionTimeline;
        }

        public void AddTimeline(TimerName timelineName, ActionTimeline actionTimeline)
        {
            if (m_IsDestroying)
                return;

            Initialize();

            if (timelineName == null)
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"Cannot add a timeline with a null {nameof(TimerName)}.",
                    this);

                return;
            }

            if (actionTimeline == null)
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"Cannot add timeline '{timelineName}' because its " +
                    $"{nameof(ActionTimeline)} is null.",
                    this);

                return;
            }

            if (m_TimelineLookup.ContainsKey(timelineName))
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"A timeline named '{timelineName}' already exists. " +
                    $"Timeline names must be unique inside a controller.",
                    this);

                return;
            }

            if (!actionTimeline.SetGameObject(gameObject))
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"One or more actions in timeline '{timelineName}' " +
                    $"failed to initialize with GameObject '{gameObject.name}'.",
                    this);
            }

            RuntimeTimelineData runtimeData =
                new RuntimeTimelineData
                {
                    WhenToStartTimeline =
                        WhenToStartTimeline.DontStartAutomatically,

                    WhenToStopTimeline =
                        WhenToStopTimeline.DontStopAutomatically,

                    WhatHappensIfCallStartWhileTimelinePlaying =
                        WhatHappensIfCallStartWhileTimelinePlaying.StartAgain,

                    TimelineName = timelineName,
                    ActionTimeline = actionTimeline,

                    IsStarted = false,
                    IsPlaying = false,

                    ListIndex = m_AllTimelineActions.Count
                };

            m_AllTimelineActions.Add(runtimeData);
            m_TimelineLookup.Add(timelineName, runtimeData);
        }

        public void RemoveTimeline(TimerName timelineName)
        {
            if (m_IsDestroying)
                return;

            if (timelineName == null)
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"Cannot remove a timeline with a null {nameof(TimerName)}.",
                    this);

                return;
            }

            Initialize();

            if (!m_TimelineLookup.TryGetValue(
                timelineName,
                out RuntimeTimelineData data))
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"No timeline named '{timelineName}' exists.",
                    this);

                return;
            }

            ExecuteCommand(data, TimelineCommand.Remove);
        }

        private void RemoveTimelineCore(RuntimeTimelineData data)
        {
            StopTimelineCore(data);

            int indexToRemove = data.ListIndex;
            int lastIndex = m_AllTimelineActions.Count - 1;

            /*
             * Swap the timeline with the last entry so removal is O(1).
             * SwapTimelineEntries also updates ListIndex on both entries.
             */
            if (indexToRemove != lastIndex)
            {
                SwapTimelineEntries(indexToRemove, lastIndex);
            }

            m_AllTimelineActions.RemoveAt(lastIndex);
            m_TimelineLookup.Remove(data.TimelineName);

            data.ListIndex = -1;
        }

        private void Initialize()
        {
            if (m_Initialized || m_IsDestroying)
            {
                return;
            }

            m_Initialized = true;

            m_AllTimelineActions.Clear();
            m_TimelineLookup.Clear();

            m_ActiveTimelineCount = 0;

            InitializeScriptableTimelines();
            InitializeInlineTimelines();
        }

        private void InitializeInlineTimelines()
        {
            if (m_TimeLineActions == null)
                return;

            for (int i = 0; i < m_TimeLineActions.Count; i++)
            {
                ActionTimelineData source = m_TimeLineActions[i];
                if (source == null || source.TimelineName == null ||
                    source.ActionTimeline == null)
                {
                    Debug.LogError(
                        $"{nameof(ActionTimelineController)} on {name}: " +
                        $"Invalid inline timeline at index {i}.", this);
                    continue;
                }

                if (m_TimelineLookup.ContainsKey(source.TimelineName))
                {
                    Debug.LogError(
                        $"{nameof(ActionTimelineController)} on {name}: " +
                        $"Duplicate timeline name '{source.TimelineName}'.", this);
                    continue;
                }

                ActionTimeline runtime = (ActionTimeline)source.ActionTimeline.Clone();
                if (!runtime.SetGameObject(gameObject))
                {
                    Debug.LogError(
                        $"{nameof(ActionTimelineController)} on {name}: " +
                        $"Failed to initialize inline timeline '{source.TimelineName}'.", this);
                }

                RuntimeTimelineData data = new RuntimeTimelineData
                {
                    WhenToStartTimeline = source.WhenToStartTimeline,
                    WhenToStopTimeline = source.WhenToStopTimeline,
                    WhatHappensIfCallStartWhileTimelinePlaying = source.WhatHappensIfCallStartWhileTimelinePlaying,
                    TimelineName = source.TimelineName,
                    ActionTimeline = runtime,
                    NumberOfTimesToPlay = source.NumberOfTimesToPlay,
                    OnLoopStart = source.OnLoopStart,
                    OnLoopEnd = source.OnLoopEnd,
                    OnTimelineStart = source.OnTimelineStart,
                    OnTimelineEnd = source.OnTimelineEnd,
                    IsStarted = false,
                    IsPlaying = false,
                    ListIndex = m_AllTimelineActions.Count
                };

                m_AllTimelineActions.Add(data);
                m_TimelineLookup.Add(source.TimelineName, data);
            }
        }

        private void InitializeScriptableTimelines()
        {
            if (m_ScriptableTimeLineActions == null)
            {
                return;
            }

            for (int i = 0; i < m_ScriptableTimeLineActions.Count; i++)
            {
                ActionTimelineScriptableObjectData source =
                    m_ScriptableTimeLineActions[i];

                if (source == null)
                {
                    Debug.LogError(
                        $"{nameof(ActionTimelineController)} on {name}: " +
                        $"Null ScriptableObject timeline data at index {i}.",
                        this);

                    continue;
                }

                AddRuntimeTimeline(source);
            }
        }

        private void AddRuntimeTimeline(ActionTimelineScriptableObjectData data)
        {
            if (data == null)
            {
                Debug.LogError($"{nameof(ActionTimelineController)} on {name}: Null timeline configuration.", this);
                return;
            }

            if (data.TimelineName == null)
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"A timeline has a null {nameof(TimerName)}.",
                    this);

                return;
            }

            if (m_TimelineLookup.ContainsKey(data.TimelineName))
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"More than one timeline uses the name '{data.TimelineName}'. " +
                    $"Timeline names must be unique inside a controller.",
                    this);

                return;
            }

            ActionTimeline runtimeTimeline =
                data.Clone();

            if (runtimeTimeline == null)
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"Failed to clone timeline '{data.TimelineName}'.",
                    this);

                return;
            }

            if (!runtimeTimeline.SetGameObject(gameObject))
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"One or more actions in timeline '{data.TimelineName}' " +
                    $"failed to initialize with GameObject '{gameObject.name}'.",
                    this);
            }

            RuntimeTimelineData runtimeData =
                new RuntimeTimelineData
                {
                    WhenToStartTimeline = data.WhenToStartTimeline,
                    WhenToStopTimeline = data.WhenToStopTimeline,
                    WhatHappensIfCallStartWhileTimelinePlaying = data.WhatHappensIfCallStartWhileTimelinePlaying,
                    TimelineName = data.TimelineName,
                    ActionTimeline = runtimeTimeline,
                    NumberOfTimesToPlay = data.NumberOfTimesToPlay,
                    OnLoopStart = data.OnLoopStart,
                    OnLoopEnd = data.OnLoopEnd,
                    OnTimelineStart = data.OnTimelineStart,
                    OnTimelineEnd = data.OnTimelineEnd,

                    IsStarted = false,
                    IsPlaying = false,

                    ListIndex = m_AllTimelineActions.Count
                };

            m_AllTimelineActions.Add(runtimeData);
            m_TimelineLookup.Add(data.TimelineName, runtimeData);
        }


        private void StartAutomaticTimelines(
            WhenToStartTimeline trigger)
        {
            if (!m_Initialized)
                return;

            // Snapshot candidates before starting them: StartAction callbacks can
            // end/reorder entries immediately, so iterating the active/inactive
            // partition in-place could retry the same entry indefinitely.
            var candidates = new List<RuntimeTimelineData>();
            for (int i = m_ActiveTimelineCount; i < m_AllTimelineActions.Count; i++)
            {
                RuntimeTimelineData data = m_AllTimelineActions[i];
                if (data.WhenToStartTimeline == trigger && !data.IsStarted)
                    candidates.Add(data);
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                RuntimeTimelineData data = candidates[i];
                if (data.ListIndex >= 0 && !data.IsStarted &&
                    data.ListIndex < m_AllTimelineActions.Count &&
                    ReferenceEquals(m_AllTimelineActions[data.ListIndex], data))
                    StartTimeline(data);
            }
        }


        public void StartTimeline(TimerName timelineName)
        {
            if (!TryGetTimeline(
                timelineName,
                out RuntimeTimelineData data))
            {
                return;
            }

            StartTimeline(data);
        }

        private void StartTimeline(RuntimeTimelineData data)
        {
            // Discard a no-op before it can allocate a reentrant command queue
            // or defer StartLoop. If earlier commands are pending, preserve
            // FIFO ordering (for example, Stop followed by Start).
            if (data != null && ShouldIgnoreStart(data) && !HasPendingCommands(data))
                return;

            ExecuteCommand(data, TimelineCommand.Start);
        }

        private static bool ShouldIgnoreStart(RuntimeTimelineData data)
        {
            return data.IsPlaying &&
                   data.WhatHappensIfCallStartWhileTimelinePlaying ==
                       WhatHappensIfCallStartWhileTimelinePlaying.IgnoreCall;
        }

        public void StopTimeline(TimerName timelineName)
        {
            if (TryGetTimeline(timelineName, out RuntimeTimelineData data))
                StopTimeline(data);
        }

        private void StopTimeline(RuntimeTimelineData data)
        {
            ExecuteCommand(data, TimelineCommand.Stop);
        }

        public void PlayTimeline(TimerName timelineName)
        {
            if (TryGetTimeline(timelineName, out RuntimeTimelineData data))
                ExecuteCommand(data, TimelineCommand.Play);
        }

        public void PauseTimeline(TimerName timelineName)
        {
            if (TryGetTimeline(timelineName, out RuntimeTimelineData data))
                ExecuteCommand(data, TimelineCommand.Pause);
        }

        /// <summary>
        /// Serializes transitions on the same timeline. UnityEvents and the
        /// underlying actions can safely request Stop, Start, Pause, etc.
        /// without recursively modifying a half-finished transition.
        /// Different timelines can still be controlled immediately.
        /// </summary>
        private void ExecuteCommand(
            RuntimeTimelineData data,
            TimelineCommand command,
            ActionTimeline replacement = null)
        {
            if (data == null || data.ListIndex < 0)
                return;

            if (data.IsProcessing)
            {
                if (data.PendingCommands == null)
                    data.PendingCommands = new Queue<PendingTimelineCommand>();

                data.PendingCommands.Enqueue(new PendingTimelineCommand
                {
                    Command = command,
                    Replacement = replacement
                });
                return;
            }

            data.IsProcessing = true;
            m_ProcessingCommandCount++;
            try
            {
                ExecuteCommandCore(data, command, replacement);

                // Protect against an event that continuously restarts/stops
                // its own timeline, which would otherwise freeze the frame.
                const int maxReentrantCommands = 256;
                int processed = 0;
                while (data.ListIndex >= 0 && HasPendingCommands(data))
                {
                    if (processed++ >= maxReentrantCommands)
                    {
                        Debug.LogError(
                            $"{nameof(ActionTimelineController)} on {name}: " +
                            $"Too many recursive commands for timeline '{data.TimelineName}'.", this);
                        break;
                    }

                    PendingTimelineCommand pending = data.PendingCommands.Dequeue();
                    ExecuteCommandCore(data, pending.Command, pending.Replacement);
                }
            }
            finally
            {
                data.PendingCommands?.Clear();
                data.IsProcessing = false;
                data.StopRequestedOnDisable = false;
                if (--m_ProcessingCommandCount == 0 && m_IsDestroying)
                    ClearDestroyedController();
            }
        }

        private static bool HasPendingCommands(RuntimeTimelineData data)
        {
            return data.PendingCommands != null && data.PendingCommands.Count > 0;
        }

        private bool CanStartTimeline(RuntimeTimelineData data)
        {
            return !m_IsDestroying &&
                !(data.WhenToStopTimeline == WhenToStopTimeline.OnDisable &&
                  (m_IsDisabling || (data.StopRequestedOnDisable && !isActiveAndEnabled)));
        }

        private void ExecuteCommandCore(
            RuntimeTimelineData data,
            TimelineCommand command,
            ActionTimeline replacement)
        {
            switch (command)
            {
                case TimelineCommand.Start:
                    if (CanStartTimeline(data))
                        StartTimelineCore(data);
                    break;

                case TimelineCommand.Stop:
                    StopTimelineCore(data);
                    break;

                case TimelineCommand.Play:
                    if (!CanStartTimeline(data))
                        break;

                    if (!data.IsStarted)
                    {
                        StartTimelineCore(data);
                    }
                    else if (!data.IsPlaying)
                    {
                        data.IsPlaying = true;
                        MoveToActiveRegion(data);
                    }
                    break;

                case TimelineCommand.Pause:
                    if (data.IsStarted && data.IsPlaying)
                    {
                        data.IsPlaying = false;
                        MoveToInactiveRegion(data);
                    }
                    break;

                case TimelineCommand.Update:
                    UpdateTimelineCore(data);
                    break;

                case TimelineCommand.Replace:
                    if (!m_IsDestroying)
                        ReplaceTimelineCore(data, replacement);
                    break;

                case TimelineCommand.Remove:
                    if (!m_IsDestroying)
                        RemoveTimelineCore(data);
                    break;
            }
        }

        private void StartTimelineCore(RuntimeTimelineData data)
        {
            // Recheck here because queued commands may have changed the state.
            if (data.ActionTimeline == null || ShouldIgnoreStart(data))
                return;

            // Start restarts an allowed session, including a paused session,
            // whereas Play resumes a paused session.
            if (data.IsStarted)
                StopTimelineCore(data);

            if (!CanStartTimeline(data))
                return;

            data.RemainingPlays = data.NumberOfTimesToPlay;
            data.IsStarted = true;
            data.IsPlaying = true;
            data.IsLoopStarted = false;
            data.HasActionStarted = false;
            MoveToActiveRegion(data);

            data.OnTimelineStart?.Invoke();
            m_OnTimelineStart?.Invoke();

            // Give commands from the start event priority over starting a loop.
            if (!HasPendingCommands(data) && CanStartTimeline(data))
                StartLoop(data);
        }

        private void StartLoop(RuntimeTimelineData data)
        {
            if (!data.IsStarted || !data.IsPlaying)
                return;

            if (!data.IsLoopStarted)
            {
                data.IsLoopStarted = true;
                data.OnLoopStart?.Invoke();
                m_OnLoopStart?.Invoke();
            }

            // A stop, pause, restart or removal requested by OnLoopStart
            // must be processed before executing the underlying actions.
            if (!HasPendingCommands(data) && CanStartTimeline(data) &&
                !data.HasActionStarted)
            {
                data.HasActionStarted = true;
                data.ActionTimeline.StartAction();
            }
        }

        private void UpdateTimelineCore(RuntimeTimelineData data)
        {
            if (!data.IsStarted || !data.IsPlaying)
                return;

            // May be between loops or waiting to start after a pause.
            if (!data.HasActionStarted)
            {
                StartLoop(data);
                if (!data.HasActionStarted || HasPendingCommands(data) || m_IsDestroying)
                    return;
            }

            if (data.ActionTimeline.IsRunning)
                data.ActionTimeline.UpdateAction();

            if (!data.ActionTimeline.IsRunning)
                CompleteLoop(data);
        }

        private void CompleteLoop(RuntimeTimelineData data)
        {
            // ActionTimeline already ended itself. Do not call EndAction again.
            data.HasActionStarted = false;
            data.IsLoopStarted = false;

            // Infinite playback does not increment a counter that can overflow.
            bool finished = data.NumberOfTimesToPlay != 0 &&
                            --data.RemainingPlays == 0;

            data.OnLoopEnd?.Invoke();
            m_OnLoopEnd?.Invoke();

            if (finished)
            {
                EndPlaybackSession(data);
                return;
            }

            // At most one loop completion per Update. A zero-duration infinite
            // timeline therefore cannot recursively loop within the frame.
            if (!HasPendingCommands(data) && CanStartTimeline(data))
                StartLoop(data);
        }

        private void StopTimelineCore(RuntimeTimelineData data)
        {
            if (!data.IsStarted)
                return;

            bool invokeLoopEnd = data.IsLoopStarted;
            bool endAction = data.HasActionStarted && data.ActionTimeline.IsRunning;

            // Publish stopped state before any user callback runs.
            ResetPlaybackState(data);

            if (endAction)
                data.ActionTimeline.EndAction();

            if (invokeLoopEnd)
            {
                data.OnLoopEnd?.Invoke();
                m_OnLoopEnd?.Invoke();
            }

            data.OnTimelineEnd?.Invoke();
            m_OnTimelineEnd?.Invoke();
        }

        private void EndPlaybackSession(RuntimeTimelineData data)
        {
            ResetPlaybackState(data);
            data.OnTimelineEnd?.Invoke();
            m_OnTimelineEnd?.Invoke();
        }

        private void ResetPlaybackState(RuntimeTimelineData data)
        {
            data.IsStarted = false;
            data.IsPlaying = false;
            data.IsLoopStarted = false;
            data.HasActionStarted = false;
            data.RemainingPlays = 0;
            MoveToInactiveRegion(data);
        }


        /// <summary>
        /// Moves a timeline into the contiguous playing region.
        ///
        /// O(1).
        /// </summary>
        private void MoveToActiveRegion(RuntimeTimelineData data)
        {
            int currentIndex = data.ListIndex;

            // Already active.
            if (currentIndex < m_ActiveTimelineCount)
            {
                return;
            }

            int targetIndex = m_ActiveTimelineCount;

            SwapTimelineEntries(currentIndex, targetIndex);

            m_ActiveTimelineCount++;
        }

        /// <summary>
        /// Removes a timeline from the contiguous playing region.
        ///
        /// O(1).
        /// </summary>
        private void MoveToInactiveRegion(RuntimeTimelineData data)
        {
            int currentIndex = data.ListIndex;

            // Already inactive.
            if (currentIndex >= m_ActiveTimelineCount)
            {
                return;
            }

            int lastActiveIndex =
                m_ActiveTimelineCount - 1;

            SwapTimelineEntries(
                currentIndex,
                lastActiveIndex);

            m_ActiveTimelineCount--;
        }

        /// <summary>
        /// Swaps two entries without changing their RuntimeTimelineData
        /// references, so the dictionary remains valid.
        /// </summary>
        private void SwapTimelineEntries(
            int firstIndex,
            int secondIndex)
        {
            if (firstIndex == secondIndex)
            {
                return;
            }

            RuntimeTimelineData first =
                m_AllTimelineActions[firstIndex];

            RuntimeTimelineData second =
                m_AllTimelineActions[secondIndex];

            m_AllTimelineActions[firstIndex] = second;
            m_AllTimelineActions[secondIndex] = first;

            second.ListIndex = firstIndex;
            first.ListIndex = secondIndex;
        }


        private bool TryGetTimeline(
            TimerName timelineName,
            out RuntimeTimelineData timelineData)
        {
            timelineData = null;

            if (m_IsDestroying)
                return false;

            if (timelineName == null)
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"Cannot search for a null {nameof(TimerName)}.",
                    this);

                return false;
            }

            Initialize();

            if (!m_TimelineLookup.TryGetValue(
                timelineName,
                out timelineData))
            {
                Debug.LogError(
                    $"{nameof(ActionTimelineController)} on {name}: " +
                    $"No timeline named '{timelineName}' exists.",
                    this);

                return false;
            }

            return true;
        }
    }
}