using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System;
using System.Collections;
using System.Collections.Generic;
using SilverPillar.EventTools;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Core
{
    [Serializable]
    public class Timer
    {
        public enum StartOptions
        {
            DontAutoStart,
            Awake,
            Start,
            OnEnable
        }

        public enum StopOptions
        {
            OnDisable,
            OnDestroy // Continues while the owner is disabled.
        }


        [Title("Auto Calling")]
        [SerializeField]
        private StartOptions m_WhenToAutoStart;

        [SerializeField]
        private StopOptions m_WhenToAutoStop;

        public StartOptions WhenToAutoStart
        {
            get { return m_WhenToAutoStart; }
        }

        public StopOptions WhenToAutoStop
        {
            get { return m_WhenToAutoStop; }
        }

        [Title("Timer Data")]
        [OdinSerialize, ShowInInspector]
        private ITimerType m_TimerType;

        [OdinSerialize, ShowInInspector]
        private ICachedScore m_MaxTime;


        [Title("Events")]
        [SerializeField]
        private UnityEvent m_OnStart;

        [SerializeField]
        private UnityEvent m_OnEnd;

        [SerializeField]
        private UnityEvent m_OnPause;

        [SerializeField]
        private UnityEvent m_OnPlay;

        [SerializeField]
        private UnityEvent<float> m_OnValueChange;

        [SerializeField]
        private UnityEvent<float> m_OnValueChangeUnitPercentage;


        [Title("Debug")]
        [ReadOnly]
        private float m_MaxTimeValue = 0;

        [ReadOnly]
        private float m_CurrentTime = 0;

        [ReadOnly]
        private bool m_HasStarted = false;


        private GameObject m_GameObject;


        public float CurrentTime => m_CurrentTime;
        public float MaxTime => m_MaxTimeValue;
        public bool HasStarted => m_HasStarted;


        public Timer()
        {
        }

        public Timer(Timer other)
        {
            m_WhenToAutoStart = other.m_WhenToAutoStart;
            m_WhenToAutoStop = other.m_WhenToAutoStop;

            m_CurrentTime = other.m_CurrentTime;
            m_MaxTimeValue = other.m_MaxTimeValue;

            m_MaxTime = other.m_MaxTime?.Clone();
            m_TimerType = other.m_TimerType;

            // UnityEvents are kept as the same serialized event objects.
            m_OnStart = other.m_OnStart;
            m_OnEnd = other.m_OnEnd;
            m_OnPause = other.m_OnPause;
            m_OnPlay = other.m_OnPlay;

            m_OnValueChange = other.m_OnValueChange;
            m_OnValueChangeUnitPercentage = other.m_OnValueChangeUnitPercentage;

            // A clone has no controller or active execution yet.
            m_HasStarted = false;
        }

        public Timer Clone()
        {
            return new Timer(this);
        }


        public bool SetGameObject(GameObject gameObj)
        {
            if (gameObj == null)
            {
                Debug.LogError(
                    $"{nameof(Timer)} received a NULL {nameof(GameObject)}.");
                return false;
            }

            if (m_MaxTime == null)
            {
                Debug.LogError(
                    $"{nameof(m_MaxTime)} is NULL in {nameof(Timer)} " +
                    $"in {gameObj.name} gameObj.");

                return false;
            }

            if (m_TimerType == null)
            {
                Debug.LogError(
                    $"{nameof(m_TimerType)} is NULL in {nameof(Timer)} " +
                    $"in {gameObj.name} gameObj.");

                return false;
            }

            m_GameObject = gameObj;

            if (!m_MaxTime.SetGameObject(gameObj))
            {
                Debug.LogError(
                    $"{nameof(m_MaxTime)} could not be set in {nameof(Timer)} " +
                    $"in {gameObj.name} gameObj.");

                return false;
            }

            m_MaxTimeValue = m_MaxTime.CalculateScore();

            return true;
        }


        public bool IsFinished()
        {
            return m_CurrentTime >= m_MaxTimeValue;
        }


        public void ResetTimer()
        {
            m_CurrentTime = 0;
        }


        public bool SetMaxTime(float max)
        {
            if (max <= 0)
            {
                return false;
            }

            m_MaxTimeValue = max;

            return true;
        }


        public void RecalculateMaxTime(bool reset)
        {
            if (m_GameObject == null || m_MaxTime == null)
            {
                return;
            }

            if (m_MaxTime.SetGameObject(m_GameObject))
            {
                m_MaxTimeValue = m_MaxTime.CalculateScore();

                if (reset)
                {
                    ResetTimer();
                }
            }
        }


        /// <summary>
        /// Begins the timer from zero.
        /// </summary>
        public void StartTimer()
        {
            ResetTimer();

            m_HasStarted = true;

            m_OnStart?.Invoke();
        }


        /// <summary>
        /// Marks the timer as paused.
        /// The TimerController is responsible for stopping its updates.
        /// </summary>
        public void Pause()
        {
            if (!m_HasStarted)
            {
                return;
            }

            m_OnPause?.Invoke();
        }


        /// <summary>
        /// Marks a paused timer as playing again.
        /// </summary>
        public void Play()
        {
            if (!m_HasStarted)
            {
                return;
            }

            m_OnPlay?.Invoke();
        }


        /// <summary>
        /// Ends the current timer run.
        /// </summary>
        public void End()
        {
            if (!m_HasStarted)
            {
                return;
            }

            m_HasStarted = false;

            m_OnEnd?.Invoke();
        }


        public void Update()
        {
            if (!m_HasStarted || m_TimerType == null)
            {
                return;
            }

            // Clamp before notifying so the final event agrees with CurrentTime.
            m_CurrentTime = Mathf.Min(
                m_TimerType.IncreaseTime(m_CurrentTime), m_MaxTimeValue);

            float currentTime = m_CurrentTime;
            float unitPercentage = m_MaxTimeValue > 0f
                ? Mathf.Clamp01(currentTime / m_MaxTimeValue)
                : 0f;

            m_OnValueChange?.Invoke(currentTime);
            m_OnValueChangeUnitPercentage?.Invoke(unitPercentage);
        }
    }


    public class TimerController : SerializedMonoBehaviour
    {
        [OdinSerialize, ShowInInspector, DictionaryDrawerSettings(
            DisplayMode = DictionaryDisplayOptions.Foldout,
            KeyLabel = "Timer Name", ValueLabel = "Timer Data")]
        private Dictionary<TimerName, Timer> m_Timers = null;

        private sealed class TimerEntry
        {
            public Timer Timer;
            public ActiveTimers Group;
            public int Index = -1;
            public ulong Revision;
            public ulong LastTick;
        }

        // Only active timers occupy these lists. Inactive timers have Index = -1.
        private sealed class ActiveTimers
        {
            public readonly List<TimerEntry> Items = new();
            public ulong TickVersion;
            public int NextIndex;
            public bool IsTicking;
        }

        private readonly ActiveTimers m_LocalTimers = new();
        private readonly ActiveTimers m_PersistentTimers = new();
        private readonly List<TimerEntry> m_AllTimers = new();
        private readonly List<TimerEntry> m_StopOnDisableTimers = new();
        private Dictionary<TimerName, TimerEntry> m_Entries;

        private Coroutine m_PersistentCoroutine;
        private bool m_IsInitialized;
        private bool m_IsDisabling;
        private bool m_IsDestroying;

        private void Awake()
        {
            Initialize();
            AutoStartTimers(Timer.StartOptions.Awake);
        }

        private void OnEnable()
        {
            Initialize();
            AutoStartTimers(Timer.StartOptions.OnEnable);
        }

        private void Start()
        {
            Initialize();
            AutoStartTimers(Timer.StartOptions.Start);
        }

        private void OnDisable()
        {
            if (!m_IsInitialized || m_IsDestroying)
            {
                return;
            }

            m_IsDisabling = true;
            try
            {
                // Includes paused timers, not only active ones.
                for (int i = 0; i < m_StopOnDisableTimers.Count; i++)
                {
                    FinishTimer(m_StopOnDisableTimers[i]);
                }
            }
            finally
            {
                m_IsDisabling = false;
            }
        }

        private void OnDestroy()
        {
            m_IsDestroying = true;

            Coroutine coroutine = m_PersistentCoroutine;
            m_PersistentCoroutine = null;

            // If destruction originates inside a timer callback, allow the
            // currently executing iterator to exit rather than stopping itself.
            if (coroutine != null && !m_PersistentTimers.IsTicking)
            {
                CoroutineController.Stop(coroutine);
            }

            for (int i = 0; i < m_AllTimers.Count; i++)
            {
                FinishTimer(m_AllTimers[i]);
            }
        }

        private void Initialize()
        {
            if (m_IsInitialized || m_IsDestroying)
            {
                return;
            }

            int count = m_Timers?.Count ?? 0;
            m_Entries = new Dictionary<TimerName, TimerEntry>(count);
            m_AllTimers.Capacity = count;

            if (m_Timers != null)
            {
                // Multiple names referencing the same Timer share one entry.
                var uniqueTimers = new Dictionary<Timer, TimerEntry>(count);

                foreach (KeyValuePair<TimerName, Timer> item in m_Timers)
                {
                    Timer timer = item.Value;

                    if (timer == null)
                    {
                        Debug.LogError(
                            $"{nameof(TimerController)} in {gameObject.name}: " +
                            $"Timer '{item.Key}' is NULL.", this);
                        continue;
                    }

                    if (uniqueTimers.TryGetValue(timer, out TimerEntry existing))
                    {
                        m_Entries.Add(item.Key, existing);
                        continue;
                    }

                    if (!timer.SetGameObject(gameObject))
                    {
                        Debug.LogError(
                            $"{nameof(TimerController)} in {gameObject.name}: " +
                            $"Timer '{item.Key}' could not be initialized.", this);
                        continue;
                    }

                    bool persistent = timer.WhenToAutoStop == Timer.StopOptions.OnDestroy;
                    var entry = new TimerEntry
                    {
                        Timer = timer,
                        Group = persistent ? m_PersistentTimers : m_LocalTimers
                    };

                    uniqueTimers.Add(timer, entry);
                    m_Entries.Add(item.Key, entry);
                    m_AllTimers.Add(entry);

                    if (!persistent)
                    {
                        m_StopOnDisableTimers.Add(entry);
                    }
                }
            }

            // Reserve enough capacity so start/play never resize active lists.
            m_LocalTimers.Items.Capacity = m_StopOnDisableTimers.Count;
            m_PersistentTimers.Items.Capacity =
                m_AllTimers.Count - m_StopOnDisableTimers.Count;
            m_IsInitialized = true;
        }

        private void Update()
        {
            Tick(m_LocalTimers);
        }

        private IEnumerator ExecutePersistentTimers()
        {
            try
            {
                // StartCoroutine runs synchronously up to its first yield.
                // Let the returned handle be assigned before invoking callbacks.
                yield return null;

                while (!m_IsDestroying && this != null &&
                       m_PersistentTimers.Items.Count != 0)
                {
                    Tick(m_PersistentTimers);

                    if (m_IsDestroying || this == null ||
                        m_PersistentTimers.Items.Count == 0)
                    {
                        break;
                    }

                    yield return null;
                }
            }
            finally
            {
                m_PersistentCoroutine = null;
            }
        }

        private bool EnsurePersistentCoroutine()
        {
            if (m_PersistentCoroutine != null)
            {
                return true;
            }

            // The owner, not an arbitrary scene unload, controls its lifetime.
            m_PersistentCoroutine = CoroutineController.Run(
                ExecutePersistentTimers(), stopOnSceneEnd: false);

            if (m_PersistentCoroutine != null)
            {
                return true;
            }

            Debug.LogError(
                $"{nameof(TimerController)} could not start its persistent timer coroutine.",
                this);
            return false;
        }

        private void Tick(ActiveTimers group)
        {
            if (group.Items.Count == 0 || group.IsTicking || m_IsDestroying)
            {
                return;
            }

            group.IsTicking = true;
            unchecked { group.TickVersion++; }
            ulong tick = group.TickVersion;
            group.NextIndex = 0;

            try
            {
                while (!m_IsDestroying && group.NextIndex < group.Items.Count)
                {
                    TimerEntry entry = group.Items[group.NextIndex++];

                    // Swap-removal may rewind the cursor. Never tick twice.
                    if (entry.LastTick == tick)
                    {
                        continue;
                    }

                    entry.LastTick = tick;
                    ulong revision = entry.Revision;
                    Timer timer = entry.Timer;
                    timer.Update();

                    // Listeners may pause, end or restart the timer in Update.
                    if (entry.Index >= 0 && entry.Revision == revision &&
                        timer.HasStarted && timer.IsFinished())
                    {
                        FinishTimer(entry);
                    }
                }
            }
            finally
            {
                group.IsTicking = false;
            }
        }

        // Public API

        public void StartTimer(TimerName timerName)
        {
            if (TryGetTimer(timerName, out TimerEntry entry))
            {
                StartEntry(entry);
            }
        }

        public bool IsFinished(TimerName timerName)
        {
            return TryGetTimer(timerName, out TimerEntry entry) &&
                   entry.Timer.IsFinished();
        }

        public void ResetTimer(TimerName timerName)
        {
            if (TryGetTimer(timerName, out TimerEntry entry))
            {
                entry.Timer.ResetTimer();
            }
        }

        public bool SetMaxTime(TimerName timerName, float max)
        {
            return TryGetTimer(timerName, out TimerEntry entry) &&
                   entry.Timer.SetMaxTime(max);
        }

        public void RecalculateMaxTime(TimerName timerName, bool reset)
        {
            if (TryGetTimer(timerName, out TimerEntry entry))
            {
                entry.Timer.RecalculateMaxTime(reset);
            }
        }

        public void Pause(TimerName timerName)
        {
            if (!TryGetTimer(timerName, out TimerEntry entry) || entry.Index < 0)
            {
                return;
            }

            DeactivateTimer(entry);
            entry.Timer.Pause();
        }

        public void Play(TimerName timerName)
        {
            if (!TryGetTimer(timerName, out TimerEntry entry) || entry.Index >= 0)
            {
                return;
            }

            if (!CanActivate(entry))
            {
                return;
            }

            ActivateTimer(entry);

            if (!entry.Timer.HasStarted || entry.Timer.IsFinished())
            {
                entry.Timer.StartTimer();
            }
            else
            {
                entry.Timer.Play();
            }
        }

        public void End(TimerName timerName)
        {
            if (TryGetTimer(timerName, out TimerEntry entry))
            {
                FinishTimer(entry);
            }
        }

        public bool IsTimerActive(TimerName timerName)
        {
            return TryGetTimer(timerName, out TimerEntry entry) && entry.Index >= 0;
        }

        // Lifecycle and active list management

        private void AutoStartTimers(Timer.StartOptions startOption)
        {
            for (int i = 0; i < m_AllTimers.Count; i++)
            {
                TimerEntry entry = m_AllTimers[i];
                if (entry.Timer.WhenToAutoStart == startOption)
                {
                    StartEntry(entry);
                }
            }
        }

        private void StartEntry(TimerEntry entry)
        {
            if (!CanActivate(entry))
            {
                return;
            }

            // Activate first so OnStart listeners can pause or end this run.
            ActivateTimer(entry);
            entry.Timer.StartTimer();
        }

        private bool CanActivate(TimerEntry entry)
        {
            if (m_IsDestroying)
            {
                return false;
            }

            if (entry.Group == m_LocalTimers)
            {
                return !m_IsDisabling && isActiveAndEnabled;
            }

            return EnsurePersistentCoroutine();
        }

        private void ActivateTimer(TimerEntry entry)
        {
            unchecked { entry.Revision++; }

            if (entry.Index >= 0)
            {
                return;
            }

            List<TimerEntry> items = entry.Group.Items;
            entry.Index = items.Count;
            items.Add(entry);
        }

        private void DeactivateTimer(TimerEntry entry)
        {
            unchecked { entry.Revision++; }

            int index = entry.Index;
            if (index < 0)
            {
                return;
            }

            ActiveTimers group = entry.Group;
            List<TimerEntry> items = group.Items;
            int lastIndex = items.Count - 1;

            if (index != lastIndex)
            {
                TimerEntry moved = items[lastIndex];
                items[index] = moved;
                moved.Index = index;
            }

            items.RemoveAt(lastIndex);
            entry.Index = -1;

            // A callback may remove an item before the iteration cursor.
            // Revisit that position so the swapped-in item cannot be skipped.
            if (group.IsTicking && index < group.NextIndex)
            {
                group.NextIndex = index;
            }
        }

        private void FinishTimer(TimerEntry entry)
        {
            DeactivateTimer(entry);
            entry.Timer.End();
        }

        private bool TryGetTimer(TimerName timerName, out TimerEntry entry)
        {
            entry = null;

            if (m_IsDestroying)
            {
                return false;
            }

            Initialize();

            if (timerName == null)
            {
                Debug.LogError($"{nameof(TimerController)}: timer name is NULL.", this);
                return false;
            }

            if (!m_Entries.TryGetValue(timerName, out entry))
            {
                Debug.LogError(
                    $"{nameof(TimerController)} in {gameObject.name}: " +
                    $"Timer '{timerName.name}' was not found or could not be initialized.", this);
                return false;
            }

            return true;
        }
    }
}
