using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SilverPillar.Minimap.Editor
{
    public static class MinimapSetupMenu
    {
        [MenuItem("GameObject/SilverPillar/Minimap/Create minimap",false,30)]
        public static void CreateMinimap()
        {
            MinimapController controller=Selection.activeGameObject!=null?Selection.activeGameObject.GetComponentInParent<MinimapController>():null;
            if(controller==null)
            {
                var go=new GameObject("Minimap Controller");Undo.RegisterCreatedObjectUndo(go,"Create minimap controller");
                controller=Undo.AddComponent<MinimapController>(go);
            }
            var view=CreateView(controller,false);
            Selection.activeGameObject=view.gameObject;
        }
        [MenuItem("GameObject/SilverPillar/Minimap/Create fullscreen map",false,31)]
        public static void CreateFullscreen()
        {
            MinimapController controller=Selection.activeGameObject!=null?Selection.activeGameObject.GetComponentInParent<MinimapController>():null;
            if(controller==null&&Selection.activeGameObject!=null)
            {
                var existing=Selection.activeGameObject.GetComponentInParent<MinimapView>();
                if(existing!=null)controller=existing.Controller;
            }
            if(controller==null){EditorUtility.DisplayDialog("Minimap","Select a MinimapController or an existing MinimapView first.","OK");return;}
            var view=CreateView(controller,true);Selection.activeGameObject=view.gameObject;
        }
        private static MinimapView CreateView(MinimapController controller,bool fullscreen)
        {
            var canvas=Selection.activeGameObject!=null?Selection.activeGameObject.GetComponentInParent<Canvas>():null;
            if(canvas==null)
            {
                canvas=Object.FindObjectOfType<Canvas>();
                if(canvas==null)
                {
                    var go=new GameObject("Minimap Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                    Undo.RegisterCreatedObjectUndo(go,"Create minimap canvas");
                    canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                    var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution=new Vector2(1920,1080);
                }
            }
            var root=new GameObject(fullscreen?"Fullscreen Map":"Minimap",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            Undo.RegisterCreatedObjectUndo(root,"Create minimap view");Undo.SetTransformParent(root.transform,canvas.transform,"Parent minimap view");
            var rect=root.GetComponent<RectTransform>();rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
            if(fullscreen)
            {
                rect.anchorMin=new Vector2(.1f,.1f);rect.anchorMax=new Vector2(.9f,.9f);
                rect.offsetMin=rect.offsetMax=Vector2.zero;
            }
            else
            {
                rect.anchorMin=rect.anchorMax=Vector2.one;rect.pivot=Vector2.one;
                rect.sizeDelta=new Vector2(260,260);rect.anchoredPosition=new Vector2(-24,-24);
            }
            var background=root.GetComponent<Image>();background.color=new Color(.025f,.035f,.055f,.9f);background.raycastTarget=fullscreen;
            var view=Undo.AddComponent<MinimapView>(root);var so=new SerializedObject(view);
            so.FindProperty("m_Controller").objectReferenceValue=controller;
            so.FindProperty("m_ClipShape").enumValueIndex=(int)MinimapClipShape.Rectangle;
            so.FindProperty("m_FollowPlayer").boolValue=!fullscreen;
            so.FindProperty("m_FollowPlayerFloor").boolValue=!fullscreen;
            so.FindProperty("m_AllowPanAndZoom").boolValue=fullscreen;
            so.FindProperty("m_ShowNorthIndicator").boolValue=!fullscreen;
            so.ApplyModifiedProperties();
            return view;
        }
    }
}
