using Sirenix.OdinInspector;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace SilverPillar.Minimap
{
    public enum MinimapOrientation
    {
        NorthUp = 0,
        FocusUp = 1,
        [Obsolete("Use FocusUp instead.")]
        PlayerUp = FocusUp
    }
    public enum MinimapClipShape
    {
        Rectangle,
        Circle
    }
    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MinimapView : MonoBehaviour, IDragHandler, IScrollHandler
    {
        [Title("Style")]
        [SerializeField]
        private MinimapStyle m_Style;
        [Tooltip("Optional nested Canvas isolates the geometry from frequently moving marker UI. Profile on target hardware.")]
        [SerializeField]
        private bool m_IsolateGeometryCanvas;
        [SerializeField, Min(0)]
        private float m_EdgePadding = 4;
        [Header("North indicator")]
        [SerializeField]
        private bool m_ShowNorthIndicator = true;
        [SerializeField, ShowIf(nameof(m_ShowNorthIndicator))]
        private RectTransform m_NorthIndicator;

        [Title("View")]
        [SerializeField]
        private RectTransform m_Viewport;
        [SerializeField]
        private MinimapClipShape m_ClipShape = MinimapClipShape.Circle;
        [SerializeField]
        private MinimapOrientation m_Orientation;

        [Title("Follow Focus")]
        [SerializeField, FormerlySerializedAs("m_FollowPlayer")]
        private bool m_FollowFocus = true;
        [SerializeField, FormerlySerializedAs("m_FollowPlayerFloor")]
        private bool m_FollowFocusFloor = true;
        [SerializeField]
        private bool m_FitFloorWhenNotFollowing = true;

        [Title("Resolution")]
        [SerializeField, Min(0.01f)]
        private float m_PixelsPerWorldUnit = 8;
        [SerializeField, Range(256, 60000)]
        private int m_ChunkVertexBudget = 8192;

        [Title("Zoom")]
        [SerializeField, Min(0.01f)]
        private float m_Zoom = 1;
        [SerializeField, Min(0.001f)]
        private float m_MinZoom = 0.1f;
        [SerializeField, Min(0.01f)]
        private float m_MaxZoom = 8;
        [SerializeField]
        private bool m_AllowPanAndZoom;

        private RectTransform m_MapRoot, m_MarkerRoot;
        private RectTransform m_FocusRect;
        private Image m_FocusImage;
        private MinimapPlayerGraphic m_FocusArrow;
        private Vector2 m_FocusSize = new Vector2(22, 26);
        private MinimapRenderer m_Renderer;
        private MinimapMarkerSystem m_Markers;
        private MinimapStyle m_DefaultStyle;
        private Texture2D m_MaskTexture;
        private Sprite m_MaskSprite;
        private MinimapController m_BoundController;
        private Vector2 m_Center;
        private int m_Floor;
        private bool m_Built, m_FitPending;
        private bool m_Visible = true;
        private CanvasGroup m_VisibilityGroup;
        private float m_Angle;
        private float Scale => Mathf.Max(0.0001f, m_PixelsPerWorldUnit * m_Zoom);
        public int DisplayedFloorID => m_Floor;
        public float MapAngle => m_Angle;
        public float Zoom => m_Zoom;
        public Vector2 Center => m_Center;
        public event Action<int> DisplayedFloorChanged;
        public MinimapController Controller => m_BoundController;

        public void SetStyle(MinimapStyle style)
        {
            m_Style = style;
            RefreshFocusAppearance();

            if (m_Built)
            {
                m_Renderer.Dispose();
                BuildFloor();
            }
        }

        public void SetOrientation(MinimapOrientation orientation)
        {
            m_Orientation = orientation;
        }

        public void SetFollowFocus(bool follow)
        {
            m_FollowFocus = follow;
        }

        public void SetFollowFocusFloor(bool follow)
        {
            m_FollowFocusFloor = follow;
            if (follow && m_BoundController != null)
            {
                SelectFloor(m_BoundController.FocusFloorID);
            }
        }

        [Obsolete("Use SetFollowFocus instead.")]
        public void SetFollowPlayer(bool follow) => SetFollowFocus(follow);

        [Obsolete("Use SetFollowFocusFloor instead.")]
        public void SetFollowPlayerFloor(bool follow) => SetFollowFocusFloor(follow);

        public void SetCenter(Vector2 worldXZ)
        {
            m_Center = worldXZ;
            m_FollowFocus = false;
        }

        public void SetZoom(float zoom)
        {
            m_Zoom = Mathf.Clamp(zoom, Mathf.Max(0.001f, m_MinZoom), Mathf.Max(m_MinZoom, m_MaxZoom));
        }

        public void ZoomBy(float multiplier)
        {
            if (multiplier > 0)
            {
                SetZoom(m_Zoom * multiplier);
            }
        }

        // Hide without discarding cached floor meshes or marker pool.
        public void SetVisible(bool visible)
        {
            m_Visible = visible;
            if (m_VisibilityGroup == null)
            {
                m_VisibilityGroup = GetComponent<CanvasGroup>();
                if (m_VisibilityGroup == null)
                {
                    m_VisibilityGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }
            m_VisibilityGroup.alpha = visible ? 1 : 0;
            m_VisibilityGroup.interactable = visible;
            m_VisibilityGroup.blocksRaycasts = visible;
            if (m_Viewport != null && m_Viewport.gameObject != gameObject)
            {
                m_Viewport.gameObject.SetActive(visible);
            }
            if (visible)
            {
                m_Markers?.Invalidate();
            }
        }

        public void SetDisplayedFloor(int floor)
        {
            if (m_BoundController == null || !m_BoundController.TryGetFloorBounds(floor, out _))
            {
                return;
            }
            m_FollowFocusFloor = false;
            SelectFloor(floor);
        }

        public void NextFloor() => StepFloor(1);
        public void PreviousFloor() => StepFloor(-1);
        private void StepFloor(int step)
        {
            if (m_BoundController == null)
            {
                return;
            }
            var floors = m_BoundController.FloorIDs;
            for (int i = 0; i < floors.Count; i++)
            {
                if (floors[i] == m_Floor)
                {
                    int next = i + step;
                    if (next >= 0 && next < floors.Count)
                    {
                        SetDisplayedFloor(floors[next]);
                    }
                    return;
                }
            }
        }

        public void FitFloor()
        {
            m_FollowFocus = false;
            FitFloorInternal();
        }

        private void FitFloorInternal()
        {
            if (m_BoundController == null || !m_BoundController.TryGetFloorBounds(m_Floor, out var bounds))
            {
                return;
            }
            m_Center = bounds.center;
            var size = m_Viewport.rect.size;
            if (size.x <= 1 || size.y <= 1)
            {
                m_FitPending = true;
                return;
            }
            m_FitPending = false;
            float a = GetAngle() * Mathf.Deg2Rad;
            float w = Mathf.Abs(Mathf.Cos(a)) * bounds.width + Mathf.Abs(Mathf.Sin(a)) * bounds.height;
            float h = Mathf.Abs(Mathf.Sin(a)) * bounds.width + Mathf.Abs(Mathf.Cos(a)) * bounds.height;
            if (m_ClipShape == MinimapClipShape.Circle)
            {
                float ratio = Mathf.Sqrt(2);
                w *= ratio;
                h *= ratio;
            }
            float padding = 2 * m_EdgePadding;
            SetZoom(Mathf.Min(Mathf.Max(1, size.x - padding) / Mathf.Max(0.01f, w), Mathf.Max(1, size.y - padding) / Mathf.Max(0.01f,
                h)) / m_PixelsPerWorldUnit);
        }

        public Vector2 WorldToViewport(Vector3 world)
            => MinimapCoordinates.Rotate(MinimapCoordinates.Project(world) - m_Center, m_Angle) * Scale;
        public Vector2 ViewportToWorld(Vector2 viewport)
            => m_Center + MinimapCoordinates.Rotate(viewport / Scale, -m_Angle);
        internal bool TryConstrainMarker(ref Vector2 p, Vector2 size, bool clamp)
        {
            Vector2 half = m_Viewport.rect.size * 0.5f;
            // A conservative radius works for rotated icons too.
            float margin = m_EdgePadding + size.magnitude * 0.5f;
            half = Vector2.Max(Vector2.one, half - Vector2.one * margin);
            if (m_ClipShape == MinimapClipShape.Circle)
            {
                float normalized = Mathf.Sqrt(p.x * p.x / (half.x * half.x) + p.y * p.y / (half.y * half.y));
                if (normalized <= 1)
                {
                    return true;
                }
                if (!clamp)
                {
                    return false;
                }
                p /= normalized;
                return true;
            }
            if (Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y)
            {
                return true;
            }
            if (!clamp)
            {
                return false;
            }
            float scale = Mathf.Max(Mathf.Abs(p.x) / half.x, Mathf.Abs(p.y) / half.y);
            p /= scale;
            return true;
        }

        private void OnEnable()
        {
            if (Application.isPlaying)
            {
                MinimapController.ActiveControllerChanged += Bind;
                Bind(MinimapController.ActiveController);
            }
        }

        private void OnDisable()
        {
            MinimapController.ActiveControllerChanged -= Bind;
            Unbind();
        }

        private void Bind(MinimapController controller)
        {
            if (ReferenceEquals(m_BoundController, controller) && m_Renderer != null)
            {
                return;
            }
            Unbind();

            if (controller == null)
            {
                return;
            }
            EnsureHierarchy();
            m_BoundController = controller;
            m_Markers = new MinimapMarkerSystem(m_MarkerRoot, controller);
            m_Renderer = new MinimapRenderer();

            controller.LayoutChanged.AddListener(LayoutChanged);
            controller.RoomChanged.AddListener(RoomChanged);
            controller.DoorChanged.AddListener(DoorChanged);
            controller.ExplorationReset.AddListener(ResetExploration);
            controller.FocusFloorChanged.AddListener(FocusFloorChanged);
            controller.FocusChanged.AddListener(FocusChanged);
            controller.FocusAppearanceChanged.AddListener(RefreshFocusAppearance);

            RefreshFocusAppearance();
            LayoutChanged();

            if (!m_Visible)
            {
                SetVisible(false);
            }
        }

        private void Unbind()
        {
            if (m_BoundController != null)
            {
                m_BoundController.LayoutChanged.RemoveListener(LayoutChanged);
                m_BoundController.RoomChanged.RemoveListener(RoomChanged);
                m_BoundController.DoorChanged.RemoveListener(DoorChanged);
                m_BoundController.ExplorationReset.RemoveListener(ResetExploration);
                m_BoundController.FocusFloorChanged.RemoveListener(FocusFloorChanged);
                m_BoundController.FocusChanged.RemoveListener(FocusChanged);
                m_BoundController.FocusAppearanceChanged.RemoveListener(RefreshFocusAppearance);
            }
            m_Renderer?.Dispose();
            m_Renderer = null;
            m_Markers?.Dispose();
            m_Markers = null;
            if (m_FocusRect != null)
            {
                m_FocusRect.gameObject.SetActive(false);
            }
            if (m_NorthIndicator != null)
            {
                m_NorthIndicator.gameObject.SetActive(false);
            }
            m_BoundController = null;
            m_Built = false;
            m_FitPending = false;
        }

        private void LayoutChanged()
        {
            m_Markers?.Invalidate();
            m_Renderer.Dispose();
            m_FitPending = false;
            if (!m_BoundController.HasLayout)
            {
                m_Built = false;
                return;
            }
            if (m_FollowFocusFloor || !m_BoundController.TryGetFloorBounds(m_Floor, out _))
            {
                m_Floor = m_BoundController.FocusFloorID;
            }
            BuildFloor();
            if (!m_FollowFocus && m_FitFloorWhenNotFollowing)
            {
                FitFloor();
            }
            else if (m_BoundController.TryGetFloorBounds(m_Floor, out var bounds))
            {
                m_Center = bounds.center;
            }
            DisplayedFloorChanged?.Invoke(m_Floor);
        }

        private void SelectFloor(int floor)
        {
            if (m_BoundController == null || !m_BoundController.TryGetFloorBounds(floor, out var bounds) || m_Built && m_Floor == floor)
            {
                return;
            }
            m_Floor = floor;
            m_FitPending = false;
            BuildFloor();
            if ((!m_FollowFocus || floor != m_BoundController.FocusFloorID) && m_FitFloorWhenNotFollowing)
            {
                FitFloorInternal();
            }
            else
            {
                m_Center = bounds.center;
            }
            DisplayedFloorChanged?.Invoke(floor);
        }

        private void FocusFloorChanged(int floor)
        {
            if (m_FollowFocusFloor)
            {
                SelectFloor(floor);
            }
        }

        private void FocusChanged(Transform focus)
        {
            RefreshFocusAppearance();
            if (focus == null && m_FocusRect != null)
            {
                m_FocusRect.gameObject.SetActive(false);
            }
        }

        private void RefreshFocusAppearance()
        {
            if (m_FocusRect == null || m_BoundController == null)
            {
                return;
            }
            var definition = m_BoundController.FocusDefinition;
            Sprite icon = definition != null ? definition.Icon : null;
            Color color = definition != null ? definition.Color : Color.white;
            m_FocusSize = definition != null ? definition.Size : new Vector2(22, 26);
            m_FocusRect.sizeDelta = m_FocusSize;
            m_FocusImage.sprite = icon;
            m_FocusImage.color = color;
            m_FocusArrow.color = color;
            m_FocusImage.gameObject.SetActive(icon != null);
            m_FocusArrow.gameObject.SetActive(icon == null);
        }

        private void RoomChanged(int id) => m_Renderer?.DirtyRoom(id);
        private void DoorChanged(int id) => m_Renderer?.DirtyDoor(id);
        private void ResetExploration() => m_Renderer?.DirtyAll();
        private MinimapStyle Style
        {
            get
            {
                if (m_Style != null)
                {
                    return m_Style;
                }
                if (m_DefaultStyle == null)
                {
                    m_DefaultStyle = ScriptableObject.CreateInstance<MinimapStyle>();
                    m_DefaultStyle.hideFlags = HideFlags.HideAndDontSave;
                }
                return m_DefaultStyle;
            }
        }

        private void BuildFloor()
        {
            if (m_Renderer == null || m_BoundController == null)
            {
                return;
            }
            m_Renderer.Build(m_MapRoot, m_BoundController, Style, m_Floor, Mathf.Clamp(m_ChunkVertexBudget, 256, 60000));
            m_Built = true;
        }

        private float GetAngle() => m_Orientation == MinimapOrientation.FocusUp && m_BoundController != null && m_BoundController.Focus != null ?
            m_BoundController.Focus.eulerAngles.y : 0;
        private void LateUpdate()
        {
            if (!m_Visible)
            {
                return;
            }
            if (!m_Built || m_BoundController == null || !m_BoundController.HasLayout)
            {
                if (m_FocusRect != null)
                {
                    m_FocusRect.gameObject.SetActive(false);
                }
                if (m_NorthIndicator != null)
                {
                    m_NorthIndicator.gameObject.SetActive(false);
                }
                m_Markers?.Tick(this);
                return;
            }
            if (m_FitPending)
            {
                FitFloorInternal();
            }
            Transform focus = m_BoundController.Focus;
            bool focusOnFloor = focus != null && m_Floor == m_BoundController.FocusFloorID;
            if (m_FollowFocus && focusOnFloor)
            {
                m_Center = MinimapCoordinates.Project(focus.position);
            }
            m_Angle = GetAngle();
            Quaternion rotation = Quaternion.Euler(0, 0, m_Angle);
            Vector3 scale = new Vector3(Scale, Scale, 1);
            Vector2 translation = MinimapCoordinates.Rotate(m_BoundController.MapOrigin - m_Center, m_Angle) * Scale;
            if (m_MapRoot.localRotation != rotation)
            {
                m_MapRoot.localRotation = rotation;
            }
            if (m_MapRoot.localScale != scale)
            {
                m_MapRoot.localScale = scale;
            }
            if (m_MapRoot.anchoredPosition != translation)
            {
                m_MapRoot.anchoredPosition = translation;
            }
            m_Markers.Tick(this);
            Vector2 pos = focusOnFloor ? WorldToViewport(focus.position) : Vector2.zero;
            bool visible = focusOnFloor && TryConstrainMarker(ref pos, m_FocusSize, true);
            if (m_FocusRect.gameObject.activeSelf != visible)
            {
                m_FocusRect.gameObject.SetActive(visible);
            }
            if (visible)
            {
                if (m_FocusRect.anchoredPosition != pos)
                {
                    m_FocusRect.anchoredPosition = pos;
                }
                Quaternion focusRotation = Quaternion.Euler(0, 0, m_Angle - focus.eulerAngles.y);
                if (m_FocusRect.localRotation != focusRotation)
                {
                    m_FocusRect.localRotation = focusRotation;
                }
            }
            if (m_NorthIndicator != null)
            {
                if (m_NorthIndicator.gameObject.activeSelf != m_ShowNorthIndicator)
                {
                    m_NorthIndicator.gameObject.SetActive(m_ShowNorthIndicator);
                }
                Vector2 north = MinimapCoordinates.Rotate(Vector2.up, m_Angle) * 100000;
                TryConstrainMarker(ref north, m_NorthIndicator.rect.size, true);
                m_NorthIndicator.anchoredPosition = north;
            }
        }

        public void OnDrag(PointerEventData e)
        {
            if (!m_Visible || !m_AllowPanAndZoom || m_Viewport == null)
            {
                return;
            }
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Viewport, e.position, e.pressEventCamera, out var current)
                &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Viewport, e.position - e.delta, e.pressEventCamera,
                out var previous))
            {
                m_FollowFocus = false;
                m_Center -= MinimapCoordinates.Rotate((current - previous) / Scale, -m_Angle);
            }
        }

        public void OnScroll(PointerEventData e)
        {
            if (!m_Visible || !m_AllowPanAndZoom)
            {
                return;
            }
            ZoomBy(Mathf.Exp(e.scrollDelta.y * 0.12f));
        }

        private void EnsureHierarchy()
        {
            if (m_Viewport == null)
            {
                m_Viewport = MinimapRenderer.NewRect("Minimap viewport", transform);
                m_Viewport.anchorMin = Vector2.zero;
                m_Viewport.anchorMax = Vector2.one;
                m_Viewport.offsetMin = m_Viewport.offsetMax = Vector2.zero;
            }
            if (m_MapRoot != null)
            {
                return;
            }
            m_Viewport.pivot = new Vector2(0.5f, 0.5f);
            var image = m_Viewport.GetComponent<Image>();
            if (image == null)
            {
                image = m_Viewport.gameObject.AddComponent<Image>();
            }
            image.raycastTarget = m_AllowPanAndZoom;
            if (m_ClipShape == MinimapClipShape.Circle)
            {
                var mask = m_Viewport.GetComponent<Mask>();
                if (mask == null)
                {
                    mask = m_Viewport.gameObject.AddComponent<Mask>();
                }
                mask.showMaskGraphic = false;
                if (image.sprite == null)
                {
                    image.sprite = CreateCircleSprite();
                }
            }
            else
            {
                if (m_Viewport.GetComponent<RectMask2D>() == null)
                {
                    m_Viewport.gameObject.AddComponent<RectMask2D>();
                }
                // Transparent image provides a drag surface.
                image.color = new Color(1, 1, 1, 0);
            }
            m_MapRoot = MinimapRenderer.NewRect("Map transform", m_Viewport);
            if (m_IsolateGeometryCanvas)
            {
                m_MapRoot.gameObject.AddComponent<Canvas>().overrideSorting = false;
            }
            m_MarkerRoot = MinimapRenderer.NewRect("Marker overlay", m_Viewport);
            m_FocusRect = MinimapRenderer.NewRect("Focus", m_Viewport);
            m_FocusRect.sizeDelta = m_FocusSize;
            var iconRect = CreateFocusGraphicRect("Icon");
            m_FocusImage = iconRect.gameObject.AddComponent<Image>();
            m_FocusImage.preserveAspect = true;
            m_FocusImage.raycastTarget = false;
            var arrowRect = CreateFocusGraphicRect("Default arrow");
            m_FocusArrow = arrowRect.gameObject.AddComponent<MinimapPlayerGraphic>();
            m_FocusArrow.raycastTarget = false;
            m_FocusRect.gameObject.SetActive(false);
            if (m_NorthIndicator == null && m_ShowNorthIndicator)
            {
                m_NorthIndicator = MinimapRenderer.NewRect("North", m_Viewport);
                m_NorthIndicator.sizeDelta = new Vector2(20, 18);
                var label = m_NorthIndicator.gameObject.AddComponent<Text>();
#if UNITY_2022_2_OR_NEWER
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                label.text = "N";
                label.alignment = TextAnchor.MiddleCenter;
                label.fontSize = 14;
                label.color = Color.white;
                label.raycastTarget = false;
            }
        }

        private RectTransform CreateFocusGraphicRect(string name)
        {
            var rect = MinimapRenderer.NewRect(name, m_FocusRect);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private Sprite CreateCircleSprite()
        {
            const int size = 128;
            m_MaskTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Minimap circle mask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f, dy = y + 0.5f - size * 0.5f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(dx * dx + dy * dy <= size * size * 0.25f ? 255 : 0));
                }
            }
            m_MaskTexture.SetPixels32(pixels);
            m_MaskTexture.Apply(false, false);
            m_MaskSprite = Sprite.Create(m_MaskTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            m_MaskTexture.Apply(false, true);
            return m_MaskSprite;
        }

        private void OnDestroy()
        {
            if (m_DefaultStyle != null)
            {
                MinimapRenderer.DestroyObject(m_DefaultStyle);
            }
            if (m_MaskSprite != null)
            {
                MinimapRenderer.DestroyObject(m_MaskSprite);
            }
            if (m_MaskTexture != null)
            {
                MinimapRenderer.DestroyObject(m_MaskTexture);
            }
        }
    }
}
