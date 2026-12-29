using System;
using UnityEngine;

namespace SilverPillar.DungeonRooms
{
    /// <summary>
    /// Optional procedural focus registration. The most recent explicit claim wins.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DungeonRoomFocus : MonoBehaviour
    {
        [SerializeField]
        private bool m_FocusThisOnEnable = true;

        public static DungeonRoomFocus Current { get; private set; }
        public static event Action<DungeonRoomFocus> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Changed = null;
        }

        private void OnEnable()
        {
            if (m_FocusThisOnEnable)
            {
                FocusThis();
            }
        }

        private void OnDisable()
        {
            if (ReferenceEquals(Current, this))
            {
                ClearFocus();
            }
        }

        public void FocusThis()
        {
            if (!isActiveAndEnabled || ReferenceEquals(Current, this))
            {
                return;
            }

            Current = this;
            Changed?.Invoke(this);
        }

        public static void ClearFocus()
        {
            if (ReferenceEquals(Current, null))
            {
                return;
            }

            Current = null;
            Changed?.Invoke(null);
        }
    }
}
