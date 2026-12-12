using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private const string MapUnlockAnimation="ANIM_15",MapCurrentAnimation="ANIM_16";
        private const string MapShopArt="MAP_DECOR_SHOP_FULL";
        private static readonly Color MapPurple=new Color32(110,53,126,255);
        private static readonly Color MapGold=new Color32(255,183,59,255);
        private static readonly Color MapGray=new Color32(181,181,181,255);
        private static readonly Color MapLocked=new Color32(156,127,170,255);
        private static readonly string[] MapArt={
            "MAP_BG_01","MAP_HEADER","MAP_NODE_COMPLETED","MAP_NODE_CURRENT","MAP_NODE_LOCKED",
            "MAP_FRAME","MAP_COMPLETED_ICON","MAP_LOCK_ICON","MAP_CURRENT_GLOW","MAP_DECOR_CART_01",
            "MAP_DECOR_CART_02","MAP_DECOR_TREE",MapShopArt,"MAP_DECOR_GIFT"
        };
        private RectTransform mapBackdrop,mapView,mapFrame,mapViewport,mapContent;
        private LevelMapPath mapPath;
        private RectTransform mapShop,mapShopGift;
        private LevelMapScrollRect mapScroll;
        private readonly List<MapNode> mapNodes=new List<MapNode>();
        private readonly List<MapDecor> mapDecor=new List<MapDecor>();
        private Vector2 mapSafeSize,mapViewportSize;
        private bool mapNeedsFocus;
        private int pendingUnlock=-1;
        private int unlockInView=-1;
        private Coroutine mapMotion;
        private Image currentGlow;
        private MapNode currentMapNode;

        private sealed class MapNode
        {
            public int CatalogIndex,InternalId;
            public MapNodeState State;
            public string Animation;
            public RectTransform Rect;
            public Image Face;
        }

        private sealed class MapDecor
        {
            public RectTransform Rect;
            public int NodeIndex;
            public float X,Y,Width;
        }

        private static void PrepareMapArt()
        {
            foreach(string key in MapArt)VisualSlot.Find(key);
            VisualSlot.Find(VisualIds.Settings);
        }

        private void ShowLevelMap()
        {
            CancelTutorialSearch();
            tracker?.Quit("home");
            reactionToken++;
            visualEpoch++;
            ResetVisualTransforms();
            FinishSoldOutStamps();
            SetGameplayVisible(false);
            CloseModal();
            CloseLevelMap();
            screen="map";

            mapBackdrop=Panel(canvas.GetComponent<RectTransform>(),"MAP_BACKDROP",MapPurple);
            mapBackdrop.SetAsFirstSibling();
            Stretch(mapBackdrop,0,0,1,1);
            VisualSlot.Mark(mapBackdrop,"MAP_BACKDROP");
            mapView=Panel(safe,"MAP_01",Color.clear,false);
            Stretch(mapView,0,0,1,1);
            VisualSlot.Mark(mapView,"MAP_01");
            mapFrame=Panel(mapView,"MAP_FRAME",new Color32(255,160,226,255));
            mapViewport=Panel(mapFrame,"MAP_VIEWPORT",MapPurple);
            int count=LevelMapLayout.VisibleCount(progress);
            int savedIndex=savedAttempt==null?-1:IndexOfLevel(savedAttempt.levelId);
            if(!progress.CanPlay(savedIndex+1))savedIndex=-1;
            Stretch(mapViewport,.009f,savedIndex>=0?.093f:.006f,.991f,.993f);
            var frameImage=mapFrame.GetComponent<Image>();
            var clipImage=mapViewport.GetComponent<Image>();
            VisualSlot.Mark(frameImage,"MAP_FRAME");
            VisualSlot.Skin(frameImage,"MAP_FRAME",frameImage.color);
            if(frameImage.sprite!=null)
            {
                frameImage.type=Image.Type.Sliced;
                clipImage.sprite=frameImage.sprite;
                clipImage.type=Image.Type.Sliced;
                mapViewport.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            }
            else mapViewport.gameObject.AddComponent<RectMask2D>();
            clipImage.raycastTarget=true;
            mapScroll=mapViewport.gameObject.AddComponent<LevelMapScrollRect>();
            mapScroll.horizontal=false;
            mapScroll.movementType=ScrollRect.MovementType.Clamped;
            mapScroll.scrollSensitivity=42;
            mapScroll.viewport=mapViewport;
            mapScroll.ManualScroll=StopMapMotion;
            mapContent=Panel(mapViewport,"MAP_CONTENT",Color.clear,false);
            mapContent.anchorMin=Vector2.zero;
            mapContent.anchorMax=Vector2.right;
            mapContent.pivot=new Vector2(.5f,0);
            mapScroll.content=mapContent;

            var floor=Panel(mapContent,"MAP_BG_01",new Color32(213,125,194,255));
            Stretch(floor,0,0,1,1);
            var floorImage=floor.GetComponent<Image>();
            VisualSlot.Mark(floorImage,"MAP_BG_01");
            VisualSlot.Skin(floorImage,"MAP_BG_01",floorImage.color);
            if(floorImage.sprite!=null)floorImage.type=Image.Type.Tiled;

            BuildMapScenery(count);

            var path=Panel(mapContent,"MAP_PATH_01",Color.clear,false);
            Stretch(path,0,0,1,1);
            path.gameObject.AddComponent<CanvasRenderer>();
            mapPath=path.gameObject.AddComponent<LevelMapPath>();
            VisualSlot.Mark(mapPath,"MAP_PATH_01");

            for(int i=0;i<count;i++) AddMapNode(i,savedIndex==i);

            var heading=Panel(mapFrame,"MAP_HEADER",Pink);
            Stretch(heading,.16f,.968f,.82f,1.055f);
            var headingImage=heading.GetComponent<Image>();
            VisualSlot.Mark(headingImage,"MAP_HEADER");
            VisualSlot.Skin(headingImage,VisualSlot.Find("MAP_HEADER")!=null?"MAP_HEADER":VisualIds.Turn,Pink);
            var mapTitle=Label(heading,"MAP_TITLE",Color.white,88);
            Stretch(mapTitle.rectTransform,.06f,.10f,.94f,.94f);
            mapTitle.text="Level Map";
            VisualSlot.Mark(mapTitle,"MAP_TITLE");
            OutlineType(mapTitle);
            ModalButton(mapFrame,"MAP_SETTINGS","Settings",.976f,1.053f,()=>ShowSettings("map"),.83f,.986f,VisualIds.Settings,true);
            if(savedIndex>=0)
                ModalButton(mapFrame,"MAP_CONTINUE","Continue Level "+(savedIndex+1),.012f,.084f,()=>SelectMapLevel(savedIndex),.16f,.84f);

            unlockInView=progress.Complete?-1:pendingUnlock;
            pendingUnlock=-1;
            mapNeedsFocus=true;
            mapSafeSize=Vector2.zero;
            mapViewportSize=Vector2.zero;
            Canvas.ForceUpdateCanvases();
            ResizeLevelMap();
        }

        private void BuildMapScenery(int count)
        {
            AddMapDecoration("MAP_DECOR_TREE",.018f,.15f,.30f,flip:true);
            AddMapDecoration("MAP_DECOR_TREE",.98f,.20f,.32f);
            AddMapDecoration("MAP_DECOR_CART_01",.81f,-.025f,.23f,nodeIndex:0);
            if(count>1)AddMapDecoration("MAP_DECOR_CART_02",.14f,-.105f,.18f,nodeIndex:1);
            for(int index=3;index<count-1;index+=4)
            {
                bool left=index%8==3;
                AddMapDecoration("MAP_DECOR_TREE",left?.025f:.975f,.02f,.23f,index,left);
            }

            var shop=SpriteSlot(mapContent,MapShopArt,.5f,0,.5f,0);
            VisualSlot.Mark(shop,"MAP_DECOR_SHOP");
            mapShop=shop.rectTransform;
            mapShopGift=SpriteSlot(mapContent,"MAP_DECOR_GIFT",.5f,0,.5f,0).rectTransform;
        }

        private void AddMapDecoration(string id,float x,float y,float width,int nodeIndex=-1,bool flip=false)
        {
            var image=SpriteSlot(mapContent,id,.5f,0,.5f,0);
            if(!image.enabled)return;
            image.rectTransform.localScale=new Vector3(flip?-1:1,1,1);
            mapDecor.Add(new MapDecor{Rect=image.rectTransform,NodeIndex=nodeIndex,X=x,Y=y,Width=width});
        }

        private void ResizeMapScenery(LevelMapLayout.Route route,float width)
        {
            float unit=(float)route.Unit;
            foreach(var decor in mapDecor)
            {
                float y=unit*decor.Y;
                if(decor.NodeIndex>=0)y+=(float)route.NodeY(decor.NodeIndex);
                PlaceMapArt(decor.Rect,width*(decor.X-.5f),y,unit*decor.Width);
            }

            float shopTop=(float)(route.Height-route.ShopTopInset);
            float shopCenter=shopTop-.225f*unit;
            PlaceMapArt(mapShop,.064f*unit,shopCenter,.60f*unit,.45f*unit);
            PlaceMapArt(mapShopGift,-.32f*unit,shopCenter-.11f*unit,.143f*unit);
        }

        private static void PlaceMapArt(RectTransform rect,float x,float y,float width,float maxHeight=float.PositiveInfinity)
        {
            var sprite=rect.GetComponent<Image>().sprite;
            if(sprite==null)return;
            float aspect=sprite.rect.width/sprite.rect.height;
            width=Mathf.Min(width,maxHeight*aspect);
            rect.sizeDelta=new Vector2(width,width/aspect);
            rect.anchoredPosition=new Vector2(x,y);
        }

        private void AddMapNode(int index,bool saved)
        {
            var rect=Panel(mapContent,"MapNode",Color.clear);
            Stretch(rect,.5f,0,.5f,0);
            var hit=rect.GetComponent<Image>();
            var status=LevelMapLayout.State(progress,index);
            string id="MAP_LEVEL_"+(index+1).ToString("00");
            VisualSlot.Mark(hit,id);
            hit.raycastTarget=status!=MapNodeState.Locked;
            if(status==MapNodeState.Current)
                currentGlow=SpriteSlot(rect,"MAP_CURRENT_GLOW",-.24f,-.30f,1.24f,1.30f);
            string art=status==MapNodeState.Completed?"MAP_NODE_COMPLETED":
                status==MapNodeState.Current?"MAP_NODE_CURRENT":"MAP_NODE_LOCKED";
            var face=SpriteSlot(rect,art,0,0,1,1);
            if(!face.enabled)
            {
                face.enabled=true;
                face.color=status==MapNodeState.Completed?MapGold:status==MapNodeState.Current?MapGray:MapLocked;
            }
            var number=Label(rect,"MAP_LEVEL_NUMBER",Color.white,98);
            number.text=(index+1).ToString();
            Stretch(number.rectTransform,.15f,.22f,.85f,.84f);
            OutlineType(number);
            if(status==MapNodeState.Completed)
            {
                var done=SpriteSlot(rect,"MAP_COMPLETED_ICON",.72f,.02f,1.04f,.42f);
                if(!done.enabled)ModalText(rect,"MAP_COMPLETED_TEXT","✓",-.05f,.24f,Color.white,50);
            }
            else if(status==MapNodeState.Locked)
            {
                var locked=SpriteSlot(rect,"MAP_LOCK_ICON",.755f,.04f,1.02f,.40f);
                if(!locked.enabled)ModalText(rect,"MAP_LOCKED_TEXT","Locked",-.07f,.23f,Color.white,32);
            }

            if(saved)
            {
                var resume=Panel(rect,"MAP_SAVED_ATTEMPT",Pink);
                Stretch(resume,.12f,-.07f,.88f,.22f);
                VisualSlot.Skin(resume.GetComponent<Image>(),VisualIds.Turn,Pink);
                ModalText(resume,"MAP_RESUME_TEXT","Saved",.05f,.95f,Color.white,35);
            }

            var button=rect.gameObject.AddComponent<Button>();
            button.targetGraphic=face;
            button.transition=Selectable.Transition.ColorTint;
            button.interactable=status!=MapNodeState.Locked;
            var colors=button.colors;
            colors.disabledColor=Color.white;
            button.colors=colors;
            button.onClick.AddListener(()=>SelectMapLevel(index));
            var node=new MapNode{CatalogIndex=index,InternalId=catalog.levels[index].id,Rect=rect,Face=face,State=status};
            mapNodes.Add(node);
            if(status==MapNodeState.Current)currentMapNode=node;
        }

        private void SelectMapLevel(int index)
        {
            if(screen!="map"||busy||loadingView!=null||mapScroll.Dragging||
                index<0||index>=mapNodes.Count||!progress.CanPlay(index+1))return;
            StopMapMotion();
            if(savedAttempt==null||savedAttempt.levelId==mapNodes[index].InternalId)
            {
                StartMapLevel(index,savedAttempt!=null);
                return;
            }

            screen="confirm";
            mapScroll.enabled=false;
            var panel=OpenModal("MAP_DISCARD_01");
            VisualSlot.Skin(panel.GetComponent<Image>(),"SET_01_PANEL",Cream);
            Stretch(panel,.10f,.30f,.90f,.70f);
            ModalText(panel,"MAP_DISCARD_TITLE","Leave saved level?",.58f,.81f,Ink,62);
            ModalText(panel,"MAP_DISCARD_TEXT","Starting another level will discard your saved attempt.",.33f,.58f,Ink,42);
            ModalButton(panel,"MAP_DISCARD_CANCEL","Keep save",.12f,.30f,NavigateBack,.10f,.49f);
            ModalButton(panel,"MAP_DISCARD_CONFIRM","Start level "+(index+1),.12f,.30f,()=>StartMapLevel(index),.51f,.90f);
        }

        private void ResizeLevelMap()
        {
            if(mapView==null)return;
            var safeSize=mapView.rect.size;
            if(safeSize!=mapSafeSize)
            {
                mapSafeSize=safeSize;
                float width=Mathf.Min(safeSize.x*.97f,safeSize.y*.72f);
                mapFrame.anchorMin=new Vector2(.5f,.015f);
                mapFrame.anchorMax=new Vector2(.5f,.93f);
                mapFrame.offsetMin=new Vector2(-width*.5f,0);
                mapFrame.offsetMax=new Vector2(width*.5f,0);
                mapViewport.ForceUpdateRectTransforms();
            }
            var size=mapViewport.rect.size;
            if(size==mapViewportSize||size.x<=0||size.y<=0)return;

            float position=mapScroll.verticalNormalizedPosition;
            if(!mapNeedsFocus)StopMapMotion();
            mapViewportSize=size;
            var route=LevelMapLayout.Fit(mapNodes.Count,size.x,size.y);
            mapContent.sizeDelta=new Vector2(0,(float)route.Height);
            mapPath.SetLayout(mapNodes.Count,route);
            mapScroll.vertical=mapContent.sizeDelta.y>size.y;
            foreach(var node in mapNodes)
            {
                int index=node.CatalogIndex;
                float diameter=(float)route.Unit*(node.State==MapNodeState.Current?.252f:.232f);
                node.Rect.sizeDelta=new Vector2(diameter,diameter*.90f);
                node.Rect.anchoredPosition=new Vector2(size.x*((float)LevelMapLayout.X(index)-.5f),
                    (float)route.NodeY(index));
            }

            ResizeMapScenery(route,size.x);
            mapContent.ForceUpdateRectTransforms();
            Canvas.ForceUpdateCanvases();

            if(!mapNeedsFocus){SetMapPosition(position*MapTravel);return;}
            mapNeedsFocus=false;
            float target=MapFocus(progress.ContinueLevel-1);
            if(unlockInView>0&&!feel.reducedMotion)
            {
                SetMapPosition(MapFocus(unlockInView-1));
                mapMotion=StartCoroutine(AnimateMapUnlock(unlockInView,target));
            }
            else
            {
                unlockInView=-1;
                SetMapPosition(target);
            }
        }

        private float MapTravel=>Mathf.Max(0,mapContent.rect.height-mapViewportSize.y);
        private float MapFocus(int index)=>(float)LevelMapLayout.ScrollTarget(
            mapNodes[index].Rect.anchoredPosition.y,mapContent.rect.height,mapViewportSize.y);

        private void SetMapPosition(float offset)
        {
            mapScroll.StopMovement();
            if(MapTravel>0)mapScroll.verticalNormalizedPosition=Mathf.Clamp01(offset/MapTravel);
            else mapContent.anchoredPosition=new Vector2(mapContent.anchoredPosition.x,0);
        }

        private IEnumerator AnimateMapUnlock(int index,float target)
        {
            var finished=mapNodes[index-1];
            var unlocked=mapNodes[index];
            var unlockedColor=unlocked.Face.sprite!=null?Color.white:MapGray;
            finished.Animation=MapUnlockAnimation;
            unlocked.Animation=MapUnlockAnimation;
            float from=MapTravel*mapScroll.verticalNormalizedPosition;
            for(float t=0;t<.58f;t+=Time.unscaledDeltaTime)
            {
                float badge=Mathf.Clamp01(t/.27f);
                finished.Rect.localScale=Vector3.one*(1+.10f*Mathf.Sin(badge*Mathf.PI));
                float scroll=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.48f,t));
                SetMapPosition(Mathf.Lerp(from,target,scroll));
                float reveal=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.56f,t));
                unlocked.Face.color=Color.Lerp(MapLocked,unlockedColor,reveal);
                if(currentGlow!=null)currentGlow.color=new Color(1,1,1,reveal);
                yield return null;
            }
            SetMapPosition(target);
            ResetMapUnlock();
            mapMotion=null;
        }

        private void ResetMapUnlock()
        {
            if(unlockInView>0&&unlockInView<mapNodes.Count)
            {
                mapNodes[unlockInView-1].Rect.localScale=Vector3.one;
                mapNodes[unlockInView-1].Animation=null;
                mapNodes[unlockInView].Animation=null;
                var face=mapNodes[unlockInView].Face;
                face.color=face.sprite!=null?Color.white:MapGray;
            }
            unlockInView=-1;
            if(currentGlow!=null)currentGlow.color=Color.white;
        }

        private void StopMapMotion()
        {
            if(mapMotion!=null){StopCoroutine(mapMotion);mapMotion=null;}
            ResetMapUnlock();
            if(mapScroll!=null)mapScroll.StopMovement();
        }

        private void TickLevelMap()
        {
            if(mapView==null)return;
            ResizeLevelMap();
            if(currentGlow==null||currentMapNode==null||mapMotion!=null||screen!="map")return;
            currentMapNode.Animation=feel.reducedMotion?null:MapCurrentAnimation;
            float scale=currentMapNode.Animation==MapCurrentAnimation?1+.055f*Mathf.Sin(Time.unscaledTime*4f):1;
            currentGlow.rectTransform.localScale=Vector3.one*scale;
        }

        private void CloseLevelMap()
        {
            if(mapView==null)return;
            StopMapMotion();
            mapBackdrop.gameObject.SetActive(false);
            mapView.gameObject.SetActive(false);
            Destroy(mapBackdrop.gameObject);
            Destroy(mapView.gameObject);
            mapBackdrop=null;
            mapView=null;
            mapScroll=null;
            mapPath=null;
            mapShop=null;
            mapShopGift=null;
            currentGlow=null;
            currentMapNode=null;
            mapNodes.Clear();
            mapDecor.Clear();
        }
    }
}
