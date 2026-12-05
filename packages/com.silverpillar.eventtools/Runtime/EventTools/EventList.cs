using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.EventTools
{
    public class EventList : MonoBehaviour
    {
        [Serializable]
        private class EventData
        {
            public UnityEvent Event;
        }

        [Title("Data")]
        [SerializeField] private List<EventData> m_Events;

        [Title("Debug")]
        [SerializeField] private bool m_LogWarningsIfTryToSelectOutOfBounds;

        private EventData m_CurrentData;

        public void SelectCurrent(int index)
        {
            if (m_Events == null || m_Events.Count == 0)
            {
                if (m_LogWarningsIfTryToSelectOutOfBounds)
                {
                    Debug.LogWarning($"[{nameof(EventList)}] Cannot select index {index} on '{name}': Events list is null or empty.", this);
                }

                return;
            }
            else if (index >= m_Events.Count)
            {
                if (m_LogWarningsIfTryToSelectOutOfBounds)
                {
                    Debug.LogWarning($"[{nameof(EventList)}] Cannot select index {index} on '{name}': Index is out of bounds (Events count: {m_Events.Count}).", this);
                }

                return;
            }
            else if (index < 0)
            {
                if (m_LogWarningsIfTryToSelectOutOfBounds)
                {
                    Debug.LogWarning($"[{nameof(EventList)}] Cannot select index {index} on '{name}': Index cannot be negative.", this);
                }

                return;
            }

            m_CurrentData = m_Events[index];
        }

        public void TriggerCurrent()
        {
            m_CurrentData?.Event?.Invoke();
        }
    }
}
