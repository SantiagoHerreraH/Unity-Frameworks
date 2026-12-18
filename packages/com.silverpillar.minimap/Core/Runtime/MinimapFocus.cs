using UnityEngine;

namespace SilverPillar.Minimap
{
    [DisallowMultipleComponent]
    public class MinimapFocus : MonoBehaviour
    {
        [SerializeField]
        private bool m_FocusThisOnEnable = true;

        [SerializeField]
        private Sprite m_Icon;

        [SerializeField]
        private Color m_Color = UnityEngine.Color.white;

        [SerializeField]
        private Vector2 m_Size = new Vector2(18, 18);

        // Only the most recent explicit focus request survives initialization ordering.
        private static MinimapFocus s_PendingFocus;

        public Sprite Icon => m_Icon;
        public Color Color => m_Color;
        public Vector2 Size => Vector2.Max(Vector2.one, m_Size);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPendingFocus()
        {
            s_PendingFocus = null;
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
            if (s_PendingFocus == this)
            {
                s_PendingFocus = null;
            }

            var controller = MinimapController.ActiveController;
            if (controller != null && controller.Focus == transform)
            {
                controller.SetFocus(null);
            }
        }

        public void FocusThis()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            var controller = MinimapController.ActiveController;
            if (controller == null)
            {
                s_PendingFocus = this;
                return;
            }

            s_PendingFocus = null;
            controller.SetFocus(transform);
        }

        public void SetAppearance(Sprite icon, Color color, Vector2 size)
        {
            m_Icon = icon;
            m_Color = color;
            m_Size = Vector2.Max(Vector2.one, size);

            var controller = MinimapController.ActiveController;
            if (controller != null)
            {
                controller.NotifyFocusAppearanceChanged(this);
            }
        }

        internal static void ApplyPendingFocus(MinimapController controller)
        {
            MinimapFocus focus = s_PendingFocus;
            s_PendingFocus = null;

            if (focus != null && focus.isActiveAndEnabled)
            {
                controller.SetFocus(focus.transform);
            }
        }

        internal static void RememberFocus(MinimapFocus focus)
        {
            if (s_PendingFocus == null && focus != null && focus.isActiveAndEnabled)
            {
                s_PendingFocus = focus;
            }
        }

        private void OnValidate()
        {
            m_Size = Vector2.Max(Vector2.one, m_Size);
        }
    }
}
