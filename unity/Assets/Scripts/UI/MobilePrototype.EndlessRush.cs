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
        private static readonly Color ERTeal=new Color32(13,89,89,255), ERTile=new Color32(15,91,84,255),
            ERGold=new Color32(255,192,31,255), ERDarkGold=new Color32(133,65,16,255),
            ERWarning2=new Color32(205,70,255,255), ERWarning1=new Color32(255,71,62,255);
        private RectTransform erRoot,erBackdrop,erContent,erBoard,erGrid,erFx,erOverlay,erNav,erNavBleed;
        private TMP_Text erScore,erBest,erCharge,erFeedback,erBonus;
        private Image erRecord, erSaleTag, erFill;
        private Image[] erSegments;
        private readonly ERCell[] erCells=new ERCell[EndlessSnapshot.Count];
        private EndlessRushPointer erPointer;
        private IEndlessRushSession erSession;
        private EndlessSnapshot erDisplayed;
        private Coroutine erAnimation;
        private bool erBusy,erPreview,erRecordShown;
        private int erSelected=-1,erPreviewStep;
        private string erModalKind="";
        private static Sprite erRounded;
        private static Texture2D erRoundedTexture;
        private static Sprite erPlayIcon;
        private sealed class ERCell
        {
            public RectTransform Root;
            public Image Edge, Face, Product, Stamp, Badge, Threat, Selection, Glow, CoreGlow, Urgency, BadgeRim;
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
            const int n=64;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="ER_RUNTIME_PLAY",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float edge=Mathf.Min(x-12f,(54f-x)*.5f-Mathf.Abs(y+.5f-n*.5f)*.9f);
                pixels[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(Mathf.Clamp01(edge+.5f)*255));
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
        private Button ERButton(RectTransform parent,string id,string label,float x0,float y0,float x1,float y1,Action action,bool primary=true)
        {
            var r=ERroundButton(parent,id,x0,y0,x1,y1,primary);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r;b.onClick.AddListener(()=>{if(!erBusy&&!appPaused&&appFocused)action();});
            ERText(r.rectTransform,id+"_TEXT",label,primary?TypographyPresetId.PrimaryButton:TypographyPresetId.SecondaryButton,
                .055f,.12f,.945f,.89f,76f,primary?TypographyPalette.TextWhite:TypographyPalette.TextDarkBrown,
                primary?TypographyPalette.OutlineGreen:TypographyPalette.OutlineBrown);
            return b;
        }
        private Image ERroundButton(RectTransform parent,string id,float x0,float y0,float x1,float y1,bool primary)
        {
            var image=ERRound(parent,id,primary?new Color32(55,177,16,255):new Color32(255,224,161,255),x0,y0,x1,y1);
            if(primary&&VisualSlot.Find("UI_BUTTON_PRIMARY")!=null)
                SkinPanel(image,"UI_BUTTON_PRIMARY",image.color);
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
            bool lobby=screen=="endless-lobby"&&id.StartsWith("ER_NAV_");
            var tile=lobby?ERSkinImage(parent,id,active?ERSkin.GoldFill:ERSkin.PurpleTab,left,.015f,right,.995f):ERRound(parent,id,active?ERGold:Color.clear,left,.045f,right,.96f);
            tile.raycastTarget=action!=null;
            if(asset!=null)ERArt(tile.rectTransform,id+"_ICON",asset,.11f,.03f,.89f,.98f);
            if(action!=null)
            {
                var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=tile;
                button.transition=Selectable.Transition.None;
                button.onClick.AddListener(()=>{if(!busy&&!erBusy&&loadingView==null&&!appPaused&&appFocused)action();});
            }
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
            ERResetFeel();
            if(erRoot!=null){erRoot.gameObject.SetActive(false);Destroy(erRoot.gameObject);}
            if(erBackdrop!=null){erBackdrop.gameObject.SetActive(false);Destroy(erBackdrop.gameObject);}
            erRoot=erBackdrop=erContent=erBoard=erGrid=erFx=erOverlay=erNav=erNavBleed=null;
            erScore=erBest=erCharge=erFeedback=erBonus=null;erRecord=erSaleTag=erFill=null;erSegments=null;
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
            // The checkout register is part of the new lobby-only background; no second empty score HUD.
            ERArt(erContent,"ER_LOBBY_HERO","MAIN_CHAR_IDLE",-.04f,.32f,.74f,.75f);
            var scoreCard=ERSkinImage(erContent,"ER_LOBBY_BEST",ERSkin.BestPlate,.09f,.205f,.91f,.348f).rectTransform;
            ERText(scoreCard,"ER_LOBBY_BEST_LABEL","BEST SCORE",TypographyPresetId.GameplayLabel,.19f,.66f,.81f,.945f,68f,new Color32(255,237,185,255),new Color32(113,43,6,255));
            ERSkinImage(scoreCard,"ER_LOBBY_BEST_CROWN",ERSkin.Crown,.15f,.16f,.34f,.64f);
            ERText(scoreCard,"ER_LOBBY_BEST_VAL",PlayerPrefs.GetInt(ERBestKey,0).ToString("N0"),TypographyPresetId.RewardNumber,.34f,.12f,.89f,.68f,160f,new Color32(255,229,130,255),new Color32(113,43,6,255));
            bool playable=ERUnlocked && EndlessRushProvider.IsReady;
            string playLabel=playable?"PLAY":!ERUnlocked?$"UNLOCK AFTER LEVEL {endlessUnlockAfterLevel}":"COMING SOON";
            Action playAction=StartEndless;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Only without an engine, or when asked for: a locked mode looks locked here too.
            if(!EndlessRushProvider.IsReady||endlessForceVisualPreview){playable=true;playLabel="PREVIEW UI";playAction=StartEndlessPreview;}
#endif
            var play=ERButton(erContent,"ER_LOBBY_PLAY",playLabel,.075f,.111f,.925f,.202f,playAction);
            play.interactable=playable;play.GetComponentInChildren<TMP_Text>().fontSizeMax=playable?118f:76f;
            var nav=ERArt(erRoot,"ER_NAV","MAIN_NAV_01",0,0,1,.10f,false,MapPurple);erNav=nav.rectTransform;
            erNavBleed=Panel(erNav,"ER_NAV_BLEED",nav.sprite!=null?new Color32(128,54,209,255):MapPurple);
            Canvas.ForceUpdateCanvases();ERPinNav();
            ERNavTile(nav.rectTransform,"ER_NAV_SHOP","MAIN_SHOP_01",0,.32f,false,null);
            var home=ERSkinImage(nav.rectTransform,"ER_NAV_PLAY",ERSkin.PurpleTab,.333f,.015f,.666f,.995f);
            home.raycastTarget=true;var homeButton=home.gameObject.AddComponent<Button>();homeButton.targetGraphic=home;
            homeButton.onClick.AddListener(()=>{if(!appPaused&&!erBusy)ShowLevelMap();});
            var playIcon=ERArt(home.rectTransform,"ER_NAV_PLAY_ICON","ER_NAV_PLAY_ICON",.15f,.47f,.85f,.93f);
            playIcon.sprite=ERPlayIcon();playIcon.color=Color.white;playIcon.preserveAspect=true;playIcon.enabled=true;
            ERText(home.rectTransform,"ER_NAV_PLAY_LABEL","Play",TypographyPresetId.PrimaryButton,.07f,.04f,.93f,.46f,43f);
            ERNavTile(nav.rectTransform,"ER_NAV_CHALLENGE","MAIN_CHALLENGE_01",.67f,1,true,null);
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
            ERIconButton(erContent,"ER_BACK",ERSkin.BackArrow,.035f,.15f,ERBack);
            ERIconButton(erContent,"ER_SETTINGS",ERSkin.Gear,.85f,.965f,ERShowSettings);

            var register=ERFit(erContent,"ER_REGISTER",.065f,.67f,.665f,.897f,1.5f);erRegisterRoot=register;
            ERArt(register,"ER_HUD_SCORE_01","ER_HUD_SCORE_01",0,0,1,1,false,ERDarkGold);
            erScore=ERText(register,"ER_SCORE","0",TypographyPresetId.RewardNumber,.14f,.435f,.86f,.725f,156f,new Color32(255,237,182,255),ERDarkGold);
            ERSkinImage(register,"ER_BEST_CROWN",ERSkin.Crown,.175f,.205f,.305f,.375f);
            erBest=ERText(register,"ER_BEST","BEST 0",TypographyPresetId.GameplayLabel,.31f,.20f,.88f,.37f,65f,new Color32(116,43,8,255),Color.clear);
            erBest.alignment=TextAlignmentOptions.Left;
            var track=ERSkinImage(register,"ER_RECORD_TRACK",ERSkin.BrownWell,.16f,.085f,.84f,.205f);
            erFill=ERSkinImage(track.rectTransform,"ER_RECORD_FILL",ERSkin.GoldFill,.015f,.13f,.015f,.87f);
            erRecord=ERRound(erContent,"ER_NEW_RECORD",ERGold,.035f,.858f,.415f,.902f); // clear of ER_POINTS
            ERText(erRecord.rectTransform,"ER_NEW_RECORD_LABEL","NEW RECORD!",TypographyPresetId.BadgeLabel,.03f,.05f,.97f,.95f,46f,ERDarkGold,Color.clear);
            erRecord.gameObject.SetActive(false);

            var sale=ERFit(erContent,"ER_SALE",.675f,.67f,.955f,.897f,.72f);erSaleRoot=sale;
            // Existing SALE sprite has transparent padding above the eyelet; compensate without changing the asset.
            erSaleTag=ERArt(sale,"ER_SALE_TAG","FLASH_SALE_BODY_GOLD",0,0,1,1.25f,false,ERGold);
            var saleTrack=ERSkinImage(sale,"ER_SALE_TRACK",ERSkin.BrownWell,.12f,.235f,.88f,.36f);
            erChargeTrack=saleTrack.rectTransform;ERMakeChargeSegments(initial.SaleThreshold);
            ERSkinImage(sale,"ER_SALE_COUNT_PLAQUE",ERSkin.CreamPlaque,.10f,.045f,.90f,.224f);
            erCharge=ERText(sale,"ER_SALE_COUNT","0/4",TypographyPresetId.GameplayCounter,.12f,.055f,.88f,.21f,81f,new Color32(116,43,8,255),Color.clear);

            erBoard=ERFit(erContent,"ER_BOARD",.004f,.055f,.996f,.62f,1);
            // The supplied tray sprite has semi-transparent center pixels. The solid backing prevents teal BG bleeding through.
            ERRound(erBoard,"ER_BOARD_OPAQUE_WELL",new Color32(14,98,91,255),.047f,.07f,.953f,.955f);
            ERArt(erBoard,"ER_BOARD_FRAME_01","ER_BOARD_FRAME_01",0,0,1,1,false,ERTeal);
            // The frame art has an 8–9% opaque gold lip. Stay inside it so the upper corners and full rim remain visible.
            erGrid=Panel(erBoard,"ER_GRID",Color.clear,false);Stretch(erGrid,.092f,.098f,.908f,.914f);
            for(int index=0;index<EndlessSnapshot.Count;index++)ERBuildCell(index);
            var hit=Panel(erGrid,"ER_BOARD_INPUT",new Color(1,1,1,0));Stretch(hit,0,0,1,1);
            hit.GetComponent<Image>().raycastTarget=true;erPointer=hit.gameObject.AddComponent<EndlessRushPointer>();erPointer.Gesture=ERGesture;
            erFx=Panel(erContent,"ER_FX_LAYER",Color.clear,false);Stretch(erFx,0,0,1,1);
            erFeedback=ERText(erFx,"ER_FEEDBACK","",TypographyPresetId.ComboFeedback,.035f,.602f,.965f,.671f,98f,TypographyPalette.TextGold,TypographyPalette.OutlineRed);
            erFeedback.gameObject.SetActive(false);
            erBonus=ERText(register,"ER_POINTS","",TypographyPresetId.GameplayCounter,.54f,.748f,1f,.96f,65f,TypographyPalette.TextGold,ERDarkGold);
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
            var edge=ERSkinImage(root,"ER_CELL_EDGE",ERSkin.Tile,.025f,.025f,.975f,.975f,ERTeal);
            var face=ERSkinImage(root,"ER_CELL_FACE",ERSkin.Tile,.047f,.047f,.953f,.953f,ERTile);
            var threat=ERSkinImage(root,"ER_CELL_THREAT",ERSkin.Tile,.065f,.065f,.935f,.935f,Color.clear);
            var selection=ERRound(root,"ER_CELL_SELECTION",new Color(1,.79f,.20f,.24f),.095f,.095f,.905f,.905f);
            selection.enabled=false;
            float inset=(1-EndlessRushFeel.ProductVisualFactor)*.5f;
            var product=ERArt(root,"ER_PRODUCT","ITEM_01",inset,inset,1-inset,1-inset);
            var stamp=ERArt(root,"ER_STAMP","BOARD_SOLD_OUT_01",.045f,.045f,.955f,.955f);
            var urgency=ERSkinImage(root,"ER_WARNING_RAYS",ERSkin.Urgency,-.22f,-.22f,1.22f,1.22f);
            var glow=ERSkinImage(root,"ER_WARNING_HALO",ERSkin.NeonHalo,-.12f,-.12f,1.12f,1.12f);
            var core=ERSkinImage(root,"ER_WARNING_NEON",ERSkin.NeonCore,-.12f,-.12f,1.12f,1.12f);
            var rim=ERSkinImage(root,"ER_COUNT_RIM",ERSkin.Circle,.62f,.62f,1.12f,1.12f);
            var badge=ERSkinImage(root,"ER_COUNT_BADGE",ERSkin.Circle,.655f,.655f,1.085f,1.085f,ERWarning2);
            var number=ERText(badge.rectTransform,"ER_COUNT","2",TypographyPresetId.GameplayCounter,.02f,.02f,.98f,.98f,62f,Color.white,Color.clear);
            urgency.enabled=glow.enabled=core.enabled=rim.enabled=false;
            erCells[i]=new ERCell{Root=root,Edge=edge,Face=face,Product=product,Stamp=stamp,Badge=badge,Countdown=number,Threat=threat,Selection=selection,Glow=glow,CoreGlow=core,Urgency=urgency,BadgeRim=rim};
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
                tile.Empty=empty;
                if(!empty)tile.Stamped=false;else if(stable)tile.Stamped=true;
                tile.Stamp.enabled=empty&&tile.Stamped&&tile.Stamp.sprite!=null;
                tile.Stamp.rectTransform.localScale=Vector3.one;tile.Stamp.color=Color.white;
                tile.Warning=s.RaidCells.Contains(i)?s.RaidMovesLeft:0;
                tile.Badge.enabled=tile.Warning>0;tile.Countdown.gameObject.SetActive(tile.Warning>0);
                tile.Countdown.text=tile.Warning.ToString();tile.Badge.color=tile.Warning==1?ERWarning1:ERWarning2;
                tile.Face.color=ERTile;tile.Selection.enabled=i==erSelected;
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
            if(quiet)tint=Color.Lerp(ERTeal,tint,.35f);else if(warned&&pulse>0)tint.a=.80f+.20f*pulse;
            tile.Edge.color=tint;var badgeScale=Vector3.one*(quiet?1:1+.045f*pulse);
            tile.Badge.rectTransform.localScale=tile.BadgeRim.rectTransform.localScale=badgeScale;
            tile.BadgeRim.enabled=warned;tile.BadgeRim.color=new Color(1,.97f,.88f,quiet?.40f:1);
            // Bright white inner line + purple/red halo, not a flat tinted square. Still exactly the engine's warned cell.
            tile.Glow.enabled=tile.CoreGlow.enabled=warned;
            Color neon=tile.Warning==1?new Color32(255,55,22,255):new Color32(210,46,255,255);
            neon.a=quiet?.20f:.78f+.22f*pulse;tile.Glow.color=neon;
            var white=Color.Lerp(Color.white,neon,.09f);white.a=quiet?.30f:.92f+.08f*pulse;tile.CoreGlow.color=white;
            tile.Urgency.enabled=warned&&!quiet&&tile.Warning==1&&!feel.reducedMotion;
            tile.Urgency.color=new Color(1,.35f,.09f,.48f+.48f*pulse);
            tile.Threat.color=!warned||quiet?Color.clear:new Color(tint.r,tint.g,tint.b,pulse>0?.035f+.055f*pulse:.05f);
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
        private RectTransform ERModal(string id,float aspect= .8f)
        {
            ERCloseOverlay();erModalKind=id;erPointer?.Cancel();erSelected=-1;
            erOverlay=Panel(erRoot,id,new Color32(15,36,44,205));Stretch(erOverlay,0,0,1,1);
            erOverlay.GetComponent<Image>().raycastTarget=true;erOverlay.SetAsLastSibling();
            var card=ERFit(erOverlay,id+"_CARD_BOUNDS",.07f,.10f,.93f,.90f,aspect);
            ERRound(card,id+"_EDGE",ERGold,0,0,1,1);
            ERRound(card,id+"_BODY",Cream,.023f,.025f,.977f,.975f);
            return card;
        }
        private void ERCloseOverlay()
        {
            if(erOverlay!=null){erOverlay.gameObject.SetActive(false);Destroy(erOverlay.gameObject);}
            erOverlay=null;erModalKind="";
        }
        private void ERShowMessage(string titleText,string body,string buttonText,Action action)
        {
            var card=ERModal("ER_MESSAGE",1.02f);
            ERText(card,"ER_MESSAGE_TITLE",titleText,TypographyPresetId.ScreenTitle,.04f,.73f,.96f,.95f,76f,TypographyPalette.TextGold,TypographyPalette.OutlineRed);
            ERText(card,"ER_MESSAGE_BODY",body,TypographyPresetId.BodyText,.09f,.37f,.91f,.71f,48f,ERDarkGold,Color.clear).textWrappingMode=TextWrappingModes.Normal;
            ERButton(card,"ER_MESSAGE_OK",buttonText,.12f,.08f,.88f,.30f,action);
        }
        private void ERShowTutorial()
        {
            var card=ERModal("ER_TUTORIAL",.94f);
            ERText(card,"ER_TUT_TITLE","WATCH OUT!",TypographyPresetId.ScreenTitle,.04f,.78f,.96f,.96f,84f,TypographyPalette.TextGold,TypographyPalette.OutlineRed);
            ERMiniWarning(card,2,.12f,.47f,.39f,.75f);
            ERText(card,"ER_TUT_ARROW","→",TypographyPresetId.RewardNumber,.43f,.50f,.57f,.73f,68f,ERGold,ERDarkGold);
            ERMiniWarning(card,1,.61f,.47f,.88f,.75f);
            var instruction=ERText(card,"ER_TUT_BODY","Clear or move groceries out of the glowing slots!",TypographyPresetId.Tutorial,.08f,.27f,.92f,.45f,47f,ERDarkGold,Color.clear);
            instruction.textWrappingMode=TextWrappingModes.Normal;
            ERButton(card,"ER_TUT_OK","GOT IT",.12f,.075f,.88f,.24f,()=>
            {
                ERLessonSeen();ERCloseOverlay();
            });
        }
        private void ERShowSaleTutorial(int threshold)
        {
            var card=ERModal("ER_SALE_TUTORIAL",.91f);
            ERText(card,"ER_SALE_TUT_TITLE","FLASH SALE!",TypographyPresetId.ScreenTitle,.04f,.78f,.96f,.96f,78f,TypographyPalette.TextGold,TypographyPalette.OutlineRed);
            ERArt(card,"ER_SALE_TUT_TAG","FLASH_SALE_BODY_GOLD",.27f,.43f,.73f,.78f);
            var instruction=ERText(card,"ER_SALE_TUT_BODY",$"Match to charge. Every {threshold} valid moves restock empty slots.",TypographyPresetId.Tutorial,.08f,.27f,.92f,.43f,45f,ERDarkGold,Color.clear);
            instruction.textWrappingMode=TextWrappingModes.Normal;
            ERButton(card,"ER_SALE_TUT_OK","GOT IT",.12f,.075f,.88f,.24f,()=>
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
            ERRound(root,"ER_TUT_EDGE",moves==2?ERWarning2:ERWarning1,0,0,1,1);
            ERRound(root,"ER_TUT_FACE",ERTile,.07f,.07f,.93f,.93f);
            ERArt(root,"ER_TUT_ITEM","ITEM_12",.08f,.08f,.92f,.92f);
            var badge=ERRound(root,"ER_TUT_BADGE",moves==2?ERWarning2:ERWarning1,.65f,.65f,1.04f,1.04f);
            ERText(badge.rectTransform,"ER_TUT_MOVES",moves.ToString(),TypographyPresetId.GameplayCounter,.04f,.04f,.96f,.96f,70f);
        }
        private void ERShowResult(EndlessSnapshot final)
        {
            screen="endless-result";var card=ERModal("ER_RESULT",.70f);
            ERArt(card,"ER_RESULT_CHARACTER",final.Score>final.BestAtStart?"MAIN_CHAR_WIN":"MAIN_CHAR_LOSE",.16f,.65f,.84f,1.20f);
            string heading=final.Score>final.BestAtStart?"NEW RECORD!":final.Loss==EndlessLossReason.SoldOut?"SOLD OUT!":"NO MOVES!";
            ERText(card,"ER_RESULT_TITLE",heading,TypographyPresetId.ScreenTitle,.035f,.64f,.965f,.79f,80f,TypographyPalette.TextGold,TypographyPalette.OutlineRed);
            ERText(card,"ER_RESULT_SCORE_LABEL","SCORE",TypographyPresetId.GameplayLabel,.10f,.565f,.90f,.64f,50f,ERDarkGold,Color.clear);
            var scorePanel=ERRound(card,"ER_RESULT_SCORE_PANEL",ERDarkGold,.12f,.45f,.88f,.56f);
            ERText(scorePanel.rectTransform,"ER_RESULT_SCORE",final.Score.ToString("N0"),TypographyPresetId.RewardNumber,.05f,.02f,.95f,.98f,110f,TypographyPalette.TextGold,TypographyPalette.OutlineBrown);
            ERText(card,"ER_RESULT_BEST","BEST SCORE  "+final.BestScore.ToString("N0"),TypographyPresetId.GameplayLabel,.04f,.375f,.96f,.447f,47f,ERDarkGold,Color.clear);
            float ratio=final.BestScore==0?0:Mathf.Clamp01((float)final.Score/final.BestScore);
            var track=ERRound(card,"ER_RESULT_TRACK",ERDarkGold,.12f,.32f,.76f,.371f);
            ERRound(track.rectTransform,"ER_RESULT_FILL",ERGold,.015f,.10f,.015f+.97f*ratio,.90f);
            ERText(card,"ER_RESULT_PERCENT",Mathf.RoundToInt(ratio*100)+"%",TypographyPresetId.GameplayLabel,.77f,.31f,.95f,.38f,40f,ERDarkGold,Color.clear);
            ERButton(card,"ER_RETRY","TRY AGAIN",.12f,.15f,.88f,.285f,()=>{if(erPreview){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                StartEndlessPreview();
#endif
            }else StartEndless();});
            ERButton(card,"ER_RESULT_HOME","HOME",.24f,.045f,.76f,.135f,ShowEndlessLobby,false);
            if(final.Score<=final.BestAtStart)ERSound(FeedbackPlanner.LoseSound,.9f,1,true);
            else if(!erRecordShown)ERSound(FeedbackPlanner.WinSound,.78f,1.1f,true); // a first record has no badge during the run
        }
        private void ERShowSettings()
        {
            var card=ERModal("ER_SETTINGS_MODAL",.90f);
            ERText(card,"ER_SETTINGS_TITLE","SETTINGS",TypographyPresetId.ScreenTitle,.04f,.81f,.96f,.96f,76f);
            ERButton(card,"ER_SOUND","SOUND: "+(enableSound?"ON":"OFF"),.12f,.61f,.88f,.77f,()=>{enableSound=!enableSound;if(!enableSound){erCueVoice?.Stop();erAccentVoice?.Stop();}SaveSettings();ERShowSettings();},false);
            ERButton(card,"ER_HAPTIC","VIBRATION: "+(enableHaptics?"ON":"OFF"),.12f,.43f,.88f,.59f,()=>{enableHaptics=!enableHaptics;SaveSettings();ERShowSettings();},false);
            ERButton(card,"ER_MOTION","REDUCED MOTION: "+(feel.reducedMotion?"ON":"OFF"),.06f,.25f,.94f,.41f,()=>{feel.reducedMotion=!feel.reducedMotion;SaveSettings();ERShowSettings();},false);
            ERButton(card,"ER_SETTINGS_CLOSE","RESUME",.14f,.06f,.86f,.22f,ERCloseOverlay);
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
                var card=ERModal("ER_LEAVE",1f);
                ERText(card,"ER_LEAVE_TITLE","LEAVE RUN?",TypographyPresetId.ScreenTitle,.04f,.75f,.96f,.95f,70f);
                ERText(card,"ER_LEAVE_BODY","Your best score is saved.",TypographyPresetId.BodyText,.09f,.57f,.91f,.74f,43f,ERDarkGold,Color.clear);
                ERButton(card,"ER_LEAVE_RESUME","KEEP PLAYING",.12f,.30f,.88f,.54f,ERCloseOverlay);
                ERButton(card,"ER_LEAVE_CONFIRM","LEAVE",.22f,.075f,.78f,.26f,ShowEndlessLobby,false);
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
