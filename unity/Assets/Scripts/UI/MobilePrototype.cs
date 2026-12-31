using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;
using SupermarketRush.Analytics;
using System.IO;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype : MonoBehaviour
    {
        private LevelCatalog catalog;
        private Level level;
        private State state;
        private int levelIndex, selected=-1, activePointer=int.MinValue;
        private Vector2 pointerStart;
        private int pointerCell=-1;
        private bool busy;
        [SerializeField] private bool debugPlayMode;
        // Experimental: insert Resources/TimeRivalLevels.json into the run (separate save slot). Off by default.
        [SerializeField] private bool includeTimeRivalPack;
        // Experimental: Resources/FlashSaleLevels.json on top of the time pack (own progression and save slot). Off by default.
        [SerializeField] private bool includeFlashSalePack;
        // Generator catalog of the default run (Production unless the owner picks the Balanced candidate for playtest).
        // In the editor, "Supermarket Rush > Playtest Catalog" overrides it without touching the scene or level files.
        [SerializeField] private CatalogChoice playtestCatalog=CatalogChoice.Production;
        public const string PlaytestCatalogPref="rush.playtestCatalog";
        private CatalogChoice ActiveCatalogChoice
        {
            get
            {
#if UNITY_EDITOR
                // A smoke run may pin its catalog for its own editor process; the menu setting is shared by every open editor.
                int v=UnityEditor.SessionState.GetInt(PlaytestCatalogPref,-1);
                if(v<0)v=UnityEditor.EditorPrefs.GetInt(PlaytestCatalogPref,-1);
                if(v>=0)return (CatalogChoice)v;
#endif
                return playtestCatalog;
            }
        }
        private CatalogChoice loadedCatalogChoice=CatalogChoice.Production;
        private RectTransform saleBanner;
        private RectTransform levelBadgeOuter, goalsInner, boosterCluster, boosterShelf, boosterShelfBleed, settingsShelfBleed;
        private AspectRatioFitter levelBadgeFitter;
        private Image levelBadgeImage;
        private RectTransform rivalCountdownRoot;
        private Image rivalCountdownIcon, vsBadgeImage, vsClashFx;
        private Image playerFillImage, rivalFillImage, playerCart, rivalCart;
        private int playerCartTier=-1, rivalCartTier=-1;
        private bool rivalUrgent;
        private bool? rivalUrgentVisual, rivalTimedVisual;
        private float vsClashTime=-10f;
        private long lastVsCollected=-1, lastVsStolen=-1;
        private readonly List<RectTransform> goalDividers=new List<RectTransform>();
        private RivalClock rivalClock;
        private bool appPaused, appFocused=true;
        private RectTransform timerTrack, timerFill;
        private string timerText="";
        private ProgressFlow progress;
        private RectTransform modal;
        private string screen="loading", settingsReturn="map";
        private const string SaveKey="rush.progress.v1";
        // Production (Generator V5) progression is the default run with its own slots; the old default keys stay untouched.
        private CatalogMeta catalogMeta;
        private bool UseProduction=>!includeFlashSalePack&&!includeTimeRivalPack&&catalogMeta!=null;
        private string CatalogSlot=>ProductionCatalog.SlotSuffix(loadedCatalogChoice,catalogMeta?.catalogVersion);
        private string ProgressKey=>includeFlashSalePack?SaveKey+".salepack":includeTimeRivalPack?SaveKey+".timepack":UseProduction?SaveKey+CatalogSlot:SaveKey;
        // Legacy attempt keys are discarded when their campaign is opened.
        private const string AttemptKeyBase="rush.attempt.v1";
        private string AttemptKey=>includeFlashSalePack?AttemptKeyBase+".salepack":includeTimeRivalPack?AttemptKeyBase+".timepack":UseProduction?AttemptKeyBase+CatalogSlot:AttemptKeyBase;
        private const string SoundKey="rush.sound.v1", HapticKey="rush.haptic.v1", MotionKey="rush.motion.v1";
        [SerializeField] private bool enableLocalTracking;
        private PlaytestTracker tracker;
        private bool trackingWriteFailed;
        [SerializeField] private FeelSettings feel=new FeelSettings();
        [SerializeField] private bool showVisualIds;
        private string activeAnimationId="";
        private RectTransform flightLayer,rivalPickupLayer;
        private sealed class RivalPickup
        {
            public RectTransform Root;
            public Image Hand, Cargo;
            public Vector3 Contact, Retreat;
        }
        private readonly List<RivalPickup> rivalPickups=new List<RivalPickup>();
        private readonly Dictionary<char,(RectTransform Slot,TMP_Text Count,bool HasIcon)> goalSlots=
            new Dictionary<char,(RectTransform,TMP_Text,bool)>();
        private readonly List<RectTransform> flightPool=new List<RectTransform>();
        private readonly Dictionary<string,AudioClip> soundCache=new Dictionary<string,AudioClip>();
        [SerializeField] private bool enableSound=true, enableHaptics=false;
        [SerializeField,Range(0,1)] private float sfxVolume=.7f;
        private AudioSource soundSource, stampSoundSource;
        private int lastMajorTurn=-100, visualEpoch, reactionToken;
        private readonly List<RectTransform> itemVisuals=new List<RectTransform>();
        private readonly List<Image> groceryImages=new List<Image>();
        private Image playerPop,rivalPop;
        [SerializeField] private TypographyConfig typographyConfig;
        private TypographySystem typography;
        private RectTransform board, safe, header, footer, reaction, goals, playerFill, rivalFill;
        private TMP_Text title, warning, playerFace, rivalFace, result, reactionText, tutorialText;
        private long goalTotal,rivalCapacity;
        private TutorialCue tutorialCue;
        private State tutorialSearchState;
        private Coroutine tutorialSearch;
        private bool showHintResult;
        private const double TutorialSliceMilliseconds=2;
        private int invalidAttempts;
        private Canvas canvas;
        private readonly Vector3[] safeCorners=new Vector3[4];
        private readonly List<Outline> tutorialOutlines=new List<Outline>();
        private MobileResponsiveLayout layout;
        private readonly List<Image> tileImages=new List<Image>();
        private readonly List<Image> tileFaces=new List<Image>();
        private readonly List<SoldOutStamp> soldOutStamps=new List<SoldOutStamp>();
        private readonly List<SoldOutStampWave> stampWaves=new List<SoldOutStampWave>();
        private readonly List<int> freshStampCells=new List<int>(64);
        private bool reducedStampSoundPlayed;
        private readonly List<TMP_Text> tileLabels=new List<TMP_Text>();
        private struct UndoStep{public State State;public double[] Clock;public bool IdleGrab;public Booster? Booster;}
        private readonly Stack<UndoStep> undo=new Stack<UndoStep>();
        private readonly List<Button> controls=new List<Button>();
        private static readonly Color Tile=new Color32(209,167,120,255);
        private static readonly Color Danger=new Color32(225,113,112,255);
        private static readonly Color Empty=new Color32(156,116,83,255);
        private static readonly Color Cream=new Color32(255,240,215,255);
        private static readonly Color Ink=new Color32(65,42,64,255);
        private static readonly Color Purple=new Color32(101,65,135,255);
        private static readonly Color Pink=new Color32(195,61,112,255);
        private static readonly Color Blue=new Color32(35,117,189,255);
        private static readonly Color Gold=new Color32(255,219,90,255);

        private void Start()
        {
            Application.targetFrameRate=60;
            Screen.autorotateToPortrait=true;
            Screen.autorotateToPortraitUpsideDown=false;
            Screen.autorotateToLandscapeLeft=false;
            Screen.autorotateToLandscapeRight=false;
            Screen.orientation=ScreenOrientation.Portrait;
            typography=new TypographySystem(typographyConfig);
            ReadTutorialReplay();
            BuildCanvas();
            if(debugPlayMode)BootDebug();
            else StartCoroutine(Boot());
        }
        private void InitializeSession()
        {
            if(enableLocalTracking)
            {
                string id=Guid.NewGuid().ToString("N");
                string file=Path.Combine(Application.persistentDataPath,"rush-playtest-"+id+".jsonl");
                tracker=new PlaytestTracker(id,ev=>{
                    if(trackingWriteFailed)return;
                    try{File.AppendAllText(file,JsonUtility.ToJson(ev)+Environment.NewLine);}
                    catch(Exception ex){trackingWriteFailed=true;Debug.LogWarning("Local tracking disabled: "+ex.GetType().Name);}
                },()=> (long)(Time.realtimeSinceStartupAsDouble*1000));
                Debug.Log("Local playtest tracking: "+file);
            }
            if(FindFirstObjectByType<AudioListener>()==null)gameObject.AddComponent<AudioListener>();
            soundSource=gameObject.AddComponent<AudioSource>();soundSource.playOnAwake=false;soundSource.spatialBlend=0;
            stampSoundSource=gameObject.AddComponent<AudioSource>();stampSoundSource.playOnAwake=false;
            soundCache[FeedbackPlanner.SoldOutSound]=Resources.Load<AudioClip>("Audio/"+FeedbackPlanner.SoldOutSound);
        }
        private void BuildCanvas()
        {
            var canvasGO=new GameObject("PrototypeCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform,false);
            canvas=canvasGO.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=.5f;
            var root=canvasGO.GetComponent<RectTransform>();
            safe=Panel(root,"SafeArea",Color.clear,false);Stretch(safe,0,0,1,1);
            layout=canvasGO.AddComponent<MobileResponsiveLayout>();
            layout.ConfigureSafeArea(safe);
            if(FindFirstObjectByType<EventSystem>()==null)
                new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        }
        private void BuildGameplay()
        {
            SoldOutStamp.Preload();
            var root=canvas.GetComponent<RectTransform>();
            var background=Panel(root,VisualIds.Background,new Color32(205,179,219,255));
            background.SetAsFirstSibling();
            Stretch(background,0,0,1,1);
            VisualSlot.Mark(background,VisualIds.Background);
            var backgroundImage=background.GetComponent<Image>();
            VisualSlot.Skin(backgroundImage,VisualIds.Background,backgroundImage.color);
            Cover(backgroundImage);
            header=Panel(safe,"Header",Cream);
            board=Panel(safe,"Board",Color.clear,false);
            footer=Panel(safe,"Footer",Cream);reaction=Panel(safe,"Reaction",Color.clear,false);
            VisualSlot.Mark(header,VisualIds.Header);VisualSlot.Mark(footer,VisualIds.Footer);
            trayFrame=BoardLayer<BoardTrayGraphic>(VisualIds.BoardFrame);
            trayBacking=BoardLayer<BoardTrayGraphic>(VisualIds.Board);
            outgoingRedZone=BoardLayer<BoardZoneGraphic>(VisualIds.RedZoneOutgoing);
            redZone=BoardLayer<BoardZoneGraphic>(VisualIds.RedZone);
            BuildThreatCounts();
            stampFlightLayer=Panel(board,VisualIds.SoldOutFlightLayer,Color.clear,false);
            Stretch(stampFlightLayer,0,0,1,1);
            VisualSlot.Mark(stampFlightLayer,VisualIds.SoldOutFlightLayer);
            VisualSlot.Mark(reaction,VisualIds.Reaction);
            matchFx=SpriteSlot(safe,FeedbackPlanner.MatchPulse,0,0,0,0);
            matchFx.enabled=false;
            VisualSlot.Skin(header.GetComponent<Image>(),VisualIds.Header,Color.clear);
            footer.GetComponent<Image>().color=Color.clear;
            BuildGameplayHud();
            if(debugPlayMode)
            {
                AddControl("Prev",0,()=>Load(Math.Max(0,levelIndex-1),"debug_navigation"));
                AddControl("Restart",1,()=>Load(levelIndex,"debug_navigation"));
                AddControl("Undo",2,Undo);
                AddControl("Hint",3,Hint);
                AddControl("Next",4,()=>Load(Math.Min(catalog.levels.Length-1,levelIndex+1),"debug_navigation"));
            }
            else
            {
                BuildBoosterShelf();
                AddBoosterSlot(Booster.Undo,VisualIds.BoosterLeft,GameplayHudLayout.BoosterSlotLeftBox.X0,GameplayHudLayout.BoosterSlotLeftBox.X1);
                AddBoosterSlot(Booster.Shuffle,VisualIds.BoosterCenter,GameplayHudLayout.BoosterSlotCenterBox.X0,GameplayHudLayout.BoosterSlotCenterBox.X1);
                AddBoosterSlot(Booster.Hammer,VisualIds.BoosterRight,GameplayHudLayout.BoosterSlotRightBox.X0,GameplayHudLayout.BoosterSlotRightBox.X1);
                AddFooterSettingsSlot(GameplayHudLayout.FooterSettingsSlotBox.X0,GameplayHudLayout.FooterSettingsSlotBox.X1);
            }
            reactionText=Label(reaction,"ReactionText",TypographyPresetId.ComboFeedback,maxSize:84f);Stretch(reactionText.rectTransform,.24f,0,.76f,1);
            playerPop=SpriteSlot(reaction,VisualIds.PlayerPop,0,0,.24f,1);rivalPop=SpriteSlot(reaction,VisualIds.RivalPop,.76f,0,1,1);
            playerPop.enabled=false;rivalPop.enabled=false;
            layout.Configure(safe,header,board,footer,reaction,null);
            layout.LayoutChanged+=()=>
            {
                ProjectBoard();
                CancelGesture();visualEpoch++;ResetVisualTransforms();
                RefreshProgressVisualsForLayout();
                UpdateFooterShelfBleed();
                UpdateSaleRowLayout();
                if(mapView!=null)reaction.gameObject.SetActive(false);
            };
            // Pickup hands are reserved for Rival grabs. Player matches use the match FX and collection flights.
            rivalPickupLayer=Panel(safe,"RivalPickups",Color.clear,false);Stretch(rivalPickupLayer,0,0,1,1);
            flightLayer=Panel(safe,FeedbackPlanner.FlightLayer,Color.clear,false);Stretch(flightLayer,0,0,1,1);
            VisualSlot.Mark(flightLayer,FeedbackPlanner.FlightLayer);
            gameplayLayers=new[]{background,header,board,footer,reaction,
                matchFx.rectTransform,rivalPickupLayer,flightLayer};
        }
        private void BuildGameplayHud()
        {
            // Row 1 (Top): Aspect-locked Level Badge strictly centered on x=0.50 (Settings sits on the Footer Blue Mini Counter).
            var badgeBox=GameplayHudLayout.LevelBadgeBox(LevelDifficultyClass.Normal);
            levelBadgeOuter=Panel(header,VisualIds.LevelBadge,Color.clear,false);
            Stretch(levelBadgeOuter,badgeBox.X0,badgeBox.Y0,badgeBox.X1,badgeBox.Y1);
            VisualSlot.Mark(levelBadgeOuter,VisualIds.LevelBadge);
            var badgeInner=Panel(levelBadgeOuter,"LevelBadgeAspect",Cream);
            Stretch(badgeInner,0,0,1,1);
            levelBadgeFitter=badgeInner.gameObject.AddComponent<AspectRatioFitter>();
            levelBadgeFitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            levelBadgeFitter.aspectRatio=GameplayHudLayout.BadgeAspect;
            levelBadgeImage=badgeInner.GetComponent<Image>();
            VisualSlot.Skin(levelBadgeImage,VisualIds.LevelBadgeNormal,Cream,false);
            title=Label(badgeInner,VisualIds.Title,TypographyPresetId.LevelTitle,"LEVEL 1",
                color:new Color32(113,13,62,255),alignment:TextAlignmentOptions.MidlineGeoAligned,maxSize:70f);
            title.textWrappingMode=TextWrappingModes.NoWrap;
            var txtBox=GameplayHudLayout.LevelBadgeTextBounds(LevelDifficultyClass.Normal);
            Stretch(title.rectTransform,txtBox.X0,txtBox.Y0,txtBox.X1,txtBox.Y1);
            VisualSlot.Mark(title,VisualIds.Title);

            // Row 2 (Middle): Aspect-locked Shopping List strictly centered on x=0.50; FLASH SALE hanging tag right.
            var shopBox=GameplayHudLayout.ShoppingListBox;
            goals=Panel(header,VisualIds.Goals,Color.clear,false);
            Stretch(goals,shopBox.X0,shopBox.Y0,shopBox.X1,shopBox.Y1);
            VisualSlot.Mark(goals,VisualIds.Goals);
            goalsInner=Panel(goals,"ShoppingListAspect",Cream);
            Stretch(goalsInner,0,0,1,1);
            var shopFitter=goalsInner.gameObject.AddComponent<AspectRatioFitter>();
            shopFitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            shopFitter.aspectRatio=GameplayHudLayout.ShoppingListAspect;
            var goalImage=goalsInner.GetComponent<Image>();
            bool hasNewShoppingPanel=VisualSlot.Find(VisualIds.ShoppingListPanel)!=null;
            VisualSlot.Skin(goalImage,hasNewShoppingPanel?VisualIds.ShoppingListPanel:VisualIds.Goals,Cream,false);
            if(!hasNewShoppingPanel)
            {
                var goalHeading=Label(goalsInner,"GoalHeading",TypographyPresetId.ShoppingListTitle,"SHOPPING LIST");
                if(goalImage.sprite!=null)
                {
                    typography.Apply(goalHeading,TypographyPresetId.ShoppingListTitle,
                        outlineOverride:TypographyPalette.OutlineRed,
                        colorOverride:TypographyPalette.TextCream,
                        useOutlineOverride:true,
                        useShadowOverride:true,
                        shadowOverride:TypographyPalette.ShadowRed,
                        outlineWidthOverride:0.13f,
                        faceDilateOverride:0.025f);
                }
                Stretch(goalHeading.rectTransform,.20f,.69f,.80f,.94f);
            }

            // FLASH SALE hanging tag (HUD_18): right of Shopping List, cleanly below Settings.
            BuildSaleTag(header);

            // Row 3 (Bottom of Header): Bold 2.5D Avatar medallions (~2.5x bar height) fused seamlessly on outer bar ends,
            // while inner bar ends stop cleanly beside VS so both glossy rounded end-caps remain 100% visible.
            var vsBox=GameplayHudLayout.VersusRowBox;
            var versus=Panel(header,VisualIds.Versus,Color.clear,false);
            Stretch(versus,vsBox.X0,vsBox.Y0,vsBox.X1,vsBox.Y1);
            VisualSlot.Mark(versus,VisualIds.Versus);
            playerFill=AddProgress(versus,VisualIds.PlayerProgress,Blue,.088f,.436f,isRival:false,out playerFillImage);
            rivalFill=AddProgress(versus,VisualIds.RivalProgress,Pink,.564f,.912f,isRival:true,out rivalFillImage);
            // V1 Fiery Dual-Clash FX layer (F1 compact translucent Player Pink Left <-> Rival Purple Right) behind bold VS badge.
            var vsBadgeBox=GameplayHudLayout.VsBadgeBox;
            vsClashFx=SpriteSlot(versus,VisualIds.VsClashFx,.364f,-.030f,.636f,1.110f);
            vsClashFx.preserveAspect=true;
            vsBadgeImage=SpriteSlot(versus,"HUD_11_BADGE",vsBadgeBox.X0,vsBadgeBox.Y0,vsBadgeBox.X1,vsBadgeBox.Y1);
            var badge=Label(versus,"VersusLabel",TypographyPresetId.ComboFeedback,vsBadgeImage.enabled?"":"VS",maxSize:48f);
            Stretch(badge.rectTransform,vsBadgeBox.X0,vsBadgeBox.Y0,vsBadgeBox.X1,vsBadgeBox.Y1);
            playerAvatar=AddAvatar(versus,VisualIds.Player,"P",Blue,-.004f,.216f);
            rivalAvatar=AddAvatar(versus,VisualIds.Rival,"R",Pink,.784f,1.004f);
            // M1 Leading-edge 3D Shopping Trolleys riding on each progress bar & filling progressively (0% empty -> 100% overflowing).
            playerCart=AddProgressCart(versus,isRival:false);
            rivalCart=AddProgressCart(versus,isRival:true);
            playerCartTier=-1;rivalCartTier=-1;
            UpdateProgressCart(isRival:false,0f);
            UpdateProgressCart(isRival:true,0f);
            if(debugPlayMode)
            {
                playerFace=Label(versus,"Player",TypographyPresetId.SmallLabel,"",color:TypographyPalette.TextDarkBrown,maxSize:24f);
                rivalFace=Label(versus,"Rival",TypographyPresetId.SmallLabel,"",color:TypographyPalette.TextDarkBrown,maxSize:24f);
                Stretch(playerFace.rectTransform,.15f,0,.43f,.32f);
                Stretch(rivalFace.rectTransform,.57f,0,.85f,.32f);
            }
            reactionFx=SpriteSlot(versus,"REACT_FX",.09f,.57f,.18f,1);
            reactionFx.enabled=false;

            // Wide airy S2 Pastel-Pink + Pearl-White capsule centered under VS on axis x = 0.50 (matches HUD_14/15/16 boosters).
            var cdBox=GameplayHudLayout.RivalCountdownBox;
            rivalCountdownRoot=Panel(header,VisualIds.RivalCountdownBg,Color.clear,false);
            Stretch(rivalCountdownRoot,cdBox.X0,cdBox.Y0,cdBox.X1,cdBox.Y1);
            rivalCountdownRoot.pivot=new Vector2(.5f,.5f);
            VisualSlot.Mark(rivalCountdownRoot,VisualIds.RivalCountdownBg);
            var cdInner=Panel(rivalCountdownRoot,"CountdownAspect",new Color32(236,102,150,255));
            Stretch(cdInner,0,0,1,1);
            var cdFitter=cdInner.gameObject.AddComponent<AspectRatioFitter>();
            cdFitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            cdFitter.aspectRatio=GameplayHudLayout.CountdownAspect;
            warningBackdrop=cdInner.GetComponent<Image>();
            VisualSlot.Skin(warningBackdrop,VisualIds.RivalCountdownBg,new Color32(236,102,150,255),false);
            rivalCountdownIcon=SpriteSlot(cdInner,VisualIds.RivalCountdownIconWarn,.088f,.20f,.232f,.80f);
            rivalCountdownIcon.preserveAspect=true;
            warning=Label(cdInner,VisualIds.Warning,TypographyPresetId.Timer,"",
                outline:new Color32(138,22,68,255),color:TypographyPalette.TextWhite,maxSize:44f);
            typography.Apply(warning,TypographyPresetId.Timer,
                outlineOverride:new Color32(138,22,68,255),
                colorOverride:TypographyPalette.TextWhite,
                shadowOverride:new Color32(88,12,44,175),
                outlineWidthOverride:0.17f,
                faceDilateOverride:0.05f,
                maxSizeOverride:44f);
            // Strictly single-line countdown ("2 MOVES", "1 MOVE", "NEXT MOVE", "8s · 2M") — never wraps onto 2 lines.
            warning.textWrappingMode=TextWrappingModes.NoWrap;
            warning.overflowMode=TextOverflowModes.Overflow;
            warning.fontSizeMin=12f;
            warning.characterSpacing=0.35f;
            VisualSlot.Mark(warning,VisualIds.Warning);
            Stretch(warning.rectTransform,rivalCountdownIcon.enabled?.235f:.09f,.18f,.915f,.82f);
            // HUD_17: timed-rival countdown strip inside the bottom inner rim of the wide S2 capsule (never over board).
            timerTrack=Panel(cdInner,VisualIds.RivalTimer,new Color32(98,16,52,145));
            Stretch(timerTrack,.16f,.12f,.84f,.195f);VisualSlot.Mark(timerTrack,VisualIds.RivalTimer);
            VisualSlot.Skin(timerTrack.GetComponent<Image>(),VisualIds.RivalTimer,new Color32(78,10,40,145));
            timerFill=Panel(timerTrack,VisualIds.RivalTimer+"_FILL",Gold);Stretch(timerFill,0,0,1,1);
            VisualSlot.Mark(timerFill,VisualIds.RivalTimer+"_FILL");
            timerTrack.gameObject.SetActive(false);
            rivalCountdownRoot.gameObject.SetActive(false);
            rivalUrgentVisual=null;
            rivalTimedVisual=null;

            // Tutorial cue (HUD_05): mechanic-introduction levels & explicit Hint only, padded cleanly inside background.
            var tutBox=GameplayHudLayout.TutorialSplitBox;
            tutorialBackdrop=Panel(header,"HUD_05_BG",Cream).GetComponent<Image>();
            VisualSlot.Mark(tutorialBackdrop,"HUD_05_BG");
            SkinPanel(tutorialBackdrop,"HOME_STATUS_CARD",new Color32(255,244,230,245));
            tutorialBackdrop.enabled=false;
            tutorialText=Label(header,VisualIds.Tutorial,TypographyPresetId.Tutorial,"",maxSize:28f);
            tutorialText.overflowMode=TextOverflowModes.Ellipsis;
            VisualSlot.Mark(tutorialText,VisualIds.Tutorial);
            Stretch(tutorialText.rectTransform,tutBox.X0+.028f,tutBox.Y0+.018f,tutBox.X1-.028f,tutBox.Y1-.018f);

            // Footer debug status line (hidden in normal gameplay so footer stays clean with Wooden Booster Shelf).
            result=Label(footer,VisualIds.Result,TypographyPresetId.SmallLabel,"",color:TypographyPalette.TextSoftBrown,maxSize:26f);
            Stretch(result.rectTransform,.02f,.72f,.98f,.92f);
            VisualSlot.Mark(result,VisualIds.Result);
            result.gameObject.SetActive(debugPlayMode);
        }
        private void BuildBoosterShelf()
        {
            // Approved Option 2 Dual Counter (31/12/2026):
            // Left Pink Counter displays 3 symmetrically spaced Boosters; Right Sky-Blue Mini Counter holds Settings
            // strictly level on the exact same countertop plane. Both share one aspect-locked stage so spacing and alignment
            // never drift across phones (9:16..22.5:9) or tablets (3:4), with independent bottom Safe-Area bleeds.
            var shBox=GameplayHudLayout.BoosterShelfBox;
            var shelfOuter=Panel(footer,"BoosterShelfOuter",Color.clear,false);
            Stretch(shelfOuter,shBox.X0,shBox.Y0,shBox.X1,shBox.Y1);
            boosterShelf=Panel(shelfOuter,"FooterCounterStage",Color.clear,false);
            Stretch(boosterShelf,0,0,1,1);
            var shelfFit=boosterShelf.gameObject.AddComponent<AspectRatioFitter>();
            shelfFit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            shelfFit.aspectRatio=GameplayHudLayout.BoosterShelfAspect;

            var pinkBox=GameplayHudLayout.BoosterPinkShelfBox;
            var pinkShelf=Panel(boosterShelf,VisualIds.BoosterShelf,new Color32(238,118,158,255));
            Stretch(pinkShelf,pinkBox.X0,pinkBox.Y0,pinkBox.X1,pinkBox.Y1);
            var pinkImg=pinkShelf.GetComponent<Image>();
            VisualSlot.Mark(pinkImg,VisualIds.BoosterShelf);
            VisualSlot.Skin(pinkImg,VisualIds.BoosterShelf,pinkImg.color,false);
            boosterShelfBleed=CreateShelfBleed(pinkShelf,"BOOSTER_SHELF_BLEED",pinkImg);

            var blueBox=GameplayHudLayout.SettingsBlueShelfBox;
            var blueShelf=Panel(boosterShelf,VisualIds.SettingsShelf,new Color32(64,162,232,255));
            Stretch(blueShelf,blueBox.X0,blueBox.Y0,blueBox.X1,blueBox.Y1);
            var blueImg=blueShelf.GetComponent<Image>();
            VisualSlot.Mark(blueImg,VisualIds.SettingsShelf);
            VisualSlot.Skin(blueImg,VisualIds.SettingsShelf,blueImg.color,false);
            settingsShelfBleed=CreateShelfBleed(blueShelf,"SETTINGS_SHELF_BLEED",blueImg);

            // Unified cluster anchored directly to the dual-counter stage so Boosters and Settings stay locked 1:1 on their countertops.
            var clBox=GameplayHudLayout.BoosterClusterBox;
            boosterCluster=Panel(boosterShelf,"BoosterClusterAspect",Color.clear,false);
            Stretch(boosterCluster,clBox.X0,clBox.Y0,clBox.X1,clBox.Y1);
        }
        private static RectTransform CreateShelfBleed(RectTransform shelf,string name,Image sourceImg)
        {
            var bleed=Panel(shelf,name,Color.clear,false);
            var raw=bleed.gameObject.AddComponent<RawImage>();
            raw.raycastTarget=false;
            if(sourceImg.sprite!=null)
            {
                raw.texture=sourceImg.sprite.texture;
                raw.uvRect=new Rect(0f,0.002f,1f,0.008f);
                raw.color=Color.white;
            }
            else
            {
                raw.color=sourceImg.color;
            }
            bleed.gameObject.SetActive(false);
            return bleed;
        }
        private static void ApplyShelfBleed(RectTransform bleed,float bleedHeight)
        {
            if(bleed==null)return;
            bool show=bleedHeight>0.5f;
            bleed.gameObject.SetActive(show);
            if(!show)return;
            bleed.anchorMin=new Vector2(0f,0f);
            bleed.anchorMax=new Vector2(1f,0f);
            bleed.pivot=new Vector2(0.5f,1f);
            bleed.anchoredPosition=new Vector2(0f,2f);
            bleed.sizeDelta=new Vector2(0f,bleedHeight+4f);
        }
        private void UpdateFooterShelfBleed()
        {
            if(boosterShelf==null||canvas==null||footer==null||!footer.gameObject.activeInHierarchy)return;
            var root=canvas.GetComponent<RectTransform>();
            if(root==null)return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(footer);
            boosterShelf.ForceUpdateRectTransforms();
            Vector3 rootBottomWorld=root.TransformPoint(new Vector3(0f,root.rect.yMin,0f));
            Vector3 rootBottomInShelf=boosterShelf.InverseTransformPoint(rootBottomWorld);
            float bleedHeight=boosterShelf.rect.yMin-rootBottomInShelf.y;
            ApplyShelfBleed(boosterShelfBleed,bleedHeight);
            ApplyShelfBleed(settingsShelfBleed,bleedHeight);
        }
        private Image AddAvatar(RectTransform row,string id,string initial,Color fallback,float left,float right)
        {
            var avatar=SpriteSlot(row,id,left,-.090f,right,1.070f);
            if(avatar.enabled)return avatar;
            var badge=Panel(avatar.rectTransform,"AvatarFallback",fallback);
            Stretch(badge,0,0,1,1);
            var label=Label(badge,"Initial",TypographyPresetId.LevelTitle,initial,maxSize:40f);
            Stretch(label.rectTransform,0,0,1,1);
            return avatar;
        }
        private RectTransform AddProgress(RectTransform row,string id,Color color,float left,float right,bool isRival,out Image fillImage)
        {
            var track=Panel(row,id,Purple);
            // Progress bar track aligned with avatar medallions (user-tuned Y: 0.239..0.720).
            Stretch(track,left,.239f,right,.720f);
            VisualSlot.Mark(track,id);
            var image=track.GetComponent<Image>();
            SkinPanel(image,id,Purple);
            var interior=Panel(track,"TrackInterior",Color.clear,false);
            // Exact measured dark inner slot of HUD_12/HUD_13 (Y=0.286..0.765 inside cream bevel; Avatar-side end tucked
            // at 0.085/0.915 = 0.138/0.862 in VersusRow so it stays 100% behind the Avatar rim across ALL screens from
            // 3:4 iPad/Foldable to 9:22 ultra-tall phones, while VS-side ends flush with the inner cap at 0.930/0.070).
            if(image.sprite!=null)Stretch(interior,isRival?.070f:.085f,.286f,isRival?.915f:.930f,.765f);
            else Stretch(interior,0,0,1,1);
            var fill=Panel(interior,id+"_FILL",color);
            VisualSlot.Mark(fill,id+"_FILL");
            fillImage=fill.GetComponent<Image>();
            VisualSlot.Skin(fillImage,id+"_FILL",color);
            if(fillImage.sprite!=null)
            {
                // Use Image.Type.Filled horizontally so diagonal glossy stripes & rounded caps never squish at low percentages.
                Stretch(fill,0,0,1,1);
                fillImage.type=Image.Type.Filled;
                fillImage.fillMethod=Image.FillMethod.Horizontal;
                fillImage.fillOrigin=(int)(isRival?Image.OriginHorizontal.Right:Image.OriginHorizontal.Left);
                fillImage.fillAmount=0f;
            }
            else
            {
                Stretch(fill,0,0,0,1);
            }
            return fill;
        }
        private Image AddProgressCart(RectTransform row,bool isRival)
        {
            string slotId=VisualIds.ProgressCart(isRival,0);
            var cart=SpriteSlot(row,slotId,0,0,0,0);
            cart.preserveAspect=true;
            cart.rectTransform.pivot=new Vector2(.5f,.5f);
            return cart;
        }
        private void AddBoosterSlot(Booster booster,string id,float left,float right)
        {
            var host=boosterCluster!=null?boosterCluster:footer;
            var slotBox=GameplayHudLayout.BoosterSlotLeftBox;
            // Grounded warm oval contact shadow centered right beneath the booster bottom contact edge
            // deep on the cream countertop, well clear of the glossy pink front overhang rim.
            var shadow=Panel(host,id+"_SHADOW",new Color(0.55f,0.22f,0.38f,0.72f));
            Stretch(shadow,left-.014f,.065f,right+.014f,.285f);
            var shadowImg=shadow.GetComponent<Image>();
            VisualSlot.Skin(shadowImg,VisualIds.BoosterShadow,new Color(0.55f,0.22f,0.38f,0.72f),true);
            if(shadowImg.sprite!=null)shadowImg.color=new Color(0.55f,0.22f,0.38f,0.72f);

            var slot=Panel(host,id,new Color32(238,134,170,255));
            Stretch(slot,left,slotBox.Y0,right,slotBox.Y1);
            VisualSlot.Mark(slot,id);
            var image=slot.GetComponent<Image>();
            VisualSlot.Skin(image,id,image.color,true);
            if(image.sprite!=null)image.color=Color.white;
            DressBoosterSlot(booster,image,id);
        }
        private void AddFooterSettingsSlot(float left,float right)
        {
            var host=boosterCluster!=null?boosterCluster:footer;
            var slotBox=GameplayHudLayout.FooterSettingsSlotBox;
            // Matching cool-blue contact shadow grounding Settings flush on its sky-blue mini counter, level with the 3 Boosters.
            var shadow=Panel(host,VisualIds.Settings+"_SHADOW",new Color(0.16f,0.42f,0.70f,0.62f));
            Stretch(shadow,left-.012f,.065f,right+.012f,.285f);
            var shadowImg=shadow.GetComponent<Image>();
            VisualSlot.Skin(shadowImg,VisualIds.BoosterShadow,new Color(0.16f,0.42f,0.70f,0.62f),true);
            if(shadowImg.sprite!=null)shadowImg.color=new Color(0.16f,0.42f,0.70f,0.62f);

            var button=AddControl("Settings",host,left,slotBox.Y0,right,slotBox.Y1,()=>ShowSettings("game"));
            var image=button.GetComponent<Image>();
            VisualSlot.Mark(button,VisualIds.Settings);
            VisualSlot.Skin(image,VisualIds.Settings,Blue,true);
            var caption=button.GetComponentInChildren<TMP_Text>();
            if(image.sprite!=null)caption.text="";
            else if(caption.font!=null&&caption.font.HasCharacter('⚙'))
            {
                caption.text="⚙";
                caption.fontSize=72;
                caption.fontSizeMax=72;
            }
        }
        private static RectTransform Panel(RectTransform parent,string name,Color color,bool image=true)
        {
            var go=new GameObject(name,typeof(RectTransform));
            var rect=go.GetComponent<RectTransform>();rect.SetParent(parent,false);
            if(image){var graphic=go.AddComponent<Image>();graphic.color=color;graphic.raycastTarget=false;}
            return rect;
        }
        private Image SpriteSlot(RectTransform parent,string id,float x0,float y0,float x1,float y1)
        {
            var r=Panel(parent,id,Color.clear);Stretch(r,x0,y0,x1,y1);
            var img=r.GetComponent<Image>();VisualSlot.Mark(img,id);VisualSlot.Optional(img,id);return img;
        }
        private void ResetVisualTransforms()
        {
            for(int k=0;k<itemVisuals.Count;k++)
            {
                var r=itemVisuals[k];
                if(r==null)continue;
                if(k<tileImages.Count&&tileImages[k]!=null&&r.parent!=tileImages[k].rectTransform)
                {
                    r.SetParent(tileImages[k].rectTransform,false);
                    r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);
                }
                r.anchoredPosition=Vector2.zero;
                r.localScale=Vector3.one;
            }
            foreach(var pickup in rivalPickups)pickup.Root.gameObject.SetActive(false);
            if(matchFx!=null)matchFx.enabled=false;
            if(saleBanner!=null&&!salePopBadgeActive)saleBanner.gameObject.SetActive(false);
            ResetSaleVfxState(clearActiveEffects:false);
            ResetCollectVfx(clearPulses:false);
            foreach(var f in flightPool)if(f!=null)f.gameObject.SetActive(false);
        }
        private TMP_Text Label(RectTransform parent,string name,TypographyPresetId preset,string content="",
            Color? outline=null,Color? color=null,TextAlignmentOptions? alignment=null,float? maxSize=null)
        {
            return typography.CreateText(parent,name,preset,content,outline,color,alignment,maxSize);
        }
        private static void Stretch(RectTransform r,float x0,float y0,float x1,float y1)
        {
            r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);
            r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
        }
        private void AddControl(string text,int i,Action action)
            =>AddControl(text,footer,.01f+i*.20f,.12f,.19f+i*.20f,.62f,action);

        private Button AddControl(string text,RectTransform parent,float x0,float y0,float x1,float y1,Action action)
        {
            var r=Panel(parent,text,Purple);r.GetComponent<Image>().raycastTarget=true;
            Stretch(r,x0,y0,x1,y1);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();
            b.onClick.AddListener(()=>{if(!busy)action();});
            var label=Label(r,"Label",TypographyPresetId.SecondaryButton,text,
                outline:TypographyPalette.OutlinePurple,maxSize:30f);
            Stretch(label.rectTransform,.06f,.08f,.94f,.92f);
            controls.Add(b);
            return b;
        }
        private void Load(int i,string source="normal")
        {
            if(busy||!progress.CanPlay(i+1,debugPlayMode))return;
            var nextLevel=catalog.levels[i];
            ShowAttempt(i,nextLevel,RuleEngine.Start(nextLevel),source);
        }
        private void ShowAttempt(int i,Level nextLevel,State attempt,string source)
        {
            FinishSoldOutStamps();
            CloseModal();screen="game";
            CloseLevelMap();
            if(board==null)BuildGameplay();
            SetGameplayVisible(true);
            UpdateFooterShelfBleed();
            if(debugPlayMode)source="debug_navigation";
            tracker?.Quit(source=="restart"?"restart":"level_change");
            activeAnimationId="";ResetVisualTransforms();ResetCollectVfx(clearPulses:true);ResetSaleVfxState(clearActiveEffects:true);
            ResetThreatPresentation();
            levelIndex=i;level=nextLevel;
            state=attempt;
            mapResultRecorded=state.Outcome!=Outcome.Playing;
            ClearPendingCheckout();
            var meta=catalogMeta?.For(level.id);
            tracker?.Context(levelIndex+1,catalogMeta?.catalogVersion,meta?.target,meta?.intent);
            tracker?.Begin(level,state,source);
            rivalClock=level.rivalEvents!=null&&level.rivalEvents.Any(RuleEngine.IsTimed)?new RivalClock(level):null;
            rivalClock?.Restore(state,null);timerText="";
            ResetBoosters();
            undo.Clear();selected=-1;CancelGesture();
            foreach(var old in tileImages){old.gameObject.SetActive(false);Destroy(old.gameObject);}
            tileWarps.Clear();itemShadows.Clear();
            tileImages.Clear();tileFaces.Clear();soldOutStamps.Clear();tileLabels.Clear();tutorialOutlines.Clear();itemVisuals.Clear();groceryImages.Clear();invalidAttempts=0;lastMajorTurn=-100;reactionToken++;visualEpoch++;
            for(int j=0;j<level.rows*level.columns;j++)
            {
                var tile=Panel(board,"Cell_"+j,Color.clear);var image=tile.GetComponent<Image>();image.raycastTarget=true;
                image.canvasRenderer.cullTransparentMesh=false;
                VisualSlot.Mark(tile,VisualIds.Cell(j/level.columns+1,j%level.columns+1));
                var face=Panel(tile,VisualIds.Tile,Tile);Stretch(face,0,0,1,1);
                VisualSlot.Mark(face,VisualIds.Tile);
                tileWarps.Add(face.gameObject.AddComponent<BoardTileWarp>());
                var item=Panel(tile,"ItemVisual",Color.clear,false);
                item.anchorMin=item.anchorMax=new Vector2(.5f,.5f);
                item.anchoredPosition=Vector2.zero;
                var contact=Panel(item,"BoardItemContact",Color.clear,false).gameObject;
                contact.AddComponent<CanvasRenderer>();
                var shadow=contact.AddComponent<BoardItemShadow>();
                shadow.raycastTarget=false;itemShadows.Add(shadow);
                var graphic=Panel(item,"GrocerySprite",Color.clear);Stretch(graphic,0,0,1,1);
                var grocery=graphic.GetComponent<Image>();grocery.preserveAspect=true;grocery.raycastTarget=false;
                var label=Label(item,"ItemFallback",TypographyPresetId.SmallLabel,"",color:TypographyPalette.TextDarkBrown,maxSize:44f);Stretch(label.rectTransform,0,0,1,1);
                itemVisuals.Add(item);groceryImages.Add(grocery);
                var input=tile.gameObject.AddComponent<PrototypeTileInput>();input.Owner=this;input.Index=j;
                var outline=face.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(45,170,105,255);outline.effectDistance=new Vector2(3,-3);outline.enabled=false;
                tileImages.Add(image);tileLabels.Add(label);tutorialOutlines.Add(outline);
                tileFaces.Add(face.GetComponent<Image>());soldOutStamps.Add(null);
            }
            foreach(var oldGoal in goalSlots.Values)
            {
                oldGoal.Slot.gameObject.SetActive(false);
                Destroy(oldGoal.Slot.gameObject);
            }
            goalSlots.Clear();
            foreach(var oldDiv in goalDividers)
            {
                if(oldDiv!=null){oldDiv.gameObject.SetActive(false);Destroy(oldDiv.gameObject);}
            }
            goalDividers.Clear();
            UpdateLevelBadgeVisual();
            lastVsCollected=-1;lastVsStolen=-1;vsClashTime=-10f;
            goalTotal=level.goals.Sum(g=>(long)g.count);
            rivalCapacity=(level.rivalEvents??Array.Empty<RivalEvent>()).Sum(e=>(long)e.zone.Length);
            var goalHost=goalsInner!=null?goalsInner:goals;
            int countGoals=level.goals.Length;
            int goalColumns=countGoals<=4?countGoals:(countGoals+1)/2;
            int goalRows=(countGoals+goalColumns-1)/goalColumns;
            float innerLeft=.055f,innerRight=.945f,innerSpan=innerRight-innerLeft;
            float goalWidth=countGoals==1?.44f:innerSpan/goalColumns;
            float goalStart=countGoals<=2?.5f-goalWidth*goalColumns*.5f:innerLeft;
            for(int j=0;j<countGoals;j++)
            {
                char item=level.goals[j].item[0];
                string id=FeedbackPlanner.GoalSlot(item);
                var slot=Panel(goalHost,id,Color.clear,false);
                VisualSlot.Mark(slot,id);
                int column=j%goalColumns,row=j/goalColumns;
                // Stay strictly inside SHOPPING_LIST_PANEL cream interior (0.143..0.683) with clean breathing room around icons & counts.
                float bodyBottom=.155f,bodyTop=.678f,rowHeight=(bodyTop-bodyBottom)/goalRows;
                float slotBottom=bodyTop-(row+1)*rowHeight;
                float slotTop=bodyTop-row*rowHeight;
                float x0=goalStart+goalWidth*column,x1=x0+goalWidth;
                Stretch(slot,x0,slotBottom,x1,slotTop);
                var icon=SpriteSlot(slot,VisualIds.Grocery(item),.14f,.42f,.86f,.96f);
                var label=Label(slot,"Count",TypographyPresetId.ItemQuantity,"");
                Stretch(label.rectTransform,.04f,.02f,.96f,icon.enabled?.39f:.92f);
                goalSlots.Add(item,(slot,label,icon.enabled));
                if(goalRows==1&&column>0)
                {
                    var div=Panel(goalHost,"GoalDivider_"+column,new Color32(208,166,126,125));
                    Stretch(div,x0-.003f,bodyBottom+.04f,x0+.003f,bodyTop-.04f);
                    goalDividers.Add(div);
                }
            }
            displayedSaleFill=0f;
            layout.SetBoardSize(level.rows,level.columns);
            ProjectBoard();
            SetFaces("Ready","Watching");result.text=debugPlayMode?"Tap adjacent items or swipe":"";
            reactionText.text="";playerPop.enabled=false;rivalPop.enabled=false;
            RefreshTutorial();Render(state.Board,state.Remaining);
            BeginLesson();
        }
        private void UpdateLevelBadgeVisual()
        {
            if(level==null||levelBadgeImage==null||title==null)return;
            var diff=LevelDifficultyResolver.Resolve(level);
            string badgeId=LevelDifficultyResolver.BadgeVisualId(diff);
            if(levelBadgeOuter!=null)
            {
                var box=GameplayHudLayout.LevelBadgeBox(diff);
                Stretch(levelBadgeOuter,box.X0,box.Y0,box.X1,box.Y1);
            }
            if(levelBadgeFitter!=null)
                levelBadgeFitter.aspectRatio=GameplayHudLayout.LevelBadgeAspect(diff);
            var txtBox=GameplayHudLayout.LevelBadgeTextBounds(diff);
            Stretch(title.rectTransform,txtBox.X0,txtBox.Y0,txtBox.X1,txtBox.Y1);
            Color textColor=diff==LevelDifficultyClass.Hard?new Color32(154,13,19,255):
                diff==LevelDifficultyClass.SuperHard?new Color32(83,13,132,255):new Color32(113,13,62,255);
            VisualSlot.Skin(levelBadgeImage,badgeId,Cream,false);
            VisualSlot.Mark(levelBadgeImage,badgeId);
            int displayNum=debugPlayMode||showVisualIds?level.id:levelIndex+1;
            string caption="LEVEL "+displayNum;
            if(showVisualIds&&!string.IsNullOrEmpty(activeAnimationId))caption+="\n"+activeAnimationId;
            typography.Apply(title,TypographyPresetId.LevelTitle,
                colorOverride:textColor,
                alignmentOverride:TextAlignmentOptions.MidlineGeoAligned,
                useOutlineOverride:false,
                useShadowOverride:false,
                faceDilateOverride:0f,
                maxSizeOverride:70f,
                contentHint:caption);
            title.fontSizeMin=18f;
            title.text=caption;
        }
        // The tag has its own read-only countdown, while actual warnings still drive the red zone and urgency.
        private string CountdownText()=>RivalCountdownDisplay.Text(level,state,rivalClock);
        private bool IsWarningUrgent(RivalEvent[] warnings)
        {
            if(warnings==null||warnings.Length==0)return false;
            foreach(var e in warnings)if(RivalCountdownDisplay.Urgent(level,state,rivalClock,e))return true;
            return false;
        }
        private void RenderTimerBar()
        {
            int k=-1;
            if(rivalClock!=null&&state!=null&&state.Outcome==Outcome.Playing)
                for(int j=0;j<level.rivalEvents.Length;j++)if(rivalClock.Active(j)){k=j;break;}
            timerTrack.gameObject.SetActive(k>=0);
            if(k<0)return;
            float total=level.rivalEvents[k].timerSeconds,left=(float)rivalClock.Remaining(k);
            Stretch(timerFill,0,0,total>0?Mathf.Clamp01(left/total):0,1);
            timerFill.GetComponent<Image>().color=left<=3f?Danger:Gold;
        }
        // Active time only: board idle and interactive, no modal, app foreground and not paused.
        private void TickRivalClock()
        {
            if(rivalClock==null||state==null||screen!="game"||loadingView!=null)return;
            bool running=state.Outcome==Outcome.Playing&&!busy&&modal==null&&!appPaused&&appFocused;
            var expired=rivalClock.Tick(Mathf.Min(Time.unscaledDeltaTime,.1f),running);
            foreach(int k in expired)
            {
                tracker?.TimerExpired(level,k);
                SetFaces("Hurry!","Here I come!");
                SetAvatarSprite(playerAvatar,VisualIds.Player,"P05");
                SetAvatarSprite(rivalAvatar,VisualIds.Rival,"R04");
                if(!feel.reducedMotion)StartCoroutine(PulseTimer());
            }
            // Level-triggered, not edge-triggered: a clock restored at or past zero (Undo)
            // grabs exactly like the live expiry did. Only on a stable, interactive board.
            if(running)
                for(int k=0;k<level.rivalEvents.Length;k++)
                    if(rivalClock.Expired(k)&&RuleEngine.CanExpire(level,state,k))
                    {
                        var grab=RuleEngine.Expire(level,state,k);
                        PushUndo(true);if(!debugPlayMode)RecordMapResult(grab.State.Outcome);
                        CancelTutorialSearch();busy=true;StartCoroutine(Animate(grab,0,true));return;
                    }
            var warnings=RuleEngine.Warnings(level,state);
            var text=CountdownText();
            if(text!=timerText||IsWarningUrgent(warnings)!=rivalUrgent)
            {timerText=text;SetWarningDisplay(warnings,text);RenderTutorial();RenderRedZone();}
            RenderTimerBar();
        }
        private void SetWarningDisplay(RivalEvent[] warnings,string raw)
        {
            bool active=!string.IsNullOrEmpty(raw);
            bool prevUrgent=rivalUrgent;
            rivalUrgent=active&&IsWarningUrgent(warnings);
            if(rivalUrgent&&!prevUrgent&&lastVsCollected>=0)vsClashTime=Time.unscaledTime;
            bool isTimed=active&&warnings!=null&&Array.Exists(warnings,e=>RuleEngine.IsTimed(e));
            if(rivalCountdownRoot!=null)
            {
                // Approved Option 1 (29/12/2026): hide horizontal Warning pill in normal gameplay so VS sits cleanly above the board.
                bool showPill=debugPlayMode&&active;
                rivalCountdownRoot.gameObject.SetActive(showPill);
                if(!showPill)rivalCountdownRoot.localScale=Vector3.one;
            }
            if(active&&warningBackdrop!=null&&(!rivalUrgentVisual.HasValue||rivalUrgentVisual.Value!=rivalUrgent))
            {
                rivalUrgentVisual=rivalUrgent;
                string bgId=rivalUrgent&&VisualSlot.Find(VisualIds.RivalCountdownBgUrgent)!=null
                    ?VisualIds.RivalCountdownBgUrgent:VisualIds.RivalCountdownBg;
                Color fallback=rivalUrgent?new Color32(234,62,114,255):new Color32(236,102,150,255);
                VisualSlot.Skin(warningBackdrop,bgId,fallback,false);
            }
            if(active&&rivalCountdownIcon!=null&&(!rivalTimedVisual.HasValue||rivalTimedVisual.Value!=isTimed))
            {
                rivalTimedVisual=isTimed;
                string iconId=isTimed?VisualIds.RivalCountdownIconTimer:VisualIds.RivalCountdownIconWarn;
                var iconSprite=VisualSlot.Find(iconId);
                rivalCountdownIcon.sprite=iconSprite;
                rivalCountdownIcon.enabled=iconSprite!=null;
                Stretch(warning.rectTransform,rivalCountdownIcon.enabled?.235f:.09f,.18f,.915f,.82f);
            }
            warning.text=active?FormatCountdownRichText(raw):"";
        }
        private static string FormatCountdownRichText(string raw)
        {
            if(string.IsNullOrEmpty(raw))return "";
            // Single-line lock (<nobr>): warm rich gold number + crisp white label; non-numeric ("NEXT MOVE"/"NOW!") stays uniform gold.
            var parts=raw.Split(new[]{" / "},StringSplitOptions.RemoveEmptyEntries);
            for(int i=0;i<parts.Length;i++)
            {
                string p=parts[i].Trim();
                int sp=p.IndexOf(' ');
                if(sp>0&&char.IsDigit(p[0]))
                    parts[i]="<size=112%><color=#FFD54A>"+p.Substring(0,sp)+"</color></size> <color=#FFF8F2>"+p.Substring(sp+1)+"</color>";
                else
                    parts[i]="<color=#FFE066>"+p+"</color>";
            }
            return "<nobr>"+string.Join(" <color=#FFF8F2>/</color> ",parts)+"</nobr>";
        }
        private IEnumerator PulseTimer()
        {
            activeAnimationId=VisualIds.TimerExpire;
            float duration=.35f,t=0;
            while(t<duration&&timerTrack!=null){t+=Time.unscaledDeltaTime;timerTrack.localScale=new Vector3(1,1+.8f*Mathf.Sin(Mathf.Clamp01(t/duration)*Mathf.PI),1);yield return null;}
            if(timerTrack!=null)timerTrack.localScale=Vector3.one;
            if(activeAnimationId==VisualIds.TimerExpire)activeAnimationId="";
        }
        private string Item(char v)
        {
            switch(v){case 'T':return "TOM";case 'M':return "MILK";case 'C':return "CHEESE";case 'E':return "EGG";case 'L':return "LEAF";case 'S':return "MEAT";
                case 'G':return "GRAPE";case 'R':return "CARROT";case 'F':return "FISH";case 'D':return "CHICKEN";case 'B':return "BANANA";case 'O':return "BROCCOLI";default:return "";}
        }
        private void RefreshTutorial(bool explicitHint=false)
        {
            if(ReferenceEquals(tutorialSearchState,state))return;
            CancelTutorialSearch();
            var steps=TutorialGuide.PlanCue(level,state,invalidAttempts,explicitHint,out tutorialCue);
            if(steps==null)return;
            tutorialSearchState=state;
            tutorialSearch=StartCoroutine(CompleteTutorial(steps));
        }
        private IEnumerator CompleteTutorial(IEnumerable<TutorialCue> steps)
        {
            yield return null;
            var slice=System.Diagnostics.Stopwatch.StartNew();
            foreach(var cue in steps)
            {
                if(cue!=null)
                {
                    tutorialCue=cue;
                    tutorialSearch=null;
                    RenderTutorial();
                    if(showHintResult)ShowHintStatus();
                    yield break;
                }
                if(slice.Elapsed.TotalMilliseconds>=TutorialSliceMilliseconds)
                {
                    yield return null;
                    slice.Restart();
                }
            }
        }
        private void CancelTutorialSearch()
        {
            if(tutorialSearch!=null)StopCoroutine(tutorialSearch);
            tutorialSearch=null;
            tutorialSearchState=null;
            showHintResult=false;
        }
        private static string FormatTutorialDisplay(TutorialCue cue)
        {
            if(cue==null||string.IsNullOrEmpty(cue.Text))return "";
            switch(cue.Lesson)
            {
                case Lesson.Swap: return "Swipe two items to match 3!";
                case Lesson.Square: return "Match a 2x2 square of 4 items!";
                case Lesson.RivalWarning: return "Rival takes all items in red!";
                case Lesson.DirectRescue: return "Match red-zone items first!";
                case Lesson.GravityRescue: return "Match below to drop items out!";
                case Lesson.CriticalRescue: return "Rescue items before rival grabs!";
                case Lesson.TimedWarning: return "Save red items before time runs out!";
                default: return cue.Text;
            }
        }
        private void RenderTutorial()
        {
            // Owner approved removing the floating tutorial banner from normal gameplay HUD (HUD_05 stays reserved for Debug Hint only).
            bool showCue=debugPlayMode&&!busy&&showHintResult&&tutorialCue!=null&&!string.IsNullOrEmpty(tutorialCue.Text);
            tutorialText.text=showCue?FormatTutorialDisplay(tutorialCue):"";
            bool hasTutorial=showCue;
            bool hasCountdown=rivalCountdownRoot!=null&&rivalCountdownRoot.gameObject.activeSelf;
            var box=hasCountdown?GameplayHudLayout.TutorialSplitBox:GameplayHudLayout.TutorialFullBox;
            tutorialBackdrop.enabled=hasTutorial;
            Stretch(tutorialBackdrop.rectTransform,box.X0,box.Y0,box.X1,box.Y1);
            Stretch(tutorialText.rectTransform,box.X0+.028f,box.Y0+.018f,box.X1-.028f,box.Y1-.018f);
            for(int j=0;j<tutorialOutlines.Count;j++)
                tutorialOutlines[j].enabled=debugPlayMode&&showHintResult&&!busy&&tutorialCue!=null&&Array.IndexOf(tutorialCue.Cells,j)>=0;
        }
        private void Render(string b,IReadOnlyDictionary<char,int> remaining) => RenderFrame(b,remaining,true);

        private long CollectedCount(IReadOnlyDictionary<char,int> remaining)
        {
            long collected=0;
            foreach(var g in level.goals)collected+=g.count-remaining[g.item[0]];
            return collected;
        }
        private void RenderFrame(string b,IReadOnlyDictionary<char,int> remaining,bool settled=false,
            List<int> newStampCells=null,bool updateSaleTracker=true,bool snapProgressBars=true)
        {
            renderedThreatBoard=b;
            var warnings=RuleEngine.Warnings(level,state);
            if(showVisualIds)UpdateLevelBadgeVisual();
            long collected=0;
            foreach(var g in level.goals)
            {
                char item=g.item[0];
                int count=g.count-remaining[item];
                var slot=goalSlots[item];
                slot.Count.text=(slot.HasIcon?"":Item(item)+"\n")+count+"/"+g.count;
                typography.ApplyGoalStatus(slot.Count,remaining[item]==0);
                collected+=count;
            }
            float playerRatio=goalTotal==0?0f:Mathf.Clamp01((float)collected/goalTotal);
            float rivalRatio=rivalCapacity==0?0f:Mathf.Clamp01((float)state.Stolen/rivalCapacity);
            if(snapProgressBars||feel.reducedMotion)
            {
                SetPlayerFillVisual(playerRatio);
                SetRivalFillVisual(rivalRatio);
            }
            if(lastVsCollected>=0&&(collected>lastVsCollected||state.Stolen>lastVsStolen))vsClashTime=Time.unscaledTime;
            lastVsCollected=collected;lastVsStolen=state.Stolen;
            timerText=CountdownText();
            SetWarningDisplay(warnings,timerText);RenderTimerBar();
            if(updateSaleTracker)RenderSaleTracker(false);
            RenderRedZone();
            if(!busy&&!showingReaction)SetIdleFaces(warnings);
            var boardWood=BoardWoodColors.For(boardLook.woodPalette);
            for(int j=0;j<b.Length;j++)
            {
                VisualSlot.Skin(tileFaces[j],VisualIds.Tile,Tile);
                bool soldOut=UpdateSoldOutMark(j,b[j]=='.',settled,newStampCells);
                if(j==selected)tileFaces[j].color=new Color32(255,230,139,255);
                else tileFaces[j].color=TileBaseColor(j,b[j]=='.',soldOut,boardWood);
                string groceryId=VisualIds.Grocery(b[j]);
                VisualSlot.Optional(groceryImages[j],groceryId);
                StyleGrocery(j,b[j]);
                VisualSlot.Mark(groceryImages[j],groceryId??"ITEM_EMPTY");
                tileLabels[j].text=showVisualIds?(groceryId??"EMPTY")+"\n"+(j/level.columns+1)+","+(j%level.columns+1):Item(b[j]);tileLabels[j].enabled=!soldOut&&(showVisualIds||!groceryImages[j].enabled);
            }
            RenderTutorial();
            foreach(var button in controls)button.interactable=!busy;
            if(settled)RefreshBoosters();
        }
        private bool UpdateSoldOutMark(int cell,bool empty,bool settled,List<int> newStampCells)
        {
            // Only compact, settled gaps get new marks. A sale can later refill them.
            var stamp=soldOutStamps[cell];
            bool hadMark=stamp!=null&&stamp.gameObject.activeSelf;
            bool soldOut=empty&&(settled||hadMark);
            if(soldOut&&stamp==null)
                stamp=soldOutStamps[cell]=SoldOutStamp.Create(tileImages[cell].rectTransform,tileFaces[cell],
                    tileWarps[cell],stampFlightLayer,boardLook,CellSide(cell),StampTrayTop);
            stamp?.Show(soldOut);
            if(soldOut&&!hadMark)newStampCells?.Add(cell);
            tileImages[cell].raycastTarget=!soldOut;
            return soldOut;
        }
        private void StampSettledGaps(string settledBoard)
        {
            freshStampCells.Clear();
            var wood=BoardWoodColors.For(boardLook.woodPalette);
            for(int cell=0;cell<settledBoard.Length;cell++)
            {
                if(settledBoard[cell]!='.')continue;
                UpdateSoldOutMark(cell,true,true,freshStampCells);
                tileFaces[cell].color=TileBaseColor(cell,true,true,wood);
                tileLabels[cell].enabled=false;
            }
            PlaySoldOutStamps();
        }
        public void PointerDown(int index,PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left)return;
            if(MultiplePointers(e)){CancelGesture();return;}
            if(busy||screen!="game"||state==null||state.Outcome!=Outcome.Playing||
                state.Board[index]=='.'||activePointer!=int.MinValue||layout.CellSize<=0||
                !TryBoardPosition(e,out pointerStart))return;
            activePointer=e.pointerId;pointerCell=index;
        }
        public void PointerDrag(PointerEventData e)
        {
            if(MultiplePointers(e)||(e.pointerId==activePointer&&!TryBoardPosition(e,out _)))
                CancelGesture();
        }
        public void PointerUp(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left||e.pointerId!=activePointer)return;
            int from=pointerCell;
            bool validRelease=TryBoardPosition(e,out var end)&&!MultiplePointers(e);
            CancelGesture();
            if(!validRelease||busy||screen!="game"||from<0||state==null||
                state.Outcome!=Outcome.Playing)return;
            Vector2 delta=end-pointerStart;
            if(hammerArmed)
            {
                // A tap picks the item; a swipe is an ordinary move and puts the hammer away.
                if(delta.magnitude<boardProjection.Cell*.25f){UseHammer(from);return;}
                ArmHammer(false);
            }
            if(delta.magnitude>=boardProjection.Cell*.25f)
            {
                int row=from/level.columns+1,col=from%level.columns+1,r=row,c=col;
                if(Mathf.Abs(delta.x)>Mathf.Abs(delta.y))c+=(delta.x>0?1:-1);else r+=(delta.y>0?-1:1);
                TryMove(new Move(row,col,r,c));return;
            }
            if(selected==from){selected=-1;Render(state.Board,state.Remaining);return;}
            if(selected>=0)
            {
                int row=selected/level.columns+1,col=selected%level.columns+1,r=from/level.columns+1,c=from%level.columns+1;
                if(Math.Abs(row-r)+Math.Abs(col-c)==1){TryMove(new Move(row,col,r,c));return;}
            }
            selected=from;Render(state.Board,state.Remaining);
        }
        private bool MultiplePointers(PointerEventData e)
        {
            return Input.touchCount>1||(activePointer!=int.MinValue&&e.pointerId!=activePointer);
        }
        private bool TryBoardPosition(PointerEventData e,out Vector2 position)
        {
            position=Vector2.zero;
            if(boardProjection.Width<=0||!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                board,e.position,e.pressEventCamera,out var point))return false;
            var logical=boardProjection.Unproject(point.x,point.y);
            position=new Vector2((float)logical.X,(float)logical.Y);
            return boardProjection.InsideGrid(logical.X,logical.Y);
        }
        private void CancelGesture(){activePointer=int.MinValue;pointerCell=-1;}
        private void OnApplicationPause(bool paused)
        {
            appPaused=paused;
            if(paused&&screen=="map")StopMapMotion();
            PauseIntro(paused);
            if(paused){CancelGesture();erPointer?.Cancel();tracker?.Pause();}else if(introView==null)tracker?.Resume();
        }
        private void OnDestroy()
        {
            tracker?.Quit("scene_exit");
            ERCloseView();
            if(boardWoodMaterial!=null)Destroy(boardWoodMaterial);
            if(lessonDimMaterial!=null)Destroy(lessonDimMaterial);
            typography?.Dispose();
        }
        private void OnApplicationFocus(bool focus){appFocused=focus;if(!focus){CancelGesture();erPointer?.Cancel();}}
        private void TryMove(Move move)
        {
            if(busy||screen!="game"||state==null)return;
            long inputAt=tracker?.InputStarted()??0;
            // Timer state is sampled when the move is accepted: a move accepted before zero is in time and
            // resolves fully; the rival can only act after it (simultaneity rule).
            var expiredAtInput=rivalClock?.ExpiredFlags();
            selected=-1;var next=RuleEngine.Play(level,state,move,expiredAtInput);
            if(!next.Valid){PlaySound(FeedbackPlanner.InvalidSound);tracker?.Invalid();invalidAttempts++;showHintResult=false;result.text="No match - turn unchanged";RefreshTutorial();Render(state.Board,state.Remaining);StartCoroutine(InvalidFeedback(move));return;}
            invalidAttempts=0;
            CancelTutorialSearch();
            PushUndo(false);
            if(!debugPlayMode)RecordMapResult(next.State.Outcome);
            StartCoroutine(Animate(next,inputAt,false,expiredAtInput));
        }
        // Undo keeps the clock with the state: undoing returns the exact remaining time of that moment.
        private void PushUndo(bool idleGrab,Booster? booster=null)=>
            undo.Push(new UndoStep{State=state,Clock=rivalClock?.Snapshot(),IdleGrab=idleGrab,Booster=booster});
        private IEnumerator InvalidFeedback(Move move)
        {
            int i=RuleEngine.Index(level,move.r1,move.c1),j=RuleEngine.Index(level,move.r2,move.c2);
            if(i<0||j<0||i==j||feel.reducedMotion||state==null||flightLayer==null)yield break;
            if(i>=state.Board.Length||j>=state.Board.Length)yield break;
            bool emptyI=state.Board[i]=='.',emptyJ=state.Board[j]=='.';
            if(emptyI&&emptyJ)yield break;

            ResetVisualTransforms();int epoch=++visualEpoch;
            try
            {
                if(emptyI||emptyJ)
                {
                    // Blocked against a SOLD OUT / empty cell: crisp 22% wall bump + directional squash + recoil (never flies onto SOLD OUT!).
                    int occ=emptyI?j:i;
                    int blk=emptyI?i:j;
                    var itemOcc=itemVisuals[occ];
                    Vector3 posOcc=tileImages[occ].rectTransform.position;
                    Vector3 posBlk=tileImages[blk].rectTransform.position;
                    Vector3 dir=posBlk-posOcc;
                    bool horiz=Mathf.Abs(dir.x)>=Mathf.Abs(dir.y);

                    itemOcc.SetParent(flightLayer,true);
                    itemOcc.SetAsLastSibling();

                    const float bumpDur=0.26f;
                    for(float elapsed=0f;elapsed<bumpDur&&!busy&&epoch==visualEpoch;elapsed+=Time.unscaledDeltaTime)
                    {
                        float p=Mathf.Clamp01(elapsed/bumpDur);
                        float bump,squash;
                        if(p<0.38f)
                        {
                            float k=p/0.38f;
                            float ease=1f-(1f-k)*(1f-k)*(1f-k);
                            bump=ease;
                            squash=Mathf.Sin(ease*Mathf.PI);
                        }
                        else
                        {
                            float k=(p-0.38f)/0.62f;
                            float q=k-1f;
                            float back=1f+1.7f*q*q*q+0.7f*q*q;
                            bump=Mathf.Max(-0.04f,1f-back);
                            squash=0f;
                        }
                        itemOcc.position=posOcc+dir*(0.22f*bump);
                        float sx=horiz?(1f-0.09f*squash):(1f+0.07f*squash);
                        float sy=horiz?(1f+0.07f*squash):(1f-0.09f*squash);
                        itemOcc.localScale=new Vector3(sx,sy,1f);
                        yield return null;
                    }
                    yield break;
                }

                // Normal invalid swap between two occupied items (C1 Candy Crush Classic 0.38s):
                // Elevate ONLY itemVisuals (never tileImages/tileFaces!) onto flightLayer so BOTH items stay 100% visible
                // above all tile floors and red-zone overlays never lose Z-order!
                float duration=Mathf.Max(.38f,feel.Duration(VisualIds.Invalid)),elapsed2=0f;
                Vector3 posI=tileImages[i].rectTransform.position;
                Vector3 posJ=tileImages[j].rectTransform.position;
                float sideI=Mathf.Max(1f,CellSide(i)),sideJ=Mathf.Max(1f,CellSide(j));
                float scaleItoJ=sideJ/sideI,scaleJtoI=sideI/sideJ;

                var itemI=itemVisuals[i];
                var itemJ=itemVisuals[j];
                itemJ.SetParent(flightLayer,true);
                itemJ.SetAsLastSibling();
                itemI.SetParent(flightLayer,true);
                itemI.SetAsLastSibling();

                while(elapsed2<duration&&!busy&&epoch==visualEpoch)
                {
                    elapsed2+=Time.unscaledDeltaTime;
                    float p=Mathf.Clamp01(elapsed2/duration);
                    float prog,scA=1f,scB=1f;
                    if(p<.43f)
                    {
                        float k=p/.43f;
                        float ease=1f-(1f-k)*(1f-k)*(1f-k); // easeOutCubic
                        prog=ease;
                        float lift=Mathf.Sin(ease*Mathf.PI);
                        scA=1f+.07f*lift;
                        scB=1f-.03f*lift;
                    }
                    else if(p<.55f)
                    {
                        prog=1f;
                    }
                    else
                    {
                        float k=(p-.55f)/.45f;
                        float ease=k<.5f?2f*k*k:1f-Mathf.Pow(-2f*k+2f,2f)*.5f; // easeInOutQuad
                        prog=1f-ease;
                        scA=1f+.04f*Mathf.Sin(ease*Mathf.PI);
                    }
                    itemI.position=Vector3.Lerp(posI,posJ,prog);
                    itemJ.position=Vector3.Lerp(posJ,posI,prog);
                    itemI.localScale=Vector3.one*(Mathf.Lerp(1f,scaleItoJ,prog)*scA);
                    itemJ.localScale=Vector3.one*(Mathf.Lerp(1f,scaleJtoI,prog)*scB);
                    yield return null;
                }
            }
            finally
            {
                if(epoch==visualEpoch&&!busy)ResetVisualTransforms();
            }
        }
        private IEnumerator TweenFrame(Level current,string before,IReadOnlyDictionary<char,int> priorGoals,Frame frame,int cascadeWave=0,int saleWavesAfter=0)
        {
            string id=FeelPlanner.AnimationId(current,before,frame);activeAnimationId=id;
            float duration=feel.Duration(id);int epoch=visualEpoch;
            float matchPitch=frame.Kind==FrameKind.Match?1f+Math.Min(4,Math.Max(0,cascadeWave-1))*.085f:1f;
            PlaySound(FeedbackPlanner.FrameSound(id),1f,matchPitch);
            var motions=FeelPlanner.Motions(current,before,frame);
            if(frame.Kind==FrameKind.Gravity&&motions.Length==0)duration=0f;
            if(frame.Kind==FrameKind.Match)
            {
                if(duration>0)
                {
                    PlaceMatchFx(frame,id==VisualIds.Square);
                    if(id==VisualIds.Square)TriggerBoardShake(3.2f,.22f,epoch);
                    else if(cascadeWave>=2)TriggerBoardShake(Mathf.Min(3.8f,2.0f+(cascadeWave-2)*.7f),.18f,epoch);
                }
                var flights=FeedbackPlanner.Flights(before,priorGoals,frame);
                var goalCellSet=flights.Length>0?new HashSet<int>():null;
                if(goalCellSet!=null)for(int k=0;k<flights.Length;k++)goalCellSet.Add(flights[k].Cell);
                float flyDuration=flights.Length==0?0:feel.Duration(VisualIds.Collect);
                float maxStagger=flights.Length>1?Mathf.Min(.14f,(flights.Length-1)*CollectStaggerPerItem):0f;
                float popDuration=duration>0?Mathf.Max(duration,NonGoalPopDuration):0f;
                float total=Mathf.Max(popDuration,flyDuration>0?flyDuration+maxStagger:0f);
                if(total>0)for(int k=0;k<flights.Length;k++)PrepareFlight(k,flights[k]);
                for(float elapsed=0;elapsed<total&&epoch==visualEpoch;elapsed+=Time.unscaledDeltaTime)
                {
                    float p=duration>0?Mathf.Clamp01(elapsed/duration):1f;
                    float popSc=p<.34f?Mathf.Lerp(1f,1.20f,p/.34f):Mathf.Lerp(1.20f,.08f,(p-.34f)/.66f);
                    foreach(int i in frame.Cells)itemVisuals[i].localScale=Vector3.one*popSc;
                    if(matchFx.enabled)matchFx.color=new Color(1,1,1,1-p);
                    UpdatePopBursts(frame.Cells,goalCellSet,elapsed,popDuration);
                    if(flyDuration>0)
                    {
                        float step=flights.Length>1?maxStagger/(flights.Length-1):0f;
                        for(int k=0;k<flights.Length;k++)
                        {
                            float localF=Mathf.Clamp01((elapsed-k*step)/flyDuration);
                            MoveFlightCurved(k,flights[k],localF,k);
                        }
                    }
                    yield return null;
                }
                ResetVisualTransforms();
                bool hasGoalFlights=flights.Length>0&&!feel.reducedMotion&&epoch==visualEpoch;
                RenderFrame(frame.Board,frame.Remaining,updateSaleTracker:false,snapProgressBars:!hasGoalFlights);
                // Option 1 (Consolidated Relay): N matched items arrive at Shopping List -> fire 1 single blue energy bolt into Player Progress.
                if(hasGoalFlights)
                {
                    float targetPlayerRatio=goalTotal==0?0f:Mathf.Clamp01((float)CollectedCount(frame.Remaining)/goalTotal);
                    TriggerOption1ProgressRelay(flights,targetPlayerRatio,epoch);
                }
            }
            else if(frame.Kind==FrameKind.Sale)
            {
                // The board is settled before a SALE wave. Stamp its gaps first, then wait a brief beat so eyes
                // naturally shift from the finished SOLD OUT stamps right up to the FLASH SALE tag burst!
                StampSettledGaps(before);
                var drops=FeelPlanner.SaleDrops(current,frame);
                // Sort cleanly: right-to-left by column, bottom-to-top within each column so boxes unbox one-by-one!
                Array.Sort(drops,(a,b)=>
                {
                    int colA=a.To%current.columns,colB=b.To%current.columns;
                    if(colA!=colB)return colB.CompareTo(colA);
                    return b.To.CompareTo(a.To); // higher cell index = lower row unboxes first
                });
                if(duration>0f)yield return WaitFeelBeat(0.15f,epoch);
                // ANIM_17 (Option 2): tag implosion & shatter cleanly (no orange debug boxes!), then drop pastel Sale Boxes!
                yield return SaleSweep(epoch,saleWavesAfter,drops);
                activeAnimationId=id;
                FinishStampWaves();
                RenderFrame(frame.Board,frame.Remaining,updateSaleTracker:false);

                // Option 2 (Hộp quà siêu thị BẮN THẲNG TỪ TEM FLASH SALE theo vòng cung -> đáp từng ô -> nén -> Bung mở "PÓP!"):
                const float boxArcDur=0.30f;
                const float boxSquashEnd=0.37f;
                const float itemPopDur=0.22f;
                const float singleBoxTotal=boxSquashEnd+itemPopDur;
                const int trailPerBox=3;
                float perCellStep=drops.Length>1?Mathf.Min(0.08f,0.32f/(drops.Length-1)):0f;
                float totalAnimDur=duration>0f?(singleBoxTotal+Mathf.Max(0,drops.Length-1)*perCellStep):0f;

                var boxImages=new Image[drops.Length];
                var trailDots=new Image[drops.Length,trailPerBox];
                var delays=new float[drops.Length];
                var clearedStamp=new bool[drops.Length];
                var popped=new bool[drops.Length];
                var boxStartPos=new Vector3[drops.Length];
                var boxCtrlPos=new Vector3[drops.Length];
                var boxEndPos=new Vector3[drops.Length];
                float boxSize=layout.CellSize*0.88f;
                float unitPx=layout.CellSize*canvas.scaleFactor;
                Vector3 tagOrigin=(saleTagRoot!=null&&saleTagRoot.gameObject.activeSelf)
                    ?saleTagRoot.position
                    :(tileImages[0].rectTransform.position+tileImages[current.columns-1].rectTransform.position)*0.5f+Vector3.up*(unitPx*1.4f);
                var boxSprite=totalAnimDur>0f?GetSaleBoxSprite():null;
                var starSprite=totalAnimDur>0f?GetSaleStarSprite():null;

                for(int k=0;k<drops.Length;k++)
                {
                    delays[k]=k*perCellStep;
                    int cell=drops[k].To;
                    itemVisuals[cell].anchoredPosition=Vector2.zero;
                    if(totalAnimDur>0f)
                    {
                        itemVisuals[cell].localScale=Vector3.zero;
                        soldOutStamps[cell]?.Show(true);
                        if(flightLayer!=null&&boxSprite!=null)
                        {
                            boxStartPos[k]=tagOrigin;
                            boxEndPos[k]=tileImages[cell].rectTransform.position;
                            // Lively outward parabolic arc leaping right out of the exploding FLASH SALE tag!
                            float lateralFan=unitPx*(0.26f+(k%3)*0.16f);
                            float arcLift=unitPx*(0.52f+(k%2)*0.18f);
                            boxCtrlPos[k]=new Vector3(
                                Mathf.Lerp(boxStartPos[k].x,boxEndPos[k].x,0.38f)-lateralFan,
                                Mathf.Max(boxStartPos[k].y,boxEndPos[k].y)+arcLift,
                                boxStartPos[k].z);

                            for(int td=0;td<trailPerBox;td++)
                            {
                                var tr=Panel(flightLayer,"SaleBoxTrail_"+k+"_"+td,Color.white);
                                tr.anchorMin=tr.anchorMax=tr.pivot=new Vector2(.5f,.5f);
                                var tImg=tr.GetComponent<Image>();
                                tImg.sprite=starSprite;
                                tImg.preserveAspect=true;
                                tImg.enabled=false;
                                tr.SetAsLastSibling();
                                trailDots[k,td]=tImg;
                                activeSaleBurstObjects.Add(tr.gameObject);
                            }

                            var br=Panel(flightLayer,"SaleGiftBox_"+k,Color.white);
                            br.anchorMin=br.anchorMax=br.pivot=new Vector2(.5f,.5f);
                            br.position=boxStartPos[k];
                            br.sizeDelta=new Vector2(boxSize,boxSize);
                            var bImg=br.GetComponent<Image>();
                            bImg.sprite=boxSprite;
                            bImg.preserveAspect=true;
                            bImg.enabled=false;
                            br.SetAsLastSibling();
                            boxImages[k]=bImg;
                            activeSaleBurstObjects.Add(br.gameObject);
                        }
                    }
                }

                for(float elapsed=0f;elapsed<totalAnimDur&&epoch==visualEpoch;elapsed+=Time.unscaledDeltaTime)
                {
                    for(int k=0;k<drops.Length;k++)
                    {
                        float lt=elapsed-delays[k];
                        int cell=drops[k].To;
                        var bImg=boxImages[k];
                        if(lt<0f)
                        {
                            itemVisuals[cell].localScale=Vector3.zero;
                            if(bImg!=null)bImg.enabled=false;
                            continue;
                        }

                        if(lt<boxSquashEnd)
                        {
                            // Phase 1: Cute pastel Sale Box arcs directly OUT OF THE FLASH SALE TAG onto tile (0..0.30s) then squashes (0.30..0.37s)
                            if(!clearedStamp[k]&&lt>=boxArcDur*0.86f)
                            {
                                clearedStamp[k]=true;
                                soldOutStamps[cell]?.Show(false);
                            }
                            if(bImg!=null)
                            {
                                bImg.enabled=true;
                                if(lt<boxArcDur)
                                {
                                    float dp=Mathf.Clamp01(lt/boxArcDur);
                                    float ease=dp<0.5f?2f*dp*dp:1f-Mathf.Pow(-2f*dp+2f,2f)*0.5f; // smooth ballistic toss
                                    bImg.rectTransform.position=QuadraticBezier(boxStartPos[k],boxCtrlPos[k],boxEndPos[k],ease);
                                    float sc=dp<0.55f
                                        ?Mathf.Lerp(0.36f,1.08f,dp/0.55f)
                                        :Mathf.Lerp(1.08f,1.00f,(dp-0.55f)/0.45f);
                                    bImg.rectTransform.localScale=Vector3.one*sc;
                                    float spinDir=(k%2==0)?1f:-1f;
                                    bImg.rectTransform.localRotation=Quaternion.Euler(0f,0f,spinDir*26f*(1f-ease));
                                    bImg.color=new Color(1f,1f,1f,Mathf.Clamp01(dp*8f));

                                    // Delicate trailing pastel sparkle dots guiding the eye from FLASH SALE tag -> tile!
                                    for(int td=0;td<trailPerBox;td++)
                                    {
                                        var tImg=trailDots[k,td];
                                        if(tImg==null)continue;
                                        float lag=ease-(td+1)*0.075f;
                                        if(lag<=0.02f||dp>0.92f)
                                        {
                                            tImg.enabled=false;
                                            continue;
                                        }
                                        tImg.enabled=true;
                                        tImg.rectTransform.position=QuadraticBezier(boxStartPos[k],boxCtrlPos[k],boxEndPos[k],lag);
                                        float tSz=layout.CellSize*Mathf.Lerp(0.24f,0.12f,(float)td/trailPerBox);
                                        tImg.rectTransform.sizeDelta=new Vector2(tSz,tSz);
                                        tImg.rectTransform.localRotation=Quaternion.Euler(0f,0f,(dp*180f)+td*40f);
                                        float ta=Mathf.Clamp01((1f-dp)*4f)*(1f-td*0.24f)*0.88f;
                                        tImg.color=new Color(1f,1f,1f,ta);
                                    }
                                }
                                else
                                {
                                    for(int td=0;td<trailPerBox;td++)
                                        if(trailDots[k,td]!=null)trailDots[k,td].enabled=false;
                                    float sq=Mathf.Clamp01((lt-boxArcDur)/(boxSquashEnd-boxArcDur));
                                    bImg.rectTransform.position=boxEndPos[k];
                                    bImg.rectTransform.localRotation=Quaternion.identity;
                                    bImg.rectTransform.localScale=new Vector3(1f+0.24f*sq,1f-0.22f*sq,1f);
                                    bImg.color=Color.white;
                                }
                            }
                            itemVisuals[cell].localScale=Vector3.zero;
                        }
                        else
                        {
                            // Phase 2: Box POPS OPEN -> reveals elastic popping grocery item + pastel sparkles & lid flaps!
                            if(!popped[k])
                            {
                                popped[k]=true;
                                soldOutStamps[cell]?.Show(false);
                                for(int td=0;td<trailPerBox;td++)
                                {
                                    if(trailDots[k,td]!=null)
                                    {
                                        activeSaleBurstObjects.Remove(trailDots[k,td].gameObject);
                                        Destroy(trailDots[k,td].gameObject);
                                        trailDots[k,td]=null;
                                    }
                                }
                                if(bImg!=null)
                                {
                                    bImg.enabled=false;
                                    activeSaleBurstObjects.Remove(bImg.gameObject);
                                    Destroy(bImg.gameObject);
                                    boxImages[k]=null;
                                }
                                SpawnSaleBoxPopBurst(cell,epoch);
                                SpawnSaleFreshItemFlash(cell,epoch);
                            }
                            float pp=Mathf.Clamp01((lt-boxSquashEnd)/itemPopDur);
                            float q=pp-1f,back=1f+2.0f*q*q*q+1.0f*q*q; // snappy juicy pop-out!
                            float sc=Mathf.Lerp(0.24f,1f,back);
                            itemVisuals[cell].localScale=Vector3.one*Mathf.Max(0.05f,sc);
                        }
                    }
                    yield return null;
                }

                for(int k=0;k<boxImages.Length;k++)
                {
                    for(int td=0;td<trailPerBox;td++)
                    {
                        if(trailDots[k,td]!=null)
                        {
                            activeSaleBurstObjects.Remove(trailDots[k,td].gameObject);
                            Destroy(trailDots[k,td].gameObject);
                        }
                    }
                    if(boxImages[k]!=null)
                    {
                        activeSaleBurstObjects.Remove(boxImages[k].gameObject);
                        Destroy(boxImages[k].gameObject);
                    }
                }
                foreach(var drop in drops)
                {
                    soldOutStamps[drop.To]?.Show(false);
                    itemVisuals[drop.To].anchoredPosition=Vector2.zero;
                    itemVisuals[drop.To].localScale=Vector3.one;
                }
                HideSaleRefillStreaks();
                // Dedicated 0.25s readable settle beat so eyes admire all newly unboxed items BEFORE any cascade!
                if(totalAnimDur>0f)yield return WaitFeelBeat(0.25f,epoch);
                saleBurstActive=false;
                ResetVisualTransforms();
            }
            else
            {
                RenderFrame(frame.Board,frame.Remaining,updateSaleTracker:false,snapProgressBars:false);
                if(frame.Kind==FrameKind.Miss&&duration>0&&epoch==visualEpoch)TriggerRivalMissCue(epoch);
                var offsets=MotionOffsets(motions);
                bool elevateSwap=frame.Kind==FrameKind.Swap&&duration>0f&&flightLayer!=null&&motions.Length==2;
                Vector3[] swapFromWorld=null,swapToWorld=null;
                if(elevateSwap)
                {
                    swapFromWorld=new Vector3[2];
                    swapToWorld=new Vector3[2];
                    // Elevate swapped items onto flightLayer so neither ever clips beneath a neighbor's opaque tile face!
                    for(int k=1;k>=0;k--)
                    {
                        swapFromWorld[k]=tileImages[motions[k].From].rectTransform.position;
                        swapToWorld[k]=tileImages[motions[k].To].rectTransform.position;
                        var it=itemVisuals[motions[k].To];
                        it.SetParent(flightLayer,true);
                        it.SetAsLastSibling();
                    }
                }
                for(float elapsed=0;elapsed<duration&&epoch==visualEpoch;elapsed+=Time.unscaledDeltaTime)
                {
                    float p=Mathf.Clamp01(elapsed/duration);
                    if(elevateSwap)MoveSwapItemsElevated(motions,swapFromWorld,swapToWorld,p);
                    else if(frame.Kind==FrameKind.Swap)MoveSwapItems(motions,offsets,p);
                    else if(frame.Kind==FrameKind.Gravity)MoveGravityItems(current,motions,offsets,p);
                    else MoveItems(motions,offsets,p);
                    yield return null;
                }
                ResetVisualTransforms();
            }
        }

        private Vector2[] MotionOffsets(ItemMotion[] motions)
        {
            var offsets=new Vector2[motions.Length];
            for(int k=0;k<motions.Length;k++)
                offsets[k]=tileImages[motions[k].From].rectTransform.anchoredPosition-tileImages[motions[k].To].rectTransform.anchoredPosition;
            return offsets;
        }

        private void MoveItems(ItemMotion[] motions,Vector2[] offsets,float progress)
        {
            float ease=1-(1-progress)*(1-progress);
            for(int k=0;k<motions.Length;k++)
            {
                var motion=motions[k];
                var item=itemVisuals[motion.To];
                item.anchoredPosition=offsets[k]*(1-ease);
                item.localScale=Vector3.one*Mathf.Lerp(CellSide(motion.From)/CellSide(motion.To),1,ease);
            }
        }

        private void MoveSwapItemsElevated(ItemMotion[] motions,Vector3[] fromWorld,Vector3[] toWorld,float progress)
        {
            float ease=progress<.5f?2f*progress*progress:1f-Mathf.Pow(-2f*progress+2f,2f)*.5f;
            float arch=Mathf.Sin(progress*Mathf.PI);
            float scaleF=canvas!=null?canvas.scaleFactor:1f;
            for(int k=0;k<motions.Length;k++)
            {
                var motion=motions[k];
                var item=itemVisuals[motion.To];
                Vector3 delta=toWorld[k]-fromWorld[k];
                Vector3 perp=delta.sqrMagnitude>0.01f?new Vector3(-delta.y,delta.x,0f).normalized:Vector3.up;
                float sign=k==0?1f:-1f;
                item.position=Vector3.Lerp(fromWorld[k],toWorld[k],ease)+perp*(sign*arch*CellSide(motion.To)*scaleF*.10f);
                float baseScale=Mathf.Lerp(CellSide(motion.From)/CellSide(motion.To),1f,ease);
                float depthPop=k==0?(1f+.11f*arch):(1f-.06f*arch);
                item.localScale=Vector3.one*(baseScale*depthPop);
            }
        }

        private void MoveSwapItems(ItemMotion[] motions,Vector2[] offsets,float progress)
        {
            float ease=progress<.5f?2f*progress*progress:1f-Mathf.Pow(-2f*progress+2f,2f)*.5f;
            float arch=Mathf.Sin(progress*Mathf.PI);
            for(int k=0;k<motions.Length;k++)
            {
                var motion=motions[k];
                var item=itemVisuals[motion.To];
                Vector2 perp=offsets[k].sqrMagnitude>0.01f?new Vector2(-offsets[k].y,offsets[k].x).normalized:Vector2.up;
                float sign=k==0?1f:-1f;
                item.anchoredPosition=offsets[k]*(1f-ease)+perp*(sign*arch*CellSide(motion.To)*.10f);
                float baseScale=Mathf.Lerp(CellSide(motion.From)/CellSide(motion.To),1f,ease);
                float depthPop=k==0?(1f+.11f*arch):(1f-.06f*arch);
                item.localScale=Vector3.one*(baseScale*depthPop);
            }
        }

        private void MoveGravityItems(Level current,ItemMotion[] motions,Vector2[] offsets,float progress)
        {
            int maxRow=Math.Max(1,current.rows-1);
            for(int k=0;k<motions.Length;k++)
            {
                var motion=motions[k];
                var item=itemVisuals[motion.To];
                int destRow=motion.To/current.columns;
                // Lower destination rows start falling slightly earlier so stacks cascade naturally instead of sliding as a rigid block.
                float delay=(1f-(float)destRow/maxRow)*.16f;
                float lp=Mathf.Clamp01((progress-delay)/Mathf.Max(.01f,1f-delay));
                float baseScale=Mathf.Lerp(CellSide(motion.From)/CellSide(motion.To),1f,Mathf.Clamp01(lp/.76f));
                if(lp<.76f)
                {
                    // Accelerating free-fall (u^2) into the destination slot.
                    float u=lp/.76f;
                    float fall=u*u;
                    item.anchoredPosition=offsets[k]*(1f-fall);
                    float stretch=1f+.05f*Mathf.Sin(u*Mathf.PI);
                    item.localScale=new Vector3(baseScale/stretch,baseScale*stretch,1f);
                }
                else
                {
                    // Crisp elastic squash-and-rebound on impact.
                    float b=(lp-.76f)/.24f;
                    float squash=Mathf.Sin(b*Mathf.PI)*(1f-b*.35f);
                    item.anchoredPosition=new Vector2(0f,-squash*CellSide(motion.To)*.04f);
                    item.localScale=new Vector3(1f+.11f*squash,1f-.12f*squash,1f);
                }
            }
        }

        private IEnumerator TweenGrab(Frame grab,Frame gravity,long stolenAfterGrab)
        {
            activeAnimationId=VisualIds.Grab;
            float duration=feel.Duration(VisualIds.Grab);
            float contact=duration*FeedbackPlanner.HandRetreatAt;
            int epoch=visualEpoch;
            var cells=grab.Cells;
            if(duration>0)
            {
                // Split targets by column so that hands from opposite sides don't cross each other to pick up.
                if(cells.Length>1)cells=cells.OrderBy(cell=>cell%level.columns).ToArray();
                safe.GetWorldCorners(safeCorners);
                for(int k=0;k<cells.Length;k++)
                {
                    bool fromLeft=cells.Length==1?cells[k]%level.columns==level.columns-1:k<cells.Length/2;
                    PrepareRivalPickup(k,cells[k],fromLeft?-1:1);
                }
            }
            for(float elapsed=0;elapsed<contact&&epoch==visualEpoch;elapsed+=Time.unscaledDeltaTime)
            {
                for(int k=0;k<cells.Length;k++)
                {
                    if(rivalPickups[k].Hand.enabled)MoveRivalPickup(rivalPickups[k],elapsed/duration,false);
                    else
                    {
                        float progress=elapsed/contact;
                        itemVisuals[cells[k]].localScale=Vector3.one*Mathf.Lerp(1,.10f,progress*progress);
                    }
                }
                yield return null;
            }

            // The hand carries the item during gravity. Its vacancies join the stamp wave once the board settles.
            foreach(int cell in cells)itemVisuals[cell].localScale=Vector3.one;
            RenderFrame(gravity.Board,gravity.Remaining,updateSaleTracker:false,snapProgressBars:false);
            if(duration>0&&epoch==visualEpoch)
            {
                TriggerBoardShake(3.8f,.24f,epoch);
                float targetRivalRatio=rivalCapacity==0?0f:Mathf.Clamp01((float)stolenAfterGrab/rivalCapacity);
                TriggerRivalSingleBolt(cells,targetRivalRatio,epoch);
            }
            result.text="Rival took "+grab.Cells.Length+" "+(grab.Counts.Count==1?
                Item(grab.Counts.Keys.First()):"items");
            PlaySound(FeedbackPlanner.GrabSound);

            var motions=FeelPlanner.Motions(level,grab.Board,gravity);
            var offsets=MotionOffsets(motions);
            float gravityDuration=motions.Length==0?0:feel.Duration(VisualIds.Gravity);
            float total=Mathf.Max(duration-contact,gravityDuration);
            for(float elapsed=0;elapsed<total&&epoch==visualEpoch;elapsed+=Time.unscaledDeltaTime)
            {
                MoveGravityItems(level,motions,offsets,gravityDuration>0?Mathf.Clamp01(elapsed/gravityDuration):1);
                if(duration>0)
                    for(int k=0;k<cells.Length;k++)
                        MoveRivalPickup(rivalPickups[k],(contact+elapsed)/duration,true);
                yield return null;
            }
            ResetVisualTransforms();
        }

        private void PrepareRivalPickup(int index,int cell,int side)
        {
            if(index==rivalPickups.Count)
            {
                var root=Panel(rivalPickupLayer,"RivalPickup",Color.clear,false);Stretch(root,.5f,.5f,.5f,.5f);
                var cargo=Panel(root,"ItemInHand",Color.white).GetComponent<Image>();
                cargo.preserveAspect=true;
                var hand=SpriteSlot(root,VisualIds.RivalHand,.5f,.5f,.5f,.5f);
                hand.preserveAspect=true;
                // Pivot on the grip of HAND_02, with the sleeve trailing to the right.
                hand.rectTransform.pivot=new Vector2(.27f,.41f);
                rivalPickups.Add(new RivalPickup{Root=root,Hand=hand,Cargo=cargo});
            }
            var pickup=rivalPickups[index];
            var grocery=groceryImages[cell];
            float cellSide=CellSide(cell);
            pickup.Cargo.sprite=grocery.enabled?grocery.sprite:null;
            pickup.Cargo.rectTransform.sizeDelta=grocery.rectTransform.rect.size;
            pickup.Cargo.rectTransform.localScale=Vector3.one;
            pickup.Cargo.enabled=false;
            pickup.Hand.rectTransform.sizeDelta=Vector2.one*cellSide*.95f;
            pickup.Hand.rectTransform.localScale=new Vector3(side,1,1);
            pickup.Contact=grocery.enabled?grocery.rectTransform.position:tileImages[cell].rectTransform.position;
            float scale=cellSide*canvas.scaleFactor;
            float edge=side<0?safeCorners[0].x+scale*.66f:safeCorners[2].x-scale*.66f;
            float travel=Mathf.Clamp((edge-pickup.Contact.x)*side,0,scale*1.25f);
            pickup.Retreat=new Vector3(side*travel,scale*.14f);
            pickup.Root.gameObject.SetActive(pickup.Hand.enabled);
            MoveRivalPickup(pickup,0,false);
        }

        private static void MoveRivalPickup(RivalPickup pickup,float progress,bool carrying)
        {
            if(!pickup.Root.gameObject.activeSelf)return;
            if(progress>=1)
            {
                pickup.Root.gameObject.SetActive(false);
                return;
            }
            float offset=FeedbackPlanner.HandOffset(progress);
            pickup.Root.position=pickup.Contact+pickup.Retreat*offset;
            float alpha=carrying?Mathf.Clamp01((1-offset)*4):1;
            var color=new Color(1,1,1,alpha);
            pickup.Hand.color=color;
            pickup.Cargo.enabled=carrying&&pickup.Cargo.sprite!=null;
            pickup.Cargo.color=color;
            pickup.Cargo.rectTransform.localScale=Vector3.one*(1-.27f*offset);
        }

        private void PrepareFlight(int index,CollectionFlight f)
        {
            while(flightPool.Count<=index)
            {
                var root=Panel(flightLayer,"CollectParticle",Color.clear,false);
                root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);
                var sprite=Panel(root,"Sprite",Color.clear);Stretch(sprite,0,0,1,1);
                var label=Label(root,"Fallback",TypographyPresetId.SmallLabel,"",color:TypographyPalette.TextDarkBrown,maxSize:34f);Stretch(label.rectTransform,0,0,1,1);
                flightPool.Add(root);
            }
            var r=flightPool[index];r.gameObject.SetActive(true);r.sizeDelta=Vector2.one*CellSide(f.Cell)*.88f;
            var img=r.GetChild(0).GetComponent<Image>();VisualSlot.Optional(img,VisualIds.Grocery(f.Item));
            var text=r.GetChild(1).GetComponent<TMP_Text>();text.enabled=!img.enabled;text.text=Item(f.Item);
            MoveFlight(index,f,0);
        }
        private void MoveFlight(int index,CollectionFlight f,float p)
        {
            var r=flightPool[index];
            Vector3 from=groceryImages[f.Cell].rectTransform.position,to=goalSlots[f.Item].Slot.position;
            float ease=p*p*(3-2*p);
            r.position=Vector3.Lerp(from,to,ease);
            r.localScale=Vector3.one*Mathf.Lerp(1,.35f,p);
        }
        private void PlaySound(string id,float gain=1,float pitch=1)
        {
            if(!enableSound||id==null||soundSource==null)return;
            if(!soundCache.TryGetValue(id,out var clip)){clip=Resources.Load<AudioClip>("Audio/"+id);soundCache[id]=clip;}
            if(clip==null)return;
            if(id!=FeedbackPlanner.SoldOutSound)
            {
                soundSource.pitch=Mathf.Clamp(pitch,.85f,1.45f);
                soundSource.PlayOneShot(clip,sfxVolume);
                return;
            }
            // Reuse one voice for the whole wave. A new transient replaces the previous tail.
            stampSoundSource.Stop();
            stampSoundSource.clip=clip;
            stampSoundSource.volume=sfxVolume*gain;
            stampSoundSource.Play();
        }
        private IEnumerator WaitFeelBeat(float seconds,int expectedEpoch)
        {
            if(feel.reducedMotion||seconds<=0f)yield break;
            for(float t=0f;t<seconds&&expectedEpoch==visualEpoch;t+=Time.unscaledDeltaTime)yield return null;
        }
        private IEnumerator Animate(TurnResult next,long inputAt,bool rivalOnly=false,bool[] expiredAtInput=null,Booster? booster=null)
        {
            ArmHammer(false);
            // A valid new resolution starts from the settled marks, with no tools from the previous turn still moving.
            FinishSoldOutStamps();
            reducedStampSoundPlayed=false;
            visualEpoch++;int animEpoch=visualEpoch;ResetVisualTransforms();busy=true;reactionToken++;
            SetPlayerFillVisual(goalTotal==0?0f:Mathf.Clamp01((float)CollectedCount(state.Remaining)/goalTotal));
            SetRivalFillVisual(rivalCapacity==0?0f:Mathf.Clamp01((float)state.Stolen/rivalCapacity));
            reactionText.text="";playerPop.enabled=false;rivalPop.enabled=false;
            string before=state.Board;IReadOnlyDictionary<char,int> priorGoals=state.Remaining;
            bool saleFired=false;
            bool willFireSale=next.Frames.Any(fr=>fr.Kind==FrameKind.Sale);
            bool charged=false;
            int cascadeWave=0;
            long animatedStolen=state.Stolen;
            int saleWavesRemainingAnim=RuleEngine.SaleWavesLeft(level,state);
            float postMoveSaleProgress=willFireSale?1f:ComputeSaleChargeProgressFor(next.State);
            for(int i=0;i<next.Frames.Count;i++)
            {
                var f=next.Frames[i];
                if(f.Kind==FrameKind.Match)
                {
                    cascadeWave++;
                    if(cascadeWave>=2)yield return WaitFeelBeat(BeatBeforeCascade,animEpoch);
                    result.text="Match!";
                    // Core records the first eligible player match, even when it is a later cascade.
                    if(f.SaleChargeCells.Length>0)
                    {
                        charged=true;
                        if(feel.reducedMotion)SetSaleFillVisual(postMoveSaleProgress);
                        else LaunchSaleChargeSpark(f.SaleChargeCells,postMoveSaleProgress,animEpoch);
                    }
                }
                if(f.Kind==FrameKind.Miss)result.text="Nice Save!";
                if(f.Kind==FrameKind.Sale){saleFired=true;result.text=(f.Source==SaleRule.Early?"No moves left - FLASH SALE early! +":"FLASH SALE! +")+f.Cells.Length+" items";}
                if(f.Kind==FrameKind.Grab)
                {
                    if(!rivalOnly&&i>0)yield return WaitFeelBeat(BeatBeforeRivalGrab,animEpoch);
                    var gravity=next.Frames[++i]; // The engine always follows a successful grab with gravity.
                    animatedStolen+=f.Cells.Length;
                    yield return TweenGrab(f,gravity,animatedStolen);
                    f=gravity;
                }
                else
                {
                    int wavesAfter=f.Kind==FrameKind.Sale?Math.Max(0,saleWavesRemainingAnim-1):saleWavesRemainingAnim;
                    yield return TweenFrame(level,before,priorGoals,f,cascadeWave,wavesAfter);
                    if(f.Kind==FrameKind.Swap)yield return WaitFeelBeat(BeatAfterSwap,animEpoch);
                    if(f.Kind==FrameKind.Sale)
                    {
                        // Phase E per wave: supports multi-wave turns by decrementing & resetting cleanly after each wave.
                        saleWavesRemainingAnim=wavesAfter;
                        ApplySaleWaveReset(saleWavesRemainingAnim);
                    }
                }
                if(f.Kind==FrameKind.Gravity)StampSettledGaps(f.Board);
                before=f.Board;priorGoals=f.Remaining;
            }
            state=next.State;
            if(booster.HasValue)tracker?.BoosterUsed(booster.Value,state,next.Frames);
            else if(rivalOnly)tracker?.CommitRival(next);else tracker?.Commit(next,inputAt,expiredAtInput);
            if(state.Outcome==Outcome.Win&&payout!=null)tracker?.Coins(payout.Total,"win",wallet.Balance);
            rivalClock?.Sync(state);timerText="";busy=false;activeAnimationId="";
            var plan=FeelPlanner.Reaction(next,lastMajorTurn);
            if(plan.Intensity>=2)lastMajorTurn=state.Turn;
            SetFaces(plan.Player,plan.Rival,plan.Kind);
            PlaySound(FeedbackPlanner.ReactionSound(plan.Kind));
#if UNITY_ANDROID || UNITY_IOS
            if(enableHaptics&&FeedbackPlanner.Haptic(plan))Handheld.Vibrate();
#endif
            if(state.Outcome==Outcome.Win)result.text="WIN - Shopping list complete";
            else if(state.Outcome==Outcome.Lose)result.text=state.Reason=="stock"?"LOSE - Not enough stock":"LOSE - No valid moves";
            RefreshTutorial();
            freshStampCells.Clear();
            bool barsAnimating=activeRelayObjects.Count>0||playerFillCoroutine!=null||rivalFillCoroutine!=null;
            RenderFrame(state.Board,state.Remaining,true,freshStampCells,updateSaleTracker:false,snapProgressBars:!barsAnimating);
            RenderSaleTracker(animateCharge:charged&&!saleFired);
            PlaySoldOutStamps();
            typography.SetText(reactionText,plan.Caption,TypographyPresetId.ComboFeedback);
            if(plan.PopIn&&layout.CanPopIn&&!feel.reducedMotion)
            {VisualSlot.Optional(playerPop,VisualIds.PlayerPop);VisualSlot.Optional(rivalPop,VisualIds.RivalPop);}
            // Presentation ends independently of input. A newer turn or level invalidates this token.
            float reactionDuration=feel.ReactionDuration(plan.Intensity>=3);
            StartCoroutine(ClearReaction(reactionToken,reactionDuration));
        }
        private void PlaySoldOutStamps()
        {
            if(freshStampCells.Count==0)return;
            if(feel.reducedMotion)
            {
                if(!reducedStampSoundPlayed)PlaySound(FeedbackPlanner.SoldOutSound);
                reducedStampSoundPlayed=true;
                return;
            }
            // Separate gravity batches may overlap; each keeps its own shared row timing.
            var wave=new SoldOutStampWave();
            foreach(int cell in freshStampCells)wave.Add(cell/level.columns,soldOutStamps[cell]);
            wave.Start(boardLook.stampDuration);
            stampWaves.Add(wave);
        }

        private void LateUpdate()
        {
            int impactRows=0;
            double now=Time.unscaledTimeAsDouble;
            for(int i=stampWaves.Count-1;i>=0;i--)
            {
                var wave=stampWaves[i];
                int rows=wave.RowCount;
                if(wave.Tick(now))impactRows+=rows;
                if(wave.RowCount==0)stampWaves.RemoveAt(i);
            }
            if(impactRows>0)PlaySound(FeedbackPlanner.SoldOutSound,impactRows>1?.82f:1);
        }
        private IEnumerator ClearReaction(int token,float duration)
        {
            if(duration>0)yield return new WaitForSecondsRealtime(duration);
            else yield return null;
            while(token==reactionToken&&screen=="game"&&state.Outcome!=Outcome.Playing&&stampWaves.Count>0)
                yield return null;
            if(token!=reactionToken)yield break;
            reactionText.text="";playerPop.enabled=false;rivalPop.enabled=false;
            if(state.Outcome==Outcome.Playing)
            {
                if(!feel.reducedMotion)SetIdleFaces(RuleEngine.Warnings(level,state));
                else reactionFx.enabled=false;
            }
            else if(!debugPlayMode&&screen=="game")ShowResult();
        }
        private void CloseModal()
        {
            StopResultPopupAnimation();
            if(modal!=null){modal.gameObject.SetActive(false);Destroy(modal.gameObject);modal=null;}
            CancelGesture();
        }
        private RectTransform OpenModal(string id,float aspect,float verticalMargin)
        {
            CloseModal();
            var root=canvas!=null?canvas.GetComponent<RectTransform>():safe;
            modal=Panel(root,id,new Color32(65,42,64,225));Stretch(modal,0,0,1,1);
            modal.SetAsLastSibling();
            modal.GetComponent<Image>().raycastTarget=true;VisualSlot.Mark(modal,id);
            var modalSafe=Panel(modal,"ModalSafeArea",Color.clear,false);
            modalSafe.anchorMin=safe!=null?safe.anchorMin:Vector2.zero;
            modalSafe.anchorMax=safe!=null?safe.anchorMax:Vector2.one;
            modalSafe.offsetMin=Vector2.zero;modalSafe.offsetMax=Vector2.zero;
            modal.gameObject.AddComponent<MobileResponsiveLayout>().ConfigureSafeArea(modalSafe);
            var bounds=Panel(modalSafe,"CardBounds",Color.clear,false);
            Stretch(bounds,.06f,verticalMargin,.94f,1-verticalMargin);
            var panel=Panel(bounds,id+"_PANEL",Cream);
            Stretch(panel,0,0,1,1);
            var fit=panel.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=aspect;
            VisualSlot.Mark(panel,id+"_PANEL");SkinPanel(panel.GetComponent<Image>(),id+"_PANEL",Cream);
            return panel;
        }
        private void ModalText(RectTransform parent,string id,string text,float bottom,float top,
            TypographyPresetId preset=TypographyPresetId.BodyText,float? maxSize=null,Color? color=null,Color? outline=null,
            bool? useOutline=null,bool? useShadow=null)
        {
            var label=Label(parent,id,preset,text,outline:outline,color:color,maxSize:maxSize);
            if(useOutline.HasValue||useShadow.HasValue)
            {
                typography.Apply(label,preset,outlineOverride:outline,colorOverride:color,maxSizeOverride:maxSize,
                    useOutlineOverride:useOutline,useShadowOverride:useShadow,contentHint:text);
            }
            Stretch(label.rectTransform,.06f,bottom,.94f,top);
            VisualSlot.Mark(label,id);
        }
        private RectTransform ModalButton(RectTransform parent,string id,string text,float bottom,float top,Action click,
            float left=.12f,float right=.88f,string skin="UI_BUTTON_PRIMARY",bool iconOnly=false,
            TypographyPresetId preset=TypographyPresetId.PrimaryButton,Color? outlineOverride=null)
        {
            var rect=Panel(parent,id,Purple);Stretch(rect,left,bottom,right,top);
            var image=rect.GetComponent<Image>();image.raycastTarget=true;VisualSlot.Mark(image,id);
            var style=VisualSlot.Find(id)!=null?id:skin;
            if(iconOnly)VisualSlot.Skin(image,style,Purple,true);
            else if(style==VisualIds.ButtonAmber&&VisualSlot.Find(style)==null)
            {
                image.sprite=GetModalGlossyButtonSprite(true);image.color=Color.white;image.type=Image.Type.Sliced;
                rect.gameObject.AddComponent<SlicedSpriteLayout>();
            }
            else if(style==VisualIds.ButtonBlue&&VisualSlot.Find(style)==null)
            {
                image.sprite=GetModalGlossyButtonSprite(false);image.color=Color.white;image.type=Image.Type.Sliced;
                rect.gameObject.AddComponent<SlicedSpriteLayout>();
            }
            else SkinPanel(image,style,Purple);
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>{if(!busy)click();});
            if(iconOnly&&image.sprite!=null)return rect;
            Color resolvedOutline=outlineOverride??ResolveButtonOutline(style,image.sprite!=null);
            Color resolvedShadow=ResolveButtonShadow(resolvedOutline);
            var label=Label(rect,"Label",preset,text,outline:resolvedOutline);
            typography.Apply(label,preset,outlineOverride:resolvedOutline,shadowOverride:resolvedShadow,contentHint:text);
            Stretch(label.rectTransform,.10f,.16f,.90f,.89f);
            return rect;
        }
        private static Color ResolveButtonOutline(string skin,bool hasSprite)
        {
            if(!hasSprite)return TypographyPalette.OutlinePurple;
            if(skin==VisualIds.ButtonAmber)return TypographyPalette.OutlineBrown;
            if(skin==VisualIds.ButtonBlue)return TypographyPalette.OutlineBlue;
            if(skin=="UI_BUTTON_PRIMARY"||skin==MainPlay)return TypographyPalette.OutlineGreen;
            if(skin==VisualIds.Turn||skin=="UI_BUTTON_CLOSE")return TypographyPalette.OutlineRed;
            if(skin=="UI_BUTTON_HOME"||skin==VisualIds.Settings||skin==MainSettings)return TypographyPalette.OutlineBlue;
            return TypographyPalette.OutlineGreen;
        }
        private static Color ResolveButtonShadow(Color outline)
        {
            if(outline==TypographyPalette.OutlineBrown)return TypographyPalette.ShadowWarm;
            if(outline==TypographyPalette.OutlineGreen)return TypographyPalette.ShadowGreen;
            if(outline==TypographyPalette.OutlineRed)return TypographyPalette.ShadowRed;
            if(outline==TypographyPalette.OutlineBlue)return TypographyPalette.ShadowBlue;
            return TypographyPalette.ShadowPurple;
        }
        private void ShowHome()
        {
            if(busy)return;
            if(debugPlayMode)ShowLevelMap();
            else ReturnToMapWithLoading();
        }
        private void DiscardLegacyAttempt()
        {
            if(!PlayerPrefs.HasKey(AttemptKey))return;
            PlayerPrefs.DeleteKey(AttemptKey);
            PlayerPrefs.Save();
        }
        private void SaveSettings()
        {
            if(feel.reducedMotion)FinishSoldOutStamps();
            PlayerPrefs.SetInt(SoundKey,enableSound?1:0);
            PlayerPrefs.SetInt(HapticKey,enableHaptics?1:0);
            PlayerPrefs.SetInt(MotionKey,feel.reducedMotion?1:0);PlayerPrefs.Save();
        }
        private void FinishSoldOutStamps()
        {
            FinishStampWaves();
            if(stampSoundSource!=null)stampSoundSource.Stop();
        }
        private void FinishStampWaves()
        {
            foreach(var wave in stampWaves)wave.Finish();
            stampWaves.Clear();
        }
        private void ShowSettings(string origin)
        {
            if(origin=="map")StopMapMotion();
            settingsReturn=origin;screen="settings";
            bool inGame=origin=="game";
            var p=OpenModal("SET_01",inGame?.83f:1.00f,inGame?.13f:.20f);
            bool hasPanel=p.GetComponent<Image>().sprite!=null;
            var titleLbl=Label(p,"SET_01_TITLE",TypographyPresetId.ScreenTitle,"Settings",
                outline:hasPanel?TypographyPalette.OutlineRed:(Color?)null,
                color:hasPanel?TypographyPalette.TextCream:TypographyPalette.TextDarkBrown,maxSize:72f);
            typography.Apply(titleLbl,TypographyPresetId.ScreenTitle,
                colorOverride:hasPanel?TypographyPalette.TextCream:TypographyPalette.TextDarkBrown,
                outlineOverride:hasPanel?TypographyPalette.OutlineRed:(Color?)null,
                shadowOverride:hasPanel?TypographyPalette.ShadowRed:(Color?)null,
                useOutlineOverride:hasPanel,useShadowOverride:hasPanel,maxSizeOverride:72f,contentHint:"Settings");
            Stretch(titleLbl.rectTransform,.22f,.815f,.78f,.965f);
            VisualSlot.Mark(titleLbl,"SET_01_TITLE");
            ModalButton(p,"SET_05","Close",.83f,1,BackFromSettings,.83f,.985f,"UI_BUTTON_CLOSE",true);
            // Keep clean cream gutter inside SET_01_PANEL's painted pink border (X: 0.08..0.92, Y: 0.085..0.77).
            var inner=AddModalInnerCard(p,"SET_INNER",.105f,inGame?.418f:.298f,.895f,.748f);
            SettingRow(inner,"SET_02","Sound","SET_SOUND_ICON",enableSound,.670f,.295f,()=>{enableSound=!enableSound;if(!enableSound){soundSource.Stop();if(stampSoundSource!=null)stampSoundSource.Stop();}SaveSettings();ShowSettings(origin);},true);
            SettingRow(inner,"SET_03","Vibration","SET_VIBRATION_ICON",enableHaptics,.352f,.295f,()=>{enableHaptics=!enableHaptics;SaveSettings();ShowSettings(origin);},true);
            SettingRow(inner,"SET_04","Reduced Motion",null,feel.reducedMotion,.035f,.295f,()=>{feel.reducedMotion=!feel.reducedMotion;SaveSettings();ShowSettings(origin);},false);
            if(inGame)
            {
                var resBtn=ModalButton(p,VisualIds.SettingsResume,"Resume",.252f,.384f,BackFromSettings,.15f,.85f,preset:TypographyPresetId.PrimaryButton);
                var rstBtn=ModalButton(p,"SET_06","Restart",.102f,.226f,()=>RestartLevelWithLoading(levelIndex),.105f,.485f,VisualIds.ButtonAmber,preset:TypographyPresetId.PrimaryButton);
                var homeBtn=ModalButton(p,"SET_07","Home",.102f,.226f,ReturnToMapWithLoading,.515f,.895f,VisualIds.ButtonBlue,preset:TypographyPresetId.PrimaryButton);
                // Match button text ceilings so Resume, Restart and Home feel visually balanced.
                if(resBtn.GetComponentInChildren<TMP_Text>() is TMP_Text rt)rt.fontSizeMax=46f;
                if(rstBtn.GetComponentInChildren<TMP_Text>() is TMP_Text st)st.fontSizeMax=42f;
                if(homeBtn.GetComponentInChildren<TMP_Text>() is TMP_Text ht)ht.fontSizeMax=42f;
            }
            else
            {
                ModalButton(p,VisualIds.SettingsResume,"Done",.110f,.255f,BackFromSettings,.22f,.78f,preset:TypographyPresetId.PrimaryButton);
            }
        }
        private void BackFromSettings()
        {
            if(settingsReturn=="map")ReturnToOpenMap();
            else if(state!=null&&state.Outcome!=Outcome.Playing&&!debugPlayMode)ShowResult();
            else{CloseModal();screen="game";}
        }
        private void ShowResult()
        {
            result.text="";
            bool won=state.Outcome==Outcome.Win;
            if(!won)
            {
                loseOffer=FindRevive();
                if(CanOfferRevive){ShowReviveOffer();return;}
                ShowLoseResult();
                return;
            }
            screen="result";
            var p=OpenModal("WIN_01",.68f,.045f);
            // Open-Stage 3D Pop-Out: hide the legacy full-height rectangular panel so the character & radial glow
            // float freely over the dimmed live gameplay board above the sculpted 3D checkout plaque.
            var outerImg=p.GetComponent<Image>();
            if(outerImg!=null)outerImg.enabled=false;

            var animRefs=BuildResultOpenStage(p,true,"RESULT_SEAL_PAID");

            var buttonRects=new List<RectTransform>(3);
            const int ReturnHomeFromLevel=5;
            bool finalWin=levelIndex+1==progress.Total;
            bool returnHomeOnWin=!finalWin&&levelIndex+1>=ReturnHomeFromLevel;
            doubleButton=null;winCoins=null;balanceText=null;winClaimButton=null;
            // Coins sit directly on the green primary button (no floating pill under the plaque), giving clean breathing room.
            float low=.088f,high=low+.114f;
            if(payout!=null)
            {
                ShowWinBalance(p);
                if(CanOfferDouble)ShowDoubleButton(p,low,high);
            }
            if(!finalWin&&!returnHomeOnWin)
            {
                if(payout!=null)winClaimButton=WinCoinButton(p,"WIN_03",payout.Total,low,high,.06f,.72f,()=>Load(levelIndex+1));
                else ModalButton(p,"WIN_03","Next Level",low,high,()=>Load(levelIndex+1),.06f,.72f,preset:TypographyPresetId.PrimaryButton);
                ModalButton(p,"WIN_05","Map",low,high,ShowHome,.76f,.94f,"UI_BUTTON_HOME",true,preset:TypographyPresetId.SecondaryButton);
            }
            else if(returnHomeOnWin)
            {
                // From Level 5 onward, winning returns to Home so the Checkout Conveyor progression
                // animation (ANIM_15) plays cleanly right after the BG-A transition finishes.
                if(payout!=null)winClaimButton=WinCoinButton(p,"WIN_04",payout.Total,low,high,.16f,.84f,ShowHome);
                else ModalButton(p,"WIN_04","Continue",low,high,ShowHome,.16f,.84f,preset:TypographyPresetId.PrimaryButton);
            }
            else
            {
                if(payout!=null)
                {
                    ModalButton(p,"WIN_04","Map",low,high,ShowHome,.76f,.94f,"UI_BUTTON_HOME",true,preset:TypographyPresetId.SecondaryButton);
                    winClaimButton=WinCoinButton(p,"WIN_05",payout.Total,low,high,.06f,.72f,()=>RestartLevelWithLoading(levelIndex));
                }
                else
                {
                    ModalButton(p,"WIN_04","Map",low,high,ShowHome,.06f,.48f,preset:TypographyPresetId.PrimaryButton);
                    ModalButton(p,"WIN_05","Replay",low,high,()=>RestartLevelWithLoading(levelIndex),.52f,.94f,"UI_BUTTON_PRIMARY",false,preset:TypographyPresetId.PrimaryButton);
                }
            }
            if(payout!=null&&levelIndex+1>=ReturnHomeFromLevel)PlaceWinButtons(p,finalWin,low,high);
            for(int c=p.childCount-1;c>=0;c--)
            {
                var child=p.GetChild(c) as RectTransform;
                if(child!=null&&child.GetComponent<Button>()!=null)buttonRects.Add(child);
            }
            animRefs.Buttons=buttonRects.ToArray();
            StartResultPopupAnimation(modal!=null?modal.GetComponent<Image>():null,true,animRefs);
        }
        private void ShowLoseResult()
        {
            screen="result";
            result.text="";
            var p=OpenModal("LOSE_01",.68f,.045f);
            var outerImg=p.GetComponent<Image>();
            if(outerImg!=null)outerImg.enabled=false;

            string stampAsset=state.Reason=="stock"?"RESULT_STAMP_SOLD_OUT":"RESULT_STAMP_NO_MOVES";
            var animRefs=BuildResultOpenStage(p,false,stampAsset);

            // Popup 2 of the 2-popup Lose flow (Revive moved to Popup 1, Undo removed from Lose): one clean CTA row.
            float low=.088f,high=low+.114f;
            var retryBtn=ModalButton(p,"LOSE_03","Try Again",low,high,()=>RestartLevelWithLoading(levelIndex),.06f,.72f,preset:TypographyPresetId.PrimaryButton);
            var mapBtn=ModalButton(p,"LOSE_04","Map",low,high,ShowHome,.76f,.94f,"UI_BUTTON_HOME",true,preset:TypographyPresetId.SecondaryButton);
            animRefs.Buttons=new[]{mapBtn,retryBtn};
            StartResultPopupAnimation(modal!=null?modal.GetComponent<Image>():null,false,animRefs);
        }
        private void Update()
        {
            if(boardLookDirty&&level!=null&&!busy)
            {
                ProjectBoard();
                Render(state.Board,state.Remaining);
                CancelGesture();
                visualEpoch++;
                ResetVisualTransforms();
            }
            if(activePointer!=int.MinValue&&Input.touchCount>1)CancelGesture();
            TickRivalClock();
            TickLevelMap();
            ERTick();
            TickThreatTileBreathing();
            if(rivalCountdownRoot!=null&&rivalCountdownRoot.gameObject.activeSelf)
            {
                if(!feel.reducedMotion&&screen=="game"&&modal==null&&loadingView==null)
                    rivalCountdownRoot.localScale=Vector3.one*warningMotion.HudScale;
                else
                    rivalCountdownRoot.localScale=Vector3.one;
            }
            TickVsClashFx();
            TickSaleTagIdle();
            TickLesson();
            TickHammer();
            if(debugPlayMode||busy||loadingView!=null||!Input.GetKeyDown(KeyCode.Escape))return;
            if(introView!=null){SkipIntro();return;}
            NavigateBack();
        }
        private void TickVsClashFx()
        {
            if(vsBadgeImage==null&&vsClashFx==null)return;
            bool animate=!feel.reducedMotion&&screen=="game"&&modal==null&&loadingView==null;
            if(!animate)
            {
                if(vsBadgeImage!=null){vsBadgeImage.rectTransform.localScale=Vector3.one;vsBadgeImage.rectTransform.localRotation=Quaternion.identity;}
                if(vsClashFx!=null){vsClashFx.rectTransform.localScale=Vector3.one;vsClashFx.rectTransform.localRotation=Quaternion.identity;vsClashFx.color=new Color(1f,1f,1f,.88f);}
                return;
            }
            float now=Time.unscaledTime;
            bool quietVs=rivalUrgent||activeThreatImminent;
            float speed=3.1f;
            float breath=quietVs?1f:(1f+.036f*Mathf.Sin(now*speed));
            float dt=now-vsClashTime;
            float clashScale=1f, clashTilt=0f, fxFlare=1f;
            if(dt>=0f&&dt<.38f)
            {
                float p=dt/.38f;
                float kick=Mathf.Sin(p*Mathf.PI);
                clashScale=1f+.22f*kick*Mathf.Cos(p*Mathf.PI*.85f);
                clashTilt=-5.5f*Mathf.Sin(p*Mathf.PI*2f)*(1f-p);
                fxFlare=1f+.32f*kick;
            }
            if(vsBadgeImage!=null)
            {
                vsBadgeImage.rectTransform.localScale=Vector3.one*(breath*clashScale);
                vsBadgeImage.rectTransform.localRotation=Quaternion.Euler(0,0,clashTilt);
            }
            if(vsClashFx!=null&&vsClashFx.enabled)
            {
                // Keep orientation fixed (zero rotation) so Player Pink aura always stays Left and Rival Purple aura always stays Right.
                // Stay calm when 1 MOVE is pulsing so the player's eye focuses cleanly on the imminent warning without competing motion.
                float fxScale=(quietVs?1f:(.96f+.065f*Mathf.Sin(now*(speed*1.15f)+1.1f)))*fxFlare;
                float alpha=Mathf.Clamp01((quietVs?.82f:(.86f+.12f*Mathf.Sin(now*speed)))+(fxFlare-1f)*.55f);
                vsClashFx.rectTransform.localScale=Vector3.one*fxScale;
                vsClashFx.rectTransform.localRotation=Quaternion.identity;
                vsClashFx.color=new Color(1f,1f,1f,alpha);
            }
        }
        private void NavigateBack()
        {
            if(adOpen)return; // An ad has its own way out.
            if(erRoot!=null){ERBack();return;}
            if(screen=="settings")BackFromSettings();
            else if(screen=="buy")CloseBoosterOffer();
            else if(screen=="revive")DeclineRevive();
            else if(screen=="game"||screen=="result")ShowHome();
        }
        private void ReturnToOpenMap()
        {
            CloseModal();
            screen="map";
        }
        private void Undo()
        {
            if(busy||undo.Count==0)return;
            StepBack();
            tracker?.Undo(level,state);result.text="Undo (GD only)";
        }
        // Back to the previous decision point. Returns the booster whose use is undone, if that was the last step.
        private Booster? StepBack()
        {
            // The clock returns with the state. An idle timed grab is undone together with the move before it (the
            // previous decision point); restoring its at-zero snapshot would replay the grab at once.
            var step=undo.Pop();
            while(step.IdleGrab&&undo.Count>0)step=undo.Pop();
            ReturnTo(step,step.IdleGrab);
            return step.Booster;
        }
        private void ReturnTo(UndoStep step,bool freshClock)
        {
            FinishSoldOutStamps();
            state=step.State;
            rivalClock?.Restore(state,freshClock?null:step.Clock);timerText="";selected=-1;ResetCollectVfx(clearPulses:true);CancelGesture();reactionText.text="";reactionToken++;visualEpoch++;ResetVisualTransforms();ResetSaleVfxState(clearActiveEffects:true);playerPop.enabled=false;rivalPop.enabled=false;lastMajorTurn=-100;
            invalidAttempts=0;RefreshTutorial();SetFaces("Ready","Watching");Render(state.Board,state.Remaining);
        }
        private void Hint()
        {
            if(state.Outcome!=Outcome.Playing)return;
            tracker?.Hint();selected=-1;RefreshTutorial(true);
            showHintResult=tutorialSearch!=null;
            if(showHintResult)result.text="Checking for a winning move...";
            else ShowHintStatus();
            Render(state.Board,state.Remaining);
        }
        private void ShowHintStatus()
        {
            showHintResult=false;
            result.text=tutorialCue.SuggestedMove!=null?"Hint: swap outlined items":"No verified hint available";
        }
    }

    public sealed class PrototypeTileInput : MonoBehaviour, ICanvasRaycastFilter, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IDragHandler
    {
        public MobilePrototype Owner;public int Index;
        public bool IsRaycastLocationValid(Vector2 screenPoint,Camera eventCamera) =>
            Owner!=null&&Owner.ContainsTile(Index,screenPoint,eventCamera);
        public void OnPointerDown(PointerEventData e){Owner.PointerDown(Index,e);}
        public void OnInitializePotentialDrag(PointerEventData e){e.useDragThreshold=false;}
        public void OnDrag(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left)Owner.PointerDrag(e);
        }
        public void OnPointerUp(PointerEventData e){Owner.PointerUp(e);}
    }
}
