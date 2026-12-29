using MoreMountains.Tools;
using MoreMountains.TopDownEngine;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Integrations.MMTopDown
{
    public class EnhancedCharacterHandleWeapon : CharacterHandleWeapon
    {
        [Header("Super Weapon")]

        /// <summary>
        /// The initial super weapon owned by the character.
        /// </summary>
        [Tooltip("The initial super weapon owned by the character")]
        public Weapon InitialSuperWeapon;

        /// <summary>
        /// Whether the character is currently allowed to use the super weapon.
        /// </summary>
        [SerializeField]
        protected bool SuperWeaponAllowed;

        public void AllowSuperWeapon(bool allow)
        {
            SuperWeaponAllowed = allow;
        }

        [Header("Weapon Events")]

        [SerializeField, Tooltip("Triggered when any weapon starts shooting")]
        private UnityEvent m_OnStartShoot;

        [SerializeField, Tooltip("Triggered when any weapon finishes shooting")]
        private UnityEvent m_OnEndShoot;

        [Header("Non Super Weapon Events")]

        [SerializeField]
        private UnityEvent m_OnStartNonSuperShoot;

        [SerializeField]
        private UnityEvent m_OnEndNonSuperShoot;

        [Header("Super Weapon Events")]

        [SerializeField]
        private UnityEvent m_OnStartSuperShoot;

        [SerializeField]
        private UnityEvent m_OnEndSuperShoot;

        /// <summary>
        /// Runtime instance of the super weapon.
        /// </summary>
        [MMReadOnly]
        public Weapon CurrentSuperWeapon;

        /// <summary>
        /// Runtime instance of the normal weapon.
        /// </summary>
        [MMReadOnly]
        public Weapon CurrentNonSuperWeapon;

        [Serializable]
        public struct WeaponEvent
        {
            public Weapon.WeaponStates WeaponState;
            public UnityEvent Event;
        }

        [Header("Weapon State Events")]
        [SerializeField, Tooltip("Invoked once whenever the equipped weapon enters the specified state.")]
        private List<WeaponEvent> m_WeaponEvents = new();

        protected GameInputManager m_GameInputManager;
        private bool m_IsShooting;
        private bool m_IsSuperShooting;
        private bool m_IsNonSuperShooting;

        // The weapon that actually started this session. Keep it separate
        // from CurrentWeapon, which can change during combos or equipment
        // setup, even while the old weapon is still completing its attack.
        private Weapon m_ShootingWeapon;

        private Weapon m_ObservedWeapon;
        private MMStateMachine<Weapon.WeaponStates> m_ObservedWeaponState;
        private Weapon.WeaponStates m_LastObservedWeaponState;

        // Equipment changes temporarily assign CurrentWeapon while invoking
        // base TDE methods. Rebind the observer only after the actual equipped
        // weapon has been restored.
        private int m_WeaponChangeDepth;
        private bool m_IsDead;

        // Commit session flags before invoking listeners. A listener can
        // switch a weapon, interrupt an attack or begin another attack.
        // Queuing the notifications keeps every start/end pair in order.
        private readonly Queue<UnityEvent> m_PendingWeaponEvents = new(8);
        private int m_EventBatchDepth;
        private bool m_DispatchingWeaponEvents;

        // Initialization
        protected override void Initialization()
        {
            base.Initialization();
            m_GameInputManager = _inputManager as GameInputManager;

            if (m_GameInputManager == null)
                m_GameInputManager = InputManager.Instance as GameInputManager;

            RefreshWeaponObserver();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            RefreshWeaponObserver();
        }

        protected override void OnDisable()
        {
            StopObservingWeapon();
            EndShoot();
            base.OnDisable();
        }

        protected override void OnRespawn()
        {
            m_IsDead = false;
            base.OnRespawn();
            RefreshWeaponObserver();
        }

        /// <summary>
        /// Sets up the regular weapon through CharacterHandleWeapon,
        /// then creates the super weapon instance.
        /// </summary>
        public override void Setup()
        {
            BeginWeaponChange();

            try
            {
                base.Setup();

                // The weapon created by the base Setup is our normal weapon.
                if ((CurrentWeapon != null) &&
                    (CurrentWeapon != CurrentSuperWeapon))
                {
                    CurrentNonSuperWeapon = CurrentWeapon;
                }

                SetupSuperWeapon();

                // Normal weapon should be equipped by default.
                if (CurrentNonSuperWeapon != null)
                {
                    EquipRuntimeWeapon(CurrentNonSuperWeapon);
                }
                else if (CurrentSuperWeapon != null)
                {
                    EquipRuntimeWeapon(CurrentSuperWeapon);
                }
            }
            finally
            {
                EndWeaponChange();
            }
        }

        /// <summary>
        /// Instantiates and initializes the super weapon.
        /// </summary>
        protected virtual void SetupSuperWeapon()
        {
            if (InitialSuperWeapon == null)
            {
                return;
            }

            // Don't create it twice if Setup gets called again.
            if (CurrentSuperWeapon != null)
            {
                return;
            }

            Weapon previousWeapon = CurrentWeapon;

            // InstantiateWeapon performs all the normal TDE setup:
            // owner, aim, IK, animator parameters, etc.
            InstantiateWeapon(
                InitialSuperWeapon,
                InitialSuperWeapon.WeaponName,
                false);

            CurrentSuperWeapon = CurrentWeapon;

            // Restore the previously equipped normal weapon.
            if (previousWeapon != null)
            {
                EquipRuntimeWeapon(previousWeapon);
            }
        }

        /// <summary>
        /// Processes the standard ability and checks whether
        /// the current shooting session has ended.
        /// </summary>
        public override void ProcessAbility()
        {
            // Bind before the base ability processes inputs and buffered
            // attacks; then synchronize again in case a combo changed it.
            RefreshWeaponObserver();

            base.ProcessAbility();

            RefreshWeaponObserver();
            HandleShootSessionEnd();
        }

        private void BeginWeaponChange()
        {
            m_WeaponChangeDepth++;
        }

        private void EndWeaponChange()
        {
            m_WeaponChangeDepth--;

            if (m_WeaponChangeDepth == 0)
                RefreshWeaponObserver();
        }

        private static bool IsSameWeaponGroup(Weapon first, Weapon second)
        {
            // TDE combo weapons are multiple Weapon components on one object.
            return first != null && second != null &&
                   (first == second || first.gameObject == second.gameObject);
        }

        private bool IsSuperWeapon(Weapon weapon)
        {
            return IsSameWeaponGroup(weapon, CurrentSuperWeapon);
        }

        private static bool IsAttackState(Weapon.WeaponStates state)
        {
            // DelayBetweenUses is part of an attack session. Automatic
            // weapons can go through this state repeatedly without stopping.
            switch (state)
            {
                case Weapon.WeaponStates.WeaponStart:
                case Weapon.WeaponStates.WeaponDelayBeforeUse:
                case Weapon.WeaponStates.WeaponUse:
                case Weapon.WeaponStates.WeaponDelayBetweenUses:
                    return true;

                default:
                    return false;
            }
        }

        private void RefreshWeaponObserver()
        {
            if (m_WeaponChangeDepth > 0)
                return;

            BeginEventBatch();

            try
            {
                Weapon weapon = CurrentWeapon;

                MMStateMachine<Weapon.WeaponStates> stateMachine =
                    isActiveAndEnabled && !m_IsDead &&
                    weapon != null && weapon.isActiveAndEnabled
                        ? weapon.WeaponState
                        : null;

                // Capture a final transition before detaching from an old
                // weapon (a combo may have already changed CurrentWeapon).
                if (m_ObservedWeaponState != null &&
                    !ReferenceEquals(m_ObservedWeaponState, stateMachine))
                {
                    CheckObservedWeaponState();
                }

                // Finish an old session even when the previous weapon was
                // destroyed, disabled, replaced or its state machine reset.
                if (m_IsShooting &&
                    (stateMachine == null ||
                     !ReferenceEquals(m_ShootingWeapon, weapon) ||
                     (ReferenceEquals(m_ObservedWeapon, weapon) &&
                      !ReferenceEquals(m_ObservedWeaponState, stateMachine))))
                {
                    EndShoot();
                }

                if (stateMachine == null)
                {
                    StopObservingWeapon();
                    return;
                }

                if (ReferenceEquals(m_ObservedWeapon, weapon) &&
                    ReferenceEquals(m_ObservedWeaponState, stateMachine))
                {
                    // Fallback for engine versions/custom weapons that do
                    // not invoke the local state-change delegate.
                    CheckObservedWeaponState();
                    return;
                }

                StopObservingWeapon();

                m_ObservedWeapon = weapon;
                m_ObservedWeaponState = stateMachine;
                m_LastObservedWeaponState = stateMachine.CurrentState;

                // Local delegate, not the global MM event bus. Subscribe
                // exactly once and only to the actual equipped weapon.
                m_ObservedWeaponState.OnStateChange += OnObservedWeaponStateChanged;

                // Observe an already-running attack after a late binding.
                // Merely equipping an idle weapon is not a state transition.
                UpdateShootingSessionForState(weapon, m_LastObservedWeaponState);
            }
            finally
            {
                EndEventBatch();
            }
        }

        private void StopObservingWeapon()
        {
            if (m_ObservedWeaponState != null)
                m_ObservedWeaponState.OnStateChange -= OnObservedWeaponStateChanged;

            m_ObservedWeaponState = null;
            m_ObservedWeapon = null;
        }

        private void OnObservedWeaponStateChanged()
        {
            if (m_ObservedWeaponState == null || m_ObservedWeapon == null)
                return;

            // An external weapon change or reinitialization may have
            // replaced the state machine before our next ability update.
            if (m_WeaponChangeDepth == 0 &&
                (!ReferenceEquals(m_ObservedWeapon, CurrentWeapon) ||
                 !ReferenceEquals(m_ObservedWeapon.WeaponState, m_ObservedWeaponState)))
            {
                // Refresh also processes the old machine's final state
                // before unsubscribing, so a combo's stop event is not lost.
                RefreshWeaponObserver();
                return;
            }

            CheckObservedWeaponState();
        }

        private void CheckObservedWeaponState()
        {
            if (m_ObservedWeaponState == null || m_ObservedWeapon == null)
                return;

            Weapon.WeaponStates state = m_ObservedWeaponState.CurrentState;

            if (state == m_LastObservedWeaponState)
                return;

            // Record the transition before calling any listeners. This also
            // prevents the polling fallback from firing the event twice.
            m_LastObservedWeaponState = state;

            BeginEventBatch();

            try
            {
                UpdateShootingSessionForState(m_ObservedWeapon, state);
                QueueWeaponStateEvents(state);
            }
            finally
            {
                EndEventBatch();
            }
        }

        private void UpdateShootingSessionForState(Weapon weapon, Weapon.WeaponStates state)
        {
            if (IsAttackState(state))
            {
                if (weapon != CurrentWeapon || m_IsDead)
                    return;

                if (m_IsShooting && !ReferenceEquals(m_ShootingWeapon, weapon))
                    EndShoot();

                if (!m_IsShooting)
                    StartShoot();
            }
            else if (ReferenceEquals(m_ShootingWeapon, weapon))
            {
                // WeaponStop, WeaponIdle, WeaponInterrupted and all reload
                // states terminate the attack, independent of held input.
                EndShoot();
            }
        }

        private void QueueWeaponStateEvents(Weapon.WeaponStates state)
        {
            if (m_WeaponEvents == null)
                return;

            // Support more than one event configured for the same state.
            // No per-frame allocations and no event while merely remaining
            // in a state.
            for (int i = 0; i < m_WeaponEvents.Count; i++)
            {
                WeaponEvent weaponEvent = m_WeaponEvents[i];

                if (weaponEvent.WeaponState == state)
                    QueueEvent(weaponEvent.Event);
            }
        }

        private void BeginEventBatch()
        {
            m_EventBatchDepth++;
        }

        private void EndEventBatch()
        {
            m_EventBatchDepth--;

            DispatchQueuedEvents();
        }

        private void QueueEvent(UnityEvent unityEvent)
        {
            if (unityEvent == null)
                return;

            m_PendingWeaponEvents.Enqueue(unityEvent);
            DispatchQueuedEvents();
        }

        private void DispatchQueuedEvents()
        {
            if (m_DispatchingWeaponEvents || m_EventBatchDepth > 0)
                return;

            m_DispatchingWeaponEvents = true;

            try
            {
                while (m_PendingWeaponEvents.Count > 0)
                {
                    UnityEvent unityEvent = m_PendingWeaponEvents.Dequeue();

                    try
                    {
                        unityEvent.Invoke();
                    }
                    catch (Exception exception)
                    {
                        // A faulty listener must not prevent the remaining
                        // end notifications from being dispatched.
                        Debug.LogException(exception, this);
                    }
                }
            }
            finally
            {
                m_DispatchingWeaponEvents = false;
            }
        }

        /// <summary>
        /// Requests shooting. Start events fire on actual attack-state entry,
        /// not on every input request.
        /// </summary>
        public override void ShootStart()
        {
            RefreshWeaponObserver();

            // Do not announce a start simply because input was received.
            // The request may be buffered, rejected, or require reloading.
            // StartShoot is called by the actual entry into an attack state.
            base.ShootStart();

            RefreshWeaponObserver();
        }

        public override void ShootStop()
        {
            RefreshWeaponObserver();

            // Releasing input is not the same as finishing a melee attack.
            // Let TDE finish (or interrupt) the current weapon normally.
            base.ShootStop();

            RefreshWeaponObserver();
            HandleShootSessionEnd();
        }

        public override void ForceStop()
        {
            RefreshWeaponObserver();
            base.ForceStop();
            RefreshWeaponObserver();
            HandleShootSessionEnd();
        }

        /// <summary>
        /// Marks the beginning of any weapon shooting session.
        /// </summary>
        protected virtual void StartShoot()
        {
            if (m_IsShooting || m_IsDead || !isActiveAndEnabled ||
                CurrentWeapon == null)
            {
                return;
            }

            m_ShootingWeapon = CurrentWeapon;
            m_IsShooting = true;

            BeginEventBatch();

            try
            {
                QueueEvent(m_OnStartShoot);

                if (IsSuperWeapon(m_ShootingWeapon))
                    StartSuperShoot();
                else
                    StartNonSuperShoot();
            }
            finally
            {
                EndEventBatch();
            }
        }

        /// <summary>
        /// Marks the end of the current shooting session.
        /// </summary>
        protected virtual void EndShoot()
        {
            if (!m_IsShooting &&
                !m_IsSuperShooting &&
                !m_IsNonSuperShooting)
            {
                return;
            }

            bool wasShooting = m_IsShooting;

            // Reset the session before invoking any callback. This is safe
            // even if an end listener immediately starts a new attack.
            m_IsShooting = false;
            m_ShootingWeapon = null;

            BeginEventBatch();

            try
            {
                if (m_IsSuperShooting)
                    EndSuperShoot();

                if (m_IsNonSuperShooting)
                    EndNonSuperShoot();

                if (wasShooting)
                    QueueEvent(m_OnEndShoot);
            }
            finally
            {
                EndEventBatch();
            }
        }

        /// <summary>
        /// Marks the beginning of a normal weapon shooting session.
        /// </summary>
        protected virtual void StartNonSuperShoot()
        {
            if (m_IsNonSuperShooting)
            {
                return;
            }

            m_IsNonSuperShooting = true;
            QueueEvent(m_OnStartNonSuperShoot);
        }

        /// <summary>
        /// Marks the end of a normal weapon shooting session.
        /// </summary>
        protected virtual void EndNonSuperShoot()
        {
            if (!m_IsNonSuperShooting)
            {
                return;
            }

            m_IsNonSuperShooting = false;
            QueueEvent(m_OnEndNonSuperShoot);
        }

        /// <summary>
        /// Marks the beginning of a super weapon shooting session.
        /// </summary>
        protected virtual void StartSuperShoot()
        {
            if (m_IsSuperShooting)
            {
                return;
            }

            m_IsSuperShooting = true;
            QueueEvent(m_OnStartSuperShoot);
        }

        /// <summary>
        /// Marks the end of a super weapon shooting session.
        /// </summary>
        protected virtual void EndSuperShoot()
        {
            if (!m_IsSuperShooting)
            {
                return;
            }

            m_IsSuperShooting = false;
            QueueEvent(m_OnEndSuperShoot);
        }

        /// <summary>
        /// Checks whether the active shooting session has completely ended.
        /// </summary>
        protected virtual void HandleShootSessionEnd()
        {
            if (!m_IsShooting || m_WeaponChangeDepth > 0)
                return;

            // No input gate here: a semi-auto/melee attack can finish while
            // the trigger stays held, or even be interrupted by a combo.
            if (m_IsDead ||
                m_ShootingWeapon == null ||
                CurrentWeapon != m_ShootingWeapon ||
                !m_ShootingWeapon.isActiveAndEnabled ||
                m_ShootingWeapon.WeaponState == null ||
                !IsAttackState(m_ShootingWeapon.WeaponState.CurrentState))
            {
                EndShoot();
            }
        }

        private void EndShootForWeapon(Weapon weapon)
        {
            if (m_IsShooting && IsSameWeaponGroup(m_ShootingWeapon, weapon))
                EndShoot();
        }

        /// <summary>
        /// Gets input and triggers methods based on what's been pressed.
        /// The super weapon is selected when the shoot button is initially
        /// pressed and remains selected for the duration of that attack.
        /// </summary>
        protected override void HandleInput()
        {
            if (_inputManager == null)
                return;

            // An input lock should prevent new attacks, not swallow the
            // release of a previously pressed attack input.
            bool releaseRequested =
                _inputManager.ShootButton.State.CurrentState == MMInput.ButtonStates.ButtonUp ||
                _inputManager.ShootAxis == MMInput.ButtonStates.ButtonUp;

            if (releaseRequested && CurrentWeapon != null &&
                IsShootInputReleased())
            {
                Weapon releasedWeapon = CurrentWeapon;

                ShootStop();

                if (releasedWeapon != null)
                    releasedWeapon.WeaponInputReleased();
            }

            if (!AbilityAuthorized || m_IsDead ||
                _condition == null ||
                _condition.CurrentState != CharacterStates.CharacterConditions.Normal)
            {
                return;
            }

            bool shootButtonDown =
                (_inputManager.ShootButton.State.CurrentState ==
                    MMInput.ButtonStates.ButtonDown);

            bool shootAxisDown =
                (_inputManager.ShootAxis ==
                    MMInput.ButtonStates.ButtonDown);

            bool shootButtonPressed =
                (_inputManager.ShootButton.State.CurrentState ==
                    MMInput.ButtonStates.ButtonPressed);

            bool shootAxisPressed =
                (_inputManager.ShootAxis ==
                    MMInput.ButtonStates.ButtonPressed);

            bool superInput = m_GameInputManager ?
                (m_GameInputManager.SuperButton.State.CurrentState ==
                    MMInput.ButtonStates.ButtonDown ||
                    m_GameInputManager.SuperButton.State.CurrentState ==
                    MMInput.ButtonStates.ButtonPressed) : false;

            // ---------------------------------------------------------
            // Weapon selection
            // ---------------------------------------------------------

            // A new ShootButton press decides whether the super or
            // normal weapon performs this attack.
            if (shootButtonDown)
            {
                if (superInput && SuperWeaponAllowed &&
                    (CurrentSuperWeapon != null))
                {
                    EquipSuperWeapon();
                }
                else
                {
                    EquipNonSuperWeapon();
                }
            }
            else if (shootAxisDown)
            {
                // ShootAxis continues to use the normal weapon.
                EquipNonSuperWeapon();
            }

            if (CurrentWeapon == null)
            {
                return;
            }

            // ---------------------------------------------------------
            // Original CharacterHandleWeapon input behaviour
            // ---------------------------------------------------------

            if (ForceAlwaysShoot)
            {
                ShootStart();
            }

            if (CurrentWeapon != null && CurrentWeapon.InputAuthorized &&
                (shootButtonDown || shootAxisDown))
            {
                ShootStart();
            }

            bool buttonPressed =
                shootButtonPressed ||
                shootAxisPressed;

            if (CurrentWeapon != null && CurrentWeapon.InputAuthorized
                && ContinuousPress
                && (CurrentWeapon.TriggerMode ==
                    Weapon.TriggerModes.Auto)
                && buttonPressed)
            {
                ShootStart();
            }

            if (CurrentWeapon != null && CurrentWeapon.InputAuthorized
                && ContinuousPress
                && CurrentWeapon.IsAutoComboWeapon
                && buttonPressed)
            {
                ShootStart();
            }

            if (_inputManager.ReloadButton.State.CurrentState ==
                MMInput.ButtonStates.ButtonDown)
            {
                Reload();
            }

            if ((CurrentWeapon != null)
                && (CurrentWeapon.WeaponState != null)
                && (CurrentWeapon.WeaponState.CurrentState ==
                    Weapon.WeaponStates.WeaponDelayBetweenUses)
                && (_inputManager.ShootAxis ==
                    MMInput.ButtonStates.Off)
                && (_inputManager.ShootButton.State.CurrentState ==
                    MMInput.ButtonStates.Off)
                && IsShootInputReleased())
            {
                CurrentWeapon.WeaponInputStop();
            }

            if (CurrentWeapon != null && CurrentWeapon.InputAuthorized
                && UseSecondaryAxisThresholdToShoot
                && (_inputManager.SecondaryMovement.magnitude >
                    _inputManager.Threshold.magnitude))
            {
                ShootStart();
            }
        }

        /// <summary>
        /// Returns true if any configured input is currently requesting
        /// the weapon to shoot.
        /// </summary>
        protected virtual bool IsShootInputActive()
        {
            if (ForceAlwaysShoot)
            {
                return true;
            }

            if (_inputManager == null)
            {
                return false;
            }

            bool buttonActive =
                (_inputManager.ShootButton.State.CurrentState ==
                    MMInput.ButtonStates.ButtonDown)
                ||
                (_inputManager.ShootButton.State.CurrentState ==
                    MMInput.ButtonStates.ButtonPressed);

            bool axisActive =
                (_inputManager.ShootAxis ==
                    MMInput.ButtonStates.ButtonDown)
                ||
                (_inputManager.ShootAxis ==
                    MMInput.ButtonStates.ButtonPressed);

            bool secondaryAxisActive =
                UseSecondaryAxisThresholdToShoot
                && (_inputManager.SecondaryMovement.magnitude >
                    _inputManager.Threshold.magnitude);

            return buttonActive
                || axisActive
                || secondaryAxisActive;
        }

        /// <summary>
        /// Returns true once no shooting input is active.
        /// </summary>
        protected virtual bool IsShootInputReleased()
        {
            return !IsShootInputActive();
        }

        /// <summary>
        /// Switches CurrentWeapon to the super weapon.
        /// </summary>
        public virtual void EquipSuperWeapon()
        {
            if (!SuperWeaponAllowed)
            {
                return;
            }

            if (CurrentSuperWeapon == null)
            {
                return;
            }

            EquipRuntimeWeapon(CurrentSuperWeapon);
        }

        /// <summary>
        /// Switches CurrentWeapon back to the normal weapon.
        /// </summary>
        public virtual void EquipNonSuperWeapon()
        {
            if (CurrentNonSuperWeapon == null)
            {
                return;
            }

            EquipRuntimeWeapon(CurrentNonSuperWeapon);
        }

        /// <summary>
        /// Switches between already-instantiated weapons without
        /// destroying them.
        /// </summary>
        protected virtual void EquipRuntimeWeapon(Weapon weapon)
        {
            BeginWeaponChange();

            try
            {
                if (weapon == null)
                {
                    return;
                }

                if (CurrentWeapon == weapon)
                {
                    return;
                }

                Weapon previousWeapon = CurrentWeapon;

                // If we're switching weapon in the middle of an active
                // shooting session, that session is now over.
                EndShootForWeapon(previousWeapon);

                if (previousWeapon != null)
                {
                    previousWeapon.TurnWeaponOff();

                    if (_weaponAim != null)
                    {
                        _weaponAim.RemoveReticle();
                    }

                    if (previousWeapon.gameObject != weapon.gameObject)
                        previousWeapon.gameObject.SetActive(false);
                }

                CurrentWeapon = weapon;

                if (!CurrentWeapon.gameObject.activeSelf)
                {
                    CurrentWeapon.gameObject.SetActive(true);
                }

                RefreshEquippedWeaponReferences();

                OnWeaponChange?.Invoke();
            }
            finally
            {
                EndWeaponChange();
            }
        }

        private void RefreshEquippedWeaponReferences()
        {
            if (CurrentWeapon == null)
                return;

            _weaponAim =
                CurrentWeapon.gameObject.MMGetComponentNoAlloc<WeaponAim>();

            HandleWeaponAim();
            HandleWeaponIK();

            HandleWeaponModel(
                CurrentWeapon,
                CurrentWeapon.WeaponID,
                false,
                CurrentWeapon);

            InitializeAnimatorParameters();
        }

        /// <summary>
        /// Changes the super weapon using the weapon's own
        /// WeaponName as its ID.
        /// </summary>
        public virtual void ChangeSuperWeapon(Weapon newWeapon)
        {
            ChangeSuperWeapon(
                newWeapon,
                newWeapon != null
                    ? newWeapon.WeaponName
                    : string.Empty,
                false);
        }

        /// <summary>
        /// Changes the character's super weapon while preserving
        /// the normal weapon.
        /// </summary>
        public virtual void ChangeSuperWeapon(
            Weapon newWeapon,
            string weaponID,
            bool combo = false)
        {
            BeginWeaponChange();

            try
            {
                // Changing the currently active super weapon ends its
                // existing shooting session.
                EndShootForWeapon(CurrentSuperWeapon);

                // Combo changes should operate on the currently
                // equipped super weapon.
                if (combo)
                {
                    bool superWasEquipped =
                        IsSuperWeapon(CurrentWeapon);

                    Weapon previouslyEquippedWeapon = CurrentWeapon;

                    CurrentWeapon = CurrentSuperWeapon;

                    base.ChangeWeapon(
                        newWeapon,
                        weaponID,
                        true);

                    CurrentSuperWeapon = CurrentWeapon;

                    if (!superWasEquipped)
                    {
                        CurrentWeapon = previouslyEquippedWeapon;
                        RefreshEquippedWeaponReferences();
                    }

                    return;
                }

                bool wasSuperWeaponEquipped =
                    IsSuperWeapon(CurrentWeapon);

                Weapon normalWeapon = CurrentNonSuperWeapon;

                CurrentWeapon = CurrentSuperWeapon;

                if ((CurrentWeapon != null)
                    && !CurrentWeapon.gameObject.activeSelf)
                {
                    CurrentWeapon.gameObject.SetActive(true);
                }

                base.ChangeWeapon(
                    newWeapon,
                    weaponID,
                    false);

                CurrentSuperWeapon = CurrentWeapon;

                if (wasSuperWeaponEquipped)
                {
                    if (CurrentSuperWeapon != null)
                    {
                        EquipRuntimeWeapon(CurrentSuperWeapon);
                    }
                    else if (normalWeapon != null)
                    {
                        EquipRuntimeWeapon(normalWeapon);
                    }
                }
                else
                {
                    if (CurrentSuperWeapon != null)
                    {
                        CurrentSuperWeapon.TurnWeaponOff();
                        CurrentSuperWeapon.gameObject.SetActive(false);
                    }

                    CurrentWeapon = null;

                    if (normalWeapon != null)
                    {
                        EquipRuntimeWeapon(normalWeapon);
                    }
                }
            }
            finally
            {
                EndWeaponChange();
            }
        }

        /// <summary>
        /// Changes the NORMAL weapon while preserving the super weapon.
        ///
        /// This is important for PickableWeapon and other systems that
        /// use CharacterHandleWeapon.ChangeWeapon().
        /// </summary>
        public override void ChangeWeapon(
            Weapon newWeapon,
            string weaponID,
            bool combo = false)
        {
            BeginWeaponChange();

            try
            {
                // TDE calls this same virtual method when advancing a combo.
                // Use the owning group, not just the normal slot, for super
                // melee combos.
                if (combo && (IsSuperWeapon(newWeapon) ||
                              (IsSuperWeapon(CurrentWeapon) &&
                               !IsSameWeaponGroup(newWeapon, CurrentNonSuperWeapon))))
                {
                    ChangeSuperWeapon(newWeapon, weaponID, true);
                    return;
                }

                EndShootForWeapon(CurrentNonSuperWeapon);

                // Combo weapons should retain the original TDE behaviour. When
                // updating an inactive normal combo, restore the equipped super.
                if (combo)
                {
                    Weapon previouslyEquippedWeapon = CurrentWeapon;
                    bool superWasEquippedForCombo = IsSuperWeapon(previouslyEquippedWeapon);

                    if (superWasEquippedForCombo)
                        CurrentWeapon = CurrentNonSuperWeapon;

                    base.ChangeWeapon(
                        newWeapon,
                        weaponID,
                        true);

                    CurrentNonSuperWeapon = CurrentWeapon;

                    if (superWasEquippedForCombo)
                    {
                        CurrentWeapon = previouslyEquippedWeapon;
                        RefreshEquippedWeaponReferences();
                    }

                    return;
                }

                bool superWasEquipped =
                    IsSuperWeapon(CurrentWeapon);

                Weapon superWeapon = CurrentSuperWeapon;

                // Temporarily make the normal weapon the weapon managed
                // by the base ChangeWeapon implementation.
                CurrentWeapon = CurrentNonSuperWeapon;

                if ((CurrentWeapon != null)
                    && !CurrentWeapon.gameObject.activeSelf)
                {
                    CurrentWeapon.gameObject.SetActive(true);
                }

                base.ChangeWeapon(
                    newWeapon,
                    weaponID,
                    false);

                CurrentNonSuperWeapon = CurrentWeapon;

                // If the super weapon was being used, restore it.
                if (superWasEquipped &&
                    (superWeapon != null))
                {
                    EquipRuntimeWeapon(superWeapon);
                }
            }
            finally
            {
                EndWeaponChange();
            }
        }

        /// <summary>
        /// Cleans up both weapon instances when the character dies.
        /// </summary>
        protected override void OnDeath()
        {
            m_IsDead = true;

            // Death always terminates the current session, even if an
            // interrupted melee weapon never has another update.
            EndShoot();

            StopAbilityUsedSfx();
            base.ShootStop();

            if (CurrentSuperWeapon != null)
                CurrentSuperWeapon.TurnWeaponOff();

            StopObservingWeapon();

            // Preserve both runtime weapons for the existing respawn flow.
        }
    }
}