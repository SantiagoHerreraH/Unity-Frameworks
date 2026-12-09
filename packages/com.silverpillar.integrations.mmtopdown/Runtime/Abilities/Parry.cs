using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

public class Parry : MonoBehaviour
{
    public enum GuardState
    {
        None,
        Parrying,
        Blocking
    }

    [Title("Permit")]
    [SerializeField] private bool m_PermitParry = true;

    [Title("Timing Settings (Seconds)")]
    [Tooltip("Base active parry window (0.20s = 12 frames at 60 FPS).")]
    [SerializeField] private float m_BaseParryWindow = 0.20f;

    [Tooltip("Minimum window after heavy spamming (0.066s = 4 frames, or 0 for complete lockout).")]
    [SerializeField] private float m_MinParryWindow = 0.066f;

    [Tooltip("How much the parry window shrinks per unsuccessful tap.")]
    [SerializeField] private float m_SpamDecayStep = 0.067f;

    [Tooltip("Time without releasing the guard button needed to restore the full parry window.")]
    [SerializeField] private float m_SpamRecoveryDelay = 0.50f;

    [Title("Success Events")]
    [SerializeField] private UnityEvent m_OnParrySuccess;
    [SerializeField] private UnityEvent m_OnBlockSuccess;
    [Title("Guard Events")]
    [SerializeField] private UnityEvent m_OnGuardStart;
    [SerializeField] private UnityEvent m_OnGuardEnd;
    [Title("Parry Events")]
    [SerializeField] private UnityEvent m_OnParryStart;
    [SerializeField] private UnityEvent m_OnParryEnd;
    [Title("Block Events")]
    [SerializeField] private UnityEvent m_OnBlockStart;
    [SerializeField] private UnityEvent m_OnBlockEnd;

    // Public Properties
    public GuardState CurrentState { get; private set; } = GuardState.None;
    public bool IsParrying => CurrentState == GuardState.Parrying;
    public bool IsBlocking => CurrentState == GuardState.Blocking;

    // Runtime State
    private float m_CurrentParryWindow;
    private float m_ParryTimer;
    private float m_LastReleaseTime = -999f;
    private bool m_LandedParryThisPress;

    public void PermitParry(bool permit)
    {
        m_PermitParry = permit;

        // Force-drop active guard if parry/guard is disabled mid-action
        if (!m_PermitParry && CurrentState != GuardState.None)
        {
            ReleaseGuard();
        }
    }

    private void Awake()
    {
        m_CurrentParryWindow = m_BaseParryWindow;
    }

    private void Update()
    {
        // 1. Recover full parry window if the player hasn't spammed recently
        if (CurrentState == GuardState.None && Time.time - m_LastReleaseTime >= m_SpamRecoveryDelay)
        {
            m_CurrentParryWindow = m_BaseParryWindow;
        }

        // 2. Count down the active parry frames, then fall back to a regular block
        if (CurrentState == GuardState.Parrying)
        {
            m_ParryTimer -= Time.deltaTime;
            if (m_ParryTimer <= 0f)
            {
                SetState(GuardState.Blocking);
            }
        }
    }

    /// <summary>
    /// Call this on the exact frame the player presses the Guard/Parry button.
    /// </summary>
    public void StartGuard()
    {
        if (CurrentState != GuardState.None || !m_PermitParry) return;

        m_LandedParryThisPress = false;
        m_ParryTimer = m_CurrentParryWindow;

        m_OnGuardStart?.Invoke();

        // Zero startup frames: enter Parrying immediately if window > 0, otherwise fall back to Blocking
        GuardState initialState = m_ParryTimer > 0f ? GuardState.Parrying : GuardState.Blocking;
        SetState(initialState);
    }

    /// <summary>
    /// Call this on the frame the player releases the Guard/Parry button.
    /// </summary>
    public void ReleaseGuard()
    {
        if (CurrentState == GuardState.None) return;

        SetState(GuardState.None);
        m_LastReleaseTime = Time.time;

        // Punish mashing: shrink the next window if this press didn't deflect anything
        if (!m_LandedParryThisPress)
        {
            m_CurrentParryWindow = Mathf.Max(m_MinParryWindow, m_CurrentParryWindow - m_SpamDecayStep);
        }

        m_OnGuardEnd?.Invoke();
    }

    /// <summary>
    /// Call this from your damage/hitbox receiver when an incoming attack lands.
    /// </summary>
    public void EvaluateIncomingHit()
    {
        if (CurrentState == GuardState.Parrying)
        {
            m_LandedParryThisPress = true;
            m_CurrentParryWindow = m_BaseParryWindow; // Instant reset for multi-hit combos!
            m_OnParrySuccess?.Invoke();
            return;
        }

        if (CurrentState == GuardState.Blocking)
        {
            m_OnBlockSuccess?.Invoke();
        }
    }

    /// <summary>
    /// Centralizes state transitions so Start/End events always fire cleanly in pairs.
    /// </summary>
    private void SetState(GuardState newState)
    {
        if (CurrentState == newState) return;

        GuardState previousState = CurrentState;
        CurrentState = newState;

        // Fire exit event for the state we just left
        if (previousState == GuardState.Parrying)
        {
            m_OnParryEnd?.Invoke();
        }
        else if (previousState == GuardState.Blocking)
        {
            m_OnBlockEnd?.Invoke();
        }

        // Fire enter event for the state we just entered
        if (newState == GuardState.Parrying)
        {
            m_OnParryStart?.Invoke();
        }
        else if (newState == GuardState.Blocking)
        {
            m_OnBlockStart?.Invoke();
        }
    }
}
