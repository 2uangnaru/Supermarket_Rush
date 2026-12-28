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
        [SerializeField] private bool endlessDeveloperUnlock;
#endif
        private const string ERBestKey="rush.endless.best.v1", ERTutorialKey="rush.endless.tutorial.v1", ERSaleTutKey="rush.endless.sale-tutorial.v1";
        private static readonly Color ERTeal=new Color32(13,89,89,255), ERTile=new Color32(10,72,74,255),
            ERGold=new Color32(255,192,31,255), ERDarkGold=new Color32(133,65,16,255),
            ERWarning2=new Color32(205,70,255,255), ERWarning1=new Color32(255,71,62,255);
        private RectTransform erRoot,erBackdrop,erContent,erBoard,erGrid,erFx,erOverlay;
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
        private sealed class ERCell
        {
            public RectTransform Root;
            public Image Edge, Face, Product, Stamp, Badge;
            public TMP_Text Countdown;
            public bool Stamped;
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
        private void ERCreateRoot(string nextScreen)
        {
            ERCloseView();
            CloseModal();CloseLevelMap();SetGameplayVisible(false);
            screen=nextScreen;CancelGesture();
            erBackdrop=Panel(canvas.GetComponent<RectTransform>(),"ER_BG_01",ERTeal);
            erBackdrop.SetAsFirstSibling();Stretch(erBackdrop,0,0,1,1);
            var bg=erBackdrop.GetComponent<Image>();
            VisualSlot.Skin(bg,"ER_BG_01",ERTeal);VisualSlot.Mark(bg,"ER_BG_01");Cover(bg);
            erRoot=Panel(safe,"ER_SAFE_VIEW",Color.clear,false);Stretch(erRoot,0,0,1,1);
            erContent=ERFit(erRoot,"ER_CONTENT",0,0,1,1,9f/16f);
            erContent.gameObject.AddComponent<RectMask2D>();
        }
        private void ERCloseView()
        {
            if(erAnimation!=null){StopCoroutine(erAnimation);erAnimation=null;}
            if(erRoot!=null){erRoot.gameObject.SetActive(false);Destroy(erRoot.gameObject);}
            if(erBackdrop!=null){erBackdrop.gameObject.SetActive(false);Destroy(erBackdrop.gameObject);}
            erRoot=erBackdrop=erContent=erBoard=erGrid=erFx=erOverlay=null;
            erScore=erBest=erCharge=erFeedback=erBonus=null;erRecord=erSaleTag=erFill=null;erSegments=null;
            erDisplayed=null;erSession=null;erPointer=null;erBusy=false;erPreview=false;erRecordShown=false;erSelected=-1;erModalKind="";
            Array.Clear(erCells,0,erCells.Length);
        }
        private void ShowEndlessLobby()
        {
            if(busy||loadingView!=null)return;
            ERCreateRoot("endless-lobby");
            ERText(erContent,"ER_LOBBY_TITLE","ENDLESS\nRUSH",TypographyPresetId.DisplayTitle,.08f,.805f,.92f,.986f,115f,TypographyPalette.TextCream,ERTeal).textWrappingMode=TextWrappingModes.Normal;
            ERText(erContent,"ER_LOBBY_SUB","Beat your best!",TypographyPresetId.BodyText,.12f,.755f,.88f,.81f,46f,TypographyPalette.TextCream,ERTeal);
            ERArt(erContent,"ER_LOBBY_HERO","MAIN_CHAR_IDLE",.025f,.34f,.68f,.755f);
            ERArt(erContent,"ER_LOBBY_REGISTER","ER_HUD_SCORE_01",.53f,.43f,.975f,.705f);
            var scoreCard=ERFit(erContent,"ER_LOBBY_BEST",.14f,.197f,.86f,.398f,1.5f);
            ERArt(scoreCard,"ER_LOBBY_BEST_ART","ER_HUD_SCORE_01",0,0,1,1,false,ERDarkGold);
            ERText(scoreCard,"ER_LOBBY_BEST_VAL",PlayerPrefs.GetInt(ERBestKey,0).ToString("N0"),TypographyPresetId.RewardNumber,.15f,.46f,.85f,.72f,96f);
            ERText(scoreCard,"ER_LOBBY_BEST_LABEL","BEST SCORE",TypographyPresetId.GameplayLabel,.15f,.16f,.85f,.35f,48f,ERDarkGold,Color.clear);
            bool playable=ERUnlocked && EndlessRushProvider.IsReady;
            string playLabel=playable?"PLAY":!ERUnlocked?$"UNLOCK AFTER LEVEL {endlessUnlockAfterLevel}":"COMING SOON";
            Action playAction=StartEndless;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!playable){playable=true;playLabel="PREVIEW UI";playAction=StartEndlessPreview;}
#endif
            var play=ERButton(erContent,"ER_LOBBY_PLAY",playLabel,.12f,.112f,.88f,.202f,playAction);
            play.interactable=playable;
            if(!ERUnlocked)
                ERText(erContent,"ER_UNLOCK", $"Clear Level {endlessUnlockAfterLevel} to unlock",TypographyPresetId.SmallLabel,.05f,.203f,.95f,.235f,34f,TypographyPalette.TextCream,ERTeal);
            var nav=ERArt(erContent,"ER_NAV","MAIN_NAV_01",0,0,1,.10f,false,MapPurple);
            ERNavTile(nav.rectTransform,"ER_NAV_SHOP","MAIN_SHOP_01",0,.32f,false,null);
            var home=ERRound(nav.rectTransform,"ER_NAV_PLAY",Color.clear,.33f,.045f,.66f,.96f);
            home.raycastTarget=true;var homeButton=home.gameObject.AddComponent<Button>();homeButton.targetGraphic=home;
            homeButton.onClick.AddListener(()=>{if(!appPaused&&!erBusy)ShowLevelMap();});
            ERText(home.rectTransform,"ER_NAV_PLAY_ICON","▶",TypographyPresetId.PrimaryButton,.15f,.45f,.85f,.96f,59f);
            ERText(home.rectTransform,"ER_NAV_PLAY_LABEL","Play",TypographyPresetId.PrimaryButton,.07f,.04f,.93f,.46f,43f);
            ERNavTile(nav.rectTransform,"ER_NAV_CHALLENGE","MAIN_CHALLENGE_01",.67f,1,true,null);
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
            ERCreateRoot("endless-game");erSession=session;erPreview=preview;
            ERText(erContent,"ER_TITLE","ENDLESS RUSH",TypographyPresetId.DisplayTitle,.145f,.906f,.855f,.994f,88f,TypographyPalette.TextCream,ERTeal);
            ERButton(erContent,"ER_BACK","‹",.025f,.915f,.135f,.985f,ERBack,false);
            var settings=ERArt(erContent,"ER_SETTINGS","MAIN_SETTINGS_01",.872f,.917f,.98f,.993f,true,new Color32(255,220,150,255));
            settings.raycastTarget=true;var settingsButton=settings.gameObject.AddComponent<Button>();settingsButton.targetGraphic=settings;
            settingsButton.onClick.AddListener(()=>{if(!erBusy&&!appPaused)ERShowSettings();});

            var register=ERFit(erContent,"ER_REGISTER",.035f,.665f,.64f,.905f,1.5f);
            ERArt(register,"ER_HUD_SCORE_01","ER_HUD_SCORE_01",0,0,1,1,false,ERDarkGold);
            erScore=ERText(register,"ER_SCORE","0",TypographyPresetId.RewardNumber,.14f,.455f,.86f,.714f,114f,TypographyPalette.TextCream,ERDarkGold);
            erBest=ERText(register,"ER_BEST","BEST 0",TypographyPresetId.GameplayLabel,.14f,.20f,.86f,.37f,48f,ERDarkGold,Color.clear);
            var track=ERRound(register,"ER_RECORD_TRACK",ERDarkGold,.17f,.105f,.83f,.196f);
            erFill=ERRound(track.rectTransform,"ER_RECORD_FILL",ERGold,.015f,.13f,.015f,.87f);
            erRecord=ERRound(erContent,"ER_NEW_RECORD",ERGold,.06f,.855f,.55f,.902f);
            ERText(erRecord.rectTransform,"ER_NEW_RECORD_LABEL","NEW RECORD!",TypographyPresetId.BadgeLabel,.03f,.05f,.97f,.95f,46f,ERDarkGold,Color.clear);
            erRecord.gameObject.SetActive(false);

            var sale=ERFit(erContent,"ER_SALE",.65f,.665f,.965f,.905f,.72f);
            erSaleTag=ERArt(sale,"ER_SALE_TAG","FLASH_SALE_BODY_GOLD",0,0,1,1,false,ERGold);
            var saleTrack=ERRound(sale,"ER_SALE_TRACK",ERDarkGold,.12f,.215f,.88f,.335f);
            erSegments=new Image[initial.SaleThreshold];
            for(int i=0;i<erSegments.Length;i++)
                erSegments[i]=ERRound(saleTrack.rectTransform,"ER_SALE_SEG_"+i,new Color32(188,115,20,255),
                    (float)i/erSegments.Length+.018f,.12f,(float)(i+1)/erSegments.Length-.018f,.88f);
            erCharge=ERText(sale,"ER_SALE_COUNT","0/4",TypographyPresetId.GameplayCounter,.12f,.055f,.88f,.21f,65f,ERDarkGold,Color.clear);

            erBoard=ERFit(erContent,"ER_BOARD",.018f,.04f,.982f,.62f,1);
            ERArt(erBoard,"ER_BOARD_FRAME_01","ER_BOARD_FRAME_01",0,0,1,1,false,ERTeal);
            erGrid=Panel(erBoard,"ER_GRID",Color.clear,false);Stretch(erGrid,.085f,.11f,.915f,.94f);
            for(int index=0;index<EndlessSnapshot.Count;index++)ERBuildCell(index);
            var hit=Panel(erGrid,"ER_BOARD_INPUT",new Color(1,1,1,0));Stretch(hit,0,0,1,1);
            hit.GetComponent<Image>().raycastTarget=true;erPointer=hit.gameObject.AddComponent<EndlessRushPointer>();erPointer.Gesture=ERGesture;
            erFx=Panel(erContent,"ER_FX_LAYER",Color.clear,false);Stretch(erFx,0,0,1,1);
            erFeedback=ERText(erFx,"ER_FEEDBACK","",TypographyPresetId.ComboFeedback,.03f,.605f,.97f,.676f,98f,TypographyPalette.TextGold,TypographyPalette.OutlineRed);
            erBonus=ERText(erFx,"ER_POINTS","",TypographyPresetId.GameplayCounter,.15f,.625f,.85f,.658f,55f,TypographyPalette.TextCream,ERDarkGold);
            erBonus.gameObject.SetActive(false);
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
            var edge=ERRound(root,"ER_CELL_EDGE",ERTeal,.025f,.025f,.975f,.975f);
            var face=ERRound(root,"ER_CELL_FACE",ERTile,.075f,.075f,.925f,.925f);
            var product=ERArt(root,"ER_PRODUCT","ITEM_01",.08f,.08f,.92f,.92f);
            var stamp=ERArt(root,"ER_STAMP","BOARD_SOLD_OUT_01",.095f,.095f,.905f,.905f);
            var badge=ERRound(root,"ER_COUNT_BADGE",ERWarning2,.67f,.67f,1.04f,1.04f);
            var number=ERText(badge.rectTransform,"ER_COUNT","2",TypographyPresetId.GameplayCounter,.02f,.02f,.98f,.98f,48f,Color.white,ERTeal);
            erCells[i]=new ERCell{Root=root,Edge=edge,Face=face,Product=product,Stamp=stamp,Badge=badge,Countdown=number};
        }
        private static string ERItem(char id)
        {
            switch(id){case 'T':return "ITEM_01";case 'M':return "ITEM_02";case 'B':return "ITEM_11";case 'O':return "ITEM_12";default:return null;}
        }
        private void ERHud(EndlessSnapshot s)
        {
            erScore.text=s.Score.ToString("N0");erBest.text="BEST "+s.BestScore.ToString("N0");
            float ratio=s.BestAtStart>0?Mathf.Clamp01((float)s.Score/s.BestAtStart):s.Score>0?1f:0f;
            erFill.rectTransform.anchorMax=new Vector2(.015f+.97f*ratio,.87f);
            ERSetCharge(s.SaleCharge,s.SaleThreshold);
            if(s.Score>s.BestAtStart && s.Score>0){erRecordShown=true;}
            erRecord.gameObject.SetActive(erRecordShown);
        }
        private void ERSetCharge(int charge,int threshold)
        {
            erCharge.text=$"{charge}/{threshold}";
            for(int i=0;i<erSegments.Length;i++)
                erSegments[i].color=i<charge?ERGold:new Color32(190,117,30,255);
            erSaleTag.color=Color.white;
        }
        private void ERRender(EndlessSnapshot s,bool stable)
        {
            erDisplayed=s;ERHud(s);
            for(int i=0;i<erCells.Length;i++)
            {
                var tile=erCells[i];char item=s.Board[i];bool empty=item==EndlessSnapshot.Empty;
                tile.Product.rectTransform.localScale=Vector3.one;tile.Product.rectTransform.anchoredPosition=Vector2.zero;
                tile.Product.color=Color.white;
                tile.Product.sprite=empty?null:VisualSlot.Find(ERItem(item));tile.Product.enabled=!empty&&tile.Product.sprite!=null;
                if(!empty)tile.Stamped=false;else if(stable)tile.Stamped=true;
                tile.Stamp.enabled=empty&&tile.Stamped&&tile.Stamp.sprite!=null;
                tile.Stamp.rectTransform.localScale=Vector3.one;
                tile.Warning=s.RaidCells.Contains(i)?s.RaidMovesLeft:0;
                tile.Badge.enabled=tile.Warning>0;tile.Countdown.gameObject.SetActive(tile.Warning>0);
                tile.Countdown.text=tile.Warning.ToString();tile.Badge.color=tile.Warning==1?ERWarning1:ERWarning2;
                tile.Face.color=ERTile;
                tile.Edge.color=tile.Warning==1?ERWarning1:tile.Warning==2?ERWarning2:i==erSelected?ERGold:ERTeal;
            }
        }
        private void ERTick()
        {
            if(erRoot==null||erBoard==null)return;
            if(appPaused||!appFocused||Input.touchCount>1)erPointer?.Cancel();
            if(erDisplayed==null)return;
            float seconds=Time.unscaledTime;
            for(int i=0;i<erCells.Length;i++)
            {
                var cell=erCells[i];
                Color tint=cell.Warning==1?ERWarning1:cell.Warning==2?ERWarning2:i==erSelected?ERGold:ERTeal;
                if(!feel.reducedMotion&&!appPaused&&appFocused&&erOverlay==null&&cell.Warning>0)
                {
                    float speed=cell.Warning==1?10f:5f;
                    tint.a=.65f+.35f*(.5f+.5f*Mathf.Sin(seconds*speed));
                    cell.Badge.rectTransform.localScale=Vector3.one*(1+.07f*Mathf.Sin(seconds*speed));
                }
                else cell.Badge.rectTransform.localScale=Vector3.one;
                cell.Edge.color=tint;
            }
        }
        private void ERGesture(int a,int b)
        {
            if(erBusy||erPreview||erSession==null||erOverlay!=null||screen!="endless-game"||
                appPaused||!appFocused||erDisplayed.IsOver)return;
            if(a==b)
            {
                if(erDisplayed.Board[a]==EndlessSnapshot.Empty){erSelected=-1;return;}
                if(erSelected==a){erSelected=-1;return;}
                if(erSelected<0||Math.Abs(erSelected/7-a/7)+Math.Abs(erSelected%7-a%7)!=1){erSelected=a;return;}
                b=a;a=erSelected;
            }
            erSelected=-1;
            EndlessMove m;
            try { m=erSession.TrySwap(a,b); }
            catch(Exception ex){Debug.LogError("Endless Rush move failed: "+ex.Message);ERShowMessage("UNAVAILABLE","Unable to continue this run.","HOME",ShowEndlessLobby);return;}
            if(m==null||!m.Accepted){PlaySound(FeedbackPlanner.InvalidSound);return;}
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
        private IEnumerator ERBeat(float duration,Action<float> update)
        {
            if(feel.reducedMotion||duration<=0){update(1);yield break;}
            float elapsed=0;
            while(elapsed<duration)
            {
                if(!appPaused&&appFocused)elapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f);
                update(Mathf.Clamp01(elapsed/duration));yield return null;
            }
            update(1);
        }
        private Vector2 ERCellPosition(int index)
        {
            return erFx.InverseTransformPoint(erCells[index].Root.position);
        }
        private Image ERFloating(string id,string asset,int index,float fraction)
        {
            var r=ERArt(erFx,id,asset,0,0,0,0);
            var rect=r.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
            float edge=erCells[index].Root.rect.width*fraction;
            rect.sizeDelta=new Vector2(edge,edge);rect.anchoredPosition=ERCellPosition(index);
            return r;
        }
        private IEnumerator ERPlayMove(EndlessMove move)
        {
            // Do not treat frame snapshots as stable: newly empty cells are stamped only at final resolution.
            foreach(var frame in move.Frames)
            {
                if(feel.reducedMotion){ERRender(frame.After,false);continue;}
                switch(frame.Kind)
                {
                    case EndlessFrameKind.Swap:
                        PlaySound(FeedbackPlanner.SwapSound);
                        if(frame.Cells.Count==2)
                        {
                            int a=frame.Cells[0],b=frame.Cells[1];
                            var from=erCells[a].Product.rectTransform;var to=erCells[b].Product.rectTransform;
                            Vector2 d=erCells[a].Root.InverseTransformPoint(erCells[b].Root.position);
                            yield return ERBeat(.13f,p=>{from.anchoredPosition=d*p;to.anchoredPosition=-d*p;});
                        }
                        break;
                    case EndlessFrameKind.Match:
                        PlaySound(frame.Combo>1?FeedbackPlanner.ComboSound:FeedbackPlanner.MatchSound,1,1+.07f*Mathf.Min(frame.Combo,5));
                        if(frame.Combo>1)erFeedback.text="COMBO x"+frame.Combo+"!";
                        var sparks=new List<Image>();
                        foreach(int cell in frame.Cells)
                            sparks.Add(ERFloating("ER_MATCH_SPARK",frame.Combo>1?"FX_COMBO":"VFX_SALE_SPARKLE",cell,1.3f));
                        yield return ERBeat(.23f,p=>
                        {
                            foreach(int i in frame.Cells)
                            {
                                var icon=erCells[i].Product;icon.rectTransform.localScale=Vector3.one*(1+.16f*Mathf.Sin(p*Mathf.PI)-p*.8f);
                                icon.color=new Color(1,1,1,1-p);
                                erCells[i].Face.color=Color.Lerp(ERTile,ERGold,Mathf.Sin(p*Mathf.PI)*.75f);
                            }
                            foreach(var spark in sparks){spark.color=new Color(1,1,.8f,Mathf.Sin(p*Mathf.PI));spark.rectTransform.localScale=Vector3.one*(.55f+p);}
                            erFeedback.rectTransform.localScale=Vector3.one*(1+.17f*Mathf.Sin(p*Mathf.PI));
                        });
                        foreach(var spark in sparks)Destroy(spark.gameObject);
                        break;
                    case EndlessFrameKind.Gravity:
                    {
                        var falls=new List<(Image Visual,Vector2 From,Vector2 To)>();
                        foreach(var motion in frame.Motions)
                        {
                            char prod=erDisplayed.Board[motion.From];
                            if(prod==EndlessSnapshot.Empty)continue;
                            var floating=ERFloating("ER_GRAVITY_ITEM",ERItem(prod),motion.From,.83f);
                            falls.Add((floating,ERCellPosition(motion.From),ERCellPosition(motion.To)));
                            erCells[motion.From].Product.enabled=false;
                        }
                        if(falls.Count>0)
                        {
                            foreach(var motion in frame.Motions)erCells[motion.To].Product.enabled=false;
                            yield return ERBeat(.19f,p=>{foreach(var fall in falls)fall.Visual.rectTransform.anchoredPosition=Vector2.LerpUnclamped(fall.From,fall.To,p*p);});
                            foreach(var fall in falls)Destroy(fall.Visual.gameObject);
                        }
                        break;
                    }
                    case EndlessFrameKind.Raid:
                        foreach(int i in frame.Cells)
                        {
                            if(erDisplayed.Board[i]==EndlessSnapshot.Empty)continue;
                            var hand=ERFloating("ER_RAID_HAND","HAND_02",i,2.6f);
                            var from=ERCellPosition(i)+new Vector2(erFx.rect.width*.65f,erFx.rect.height*.08f);
                            var target=ERCellPosition(i)+new Vector2(erCells[i].Root.rect.width*.55f,erCells[i].Root.rect.height*.35f);
                            hand.rectTransform.anchoredPosition=from;
                            yield return ERBeat(.11f,p=>hand.rectTransform.anchoredPosition=Vector2.Lerp(from,target,p));
                            PlaySound(FeedbackPlanner.GrabSound);
                            erCells[i].Product.enabled=false;
                            var cargo=ERFloating("ER_RAID_CARGO",ERItem(erDisplayed.Board[i]),i,.85f);
                            var cargoStart=ERCellPosition(i);
                            hand.transform.SetAsLastSibling();
                            yield return ERBeat(.14f,p=>{hand.rectTransform.anchoredPosition=Vector2.Lerp(target,from,p);cargo.rectTransform.anchoredPosition=cargoStart+(from-target)*p;});
                            Destroy(hand.gameObject);Destroy(cargo.gameObject);
                        }
                        break;
                    case EndlessFrameKind.Sale:
                    {
                        ERSetCharge(frame.After.SaleThreshold,frame.After.SaleThreshold);erFeedback.text="FLASH SALE!";
                        var glow=new List<(Image Visual,Vector2 From,Vector2 To)>();
                        var sweep=ERRound(erFx,"ER_SALE_SWEEP",new Color(1,.81f,.16f,0),.055f,.56f,.945f,.59f);
                        var sparkles=new List<Image>();
                        foreach(int i in frame.Cells)
                        {
                            char item=frame.After.Board[i];if(item==EndlessSnapshot.Empty)continue;
                            var drop=ERFloating("ER_SALE_DROP",ERItem(item),i,.89f);
                            Vector2 end=ERCellPosition(i),start=end+Vector2.up*(erBoard.rect.height*.32f);
                            drop.rectTransform.anchoredPosition=start;
                            glow.Add((drop,start,end));
                            sparkles.Add(ERFloating("ER_SALE_SPARK", "VFX_SALE_SPARKLE",i,1.3f));
                        }
                        PlaySound(FeedbackPlanner.ComboSound);
                        yield return ERBeat(.33f,p=>
                        {
                            erSaleTag.color=Color.Lerp(Color.white,new Color(1,.91f,.49f),Mathf.Sin(p*Mathf.PI));
                            erFeedback.rectTransform.localScale=Vector3.one*(1+.18f*Mathf.Sin(p*Mathf.PI));
                            foreach(var g in glow)g.Visual.rectTransform.anchoredPosition=Vector2.LerpUnclamped(g.From,g.To,1-(1-p)*(1-p));
                            sweep.color=new Color(1,.82f,.18f,.68f*Mathf.Sin(p*Mathf.PI));
                            sweep.rectTransform.anchorMin=new Vector2(.055f,.56f-.50f*p);
                            sweep.rectTransform.anchorMax=new Vector2(.945f,.59f-.50f*p);
                            foreach(var sp in sparkles){sp.color=new Color(1,1,.64f,Mathf.Sin(p*Mathf.PI));sp.rectTransform.localScale=Vector3.one*(.60f+p*.60f);}
                        });
                        foreach(var g in glow)Destroy(g.Visual.gameObject);
                        foreach(var sp in sparkles)Destroy(sp.gameObject);Destroy(sweep.gameObject);
                        break;
                    }
                }
                ERRender(frame.After,false);
            }
            var newStamps=new List<int>();
            for(int i=0;i<erCells.Length;i++)if(move.Final.Board[i]==EndlessSnapshot.Empty&&!erCells[i].Stamped)newStamps.Add(i);
            ERRender(move.Final,true);
            if(newStamps.Count>0)
            {
                PlaySound(FeedbackPlanner.SoldOutSound);
                yield return ERBeat(.22f,p=>{foreach(int i in newStamps){erCells[i].Stamp.rectTransform.localScale=Vector3.one*(1+.45f*(1-p));erCells[i].Stamp.color=new Color(1,1,1,p);}});
            }
            // End the input lock at the stable board; do not leave a stale transition overlay.
            if(!string.IsNullOrEmpty(erFeedback.text))yield return ERBeat(.12f,_=>{});
            erFeedback.text="";erFeedback.rectTransform.localScale=Vector3.one;erBusy=false;erAnimation=null;
            if(move.Final.IsOver)ERShowResult(move.Final);
            else if(!erPreview&&move.Final.Turn>0&&move.Final.SaleCharge>0&&PlayerPrefs.GetInt(ERSaleTutKey,0)==0)
                ERShowSaleTutorial(move.Final.SaleThreshold);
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
            var instruction=ERText(card,"ER_TUT_BODY","Clear glowing items before they get grabbed!",TypographyPresetId.Tutorial,.08f,.27f,.92f,.45f,47f,ERDarkGold,Color.clear);
            instruction.textWrappingMode=TextWrappingModes.Normal;
            ERButton(card,"ER_TUT_OK","GOT IT",.12f,.075f,.88f,.24f,()=>
            {
                if(!erPreview){PlayerPrefs.SetInt(ERTutorialKey,1);PlayerPrefs.Save();}
                ERCloseOverlay();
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
            {PlayerPrefs.SetInt(ERSaleTutKey,1);PlayerPrefs.Save();ERCloseOverlay();});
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
            PlaySound(final.Score>final.BestAtStart?FeedbackPlanner.WinSound:FeedbackPlanner.LoseSound);
        }
        private void ERShowSettings()
        {
            var card=ERModal("ER_SETTINGS_MODAL",.90f);
            ERText(card,"ER_SETTINGS_TITLE","SETTINGS",TypographyPresetId.ScreenTitle,.04f,.81f,.96f,.96f,76f);
            ERButton(card,"ER_SOUND","SOUND: "+(enableSound?"ON":"OFF"),.14f,.57f,.86f,.76f,()=>{enableSound=!enableSound;if(!enableSound){soundSource?.Stop();stampSoundSource?.Stop();}SaveSettings();ERShowSettings();},false);
            ERButton(card,"ER_MOTION","REDUCED MOTION: "+(feel.reducedMotion?"ON":"OFF"),.09f,.35f,.91f,.54f,()=>{feel.reducedMotion=!feel.reducedMotion;SaveSettings();ERShowSettings();},false);
            ERButton(card,"ER_SETTINGS_CLOSE","RESUME",.14f,.09f,.86f,.29f,ERCloseOverlay);
        }
        private void ERBack()
        {
            if(erBusy)return;
            if(erOverlay!=null)
            {
                if(erModalKind=="ER_RESULT"){ShowEndlessLobby();return;}
                ERCloseOverlay();return;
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
        // Explicit visual-fixture storyboard, not gameplay/RNG or production score data.
        private static readonly string[] ERPreviewBoard=
        {
            "T...O..","BOMTBMO","MTBOTBB","OBMTBOM","TMOBMT O".Replace(" ",""),"BOTMOBT","MTBO MTB".Replace(" ","")
        };
        private static readonly int[] ERPreviewTargets={8,19,31,41}; // R2C2,R3C6,R5C4,R6C7
        private char[] ERPreviewCells()=>string.Concat(ERPreviewBoard).ToCharArray();
        private EndlessSnapshot ERPreviewSnapshot(int stage)
        {
            char[] cells=ERPreviewCells();int charge=stage<2?2:stage==2?3:stage==3?3:stage==4?0:1;
            int score=stage<2?3240:stage<5?3480:5240;
            int countdown=stage==1?2:stage==2?1:0;
            if(stage>=3)foreach(int i in ERPreviewTargets)cells[i]='.';
            if(stage>=3)for(int c=0;c<7;c++)
            {
                int w=6;for(int r=6;r>=0;r--)if(cells[r*7+c]!='.')cells[w--*7+c]=cells[r*7+c];
                while(w>=0)cells[w--*7+c]='.';
            }
            if(stage>=4)for(int i=0;i<7;i++)if(cells[i]=='.')cells[i]="TMBO"[i%4];
            if(stage==5){cells[1]='.';cells[2]='.';}
            if(stage>=6){score=4380;return new EndlessSnapshot(cells,score,5000,2,4,6,Array.Empty<int>(),0,EndlessLossReason.SoldOut);}
            return new EndlessSnapshot(cells,score,5000,charge,4,stage,countdown>0?ERPreviewTargets:Array.Empty<int>(),countdown);
        }
        private void StartEndlessPreview()
        {
            erPreviewStep=0;ERBuildGame(ERPreviewSnapshot(0),true,null);ERShowTutorial();
        }
        private void ERAdvancePreview()
        {
            if(!erPreview||erBusy)return;
            erPreviewStep=Math.Min(6,erPreviewStep+1);
            var step=erPreviewStep;var final=ERPreviewSnapshot(step);
            if(step<3){ERRender(final,true);return;}
            if(step==6){erRecordShown=false;ERRender(final,true);ERShowResult(final);return;}
            EndlessFrameKind kind=step==3?EndlessFrameKind.Raid:step==4?EndlessFrameKind.Sale:EndlessFrameKind.Match;
            var targets=step==3?ERPreviewTargets:step==4?Enumerable.Range(0,49).Where(i=>erDisplayed.Board[i]=='.'&&final.Board[i]!='.').ToArray():new[]{1,2};
            erBusy=true;
            erAnimation=StartCoroutine(ERPlayMove(new EndlessMove(true,new[]{new EndlessFrame(kind,final,targets,step==5?4:0)},final)));
        }
#endif
    }
}
