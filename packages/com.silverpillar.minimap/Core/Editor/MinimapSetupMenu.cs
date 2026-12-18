using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SilverPillar.Minimap.Editor
{
    public static class MinimapSetupMenu
    {
        [MenuItem("GameObject/SilverPillar/Minimap/Create minimap", false, 30)]
        public static void CreateMinimap()
        {
            EnsureController();
            var view = CreateView(false);
            Selection.activeGameObject = view.gameObject;
        }

        [MenuItem("GameObject/SilverPillar/Minimap/Create fullscreen map", false, 31)]
        public static void CreateFullscreen()
        {
            EnsureController();
            var view = CreateView(true);
            Selection.activeGameObject = view.gameObject;
        }

        private static MinimapController EnsureController()
        {
            var controller = Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponentInParent<MinimapController>()
                : null;

            // Both views use the same singleton. Never create an extra controller because
            // the selected GameObject happens to be a Canvas or an existing view.
            if (controller == null)
            {
                controller = FindSceneComponent<MinimapController>(true);
            }

            if (controller == null)
            {
                var go = new GameObject("Minimap Controller");
                Undo.RegisterCreatedObjectUndo(go, "Create minimap controller");
                controller = Undo.AddComponent<MinimapController>(go);
            }

            return controller;
        }

        private static T FindSceneComponent<T>(bool includeInactive) where T : Component
        {
#if UNITY_2022_2_OR_NEWER
            return Object.FindFirstObjectByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude);
#else
            return Object.FindObjectOfType<T>(includeInactive);
#endif
        }

        private static MinimapView CreateView(bool fullscreen)
        {
            var canvas = Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponentInParent<Canvas>()
                : null;

            if (canvas == null)
            {
                canvas = FindSceneComponent<Canvas>(false);

                if (canvas == null)
                {
                    var go = new GameObject(
                        "Minimap Canvas",
                        typeof(RectTransform),
                        typeof(Canvas),
                        typeof(CanvasScaler),
                        typeof(GraphicRaycaster));

                    Undo.RegisterCreatedObjectUndo(go, "Create minimap canvas");
                    canvas = go.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                    var scaler = go.GetComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                }
            }

            var root = new GameObject(
                fullscreen ? "Fullscreen Map" : "Minimap",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));

            Undo.RegisterCreatedObjectUndo(root, "Create minimap view");
            Undo.SetTransformParent(root.transform, canvas.transform, "Parent minimap view");

            var rect = root.GetComponent<RectTransform>();
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            rect.localPosition = Vector3.zero;

            if (fullscreen)
            {
                rect.anchorMin = new Vector2(0.1f, 0.1f);
                rect.anchorMax = new Vector2(0.9f, 0.9f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            else
            {
                rect.anchorMin = rect.anchorMax = Vector2.one;
                rect.pivot = Vector2.one;
                rect.sizeDelta = new Vector2(260, 260);
                rect.anchoredPosition = new Vector2(-24, -24);
            }

            var background = root.GetComponent<Image>();
            background.color = new Color(0.025f, 0.035f, 0.055f, 0.9f);
            background.raycastTarget = fullscreen;

            var view = Undo.AddComponent<MinimapView>(root);
            var serialized = new SerializedObject(view);
            serialized.FindProperty("m_ClipShape").enumValueIndex = (int)MinimapClipShape.Rectangle;
            serialized.FindProperty("m_FollowFocus").boolValue = !fullscreen;
            serialized.FindProperty("m_FollowFocusFloor").boolValue = !fullscreen;
            serialized.FindProperty("m_AllowPanAndZoom").boolValue = fullscreen;
            serialized.FindProperty("m_ShowNorthIndicator").boolValue = !fullscreen;
            serialized.ApplyModifiedProperties();
            return view;
        }
    }
}
