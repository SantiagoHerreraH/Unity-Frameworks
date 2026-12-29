using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

namespace SilverPillar.Optimization
{
    public class OptimizationBox : MonoBehaviour
    {
        [Title("Bounds")]
        [SerializeField, Min(0f), Tooltip("Size along the local X axis.")]
        private float m_Width;

        [SerializeField, Min(0f), Tooltip("Size along the local Z axis.")]
        private float m_Length;

        [SerializeField, Min(0f), Tooltip("Size along the local Y axis.")]
        private float m_Height;

        [Title("Checking")]
        [SerializeField, Min(0f)]
        [Tooltip("Seconds between checks, using unscaled time. Zero checks every frame.")]
        private float m_HowOftenToCheckBounds;

        [Title("Functions")]
        [SerializeField]
        private bool m_DeactivateChildrenIfFocusOutOfBounds = true;

        [SerializeField]
        private bool m_ActivateChildrenIfFocusInBounds = true;

        [Title("Events")]
        [SerializeField]
        [Tooltip("Invoked whenever an individual focus enters the bounds.")]
        private UnityEvent<GameObject> m_OnFocusEnter;

        [SerializeField]
        [Tooltip("Invoked whenever an individual focus leaves the bounds or is unregistered.")]
        private UnityEvent<GameObject> m_OnFocusExit;

        [SerializeField]
        [Tooltip("Invoked when the box transitions from having no focuses to having at least one.")]
        private UnityEvent<GameObject> m_OnFirstFocusInBounds;

        [SerializeField]
        [Tooltip("Invoked when the last focus leaves the bounds.")]
        private UnityEvent<GameObject> m_OnLastFocusOutOfBounds;

        [Title("Debug")]
        [SerializeField]
        private bool m_DrawGizmos = true;

        private double m_NextCheckTime;

        private HashSet<GameObject> m_FocusesInBounds =
            new HashSet<GameObject>();

        private HashSet<GameObject> m_PreviousFocusesInBounds =
            new HashSet<GameObject>();

        private List<GameObject> m_OrderedFocusesInBounds =
            new List<GameObject>();

        private List<GameObject> m_PreviousOrderedFocusesInBounds =
            new List<GameObject>();

        public int FocusCount => m_FocusesInBounds.Count;

        public bool HasFocusInBounds => FocusCount > 0;

        private void OnEnable()
        {
            m_NextCheckTime = double.NegativeInfinity;
        }

        private void Update()
        {
            double currentTime = Time.unscaledTimeAsDouble;

            if (currentTime < m_NextCheckTime)
            {
                return;
            }

            m_NextCheckTime = currentTime +
                Mathf.Max(0f, m_HowOftenToCheckBounds);

            UpdateFocusesInBounds();
            UpdateChildrenActivation();
            InvokeFocusEvents();
        }

        private void UpdateFocusesInBounds()
        {
            SwapFocusCollections();

            m_FocusesInBounds.Clear();
            m_OrderedFocusesInBounds.Clear();

            var focuses = OptimizationFocus.AllRegistered;
            int focusCount = focuses.Count;

            if (focusCount == 0)
            {
                return;
            }

            Matrix4x4 worldToLocal = transform.worldToLocalMatrix;
            Vector3 halfSize = GetLocalSize() * 0.5f;

            for (int i = 0; i < focusCount; i++)
            {
                OptimizationFocus focus = focuses[i];

                if (focus == null)
                {
                    continue;
                }

                Vector3 localPosition =
                    worldToLocal.MultiplyPoint3x4(
                        focus.transform.position);

                if (Mathf.Abs(localPosition.x) > halfSize.x ||
                    Mathf.Abs(localPosition.y) > halfSize.y ||
                    Mathf.Abs(localPosition.z) > halfSize.z)
                {
                    continue;
                }

                GameObject focusGameObject = focus.gameObject;

                if (m_FocusesInBounds.Add(focusGameObject))
                {
                    m_OrderedFocusesInBounds.Add(focusGameObject);
                }
            }
        }

        private void SwapFocusCollections()
        {
            HashSet<GameObject> temporarySet = m_PreviousFocusesInBounds;

            m_PreviousFocusesInBounds = m_FocusesInBounds;
            m_FocusesInBounds = temporarySet;

            List<GameObject> temporaryList = m_PreviousOrderedFocusesInBounds;

            m_PreviousOrderedFocusesInBounds = m_OrderedFocusesInBounds;
            m_OrderedFocusesInBounds = temporaryList;
        }

        private void InvokeFocusEvents()
        {
            bool previouslyHadFocus = m_PreviousFocusesInBounds.Count > 0;
            bool currentlyHasFocus = m_FocusesInBounds.Count > 0;

            int previousCount = m_PreviousOrderedFocusesInBounds.Count;
            int currentCount = m_OrderedFocusesInBounds.Count;

            // Process exiting focuses.
            for (int i = 0; i < previousCount; i++)
            {
                GameObject focus = m_PreviousOrderedFocusesInBounds[i];

                if (m_FocusesInBounds.Contains(focus))
                {
                    continue;
                }

                m_OnFocusExit?.Invoke(focus);

                if (!currentlyHasFocus && i == previousCount - 1)
                {
                    m_OnLastFocusOutOfBounds?.Invoke(focus);
                }
            }

            // Process entering focuses.
            for (int i = 0; i < currentCount; i++)
            {
                GameObject focus = m_OrderedFocusesInBounds[i];

                if (m_PreviousFocusesInBounds.Contains(focus))
                {
                    continue;
                }

                m_OnFocusEnter?.Invoke(focus);

                if (!previouslyHadFocus && i == 0)
                {
                    m_OnFirstFocusInBounds?.Invoke(focus);
                }
            }
        }

        private void UpdateChildrenActivation()
        {
            if (HasFocusInBounds)
            {
                if (m_ActivateChildrenIfFocusInBounds)
                {
                    SetChildrenActive(true);
                }
            }
            else if (m_DeactivateChildrenIfFocusOutOfBounds)
            {
                SetChildrenActive(false);
            }
        }

        private void SetChildrenActive(bool active)
        {
            Transform boxTransform = transform;

            for (int i = boxTransform.childCount - 1; i >= 0; i--)
            {
                if (i >= boxTransform.childCount)
                {
                    continue;
                }

                GameObject child = boxTransform.GetChild(i).gameObject;

                if (child.activeSelf != active)
                {
                    child.SetActive(active);
                }
            }
        }

        private Vector3 GetLocalSize()
        {
            return new Vector3(
                Mathf.Max(0f, m_Width),
                Mathf.Max(0f, m_Height),
                Mathf.Max(0f, m_Length));
        }

        private void OnDrawGizmos()
        {
            if (!m_DrawGizmos)
            {
                return;
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireCube(Vector3.zero, GetLocalSize());

            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}