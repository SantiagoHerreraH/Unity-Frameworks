using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Core
{
    public class FloatToStringEvent : MonoBehaviour
    {
        [SerializeField]
        private UnityEvent<string> m_OnToString;

        public void ToString(float value)
        {
            m_OnToString?.Invoke(value.ToString());
        }
    }
}
