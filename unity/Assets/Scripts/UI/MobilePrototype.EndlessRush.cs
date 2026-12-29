using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core.EndlessRush;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        // Separate mode. No campaign board/state/clock, no campaign progression writes.
        [SerializeField, Min(1)] private int endlessUnlockAfterLevel=10;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // On by default so the mode can be playtested at once. A release build has no such field: players clear the level above.
        [SerializeField] private bool endlessDeveloperUnlock=true;
        [SerializeField] private bool endlessForceVisualPreview;
#endif
        private const string ERBestKey="rush.endless.best.v1", ERTutorialKey="rush.endless.tutorial.v1", ERSaleTutKey="rush.endless.sale-tutorial.v1";
        private static readonly Color ERTeal=new Color32(10,82,76,255), ERTile=new Color32(16,96,88,255),
            ERGold=new Color32(255,192,31,255), ERDarkGold=new Color32(114,44,8,255),
            ERWarning2=new Color32(204,64,255,255), ERWarning1=new Color32(255,62,48,255),
            ERChocolate=new Color32(96,36,8,255);
        private RectTransform erRoot,erBackdrop,erContent,erBoard,erGrid,erFx,erOverlay,erModalSafe,erModalCard,erNav,erNavBleed;
        private TMP_Text erScore,erBest,erCharge,erFeedback,erBonus;
        private Image erRecord,erSaleTag,erFill,erBestCrown,erBannerGlow,erSaleBannerArt;
        private Image[] erSegments;
        private readonly ERCell[] erCells=new ERCell[EndlessSnapshot.Count];
        private EndlessRushPointer erPointer;
        private IEndlessRushSession erSession;
        private EndlessSnapshot erDisplayed;
        private Coroutine erAnimation;
        private bool erBusy,erPreview,erRecordShown;
        private int erSelected=-1,erPreviewStep;
        private float erModalOpenElapsed=1f;
        private string erModalKind="";
        private static Sprite erRounded;
        private static Texture2D erRoundedTexture;
        private static Sprite erPlayIcon;
        private sealed class ERCell
        {
            public RectTransform Root;
            public Image Edge, Face, Shadow, Product, Stamp, Badge, Threat, Selection, Glow, CoreGlow, Urgency, BadgeRim;
            public TMP_Text Countdown;
            public bool Stamped, Empty;
            public int Warning;
        }

        private bool ERUnlocked
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (endlessDeveloperUnlock) return true;
#endif
                // Use only campaign completion, never challenge score; debug catalog is not a save migration.
                return progress!=null && progress.Cleared>=endlessUnlockAfterLevel;
            }
        }

        // Small reusable rounded uGUI primitive, not a gameplay rule or a new imported asset.
        private static Sprite ERRoundedSprite()
        {
            if(erRounded!=null)return erRounded;
            const int n=64; const float radius=13f;
            erRoundedTexture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="ER_RUNTIME_ROUND",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float dx=Mathf.Max(Mathf.Abs(x+0.5f-n*.5f)-(n*.5f-radius),0);
                float dy=Mathf.Max(Mathf.Abs(y+0.5f-n*.5f)-(n*.5f-radius),0);
                byte a=(byte)Mathf.RoundToInt(Mathf.Clamp01(radius-Mathf.Sqrt(dx*dx+dy*dy)+.5f)*255);
                pixels[y*n+x]=new Color32(255,255,255,a);
            }
            erRoundedTexture.SetPixels32(pixels);erRoundedTexture.Apply(false,true);
            erRounded=Sprite.Create(erRoundedTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(14,14,14,14));
            erRounded.name="ER_RUNTIME_ROUNDED";
            return erRounded;
        }
        // The UI fonts have no play glyph, so the tab icon is drawn once as a sprite.
        private static Sprite ERPlayIcon()
        {
            if(erPlayIcon!=null)return erPlayIcon;
            const int n=128;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="ER_RUNTIME_PLAY",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float fx=(x+.5f)/n*2f-1f, fy=(y+.5f)/n*2f-1f;
                // Softly rounded plump white 3D play triangle
                float e1=fx+.56f;
                float e2=(.70f-fx)*.54f-Mathf.Abs(fy)*.84f;
                float d=Mathf.Min(e1,e2);
                float a=Mathf.Clamp01(d*24f+.5f);
                float shade=Mathf.Lerp(.88f,1f,Mathf.Clamp01((fy+1f)*.55f));
                pixels[y*n+x]=new Color32((byte)(255*shade),(byte)(252*shade),(byte)(245*shade),(byte)Mathf.RoundToInt(a*255));
            }
            texture.SetPixels32(pixels);texture.Apply(false,true);
            erPlayIcon=Sprite.Create(texture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);erPlayIcon.name="ER_RUNTIME_PLAY";
            return erPlayIcon;
        }
        private Image ERRound(RectTransform parent,string id,Color tint,float x0,float y0,float x1,float y1)
        {
            var r=Panel(parent,id,tint);Stretch(r,x0,y0,x1,y1);
            var i=r.GetComponent<Image>();i.sprite=ERRoundedSprite();i.type=Image.Type.Sliced;i.pixelsPerUnitMultiplier=.5f;
            i.raycastTarget=false;VisualSlot.Mark(i,id);return i;
        }
        private TMP_Text ERText(RectTransform parent,string id,string content,TypographyPresetId preset,
            float x0,float y0,float x1,float y1,float max,Color? color=null,Color? outline=null)
        {
            var t=Label(parent,id,preset,content,outline,color,maxSize:max);
            t.textWrappingMode=TextWrappingModes.NoWrap;t.overflowMode=TextOverflowModes.Ellipsis;
            Stretch(t.rectTransform,x0,y0,x1,y1);VisualSlot.Mark(t,id);return t;
        }
        private TMP_Text ERCleanText(RectTransform parent,string id,string content,TypographyPresetId preset,
            float x0,float y0,float x1,float y1,float max,Color color,bool wrap=false)
        {
            var t=ERText(parent,id,content,preset,x0,y0,x1,y1,max,color,Color.clear);
            typography.Apply(t,preset,colorOverride:color,maxSizeOverride:max,useOutlineOverride:false,useShadowOverride:false,contentHint:content);
            t.textWrappingMode=wrap?TextWrappingModes.Normal:TextWrappingModes.NoWrap;
            return t;
        }
        private RectTransform ERFit(RectTransform parent,string id,float x0,float y0,float x1,float y1,float aspect)
        {
            var boundary=Panel(parent,id+"_BOUNDS",Color.clear,false);Stretch(boundary,x0,y0,x1,y1);
            var rect=Panel(boundary,id,Color.clear,false);Stretch(rect,0,0,1,1);
            var fit=rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=aspect;
            return rect;
        }
        private Image ERArt(RectTransform parent,string id,string asset,float x0,float y0,float x1,float y1,bool preserve=true,Color? fallback=null)
        {
            var r=Panel(parent,id,Color.clear);Stretch(r,x0,y0,x1,y1);
            var i=r.GetComponent<Image>();
            VisualSlot.Skin(i,asset,fallback??Color.clear,preserve);i.raycastTarget=false;
            VisualSlot.Mark(i,id);return i;
        }
        // Aspect-locked sprite container so child TMP_Text & icons anchor 1:1 to exact drawn sprite pixels at every aspect ratio (zero text spill-out).
        private Image ERFittedArt(RectTransform parent,string id,string asset,float x0,float y0,float x1,float y1,Color? fallback=null)
        {
            var sprite=VisualSlot.Find(asset);
            float aspect=sprite!=null&&sprite.rect.height>0?sprite.rect.width/sprite.rect.height:1f;
            var rect=ERFit(parent,id,x0,y0,x1,y1,aspect);
            var img=rect.gameObject.AddComponent<Image>();
            VisualSlot.Skin(img,asset,fallback??Color.clear,false);
            img.raycastTarget=false;VisualSlot.Mark(img,id);
            return img;
        }
        private Image ERCrownArt(RectTransform parent,string id,float x0,float y0,float x1,float y1)
        {
            if(VisualSlot.Find("ER_CROWN_01")!=null)return ERArt(parent,id,"ER_CROWN_01",x0,y0,x1,y1,true);
            return ERSkinImage(parent,id,ERSkin.Crown,x0,y0,x1,y1);
        }
        private Button ERButton(RectTransform parent,string id,string label,float x0,float y0,float x1,float y1,Action action,bool primary=true)
        {
            var r=ERroundButton(parent,id,x0,y0,x1,y1,primary);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r;b.onClick.AddListener(()=>{if(!erBusy&&!appPaused&&appFocused)action();});
            if(primary)
            {
                var t=ERText(r.rectTransform,id+"_TEXT",label,TypographyPresetId.PrimaryButton,
                    .07f,.14f,.93f,.88f,78f,TypographyPalette.TextWhite,TypographyPalette.OutlineGreen);
                typography.Apply(t,TypographyPresetId.PrimaryButton,
                    outlineOverride:new Color32(20,98,18,255),
                    colorOverride:new Color32(255,253,242,255),
                    maxSizeOverride:78f,
                    useOutlineOverride:true,
                    useShadowOverride:true,
                    shadowOverride:new Color32(14,72,12,205),
                    outlineWidthOverride:0.18f,
                    faceDilateOverride:0.055f,
                    shadowOffsetOverride:new Vector2(0f,-0.36f),
                    contentHint:label);
            }
            else
            {
                var t=ERCleanText(r.rectTransform,id+"_TEXT",label,TypographyPresetId.GameplayLabel,
                    .08f,.14f,.92f,.87f,56f,ERChocolate);
                t.fontStyle=FontStyles.Bold;
            }
            return b;
        }
        private Image ERroundButton(RectTransform parent,string id,float x0,float y0,float x1,float y1,bool primary)
        {
            string asset=primary?"UI_BUTTON_PRIMARY":"ER_BTN_CREAM_01";
            Color fallback=primary?new Color32(55,177,16,255):new Color32(255,232,182,255);
            var image=ERRound(parent,id,fallback,x0,y0,x1,y1);
            if(VisualSlot.Find(asset)!=null)SkinPanel(image,asset,fallback);
            image.raycastTarget=true;return image;
        }

        // Existing map footer geometry and main Play art stay unchanged. Shop is existing art only;
        // this mode does not implement the campaign's future shop.
        private void BuildEndlessMapTabs()
        {
            if(mapNav==null)return;
            ERNavTile(mapNav,"ER_NAV_MAP_SHOP","MAIN_SHOP_01",0,.27f,false,null);
            ERNavTile(mapNav,"ER_NAV_MAP_CHALLENGE","MAIN_CHALLENGE_01",.73f,1,false,ShowEndlessLobby);
        }
        private void ERNavTile(RectTransform parent,string id,string asset,float left,float right,bool active,Action action)
        {
            var tile=ERRound(parent,id,active?ERGold:Color.clear,left,.045f,right,.96f);
            tile.raycastTarget=action!=null;
            if(asset!=null)ERArt(tile.rectTransform,id+"_ICON",asset,.11f,.03f,.89f,.98f);
            if(action!=null)
            {
                var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=tile;
                button.transition=Selectable.Transition.None;
                button.onClick.AddListener(()=>{if(!busy&&!erBusy&&loadingView==null&&!appPaused&&appFocused)action();});
            }
        }
        private Image ERLobbyNavTab(RectTransform parent,string id,string iconAsset,Sprite runtimeIcon,string label,float left,float right,bool active,Action action)
        {
            string tabAsset=active?"ER_NAV_TAB_GOLD_01":"ER_NAV_TAB_PURPLE_01";
            var tile=ERPanelArt(parent,id,tabAsset,active?ERSkin.GoldFill:ERSkin.PurpleTab,left,active?.01f:.02f,right,active?1.04f:.98f);
            tile.raycastTarget=action!=null;
            if(iconAsset!=null&&VisualSlot.Find(iconAsset)!=null)
                ERArt(tile.rectTransform,id+"_ICON",iconAsset,.16f,.37f,.84f,.96f,true);
            else if(runtimeIcon!=null)
            {
                var icon=ERArt(tile.rectTransform,id+"_ICON",id+"_ICON",.20f,.44f,.80f,.90f,true);
                icon.sprite=runtimeIcon;icon.color=Color.white;icon.preserveAspect=true;icon.enabled=true;
            }
            var caption=ERText(tile.rectTransform,id+"_LABEL",label,TypographyPresetId.PrimaryButton,.06f,.04f,.94f,.40f,42f);
            typography.Apply(caption,TypographyPresetId.PrimaryButton,
                outlineOverride:active?new Color32(118,42,4,255):new Color32(58,14,94,255),
                colorOverride:active?new Color32(255,253,238,255):Color.white,
                maxSizeOverride:42f,
                useOutlineOverride:true,
                useShadowOverride:true,
                shadowOverride:active?new Color32(88,26,2,200):new Color32(38,8,64,195),
                outlineWidthOverride:0.18f,
                faceDilateOverride:0.05f,
                shadowOffsetOverride:new Vector2(0f,-0.30f),
                contentHint:label);
            caption.text=label; // preserve Title Case ("Shop", "Play", "Challenge")
            if(action!=null)
            {
                var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=tile;
                button.transition=Selectable.Transition.None;
                button.onClick.AddListener(()=>{if(!busy&&!erBusy&&loadingView==null&&!appPaused&&appFocused)action();});
            }
            return tile;
        }
        private void ERCreateRoot(string nextScreen)
        {
            ERCloseView();
            CloseModal();CloseLevelMap();SetGameplayVisible(false);
            screen=nextScreen;CancelGesture();
            string backdropId=nextScreen=="endless-lobby"&&VisualSlot.Find("ER_LOBBY_BG_01")!=null?"ER_LOBBY_BG_01":"ER_BG_01";
            erBackdrop=Panel(canvas.GetComponent<RectTransform>(),backdropId,ERTeal);
            erBackdrop.SetAsFirstSibling();Stretch(erBackdrop,0,0,1,1);
            var bg=erBackdrop.GetComponent<Image>();
            VisualSlot.Skin(bg,backdropId,ERTeal);VisualSlot.Mark(bg,backdropId);Cover(bg);
            erRoot=Panel(safe,"ER_SAFE_VIEW",Color.clear,false);Stretch(erRoot,0,0,1,1);
            erContent=ERFit(erRoot,"ER_CONTENT",0,0,1,1,9f/16f);
            erContent.gameObject.AddComponent<RectMask2D>();
        }
        private void ERCloseView()
        {
            if(erAnimation!=null){StopCoroutine(erAnimation);erAnimation=null;}
            ERCloseOverlay();
            ERResetFeel();
            if(erRoot!=null){erRoot.gameObject.SetActive(false);Destroy(erRoot.gameObject);}
            if(erBackdrop!=null){erBackdrop.gameObject.SetActive(false);Destroy(erBackdrop.gameObject);}
            erRoot=erBackdrop=erContent=erBoard=erGrid=erFx=erOverlay=erModalSafe=erModalCard=erNav=erNavBleed=null;
            erScore=erBest=erCharge=erFeedback=erBonus=null;
            erRecord=erSaleTag=erFill=erBestCrown=erBannerGlow=erSaleBannerArt=null;
            erSegments=null;
            erReferenceAspect=-1f;erReferenceHeader=null;
            erDisplayed=null;erSession=null;erPointer=null;erBusy=false;erPreview=false;erRecordShown=false;erSelected=-1;erModalKind="";
            Array.Clear(erCells,0,erCells.Length);
        }
        private void ShowEndlessLobby()
        {
            if(busy||loadingView!=null)return;
            ERCreateRoot("endless-lobby");
            Canvas.ForceUpdateCanvases();ERRefreshLobbyLayout();
            ERBuildLobbyReferenceTitle();
            // Grounded housewife + shopping cart hero balanced cleanly above the BEST SCORE top arch.
            ERArt(erContent,"ER_LOBBY_HERO","MAIN_CHAR_IDLE",-.05f,.362f,.73f,.765f);

            // Sculpted 3D BEST SCORE card with aspect-locked bounds so BEST SCORE stays strictly inside the dark-brown top dome on all devices.
            bool hasBestCard=VisualSlot.Find("ER_LOBBY_BEST_CARD_01")!=null;
            var scoreCard=(hasBestCard
                ? ERFittedArt(erContent,"ER_LOBBY_BEST","ER_LOBBY_BEST_CARD_01",.060f,.200f,.940f,.378f)
                : ERSkinImage(erContent,"ER_LOBBY_BEST",ERSkin.BestPlate,.09f,.205f,.91f,.348f)).rectTransform;
            var bestTitle=ERText(scoreCard,"ER_LOBBY_BEST_LABEL","BEST SCORE",TypographyPresetId.GameplayLabel,
                hasBestCard?.375f:.31f,hasBestCard?.625f:.66f,hasBestCard?.625f:.69f,hasBestCard?.765f:.945f,34f);
            typography.Apply(bestTitle,TypographyPresetId.GameplayLabel,
                outlineOverride:new Color32(62,18,0,255),
                colorOverride:new Color32(255,244,210,255),
                maxSizeOverride:34f,
                useOutlineOverride:true,
                useShadowOverride:true,
                shadowOverride:new Color32(42,10,0,185),
                outlineWidthOverride:0.13f,
                faceDilateOverride:0.03f,
                shadowOffsetOverride:new Vector2(0f,-0.22f),
                contentHint:"BEST SCORE");
            int bestVal=PlayerPrefs.GetInt(ERBestKey,0);
            string bestStr=bestVal.ToString("N0");
            // Center the crown + score pair optically inside the dark chocolate pill (x=0.125..0.875) regardless of digit count.
            float valWidth=Mathf.Clamp(.14f+bestStr.Length*.078f,.19f,.52f);
            float crownW=.155f;
            float gap=.024f;
            float groupW=crownW+gap+valWidth;
            float startX=Mathf.Max(.125f,.50f-groupW*.5f);
            float endX=Mathf.Min(.875f,startX+groupW);
            ERCrownArt(scoreCard,"ER_LOBBY_BEST_CROWN",startX,.20f,startX+crownW,.54f);
            var bestNum=ERText(scoreCard,"ER_LOBBY_BEST_VAL",bestStr,TypographyPresetId.RewardNumber,
                startX+crownW+gap,.19f,endX,.56f,134f);
            typography.Apply(bestNum,TypographyPresetId.RewardNumber,
                outlineOverride:new Color32(66,22,2,255),
                colorOverride:new Color32(255,242,190,255),
                alignmentOverride:TextAlignmentOptions.Left,
                maxSizeOverride:134f,
                useOutlineOverride:true,
                useShadowOverride:true,
                shadowOverride:new Color32(44,12,0,210),
                outlineWidthOverride:0.16f,
                faceDilateOverride:0.05f,
                shadowOffsetOverride:new Vector2(0f,-0.38f),
                contentHint:bestStr);

            bool playable=ERUnlocked && EndlessRushProvider.IsReady;
            string playLabel=playable?"PLAY":!ERUnlocked?$"UNLOCK AFTER LEVEL {endlessUnlockAfterLevel}":"COMING SOON";
            Action playAction=StartEndless;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Only without an engine, or when asked for: a locked mode looks locked here too.
            if(!EndlessRushProvider.IsReady||endlessForceVisualPreview){playable=true;playLabel="PREVIEW UI";playAction=StartEndlessPreview;}
#endif
            var play=ERButton(erContent,"ER_LOBBY_PLAY",playLabel,.075f,.108f,.925f,.196f,playAction);
            play.interactable=playable;play.GetComponentInChildren<TMP_Text>().fontSizeMax=playable?114f:66f;

            // Bottom 3-tab nav (Shop - Play - Challenge) matching demo 02 left frame: flush purple base, no peeking magenta strip above tabs.
            erNav=Panel(erRoot,"ER_NAV",Color.clear,false);
            var navBase=Panel(erNav,"ER_NAV_BASE",new Color32(104,32,160,255),false);Stretch(navBase,0,0,1,.58f);
            erNavBleed=Panel(erNav,"ER_NAV_BLEED",new Color32(104,32,160,255),false);
            Canvas.ForceUpdateCanvases();ERPinNav();
            ERLobbyNavTab(erNav,"ER_NAV_SHOP","ER_NAV_SHOP_ICON_01",null,"Shop",.006f,.330f,false,null);
            ERLobbyNavTab(erNav,"ER_NAV_PLAY",null,ERPlayIcon(),"Play",.335f,.665f,false,ShowLevelMap);
            ERLobbyNavTab(erNav,"ER_NAV_CHALLENGE","ER_NAV_CHALLENGE_ICON_01",null,"Challenge",.670f,.994f,true,null);
        }

        // Same bar as the map: full width at the bottom of the safe area, filled down to the edge of the screen.
        private void ERPinNav()
        {
            float width=erContent.rect.width;if(width<=0)return;
            erNav.anchorMin=erNav.anchorMax=erNav.pivot=new Vector2(.5f,0);erNav.anchoredPosition=Vector2.zero;
            erNav.sizeDelta=new Vector2(width,width*.185f);
            float below=erBackdrop.InverseTransformPoint(erRoot.TransformPoint(erRoot.rect.min)).y-erBackdrop.rect.yMin;
            erNavBleed.gameObject.SetActive(below>.5f);if(below<=.5f)return;
            erNavBleed.anchorMin=Vector2.zero;erNavBleed.anchorMax=new Vector2(1,0);erNavBleed.pivot=new Vector2(.5f,1);
            erNavBleed.anchoredPosition=new Vector2(0,2);erNavBleed.sizeDelta=new Vector2(0,below+4);
        }
        private void StartEndless()
        {
            if(!ERUnlocked||!EndlessRushProvider.IsReady)return;
            // A new seed for each run; engine controls RNG deterministically for that seed.
            IEndlessRushSession next;
            try
            {
                next=EndlessRushProvider.Create(Guid.NewGuid().GetHashCode(),Math.Max(0,PlayerPrefs.GetInt(ERBestKey,0)));
                if(next==null||next.Current==null||next.Current.IsOver||
                    next.Current.Board.Any(c=>c==EndlessSnapshot.Empty))throw new InvalidOperationException("Invalid initial Endless Rush snapshot");
            }
            catch(Exception ex)
            {
                Debug.LogError("Endless Rush start failed: "+ex.Message);
                ERShowMessage("UNAVAILABLE","Could not start the challenge. Please try again.","OK",ERCloseOverlay);return;
            }
            ERBuildGame(next.Current,false,next);
            bool saw=PlayerPrefs.GetInt(ERTutorialKey,0)==1;
            if(!saw)ERShowTutorial();
        }
        private void ERBuildGame(EndlessSnapshot initial,bool preview,IEndlessRushSession session)
        {
            ERCreateRoot("endless-game");erSession=session;erPreview=preview;ERCreateAudio();
            ERReferenceTitle();

            var register=ERFit(erContent,"ER_REGISTER",.008f,.67f,.650f,.897f,1.5f);erRegisterRoot=register;
            ERArt(register,"ER_HUD_SCORE_01","ER_HUD_SCORE_01",0,0,1,1,false,ERDarkGold);
            // Bold bright cream 3D score filling the dark chocolate screen cleanly for 0 through 999,999+.
            erScore=ERText(register,"ER_SCORE","0",TypographyPresetId.RewardNumber,.14f,.435f,.86f,.712f,184f);
            typography.Apply(erScore,TypographyPresetId.RewardNumber,
                outlineOverride:new Color32(62,18,0,255),
                colorOverride:new Color32(255,244,205,255),
                maxSizeOverride:184f,
                useOutlineOverride:true,
                useShadowOverride:true,
                shadowOverride:new Color32(38,10,0,220),
                outlineWidthOverride:0.14f,
                faceDilateOverride:0.065f,
                shadowOffsetOverride:new Vector2(0f,-0.34f),
                contentHint:"0");
            erBestCrown=ERCrownArt(register,"ER_BEST_CROWN",.24f,.235f,.36f,.372f);
            erBest=ERCleanText(register,"ER_BEST","BEST 0",TypographyPresetId.GameplayLabel,.37f,.232f,.86f,.370f,58f,ERChocolate);
            erBest.alignment=TextAlignmentOptions.Left;
            erBest.fontStyle=FontStyles.Bold;
            var track=ERPanelArt(register,"ER_RECORD_TRACK","ER_SCORE_WELL_01",ERSkin.BrownWell,.145f,.114f,.855f,.216f);
            erFill=ERPanelArt(track.rectTransform,"ER_RECORD_FILL","ER_BAR_FILL_GOLD_01",ERSkin.GoldFill,.016f,.13f,.016f,.87f);

            // Aspect-locked NEW RECORD! crown+laurel ribbon perched on the register top: text strictly inside pale-cream band (x=0.22..0.78, y=0.35..0.55).
            bool hasRecordRibbon=VisualSlot.Find("ER_NEW_RECORD_BADGE_01")!=null;
            erRecord=hasRecordRibbon
                ? ERFittedArt(register,"ER_NEW_RECORD","ER_NEW_RECORD_BADGE_01",.12f,.66f,.88f,1.12f)
                : ERRound(register,"ER_NEW_RECORD",ERGold,.12f,.84f,.88f,1.02f);
            var recLabel=ERCleanText(erRecord.rectTransform,"ER_NEW_RECORD_LABEL","NEW RECORD!",TypographyPresetId.BadgeLabel,
                hasRecordRibbon?.23f:.04f,hasRecordRibbon?.345f:.08f,hasRecordRibbon?.77f:.96f,hasRecordRibbon?.545f:.92f,
                30f,new Color32(174,30,18,255));
            recLabel.fontStyle=FontStyles.Bold;
            if(hasRecordRibbon)recLabel.OnPreRenderText+=ERArchRibbon;
            erRecord.gameObject.SetActive(false);

            var sale=ERFit(erContent,"ER_SALE",.624f,.67f,.980f,.897f,.74f);erSaleRoot=sale;
            // Existing SALE sprite has transparent padding above the eyelet; compensate without changing the asset.
            erSaleTag=ERArt(sale,"ER_SALE_TAG","FLASH_SALE_BODY_GOLD",0,0,1,1.25f,false,ERGold);
            var saleTrack=ERSkinImage(sale,"ER_SALE_TRACK",ERSkin.BrownWell,.13f,.265f,.87f,.395f);
            erChargeTrack=saleTrack.rectTransform;ERMakeChargeSegments(initial.SaleThreshold);
            var salePlaque=ERPanelArt(sale,"ER_SALE_COUNT_PLAQUE","ER_BTN_CREAM_01",ERSkin.CreamPlaque,.155f,.068f,.845f,.242f);
            salePlaque.color=new Color32(255,244,200,255);
            erCharge=ERCleanText(salePlaque.rectTransform,"ER_SALE_COUNT","0/4",TypographyPresetId.GameplayCounter,.08f,.10f,.92f,.90f,70f,ERChocolate);
            erCharge.fontStyle=FontStyles.Bold;

            erBoard=ERFit(erContent,"ER_BOARD",.004f,.055f,.996f,.62f,1);
            // Solid inner well strictly inside the 8.4% gold rim of ER_BOARD_FRAME_01 — zero teal ears poking out at top corners.
            ERSkinImage(erBoard,"ER_BOARD_OPAQUE_WELL",ERSkin.BoardWell,.076f,.076f,.924f,.924f);
            ERArt(erBoard,"ER_BOARD_FRAME_01","ER_BOARD_FRAME_01",0,0,1,1,false,ERTeal);
            // The frame art has an 8–9% opaque gold lip. Stay inside it so the upper corners and full rim remain visible.
            erGrid=Panel(erBoard,"ER_GRID",Color.clear,false);Stretch(erGrid,.085f,.085f,.915f,.915f);
            for(int index=0;index<EndlessSnapshot.Count;index++)ERBuildCell(index);
            var hit=Panel(erGrid,"ER_BOARD_INPUT",new Color(1,1,1,0));Stretch(hit,0,0,1,1);
            hit.GetComponent<Image>().raycastTarget=true;erPointer=hit.gameObject.AddComponent<EndlessRushPointer>();erPointer.Gesture=ERGesture;

            erFx=Panel(erContent,"ER_FX_LAYER",Color.clear,false);Stretch(erFx,0,0,1,1);
            erBannerGlow=ERSkinImage(erFx,"ER_BANNER_GLOW",ERSkin.BannerGlow,.02f,.60f,.98f,.68f);
            erBannerGlow.gameObject.SetActive(false);
            erSaleBannerArt=ERArt(erFx,"ER_SALE_BANNER_ART","VFX_SALE_SWEEP_TEXT",.04f,.595f,.96f,.685f,true);
            erSaleBannerArt.gameObject.SetActive(false);
            erFeedback=ERText(erFx,"ER_FEEDBACK","",TypographyPresetId.ComboFeedback,.03f,.602f,.97f,.675f,126f,TypographyPalette.TextGold,TypographyPalette.OutlineRed);
            typography.Apply(erFeedback,TypographyPresetId.ComboFeedback,
                outlineOverride:new Color32(166,18,10,255),
                colorOverride:Color.white,
                maxSizeOverride:126f,
                useOutlineOverride:true,
                useShadowOverride:true,
                shadowOverride:new Color32(92,10,4,225),
                outlineWidthOverride:0.27f,
                faceDilateOverride:0.09f,
                shadowOffsetOverride:new Vector2(0f,-0.48f),
                contentHint:"COMBO x4!");
            erFeedback.enableVertexGradient=true;
            erFeedback.colorGradient=new VertexGradient(new Color32(255,252,205,255),new Color32(255,252,205,255),new Color32(255,190,26,255),new Color32(255,190,26,255));
            erFeedback.OnPreRenderText+=ERArchTitle;
            erFeedback.gameObject.SetActive(false);

            erBonus=ERText(register,"ER_POINTS","",TypographyPresetId.GameplayCounter,.65f,.75f,1.03f,.97f,60f,TypographyPalette.TextGold,ERDarkGold);
            erBonus.gameObject.SetActive(false);
            ERRefreshReferenceLayout();
            ERRender(initial,true);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(preview)
            {
                ERButton(erContent,"ER_PREVIEW_NEXT","NEXT VISUAL STATE",.27f,.005f,.73f,.044f,ERAdvancePreview,false);
                ERText(erContent,"ER_PREVIEW_LABEL","PREVIEW",TypographyPresetId.SmallLabel,.015f,.006f,.25f,.04f,30f,TypographyPalette.TextCream,ERTeal);
            }
#endif
        }
        private void ERBuildCell(int i)
        {
            int row=i/7,col=i%7;
            float l=col/7f,b=(6-row)/7f,r=(col+1)/7f,t=(7-row)/7f;
            var root=Panel(erGrid,$"ER_CELL_R{row+1:00}_C{col+1:00}",Color.clear,false);
            Stretch(root,l,b,r,t);
            var edge=ERSkinImage(root,"ER_CELL_EDGE",ERSkin.Tile,.020f,.020f,.980f,.980f,ERTeal);
            var face=ERSkinImage(root,"ER_CELL_FACE",ERSkin.Tile,.038f,.038f,.962f,.962f,ERTile);
            var threat=ERSkinImage(root,"ER_CELL_THREAT",ERSkin.Tile,.055f,.055f,.945f,.945f,Color.clear);
            var selection=ERRound(root,"ER_CELL_SELECTION",new Color(1,.82f,.24f,.28f),.085f,.085f,.915f,.915f);
            selection.enabled=false;
            var shadow=ERSkinImage(root,"ER_ITEM_SHADOW",ERSkin.ItemShadow,.06f,.02f,.94f,.90f);
            float inset=(1-EndlessRushFeel.ProductVisualFactor)*.5f;
            var product=ERArt(root,"ER_PRODUCT","ITEM_01",inset,inset,1-inset,1-inset);
            var stamp=ERArt(root,"ER_STAMP","BOARD_SOLD_OUT_01",.04f,.04f,.96f,.96f);
            var urgency=ERSkinImage(root,"ER_WARNING_RAYS",ERSkin.Urgency,-.25f,-.25f,1.25f,1.25f);
            var glow=ERSkinImage(root,"ER_WARNING_HALO",ERSkin.NeonHalo,-.14f,-.14f,1.14f,1.14f);
            var core=ERSkinImage(root,"ER_WARNING_NEON",ERSkin.NeonCore,-.14f,-.14f,1.14f,1.14f);
            var rim=ERSkinImage(root,"ER_COUNT_RIM",ERSkin.Circle,.60f,.60f,1.12f,1.12f);
            var badge=ERSkinImage(root,"ER_COUNT_BADGE",ERSkin.Circle,.645f,.645f,1.075f,1.075f,ERWarning2);
            var number=ERCleanText(badge.rectTransform,"ER_COUNT","2",TypographyPresetId.GameplayCounter,.02f,.02f,.98f,.98f,62f,Color.white);
            urgency.enabled=glow.enabled=core.enabled=rim.enabled=false;
            erCells[i]=new ERCell{Root=root,Edge=edge,Face=face,Shadow=shadow,Product=product,Stamp=stamp,Badge=badge,Countdown=number,Threat=threat,Selection=selection,Glow=glow,CoreGlow=core,Urgency=urgency,BadgeRim=rim};
        }
        private static string ERItem(char id)
        {
            switch(id){case 'T':return "ITEM_01";case 'M':return "ITEM_02";case 'B':return "ITEM_11";case 'O':return "ITEM_12";default:return null;}
        }
        private void ERRender(EndlessSnapshot s,bool stable)
        {
            ERHud(s);erDisplayed=s;
            for(int i=0;i<erCells.Length;i++)
            {
                var tile=erCells[i];char item=s.Board[i];bool empty=item==EndlessSnapshot.Empty;
                tile.Product.rectTransform.localScale=Vector3.one;tile.Product.rectTransform.anchoredPosition=Vector2.zero;
                tile.Product.color=Color.white;
                tile.Product.sprite=empty?null:VisualSlot.Find(ERItem(item));tile.Product.enabled=!empty&&tile.Product.sprite!=null;
                if(tile.Shadow!=null)tile.Shadow.enabled=tile.Product.enabled;
                tile.Empty=empty;
                if(!empty)tile.Stamped=false;else if(stable)tile.Stamped=true;
                tile.Stamp.enabled=empty&&tile.Stamped&&tile.Stamp.sprite!=null;
                tile.Stamp.rectTransform.localScale=Vector3.one;tile.Stamp.color=Color.white;
                tile.Warning=s.RaidCells.Contains(i)?s.RaidMovesLeft:0;
                tile.Badge.enabled=tile.Warning>0;tile.Countdown.gameObject.SetActive(tile.Warning>0);
                tile.Countdown.text=tile.Warning.ToString();tile.Badge.color=tile.Warning==1?ERWarning1:ERWarning2;
                tile.Face.color=empty?new Color32(11,72,66,255):ERTile;tile.Selection.enabled=i==erSelected;
                ERWarn(tile,i,0);
            }
            // Put threatened badges/halos above neighbouring squares, but leave the hit surface on top.
            foreach(var cell in erCells)if(cell.Warning>0)cell.Root.SetAsLastSibling();
            if(erPointer!=null)erPointer.transform.SetAsLastSibling();
        }
        // A threatened slot that is already empty has nothing left to lose: its warning stays readable but steps back.
        private void ERWarn(ERCell tile,int i,float pulse)
        {
            bool warned=tile.Warning>0,quiet=warned&&tile.Empty;
            Color tint=tile.Warning==1?ERWarning1:tile.Warning==2?ERWarning2:i==erSelected?ERGold:ERTeal,badge=tile.Warning==1?ERWarning1:ERWarning2;
            badge.a=tile.Countdown.alpha=quiet?.45f:1;tile.Badge.color=badge;
            if(quiet)tint=Color.Lerp(ERTeal,tint,.35f);else if(warned&&pulse>0)tint.a=.82f+.18f*pulse;
            tile.Edge.color=tint;var badgeScale=Vector3.one*(quiet?1:1+.05f*pulse);
            tile.Badge.rectTransform.localScale=tile.BadgeRim.rectTransform.localScale=badgeScale;
            tile.BadgeRim.enabled=warned;tile.BadgeRim.color=new Color(1,.98f,.92f,quiet?.40f:1);
            // Bright white inner line + vivid purple/red halo, matching demo Warning 2 & Warning 1.
            tile.Glow.enabled=tile.CoreGlow.enabled=warned;
            Color neon=tile.Warning==1?new Color32(255,50,18,255):new Color32(206,42,255,255);
            neon.a=quiet?.22f:.84f+.16f*pulse;tile.Glow.color=neon;
            var white=Color.Lerp(Color.white,neon,.08f);white.a=quiet?.30f:.94f+.06f*pulse;tile.CoreGlow.color=white;
            tile.Urgency.enabled=warned&&!quiet&&tile.Warning==1&&!feel.reducedMotion;
            tile.Urgency.color=new Color(1,.36f,.10f,.60f+.40f*pulse);
            tile.Threat.color=!warned||quiet?Color.clear:new Color(tint.r,tint.g,tint.b,pulse>0?.05f+.06f*pulse:.065f);
        }
        private void ERGesture(int a,int b)
        {
            if(erBusy||erPreview||erSession==null||erOverlay!=null||screen!="endless-game"||
                appPaused||!appFocused||erDisplayed==null||erDisplayed.IsOver||a<0||a>=49||b<0||b>=49)return;
            if(a==b)
            {
                if(erDisplayed.Board[a]==EndlessSnapshot.Empty){erSelected=-1;return;}
                if(erSelected==a){erSelected=-1;return;}
                if(erSelected<0||Math.Abs(erSelected/7-a/7)+Math.Abs(erSelected%7-a%7)!=1){erSelected=a;return;}
                b=a;a=erSelected;
            }
            erSelected=-1;ERFinishInvalid();
            EndlessMove m;
            try { m=erSession.TrySwap(a,b); }
            catch(Exception ex){Debug.LogError("Endless Rush move failed: "+ex.Message);ERShowMessage("UNAVAILABLE","Unable to continue this run.","HOME",ShowEndlessLobby);return;}
            if(m==null||!m.Accepted){ERInvalid(a,b);return;}
            erBusy=true;erPointer.Cancel();
            // Score persists only after accepted stable engine moves; never from animation or preview.
            ERSaveRecord(m.Final);
            erAnimation=StartCoroutine(ERPlayMove(m));
        }
        private void ERSaveRecord(EndlessSnapshot stable)
        {
            if(erPreview)return;
            var previous=PlayerPrefs.GetInt(ERBestKey,0);
            if(stable.Score>previous){PlayerPrefs.SetInt(ERBestKey,stable.Score);PlayerPrefs.Save();}
        }

        // Full-bleed modal dim covers notch & home bar on the root Canvas; card lives safely inside ER_MODAL_SAFE.
        private RectTransform ERModal(string id,float aspect=.84f,float topMargin=.10f,float bottomMargin=.10f)
        {
            ERCloseOverlay();erModalKind=id;erPointer?.Cancel();erSelected=-1;
            var canvasRoot=canvas!=null?canvas.GetComponent<RectTransform>():erRoot;
            erOverlay=Panel(canvasRoot,id,new Color32(8,26,34,206));Stretch(erOverlay,0,0,1,1);
            erOverlay.GetComponent<Image>().raycastTarget=true;erOverlay.SetAsLastSibling();
            erModalSafe=Panel(erOverlay,id+"_SAFE",Color.clear,false);
            ERSyncModalSafeArea();
            var card=ERFit(erModalSafe,id+"_CARD_BOUNDS",.06f,bottomMargin,.94f,1f-topMargin,aspect);
            erModalCard=card;
            bool hasCardArt=VisualSlot.Find("ER_MODAL_CARD_01")!=null;
            if(hasCardArt)
            {
                var bg=ERPanelArt(card,id+"_BODY","ER_MODAL_CARD_01",ERSkin.CreamPlaque,0,0,1,1);
                VisualSlot.Mark(bg,id+"_BODY");
            }
            else
            {
                ERRound(card,id+"_EDGE",ERGold,0,0,1,1);
                ERRound(card,id+"_BODY",Cream,.026f,.028f,.974f,.972f);
            }
            erModalOpenElapsed=feel.reducedMotion?1f:0f;
            if(!feel.reducedMotion)card.localScale=Vector3.one*.92f;
            return card;
        }
        private void ERSyncModalSafeArea()
        {
            if(erModalSafe==null||safe==null)return;
            erModalSafe.anchorMin=safe.anchorMin;erModalSafe.anchorMax=safe.anchorMax;
            erModalSafe.offsetMin=Vector2.zero;erModalSafe.offsetMax=Vector2.zero;
        }
        private void ERModalRibbonHeader(RectTransform card,string id,string heading,float yBottom,float yTop,float maxFont=66f)
        {
            bool hasRibbon=VisualSlot.Find("ER_MODAL_RIBBON_01")!=null;
            RectTransform host=card;
            if(hasRibbon)
            {
                var ribbon=ERFittedArt(card,id+"_RIBBON","ER_MODAL_RIBBON_01",-.05f,yBottom,1.05f,yTop);
                host=ribbon.rectTransform;
            }
            // Measured red face of ER_MODAL_RIBBON_01: x=0.20..0.80, y=0.26..0.78; keep text strictly inside with cozy breathing room.
            var t=ERText(host,id,heading,TypographyPresetId.ScreenTitle,
                hasRibbon?.225f:.08f,hasRibbon?.30f:yBottom,hasRibbon?.775f:.92f,hasRibbon?.79f:yTop,maxFont);
            typography.Apply(t,TypographyPresetId.ScreenTitle,
                outlineOverride:new Color32(138,20,10,255),
                colorOverride:new Color32(255,248,224,255),
                maxSizeOverride:maxFont,
                useOutlineOverride:true,
                useShadowOverride:true,
                shadowOverride:new Color32(84,12,4,210),
                outlineWidthOverride:0.18f,
                faceDilateOverride:0.055f,
                shadowOffsetOverride:new Vector2(0f,-0.32f),
                contentHint:heading);
            if(hasRibbon)t.OnPreRenderText+=ERArchRibbon;
        }
        private void ERCloseOverlay()
        {
            if(erOverlay!=null){erOverlay.gameObject.SetActive(false);Destroy(erOverlay.gameObject);}
            erOverlay=null;erModalSafe=null;erModalCard=null;erModalKind="";
        }
        private void ERShowMessage(string titleText,string body,string buttonText,Action action)
        {
            var card=ERModal("ER_MESSAGE",1.06f,.22f,.22f);
            ERModalRibbonHeader(card,"ER_MESSAGE_TITLE",titleText,.82f,1.12f,62f);
            ERCleanText(card,"ER_MESSAGE_BODY",body,TypographyPresetId.BodyText,.12f,.38f,.88f,.78f,46f,ERChocolate,true);
            ERButton(card,"ER_MESSAGE_OK",buttonText,.14f,.10f,.86f,.31f,action);
        }
        private void ERShowTutorial()
        {
            // Faithful to approved demo 02 center frame: compact wide card, curved red ribbon, glowing purple 2 -> gold 3D arrow -> glowing red 1 (zero glow clipping on card frame).
            var card=ERModal("ER_TUTORIAL",.98f,.18f,.20f);
            ERModalRibbonHeader(card,"ER_TUT_TITLE","WATCH OUT!",.82f,1.11f,66f);
            ERMiniWarning(card,2,.12f,.485f,.39f,.775f);
            if(VisualSlot.Find("ER_ARROW_RIGHT_01")!=null)
                ERArt(card,"ER_TUT_ARROW","ER_ARROW_RIGHT_01",.435f,.560f,.565f,.695f,true);
            else
                ERText(card,"ER_TUT_ARROW","→",TypographyPresetId.RewardNumber,.43f,.50f,.57f,.73f,68f,ERGold,ERDarkGold);
            ERMiniWarning(card,1,.61f,.485f,.88f,.775f);
            var instruction=ERCleanText(card,"ER_TUT_BODY","Clear glowing items\nbefore they get grabbed!",TypographyPresetId.Tutorial,.11f,.265f,.89f,.445f,46f,ERChocolate,true);
            instruction.fontStyle=FontStyles.Bold;
            ERButton(card,"ER_TUT_OK","GOT IT",.14f,.075f,.86f,.235f,()=>
            {
                ERLessonSeen();ERCloseOverlay();
            });
        }
        private void ERShowSaleTutorial(int threshold)
        {
            var card=ERModal("ER_SALE_TUTORIAL",.94f,.18f,.20f);
            ERModalRibbonHeader(card,"ER_SALE_TUT_TITLE","FLASH SALE!",.82f,1.11f,64f);
            var tagBox=ERFit(card,"ER_SALE_TUT_TAG_BOX",.26f,.465f,.74f,.815f,.74f);
            ERArt(tagBox,"ER_SALE_TUT_TAG","FLASH_SALE_BODY_GOLD",0,0,1,1.25f,false,ERGold);
            var previewTrack=ERSkinImage(tagBox,"ER_SALE_TUT_TRACK",ERSkin.BrownWell,.13f,.265f,.87f,.395f);
            for(int i=0;i<4;i++)
            {
                float x0=.038f+i*(.213f+.024f);
                var seg=ERSkinImage(previewTrack.rectTransform,"ER_SALE_TUT_SEG_"+i,ERSkin.AmberSegment,x0,.14f,x0+.213f,.86f);
                if(i<3)ERSkinImage(seg.rectTransform,"ER_SALE_TUT_FILL_"+i,ERSkin.GoldFill,0,0,1,1);
            }
            var previewCount=ERPanelArt(tagBox,"ER_SALE_TUT_COUNT_BG","ER_BTN_CREAM_01",ERSkin.CreamPlaque,.155f,.068f,.845f,.242f);
            previewCount.color=new Color32(255,244,200,255);
            var pcText=ERCleanText(previewCount.rectTransform,"ER_SALE_TUT_COUNT",$"3/{threshold}",TypographyPresetId.GameplayCounter,.08f,.10f,.92f,.90f,54f,ERChocolate);
            pcText.fontStyle=FontStyles.Bold;
            var instruction=ERCleanText(card,"ER_SALE_TUT_BODY",$"Match to charge. Every {threshold} valid moves restock empty slots.",TypographyPresetId.Tutorial,.13f,.265f,.87f,.435f,41f,ERChocolate,true);
            instruction.fontStyle=FontStyles.Bold;
            ERButton(card,"ER_SALE_TUT_OK","GOT IT",.14f,.075f,.86f,.235f,()=>
            {ERLessonSeen();ERCloseOverlay();});
        }
        // However a lesson is closed, it was seen: the button and the system Back both land here.
        private void ERLessonSeen()
        {
            string key=erModalKind=="ER_TUTORIAL"?ERTutorialKey:erModalKind=="ER_SALE_TUTORIAL"?ERSaleTutKey:null;
            if(key==null||erPreview)return;
            PlayerPrefs.SetInt(key,1);PlayerPrefs.Save();
        }
        private void ERMiniWarning(RectTransform parent,int moves,float l,float b,float r,float t)
        {
            var root=ERFit(parent,"ER_TUT_CELL_"+moves,l,b,r,t,1);
            Color neon=moves==1?new Color32(255,52,18,255):new Color32(206,44,255,255);
            ERSkinImage(root,"ER_TUT_EDGE",ERSkin.Tile,.04f,.04f,.96f,.96f,ERTile);
            ERSkinImage(root,"ER_TUT_SHADOW",ERSkin.ItemShadow,.10f,.06f,.90f,.86f);
            ERArt(root,"ER_TUT_ITEM","ITEM_12",.08f,.08f,.92f,.92f,true);
            if(moves==1)
            {
                var rays=ERSkinImage(root,"ER_TUT_RAYS",ERSkin.Urgency,-.26f,-.26f,1.26f,1.26f);
                rays.color=new Color(1,.36f,.10f,.92f);
            }
            var halo=ERSkinImage(root,"ER_TUT_HALO",ERSkin.NeonHalo,-.14f,-.14f,1.14f,1.14f);halo.color=neon;
            var core=ERSkinImage(root,"ER_TUT_CORE",ERSkin.NeonCore,-.14f,-.14f,1.14f,1.14f);core.color=Color.Lerp(Color.white,neon,.08f);
            ERSkinImage(root,"ER_TUT_BADGE_RIM",ERSkin.Circle,.62f,.62f,1.10f,1.10f,new Color32(255,250,238,255));
            var badge=ERSkinImage(root,"ER_TUT_BADGE",ERSkin.Circle,.665f,.665f,1.055f,1.055f,moves==2?ERWarning2:ERWarning1);
            ERCleanText(badge.rectTransform,"ER_TUT_MOVES",moves.ToString(),TypographyPresetId.GameplayCounter,.04f,.04f,.96f,.96f,68f,Color.white);
        }
        private void ERShowResult(EndlessSnapshot final)
        {
            // Faithful to approved demo 02 right frame: angry housewife + steam (or cheering hero for New Record) peeking
            // above a curved 3D red ribbon, sculpted cream/gold card, recessed chocolate score well, crown+best, progress pill, TRY AGAIN & HOME.
            screen="endless-result";
            bool isRecord=final.Score>final.BestAtStart;
            var card=ERModal("ER_RESULT",.72f,.20f,.10f);

            // Character peeks dynamically above the top of the card behind the red ribbon!
            string charAsset=isRecord
                ?(VisualSlot.Find("WIN_PLAYER_CHEER")!=null?"WIN_PLAYER_CHEER":"MAIN_CHAR_WIN")
                :(VisualSlot.Find("LOSE_PLAYER_ANGRY")!=null?"LOSE_PLAYER_ANGRY":"MAIN_CHAR_LOSE");
            var hero=ERArt(card,"ER_RESULT_CHARACTER",charAsset,.10f,.93f,.90f,1.35f,true);
            if(!isRecord&&VisualSlot.Find("LOSE_PLAYER_STEAM")!=null)
            {
                ERArt(card,"ER_RESULT_STEAM_L","LOSE_PLAYER_STEAM",.01f,1.03f,.24f,1.19f,true);
                var sr=ERArt(card,"ER_RESULT_STEAM_R","LOSE_PLAYER_STEAM",.76f,1.03f,.99f,1.19f,true);
                sr.rectTransform.localScale=new Vector3(-1f,1f,1f);
            }

            string heading=isRecord?"NEW RECORD!":final.Loss==EndlessLossReason.SoldOut?"SOLD OUT!":"NO MOVES!";
            ERModalRibbonHeader(card,"ER_RESULT_TITLE",heading,.85f,1.09f,66f);

            var scoreLbl=ERCleanText(card,"ER_RESULT_SCORE_LABEL","SCORE",TypographyPresetId.GameplayLabel,.12f,.780f,.88f,.845f,46f,ERChocolate);
            scoreLbl.fontStyle=FontStyles.Bold;

            var scorePanel=ERPanelArt(card,"ER_RESULT_SCORE_PANEL","ER_SCORE_WELL_01",ERSkin.BrownWell,.11f,.595f,.89f,.768f);
            var scoreVal=ERText(scorePanel.rectTransform,"ER_RESULT_SCORE",final.Score.ToString("N0"),TypographyPresetId.RewardNumber,.06f,.06f,.94f,.94f,122f);
            typography.Apply(scoreVal,TypographyPresetId.RewardNumber,
                outlineOverride:new Color32(62,18,0,255),
                colorOverride:new Color32(255,244,205,255),
                maxSizeOverride:122f,
                useOutlineOverride:true,
                useShadowOverride:true,
                shadowOverride:new Color32(38,10,0,210),
                outlineWidthOverride:0.15f,
                faceDilateOverride:0.055f,
                shadowOffsetOverride:new Vector2(0f,-0.34f),
                contentHint:final.Score.ToString("N0"));

            // Crown + BEST SCORE optically centered on one line inside the cream safe zone.
            string bestLine="BEST SCORE  "+final.BestScore.ToString("N0");
            float bTextW=Mathf.Clamp(.26f+bestLine.Length*.027f,.44f,.62f);
            float bCrownW=.095f, bGap=.018f;
            float bStartX=Mathf.Max(.11f,.50f-(bCrownW+bGap+bTextW)*.5f);
            ERCrownArt(card,"ER_RESULT_CROWN",bStartX,.498f,bStartX+bCrownW,.566f);
            var bestText=ERCleanText(card,"ER_RESULT_BEST",bestLine,TypographyPresetId.GameplayLabel,bStartX+bCrownW+bGap,.498f,Mathf.Min(.89f,bStartX+bCrownW+bGap+bTextW+.05f),.566f,42f,ERChocolate);
            bestText.alignment=TextAlignmentOptions.Left;
            bestText.fontStyle=FontStyles.Bold;

            float ratio=final.BestScore==0?0:Mathf.Clamp01((float)final.Score/final.BestScore);
            var track=ERPanelArt(card,"ER_RESULT_TRACK","ER_SCORE_WELL_01",ERSkin.BrownWell,.11f,.408f,.73f,.470f);
            var fillImg=ERPanelArt(track.rectTransform,"ER_RESULT_FILL","ER_BAR_FILL_GOLD_01",ERSkin.GoldFill,.016f,.13f,.016f+.968f*ratio,.87f);
            fillImg.enabled=ratio>.001f;
            var pct=ERCleanText(card,"ER_RESULT_PERCENT",Mathf.RoundToInt(ratio*100)+"%",TypographyPresetId.GameplayLabel,.745f,.404f,.900f,.474f,40f,ERChocolate);
            pct.fontStyle=FontStyles.Bold;

            ERButton(card,"ER_RETRY","TRY AGAIN",.11f,.218f,.89f,.356f,()=>{if(erPreview){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                StartEndlessPreview();
#endif
            }else StartEndless();});
            ERButton(card,"ER_RESULT_HOME","HOME",.24f,.085f,.76f,.185f,ShowEndlessLobby,false);

            if(final.Score<=final.BestAtStart)ERSound(FeedbackPlanner.LoseSound,.9f,1,true);
            else if(!erRecordShown)ERSound(FeedbackPlanner.WinSound,.78f,1.1f,true); // a first record has no badge during the run
        }
        private void ERShowSettings()
        {
            var card=ERModal("ER_SETTINGS_MODAL",.90f,.17f,.17f);
            ERModalRibbonHeader(card,"ER_SETTINGS_TITLE","SETTINGS",.84f,1.12f,64f);
            ERSettingToggleRow(card,"ER_SOUND","SOUND","SET_SOUND_ICON",enableSound,.65f,.80f,()=>{enableSound=!enableSound;if(!enableSound){erCueVoice?.Stop();erAccentVoice?.Stop();}SaveSettings();ERShowSettings();});
            ERSettingToggleRow(card,"ER_HAPTIC","VIBRATION","SET_VIBRATION_ICON",enableHaptics,.47f,.62f,()=>{enableHaptics=!enableHaptics;SaveSettings();ERShowSettings();});
            ERSettingToggleRow(card,"ER_MOTION","REDUCED MOTION",null,feel.reducedMotion,.29f,.44f,()=>{feel.reducedMotion=!feel.reducedMotion;SaveSettings();ERShowSettings();});
            ERButton(card,"ER_SETTINGS_CLOSE","RESUME",.14f,.085f,.86f,.240f,ERCloseOverlay);
        }
        private void ERSettingToggleRow(RectTransform card,string id,string label,string iconAsset,bool isOn,float y0,float y1,Action click)
        {
            var row=ERPanelArt(card,id,"ER_BTN_CREAM_01",ERSkin.CreamPlaque,.10f,y0,.90f,y1);
            row.raycastTarget=true;
            var btn=row.gameObject.AddComponent<Button>();btn.targetGraphic=row;
            btn.onClick.AddListener(()=>{if(!erBusy&&!appPaused&&appFocused)click();});
            bool hasIcon=iconAsset!=null&&VisualSlot.Find(iconAsset)!=null;
            if(hasIcon)ERArt(row.rectTransform,id+"_ICON",iconAsset,.05f,.18f,.17f,.82f,true);
            var txt=ERCleanText(row.rectTransform,id+"_TEXT",label,TypographyPresetId.GameplayLabel,hasIcon?.19f:.08f,.14f,.69f,.86f,40f,ERChocolate);
            txt.alignment=TextAlignmentOptions.Left;txt.fontStyle=FontStyles.Bold;
            string toggleAsset=isOn?"SET_TOGGLE_ON":"SET_TOGGLE_OFF";
            if(VisualSlot.Find(toggleAsset)!=null)
                ERArt(row.rectTransform,id+"_TOGGLE",toggleAsset,.71f,.15f,.94f,.85f,true);
            else
                ERCleanText(row.rectTransform,id+"_STATE",isOn?"ON":"OFF",TypographyPresetId.GameplayLabel,.72f,.14f,.94f,.86f,38f,isOn?TypographyPalette.TextPositive:TypographyPalette.TextSoftBrown);
        }
        private void ERBack()
        {
            if(erBusy)return;
            if(erOverlay!=null)
            {
                if(erModalKind=="ER_RESULT"){ShowEndlessLobby();return;}
                ERLessonSeen();ERCloseOverlay();return;
            }
            if(screen=="endless-lobby"){ShowLevelMap();return;}
            if(screen=="endless-game")
            {
                var card=ERModal("ER_LEAVE",1.04f,.21f,.21f);
                ERModalRibbonHeader(card,"ER_LEAVE_TITLE","LEAVE RUN?",.82f,1.12f,64f);
                var body=ERCleanText(card,"ER_LEAVE_BODY","Your best score is saved.",TypographyPresetId.BodyText,.12f,.59f,.88f,.80f,46f,ERChocolate,true);
                body.fontStyle=FontStyles.Bold;
                ERButton(card,"ER_LEAVE_RESUME","KEEP PLAYING",.12f,.33f,.88f,.55f,ERCloseOverlay);
                ERButton(card,"ER_LEAVE_CONFIRM","LEAVE",.22f,.095f,.78f,.285f,ShowEndlessLobby,false);
            }
            else ShowEndlessLobby();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Editor-only visual fixtures. The second scenario is a precomputed legal seven-wave
        // cascade used to exercise actual Match/Gravity presentation, not a runtime engine.
        private static readonly string[] ERPreviewBoard=
        {
            "T...O..","BOMTBMO","MTBOTBB","OBMTBOM","TMOBMT O".Replace(" ",""),"BOTMOBT","MTBO MTB".Replace(" ","")
        };
        private static readonly int[] ERPreviewTargets={8,19,31,41}; // R2C2,R3C6,R5C4,R6C7
        private static readonly string[] ERPreviewComboBoard=
        {
            "OBOTBBO","MBOBOTM","TOMMBBM","OMBTBMO","BMOMOTO","OOMBBTB","TMMOBOB"
        };
        private static readonly int[][] ERPreviewComboWaves=
        {
            new[]{30,37,44},new[]{30,31,32},new[]{25,32,39,46},
            new[]{45,46,47},new[]{44,45,46},new[]{35,36,37},new[]{29,36,43}
        };
        private static EndlessSnapshot ERPreviewState(IEnumerable<char> board,int score,int charge,int turn,
            int warning=0,EndlessLossReason loss=EndlessLossReason.None)
            =>new EndlessSnapshot(board,score,5000,charge,4,turn,warning>0?ERPreviewTargets:Array.Empty<int>(),warning,loss);
        private static EndlessFrame ERPreviewGravity(EndlessSnapshot before)
        {
            var board=Enumerable.Repeat(EndlessSnapshot.Empty,49).ToArray();
            var motions=new List<EndlessMotion>();
            for(int c=0;c<7;c++)
            {
                int w=6;for(int r=6;r>=0;r--)
                {
                    int from=r*7+c;if(before.Board[from]==EndlessSnapshot.Empty)continue;
                    int to=w--*7+c;board[to]=before.Board[from];
                    if(from!=to)motions.Add(new EndlessMotion(from,to));
                }
            }
            var after=ERPreviewState(board,before.Score,before.SaleCharge,before.Turn);
            return new EndlessFrame(EndlessFrameKind.Gravity,after,motions.Select(m=>m.To).Distinct(),0,motions);
        }
        private void StartEndlessPreview()
        {
            erPreviewStep=0;ERBuildGame(ERPreviewState(string.Concat(ERPreviewBoard),3240,2,0),true,null);ERShowTutorial();
        }
        private void ERPreviewPlay(IReadOnlyList<EndlessFrame> frames)
        {
            var final=frames[frames.Count-1].After;
            erBusy=true;erAnimation=StartCoroutine(ERPlayMove(new EndlessMove(true,frames,final)));
        }
        private void ERAdvancePreview()
        {
            if(!erPreview||erBusy||erOverlay!=null)return;
            erPreviewStep=Math.Min(6,erPreviewStep+1);
            int step=erPreviewStep;
            if(step<=2)
            {
                ERRender(ERPreviewState(erDisplayed.Board,step==1?3240:3480,step==1?2:3,step,step==1?2:1),true);
                return;
            }
            if(step==3)
            {
                var board=erDisplayed.Board.ToArray();
                var taken=ERPreviewTargets.Where(i=>board[i]!=EndlessSnapshot.Empty).ToArray();
                foreach(int i in taken)board[i]=EndlessSnapshot.Empty;
                var takenState=ERPreviewState(board,erDisplayed.Score,3,3);
                var raid=new EndlessFrame(EndlessFrameKind.Raid,takenState,taken);
                ERPreviewPlay(new[]{raid,ERPreviewGravity(takenState)});
                return;
            }
            if(step==4)
            {
                var board=erDisplayed.Board.ToArray();
                var refill=Enumerable.Range(0,49).Where(i=>board[i]==EndlessSnapshot.Empty)
                    .OrderBy(i=>i%7).ThenByDescending(i=>i/7).Take(12).ToArray();
                foreach(int i in refill)board[i]="TMBO"[(i+i/7)%4];
                ERPreviewPlay(new[]{new EndlessFrame(EndlessFrameKind.Sale,ERPreviewState(board,erDisplayed.Score,0,4),refill)});
                return;
            }
            if(step==5)
            {
                // A distinctly labelled new fixture, not an unexplained refill into the previous board.
                ERFinishStamps();ERStopChargeFlight();erHudReady=false;erRecordShown=false;
                erBonus.gameObject.SetActive(false);erFeedback.gameObject.SetActive(false);
                if(erBannerGlow!=null)erBannerGlow.gameObject.SetActive(false);
                if(erSaleBannerArt!=null)erSaleBannerArt.gameObject.SetActive(false);
                var previewLabel=erContent.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name=="ER_PREVIEW_LABEL");
                if(previewLabel!=null)previewLabel.text="7x SAMPLE";
                char[] board=string.Concat(ERPreviewComboBoard).ToCharArray();int score=4380;
                ERRender(ERPreviewState(board,score,0,5),true);
                const int a=30,b=31;char temp=board[a];board[a]=board[b];board[b]=temp;
                var frames=new List<EndlessFrame>{new EndlessFrame(EndlessFrameKind.Swap,ERPreviewState(board,score,0,5),new[]{a,b})};
                for(int wave=0;wave<ERPreviewComboWaves.Length;wave++)
                {
                    int[] hits=ERPreviewComboWaves[wave];
                    foreach(int i in hits)board[i]=EndlessSnapshot.Empty;
                    score+=hits.Length*(wave+1)*10; // fixed QA scoring, never used by the engine
                    var match=ERPreviewState(board,score,0,5);
                    frames.Add(new EndlessFrame(EndlessFrameKind.Match,match,hits,wave+1));
                    var gravity=ERPreviewGravity(match);frames.Add(gravity);board=gravity.After.Board.ToArray();
                }
                frames.Add(new EndlessFrame(EndlessFrameKind.Stable,ERPreviewState(board,score,1,5),Array.Empty<int>()));
                ERPreviewPlay(frames);
                return;
            }
            // Result preview: consume the terminal fixture snapshot, don't write PlayerPrefs.
            var terminal=ERPreviewState(erDisplayed.Board,erDisplayed.Score,erDisplayed.SaleCharge,6,0,EndlessLossReason.NoMoves);
            ERRender(terminal,true);ERFinalizeScore();ERShowResult(terminal);
        }
#endif
    }
}
