using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Optimization
{
    public class OptimizationFocus : MonoBehaviour
    {
        private static readonly List<OptimizationFocus> s_AllRegistered =
            new List<OptimizationFocus>();

        public static IReadOnlyList<OptimizationFocus> AllRegistered => s_AllRegistered;

        public enum WhenToRegister
        {
            OnAwake,
            OnEnable
        }

        public enum WhenToUnregister
        {
            OnDestroy,
            OnDisable
        }

        [SerializeField]
        private WhenToRegister m_WhenToRegister;

        [SerializeField]
        private WhenToUnregister m_WhenToUnregister;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            s_AllRegistered.Clear();
        }

        private void Awake()
        {
            if (m_WhenToRegister == WhenToRegister.OnAwake)
            {
                Register();
            }
        }

        private void OnEnable()
        {
            // Restore registration if OnDisable previously removed this focus,
            // even when its initial registration was performed in Awake.
            if (m_WhenToRegister == WhenToRegister.OnEnable ||
                m_WhenToUnregister == WhenToUnregister.OnDisable)
            {
                Register();
            }
        }

        private void OnDisable()
        {
            if (m_WhenToUnregister == WhenToUnregister.OnDisable)
            {
                Unregister();
            }
        }

        private void OnDestroy()
        {
            // Always remove destroyed focuses, regardless of the configured policy.
            Unregister();
        }

        private void Register()
        {
            if (!s_AllRegistered.Contains(this))
            {
                s_AllRegistered.Add(this);
            }
        }

        private void Unregister()
        {
            s_AllRegistered.Remove(this);
        }
    }
}
