using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SilverPillar.Minimap
{
    public enum MinimapOrientation { NorthUp,PlayerUp }
    public enum MinimapClipShape { Rectangle,Circle }

    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class MinimapView : MonoBehaviour,IDragHandler,IScrollHandler
    {
        [SerializeField] private MinimapController m_Controller;
        [SerializeField] private MinimapStyle m_Style;
        [SerializeField] private RectTransform m_Viewport;
        [SerializeField] private MinimapClipShape m_ClipShape=MinimapClipShape.Circle;
        [SerializeField] private MinimapOrientation m_Orientation;
        [SerializeField] private bool m_FollowPlayer=true;
        [SerializeField] private bool m_FollowPlayerFloor=true;
        [SerializeField] private bool m_FitFloorWhenNotFollowing=true;
        [SerializeField,Min(.01f)] private float m_PixelsPerWorldUnit=8;
        [SerializeField,Min(.01f)] private float m_Zoom=1;
        [SerializeField,Min(.001f)] private float m_MinZoom=.1f;
        [SerializeField,Min(.01f)] private float m_MaxZoom=8;
        [SerializeField,Range(256,60000)] private int m_ChunkVertexBudget=8192;
        [SerializeField] private bool m_AllowPanAndZoom;
        [Tooltip("Optional nested Canvas isolates the geometry from frequently moving marker UI. Profile on target hardware.")]
        [SerializeField] private bool m_IsolateGeometryCanvas;
        [SerializeField,Min(0)] private float m_EdgePadding=4;
        [Header("Player and north indicator")]
        [SerializeField] private Sprite m_PlayerSprite;
        [SerializeField] private Vector2 m_PlayerSize=new Vector2(22,26);
        [SerializeField] private bool m_ShowNorthIndicator=true;
        [SerializeField] private RectTransform m_NorthIndicator;
        private RectTransform m_MapRoot,m_MarkerRoot;
        private Graphic m_PlayerGraphic;
        private MinimapRenderer m_Renderer;
        private MinimapMarkerSystem m_Markers;
        private MinimapStyle m_DefaultStyle;
        private Texture2D m_MaskTexture;
        private Sprite m_MaskSprite;
        private MinimapController m_BoundController;
        private Vector2 m_Center;
        private int m_Floor;
        private bool m_Built,m_FitPending;
        private bool m_Visible=true;
        private CanvasGroup m_VisibilityGroup;
        private float m_Angle;
        private float Scale=>Mathf.Max(.0001f,m_PixelsPerWorldUnit*m_Zoom);
        public MinimapController Controller=>m_Controller;
        public int DisplayedFloorID=>m_Floor;
        public float MapAngle=>m_Angle;
        public float Zoom=>m_Zoom;
        public Vector2 Center=>m_Center;
        public event Action<int> DisplayedFloorChanged;

        public void SetController(MinimapController controller)
        {if(m_Controller==controller&&m_BoundController==controller)return;Unbind();m_Controller=controller;if(Application.isPlaying&&isActiveAndEnabled)Bind();}
        public void SetStyle(MinimapStyle style){m_Style=style;if(m_Built){m_Renderer.Dispose();BuildFloor();}}
        public void SetOrientation(MinimapOrientation orientation){m_Orientation=orientation;}
        public void SetFollowPlayer(bool follow){m_FollowPlayer=follow;}
        public void SetFollowPlayerFloor(bool follow){m_FollowPlayerFloor=follow;if(follow&&m_BoundController!=null)SelectFloor(m_BoundController.PlayerFloorID);}
        public void SetCenter(Vector2 worldXZ){m_Center=worldXZ;m_FollowPlayer=false;}
        public void SetZoom(float zoom){m_Zoom=Mathf.Clamp(zoom,Mathf.Max(.001f,m_MinZoom),Mathf.Max(m_MinZoom,m_MaxZoom));}
        public void ZoomBy(float multiplier){if(multiplier>0)SetZoom(m_Zoom*multiplier);}
        // Hide without discarding cached floor meshes or marker pool.
        public void SetVisible(bool visible)
        {
            m_Visible=visible;
            if(m_VisibilityGroup==null)
            {
                m_VisibilityGroup=GetComponent<CanvasGroup>();
                if(m_VisibilityGroup==null)m_VisibilityGroup=gameObject.AddComponent<CanvasGroup>();
            }
            m_VisibilityGroup.alpha=visible?1:0;
            m_VisibilityGroup.interactable=visible;m_VisibilityGroup.blocksRaycasts=visible;
            if(m_Viewport!=null&&m_Viewport.gameObject!=gameObject)m_Viewport.gameObject.SetActive(visible);
            if(visible)m_Markers?.Invalidate();
        }
        public void SetDisplayedFloor(int floor)
        {if(m_BoundController==null||!m_BoundController.TryGetFloorBounds(floor,out _))return;m_FollowPlayerFloor=false;SelectFloor(floor);}
        public void NextFloor()=>StepFloor(1);
        public void PreviousFloor()=>StepFloor(-1);
        private void StepFloor(int step)
        {
            if(m_BoundController==null)return;var floors=m_BoundController.FloorIDs;
            for(int i=0;i<floors.Count;i++)if(floors[i]==m_Floor)
            {int next=i+step;if(next>=0&&next<floors.Count)SetDisplayedFloor(floors[next]);return;}
        }
        public void FitFloor()
        {
            if(m_BoundController==null||!m_BoundController.TryGetFloorBounds(m_Floor,out var bounds))return;
            m_FollowPlayer=false;m_Center=bounds.center;
            var size=m_Viewport.rect.size;
            if(size.x<=1||size.y<=1){m_FitPending=true;return;}
            m_FitPending=false;
            float a=GetAngle()*Mathf.Deg2Rad;
            float w=Mathf.Abs(Mathf.Cos(a))*bounds.width+Mathf.Abs(Mathf.Sin(a))*bounds.height;
            float h=Mathf.Abs(Mathf.Sin(a))*bounds.width+Mathf.Abs(Mathf.Cos(a))*bounds.height;
            if(m_ClipShape==MinimapClipShape.Circle)
            {float ratio=Mathf.Sqrt(2);w*=ratio;h*=ratio;}
            float padding=2*m_EdgePadding;
            SetZoom(Mathf.Min(Mathf.Max(1,size.x-padding)/Mathf.Max(.01f,w),Mathf.Max(1,size.y-padding)/Mathf.Max(.01f,h))/m_PixelsPerWorldUnit);
        }
        public Vector2 WorldToViewport(Vector3 world)
            =>MinimapCoordinates.Rotate(MinimapCoordinates.Project(world)-m_Center,m_Angle)*Scale;
        public Vector2 ViewportToWorld(Vector2 viewport)
            =>m_Center+MinimapCoordinates.Rotate(viewport/Scale,-m_Angle);
        internal bool TryConstrainMarker(ref Vector2 p,Vector2 size,bool clamp)
        {
            Vector2 half=m_Viewport.rect.size*.5f;
            // A conservative radius works for rotated icons too.
            float margin=m_EdgePadding+size.magnitude*.5f;
            half=Vector2.Max(Vector2.one,half-Vector2.one*margin);
            if(m_ClipShape==MinimapClipShape.Circle)
            {
                float normalized=Mathf.Sqrt(p.x*p.x/(half.x*half.x)+p.y*p.y/(half.y*half.y));
                if(normalized<=1)return true;if(!clamp)return false;p/=normalized;return true;
            }
            if(Mathf.Abs(p.x)<=half.x&&Mathf.Abs(p.y)<=half.y)return true;
            if(!clamp)return false;
            float scale=Mathf.Max(Mathf.Abs(p.x)/half.x,Mathf.Abs(p.y)/half.y);p/=scale;return true;
        }

        private void OnEnable(){if(Application.isPlaying)Bind();}
        private void OnDisable(){Unbind();}
        private void Bind()
        {
            if(m_Controller==null)return;
            EnsureHierarchy();
            m_BoundController=m_Controller;
            m_Markers=new MinimapMarkerSystem(m_MarkerRoot,m_BoundController);
            m_Renderer=new MinimapRenderer();
            m_BoundController.LayoutChanged+=LayoutChanged;
            m_BoundController.RoomChanged+=RoomChanged;
            m_BoundController.DoorChanged+=DoorChanged;
            m_BoundController.ExplorationReset+=ResetExploration;
            m_BoundController.PlayerFloorChanged+=PlayerFloorChanged;
            LayoutChanged();
            if(!m_Visible)SetVisible(false);
        }
        private void Unbind()
        {
            if(m_BoundController!=null)
            {
                m_BoundController.LayoutChanged-=LayoutChanged;m_BoundController.RoomChanged-=RoomChanged;
                m_BoundController.DoorChanged-=DoorChanged;m_BoundController.ExplorationReset-=ResetExploration;
                m_BoundController.PlayerFloorChanged-=PlayerFloorChanged;
            }
            m_Renderer?.Dispose();m_Renderer=null;m_Markers?.Dispose();m_Markers=null;
            if(m_PlayerGraphic!=null)m_PlayerGraphic.gameObject.SetActive(false);
            if(m_NorthIndicator!=null)m_NorthIndicator.gameObject.SetActive(false);
            m_BoundController=null;m_Built=false;
        }
        private void LayoutChanged()
        {
            m_Markers?.Invalidate();
            m_Renderer.Dispose();
            if(!m_BoundController.HasLayout){m_Built=false;return;}
            if(m_FollowPlayerFloor||!m_BoundController.TryGetFloorBounds(m_Floor,out _)) m_Floor=m_BoundController.PlayerFloorID;
            BuildFloor();
            if(!m_FollowPlayer&&m_FitFloorWhenNotFollowing)FitFloor();
            else if(m_BoundController.TryGetFloorBounds(m_Floor,out var bounds))m_Center=bounds.center;
            DisplayedFloorChanged?.Invoke(m_Floor);
        }
        private void SelectFloor(int floor)
        {
            if(m_BoundController==null||!m_BoundController.TryGetFloorBounds(floor,out var bounds)||m_Built&&m_Floor==floor)return;
            m_Floor=floor;BuildFloor();
            if((!m_FollowPlayer||floor!=m_BoundController.PlayerFloorID)&&m_FitFloorWhenNotFollowing)
            {
                bool wasFollowing=m_FollowPlayer;FitFloor();m_FollowPlayer=wasFollowing;
            }
            else m_Center=bounds.center;
            DisplayedFloorChanged?.Invoke(floor);
        }
        private void PlayerFloorChanged(int floor){if(m_FollowPlayerFloor)SelectFloor(floor);}
        private void RoomChanged(int id)=>m_Renderer?.DirtyRoom(id);
        private void DoorChanged(int id)=>m_Renderer?.DirtyDoor(id);
        private void ResetExploration()=>m_Renderer?.DirtyAll();
        private MinimapStyle Style
        {
            get
            {
                if(m_Style!=null)return m_Style;
                if(m_DefaultStyle==null){m_DefaultStyle=ScriptableObject.CreateInstance<MinimapStyle>();m_DefaultStyle.hideFlags=HideFlags.HideAndDontSave;}
                return m_DefaultStyle;
            }
        }
        private void BuildFloor()
        {
            if(m_Renderer==null||m_BoundController==null)return;
            m_Renderer.Build(m_MapRoot,m_BoundController,Style,m_Floor,Mathf.Clamp(m_ChunkVertexBudget,256,60000));
            m_Built=true;
        }
        private float GetAngle()=>m_Orientation==MinimapOrientation.PlayerUp&&m_BoundController!=null&&m_BoundController.Player!=null?
            m_BoundController.Player.eulerAngles.y:0;
        private void LateUpdate()
        {
            if(!m_Visible)return;
            if(!m_Built||m_BoundController==null||!m_BoundController.HasLayout)
            {
                if(m_PlayerGraphic!=null)m_PlayerGraphic.gameObject.SetActive(false);
                if(m_NorthIndicator!=null)m_NorthIndicator.gameObject.SetActive(false);
                m_Markers?.Tick(this);return;
            }
            if(m_FitPending)FitFloor();
            Transform player=m_BoundController.Player;
            bool playerOnFloor=player!=null&&m_Floor==m_BoundController.PlayerFloorID;
            if(m_FollowPlayer&&playerOnFloor)m_Center=MinimapCoordinates.Project(player.position);
            m_Angle=GetAngle();
            Quaternion rotation=Quaternion.Euler(0,0,m_Angle);
            Vector3 scale=new Vector3(Scale,Scale,1);
            Vector2 translation=MinimapCoordinates.Rotate(m_BoundController.MapOrigin-m_Center,m_Angle)*Scale;
            if(m_MapRoot.localRotation!=rotation)m_MapRoot.localRotation=rotation;
            if(m_MapRoot.localScale!=scale)m_MapRoot.localScale=scale;
            if(m_MapRoot.anchoredPosition!=translation)m_MapRoot.anchoredPosition=translation;
            m_Markers.Tick(this);
            Vector2 pos=playerOnFloor?WorldToViewport(player.position):Vector2.zero;
            bool visible=playerOnFloor&&TryConstrainMarker(ref pos,m_PlayerSize,true);
            if(m_PlayerGraphic.gameObject.activeSelf!=visible)m_PlayerGraphic.gameObject.SetActive(visible);
            if(visible)
            {
                m_PlayerGraphic.rectTransform.anchoredPosition=pos;
                m_PlayerGraphic.rectTransform.localRotation=Quaternion.Euler(0,0,m_Angle-player.eulerAngles.y);
                m_PlayerGraphic.color=Style.Player;
            }
            if(m_NorthIndicator!=null)
            {
                if(m_NorthIndicator.gameObject.activeSelf!=m_ShowNorthIndicator)m_NorthIndicator.gameObject.SetActive(m_ShowNorthIndicator);
                Vector2 north=MinimapCoordinates.Rotate(Vector2.up,m_Angle)*100000;
                TryConstrainMarker(ref north,m_NorthIndicator.rect.size,true);
                m_NorthIndicator.anchoredPosition=north;
            }
        }
        public void OnDrag(PointerEventData e)
        {
            if(!m_Visible||!m_AllowPanAndZoom||m_Viewport==null)return;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Viewport,e.position,e.pressEventCamera,out var current)&&
               RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Viewport,e.position-e.delta,e.pressEventCamera,out var previous))
            {m_FollowPlayer=false;m_Center-=MinimapCoordinates.Rotate((current-previous)/Scale,-m_Angle);}
        }
        public void OnScroll(PointerEventData e)
        {
            if(!m_Visible||!m_AllowPanAndZoom)return;
            ZoomBy(Mathf.Exp(e.scrollDelta.y*.12f));
        }

        private void EnsureHierarchy()
        {
            if(m_Viewport==null)
            {
                m_Viewport=MinimapRenderer.NewRect("Minimap viewport",transform);
                m_Viewport.anchorMin=Vector2.zero;m_Viewport.anchorMax=Vector2.one;
                m_Viewport.offsetMin=m_Viewport.offsetMax=Vector2.zero;
            }
            if(m_MapRoot!=null)return;
            m_Viewport.pivot=new Vector2(.5f,.5f);
            var image=m_Viewport.GetComponent<Image>();
            if(image==null)image=m_Viewport.gameObject.AddComponent<Image>();
            image.raycastTarget=m_AllowPanAndZoom;
            if(m_ClipShape==MinimapClipShape.Circle)
            {
                var mask=m_Viewport.GetComponent<Mask>();
                if(mask==null)mask=m_Viewport.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic=false;
                if(image.sprite==null)image.sprite=CreateCircleSprite();
            }
            else
            {
                if(m_Viewport.GetComponent<RectMask2D>()==null)m_Viewport.gameObject.AddComponent<RectMask2D>();
                // Transparent image provides a drag surface.
                image.color=new Color(1,1,1,0);
            }
            m_MapRoot=MinimapRenderer.NewRect("Map transform",m_Viewport);
            if(m_IsolateGeometryCanvas)m_MapRoot.gameObject.AddComponent<Canvas>().overrideSorting=false;
            m_MarkerRoot=MinimapRenderer.NewRect("Marker overlay",m_Viewport);
            var playerRect=MinimapRenderer.NewRect("Player",m_Viewport);playerRect.sizeDelta=m_PlayerSize;
            if(m_PlayerSprite!=null)
            {var playerImage=playerRect.gameObject.AddComponent<Image>();playerImage.sprite=m_PlayerSprite;playerImage.preserveAspect=true;m_PlayerGraphic=playerImage;}
            else m_PlayerGraphic=playerRect.gameObject.AddComponent<MinimapPlayerGraphic>();
            m_PlayerGraphic.raycastTarget=false;
            if(m_NorthIndicator==null&&m_ShowNorthIndicator)
            {
                m_NorthIndicator=MinimapRenderer.NewRect("North",m_Viewport);m_NorthIndicator.sizeDelta=new Vector2(20,18);
                var label=m_NorthIndicator.gameObject.AddComponent<Text>();
#if UNITY_2022_2_OR_NEWER
                label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                label.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                label.text="N";label.alignment=TextAnchor.MiddleCenter;label.fontSize=14;label.color=Color.white;label.raycastTarget=false;
            }
        }
        private Sprite CreateCircleSprite()
        {
            const int size=128;
            m_MaskTexture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Minimap circle mask",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=x+.5f-size*.5f,dy=y+.5f-size*.5f;
                pixels[y*size+x]=new Color32(255,255,255,(byte)(dx*dx+dy*dy<=size*size*.25f?255:0));
            }
            m_MaskTexture.SetPixels32(pixels);m_MaskTexture.Apply(false,false);
            m_MaskSprite=Sprite.Create(m_MaskTexture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            m_MaskTexture.Apply(false,true);
            return m_MaskSprite;
        }
        private void OnDestroy()
        {
            if(m_DefaultStyle!=null)MinimapRenderer.DestroyObject(m_DefaultStyle);
            if(m_MaskSprite!=null)MinimapRenderer.DestroyObject(m_MaskSprite);
            if(m_MaskTexture!=null)MinimapRenderer.DestroyObject(m_MaskTexture);
        }
    }
}
