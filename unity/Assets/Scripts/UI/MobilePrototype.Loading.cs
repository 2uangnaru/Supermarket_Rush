using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private const string LoadingBootBg="LOADING_BG_01", LoadingLevelBg="LOADING_BG_LEVEL";
        private const string LastTipKey="rush.ui.last_tip";
        private static readonly string[] CoreLoadingTips=
        {
            "Match 3 in a line or a 2x2 square!",
            "Complete your Shopping List to win!",
            "Chain cascades to clear goals fast!",
            "2x2 squares clear tight corners fast!",
            "Drop upper items to spark cascades!"
        };
        private static readonly string[] RivalLoadingTips=
        {
            "Match under Red Zones to drop items safe!",
            "The Rival grabs all items in Red Zones!",
            "Use gravity to save items from the Rival!",
            "Finish your last goal before Rival grabs!",
            "Empty a Red Zone and Rival may shift once!",
            "Save goal items first, bait with spares!"
        };
        private static readonly string[] TimedRivalLoadingTips=
        {
            "Watch the timer — save Red Zone items!",
            "Hybrid timers always keep safe moves!",
            "Move fast when the Rival bar turns red!"
        };
        private static readonly string[] FlashSaleLoadingTips=
        {
            "FLASH SALE refills empty SOLD OUT tiles!",
            "Match off-list items to charge FLASH SALE!",
            "Same turn: Rival grabs before FLASH SALE!",
            "Finished an item? Match it again for SALE!"
        };
        private static readonly string[] HardLevelLoadingTips=
        {
            "Tough aisle! Plan two swaps ahead!",
            "Take your time — every move counts!"
        };

        private readonly Queue<string> recentLoadingTips=new Queue<string>(5);
        private RectTransform loadingView,loadingOverlay,loadingContent,loadingTipPanel,loadingBarTrack,loadingCart;
        private Image loadingFill;
        private TMP_Text loadingStatus,loadingTip;
        private RectTransform[] gameplayLayers;

        private void ReadStartupCatalog()
        {
            catalog=LevelLoader.Load();
            catalogMeta=null;
            if(includeFlashSalePack) catalog=LevelLoader.WithFlashSalePack(catalog);
            else if(includeTimeRivalPack) catalog=LevelLoader.WithTimeRivalPack(catalog);
            else
            {
                // Default run: the Generator V5 production progression (approved levels 1-3 unchanged), or the Balanced
                // candidate when the owner picked it for playtest (its own save slot). A missing candidate falls back to
                // production, never to a mix of the two.
                loadedCatalogChoice=ActiveCatalogChoice;
                var production=LevelLoader.Generated(ProductionCatalog.ResourceFor(loadedCatalogChoice),out catalogMeta);
                if(production==null&&loadedCatalogChoice!=CatalogChoice.Production)
                {
                    Debug.LogWarning("Playtest catalog "+loadedCatalogChoice+" missing; playing production.");
                    loadedCatalogChoice=CatalogChoice.Production;
                    production=LevelLoader.Production(out catalogMeta);
                }
                if(production!=null)catalog=production;
            }
        }

        private void ReadStartupPreferences()
        {
            // Only the production slot inherits the old default progress; a candidate catalog starts fresh.
            if(UseProduction&&loadedCatalogChoice==CatalogChoice.Production&&!PlayerPrefs.HasKey(ProgressKey)&&PlayerPrefs.HasKey(SaveKey))
            {
                int cleared=ProductionCatalog.MigrateCleared(PlayerPrefs.GetInt(SaveKey,0),catalog.levels.Length);
                PlayerPrefs.SetInt(ProgressKey,cleared);
                PlayerPrefs.SetInt(ProgressKey+".streak",ProductionCatalog.MigrateStreak(PlayerPrefs.GetInt(SaveKey+".streak",0),cleared));
                PlayerPrefs.Save();
            }
            progress=new ProgressFlow(catalog.levels.Length, PlayerPrefs.GetInt(ProgressKey,0),
                PlayerPrefs.GetInt(ProgressKey+".streak",0));
            enableSound=PlayerPrefs.GetInt(SoundKey,enableSound?1:0)!=0;
            enableHaptics=PlayerPrefs.GetInt(HapticKey,enableHaptics?1:0)!=0;
            feel.reducedMotion=PlayerPrefs.GetInt(MotionKey,feel.reducedMotion?1:0)!=0;
            if(loadingTip!=null&&string.IsNullOrEmpty(loadingTip.text))
                loadingTip.text=ResolveLoadingTip(null,progress.Cleared);
        }

        private string ResolveLoadingTip(Level targetLevel,int clearedOverride=-1)
        {
            var primary=new List<string>(10);
            var secondary=new List<string>(10);

            if(targetLevel!=null)
            {
                bool hasSale=targetLevel.saleWaves!=null&&targetLevel.saleWaves.Length>0;
                bool hasRival=targetLevel.rivalEvents!=null&&targetLevel.rivalEvents.Length>0;
                bool hasTimed=hasRival&&Array.Exists(targetLevel.rivalEvents,RuleEngine.IsTimed);
                bool isHard=targetLevel.GetDifficulty()!=LevelDifficulty.Normal;

                if(hasSale) primary.AddRange(FlashSaleLoadingTips);
                if(hasTimed) primary.AddRange(TimedRivalLoadingTips);
                if(hasRival) (primary.Count==0?primary:secondary).AddRange(RivalLoadingTips);
                if(isHard) primary.AddRange(HardLevelLoadingTips);

                if(primary.Count==0) primary.AddRange(CoreLoadingTips);
                else secondary.AddRange(CoreLoadingTips);
            }
            else
            {
                int cleared=clearedOverride>=0?clearedOverride
                    :Mathf.Max(PlayerPrefs.GetInt(ProgressKey,0),PlayerPrefs.GetInt(SaveKey+".production",0));
                if(cleared<=0)
                {
                    primary.AddRange(CoreLoadingTips);
                }
                else if(cleared<3)
                {
                    primary.AddRange(RivalLoadingTips);
                    secondary.AddRange(CoreLoadingTips);
                }
                else
                {
                    primary.AddRange(RivalLoadingTips);
                    primary.AddRange(FlashSaleLoadingTips);
                    secondary.AddRange(CoreLoadingTips);
                }
            }

            // Favor mechanic-relevant tips (~72%) while keeping variety across retries and sessions.
            bool useSecondary=secondary.Count>0&&UnityEngine.Random.value<0.28f;
            var pool=useSecondary?secondary:primary;
            string picked=PickFreshTip(pool)??PickFreshTip(useSecondary?primary:secondary)??CoreLoadingTips[0];
            RememberLoadingTip(picked);
            return picked;
        }

        private string PickFreshTip(List<string> pool)
        {
            if(pool==null||pool.Count==0)return null;
            string lastSaved=PlayerPrefs.GetString(LastTipKey,"");
            var fresh=new List<string>(pool.Count);
            foreach(string tip in pool)
            {
                if(tip==lastSaved||recentLoadingTips.Contains(tip))continue;
                fresh.Add(tip);
            }
            var source=fresh.Count>0?fresh:pool;
            return source[UnityEngine.Random.Range(0,source.Count)];
        }

        private void RememberLoadingTip(string tip)
        {
            if(string.IsNullOrEmpty(tip))return;
            if(!recentLoadingTips.Contains(tip))
            {
                if(recentLoadingTips.Count>=5)recentLoadingTips.Dequeue();
                recentLoadingTips.Enqueue(tip);
            }
            PlayerPrefs.SetString(LastTipKey,tip);
        }

        private void BootDebug()
        {
            ReadStartupCatalog();
            ReadStartupPreferences();
            InitializeSession();
            Load(0,"debug_navigation");
        }

        private IEnumerator Boot()
        {
            // A brand new player never sees Loading: the intro is the first picture and the game is prepared behind it.
            if(WantsIntro()&&OpenIntro())
            {
                bool ready=true;
                foreach(var stage in new Action[]{ReadStartupCatalog,ReadStartupPreferences,DiscardLegacyAttempt,PrepareMapArt,
                    ()=>VisualSlot.Find(LoadingLevelBg),InitializeSession,PrepareIntroLevel})
                {
                    yield return null;
                    try{stage();}catch(Exception error){Debug.LogException(error,this);ready=false;break;}
                    introView.SetAsLastSibling();
                }
                if(ready)
                {
                    yield return WaitForIntro();
                    if(introView!=null)yield return PlayIntro();
                    yield break;
                }
                CloseIntro(); // Something is wrong with the game data: the normal Loading shows it and offers Retry.
            }
            yield return PresentLoading(.85f,"Could not load the game","Retry",
            ()=>StartCoroutine(Boot()),ResolveLoadingTip(null),LoadingBootBg,true,ReadStartupCatalog,
            ReadStartupPreferences,DiscardLegacyAttempt,PrepareMapArt,
            ()=>VisualSlot.Find(LoadingLevelBg),InitializeSession,ShowStartScreen);
        }

        private void StartMapLevel(int index) => TransitionToLevel(index,"normal",.58f);

        private void RestartLevelWithLoading(int index)
        {
            if(debugPlayMode){Load(index,"restart");return;}
            TransitionToLevel(index,"restart",.50f);
        }

        private void TransitionToLevel(int index,string source,float fillDuration)
        {
            if(loadingView!=null||busy||!progress.CanPlay(index+1,debugPlayMode))return;
            var nextLevel=catalog.levels[index];
            State attempt=null;
            CloseModal();
            screen="loading";
            StartCoroutine(PresentLoading(fillDuration,"Could not load the level","Back to map",ShowLevelMap,
                ResolveLoadingTip(nextLevel),LoadingLevelBg,false,
                ()=>attempt=RuleEngine.Start(nextLevel),
                ()=>ShowAttempt(index,nextLevel,attempt,source),
                Canvas.ForceUpdateCanvases));
        }

        private void ReturnToMapWithLoading()
        {
            if(loadingView!=null||busy)return;
            if(debugPlayMode){ShowLevelMap();return;}
            CloseModal();
            screen="loading";
            StartCoroutine(PresentLoading(.48f,"Could not return to map","Retry",ShowLevelMap,
                ResolveLoadingTip(null,progress?.Cleared??-1),LoadingLevelBg,false,
                ShowLevelMap,
                Canvas.ForceUpdateCanvases));
        }

        private IEnumerator PresentLoading(float fillDuration,string failureText,string recoveryLabel,
            Action recover,string initialTip,string backgroundId,bool showStatusText,params Action[] stages)
        {
            BuildLoadingView(initialTip,backgroundId,showStatusText);
            int completed=0,percent=0;
            float displayed=0,openingTime=showStatusText?.12f:.06f;
            while(displayed<1)
            {
                yield return null;
                if(completed<stages.Length)
                {
                    if(!TryLoadingStep(stages[completed],failureText,recoveryLabel,recover))yield break;
                    completed++;
                }

                // Pace the visible bar, and never let it get ahead of completed work.
                float delta=Mathf.Min(Time.unscaledDeltaTime,.10f);
                if(openingTime>0){openingTime-=delta;UpdateLoadingCartRider(displayed);continue;}
                displayed=Mathf.MoveTowards(displayed,(float)completed/stages.Length,delta/fillDuration);
                loadingFill.fillAmount=displayed;
                UpdateLoadingCartRider(displayed);
                if(!showStatusText)continue;
                int nextPercent=Mathf.FloorToInt(displayed*100);
                if(nextPercent==percent)continue;
                percent=nextPercent;
                typography.FormatLoadingStatus(loadingStatus,percent);
            }

            UpdateLoadingCartRider(1f,settled:true);
            yield return new WaitForSecondsRealtime(showStatusText?.20f:.12f);
            if(!feel.reducedMotion)
            {
                var fade=loadingOverlay.gameObject.AddComponent<CanvasGroup>();
                float fadeDuration=showStatusText?.16f:.14f;
                for(float t=0;t<fadeDuration;t+=Time.unscaledDeltaTime)
                {
                    fade.alpha=1-t/fadeDuration;
                    yield return null;
                }
            }
            CloseLoadingView();
        }

        private bool TryLoadingStep(Action stage,string failureText,string recoveryLabel,Action recover)
        {
            try { stage(); return true; }
            catch(Exception error)
            {
                Debug.LogException(error,this);
                if(loadingStatus!=null)
                {
                    loadingStatus.gameObject.SetActive(true);
                    loadingStatus.text=failureText;
                }
                if(loadingTipPanel!=null)loadingTipPanel.gameObject.SetActive(false);
                var host=loadingContent!=null?loadingContent:loadingView;
                ModalButton(host,"LOADING_RETRY",recoveryLabel,.055f,.130f,()=>{
                    CloseLoadingView();
                    recover();
                },.22f,.78f);
                return false;
            }
        }

        private void BuildLoadingView(string initialTip,string backgroundId,bool showStatusText)
        {
            if(loadingOverlay!=null)CloseLoadingView();
            var root=canvas.GetComponent<RectTransform>();
            loadingOverlay=Panel(root,"LoadingOverlay",Color.clear,false);
            Stretch(loadingOverlay,0,0,1,1);
            string resolvedBg=!string.IsNullOrEmpty(backgroundId)&&VisualSlot.Find(backgroundId)!=null?backgroundId
                :VisualSlot.Find(LoadingBootBg)!=null?LoadingBootBg:VisualIds.Background;
            string slotBg=resolvedBg==LoadingLevelBg?LoadingLevelBg:LoadingBootBg;
            var background=Panel(loadingOverlay,slotBg,new Color32(246,162,190,255));
            Stretch(background,0,0,1,1);
            var backdrop=background.GetComponent<Image>();
            VisualSlot.Mark(backdrop,slotBg);
            VisualSlot.Skin(backdrop,resolvedBg,backdrop.color);
            Cover(backdrop);
            backdrop.raycastTarget=true;

            loadingView=Panel(loadingOverlay,"LOADING_01",Color.clear,false);
            Stretch(loadingView,0,0,1,1);
            loadingOverlay.gameObject.AddComponent<MobileResponsiveLayout>().ConfigureSafeArea(loadingView);
            VisualSlot.Mark(loadingView,"LOADING_01");

            // Keep Loading proportions consistent across 9:16, 9:20+ tall phones and 3:4 tablets
            // so character/shadow never drift apart and bar/tip never over-stretch on wide screens.
            loadingContent=Panel(loadingView,"LoadingContent",Color.clear,false);
            Stretch(loadingContent,0,0,1,1);
            var contentFit=loadingContent.gameObject.AddComponent<AspectRatioFitter>();
            contentFit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            contentFit.aspectRatio=9f/16f;

            // Balanced vertical rhythm: when status text ("LOADING... 100%") is omitted on BG-A transition,
            // shift logo/character slightly lower and raise the bar + tip card so gaps stay evenly balanced.
            var logo=SpriteSlot(loadingContent,"LOADING_LOGO",.11f,showStatusText?.785f:.765f,.89f,showStatusText?.975f:.955f);
            VisualSlot.Optional(logo,VisualIds.Logo);
            if(!logo.enabled) ModalText(loadingContent,"LOADING_TITLE","Supermarket Rush",
                showStatusText?.79f:.77f,showStatusText?.965f:.945f,TypographyPresetId.DisplayTitle,76f);

            SpriteSlot(loadingContent,"LOADING_CART_SHADOW",showStatusText?.14f:.13f,showStatusText?.292f:.262f,
                showStatusText?.86f:.87f,showStatusText?.352f:.322f);
            var character=SpriteSlot(loadingContent,"LOADING_CHAR_01",showStatusText?.08f:.07f,showStatusText?.315f:.285f,
                showStatusText?.92f:.93f,showStatusText?.765f:.745f);
            if(!character.enabled) VisualSlot.Optional(character,"HOME_PLAYER_CART");

            // Option 1 Candy Casual typography: chunky LilitaOne gold gradient with deep purple 3D stroke & shadow
            loadingStatus=Label(loadingContent,"LOADING_TEXT",TypographyPresetId.RewardNumber,"");
            typography.Apply(loadingStatus,TypographyPresetId.RewardNumber,
                outlineOverride:TypographyPalette.OutlinePurple,
                shadowOverride:TypographyPalette.ShadowPurple,
                outlineWidthOverride:0.21f,
                faceDilateOverride:0.06f,
                maxSizeOverride:62f,
                autoSizeOverride:true);
            typography.FormatLoadingStatus(loadingStatus,0);
            Stretch(loadingStatus.rectTransform,.08f,showStatusText?.226f:.248f,.92f,showStatusText?.292f:.300f);
            loadingStatus.gameObject.SetActive(showStatusText);

            loadingBarTrack=Panel(loadingContent,"LOADING_BAR_TRACK",Cream);
            Stretch(loadingBarTrack,.085f,showStatusText?.155f:.180f,.915f,showStatusText?.213f:.240f);
            VisualSlot.Mark(loadingBarTrack,"LOADING_BAR_TRACK");
            var trackImage=loadingBarTrack.GetComponent<Image>();
            SkinPanel(trackImage,VisualIds.PlayerProgress,Cream);
            var fill=Panel(loadingBarTrack,"LOADING_BAR_FILL",Blue);
            // Match exact measured dark-blue cavity of 9-sliced HUD_12 inside the 9:16 content frame
            // (Y: 0.296..0.758 avoids bottom rim bleed; X: 0.033..0.967 fills cleanly to 100% with no side gaps).
            if(trackImage.sprite!=null) Stretch(fill,.033f,.296f,.967f,.758f);
            else Stretch(fill,.03f,.16f,.97f,.84f);
            loadingFill=fill.GetComponent<Image>();
            VisualSlot.Mark(loadingFill,"LOADING_BAR_FILL");
            VisualSlot.Skin(loadingFill,VisualIds.PlayerProgress+"_FILL",Blue);
            loadingFill.type=Image.Type.Filled;
            loadingFill.fillMethod=Image.FillMethod.Horizontal;
            loadingFill.fillAmount=0;

            // Golden cart medallion riding the leading edge of the loading fill (reuses HUD_12_CART_3)
            var cartSprite=VisualSlot.Find(VisualIds.ProgressCart(false,3))??VisualSlot.Find(VisualIds.ProgressCart(false,0));
            if(cartSprite!=null)
            {
                var cartTrack=Panel(loadingBarTrack,"LoadingCartTrack",Color.clear,false);
                if(trackImage.sprite!=null) Stretch(cartTrack,.033f,.296f,.967f,.758f);
                else Stretch(cartTrack,.03f,.16f,.97f,.84f);
                var cartGo=Panel(cartTrack,"LOADING_BAR_CART",Color.white);
                var cartImg=cartGo.GetComponent<Image>();
                cartImg.sprite=cartSprite;
                cartImg.preserveAspect=true;
                VisualSlot.Mark(cartImg,"LOADING_BAR_CART");
                cartGo.pivot=new Vector2(.5f,.5f);
                cartGo.anchorMin=cartGo.anchorMax=new Vector2(.03f,.5f);
                cartGo.sizeDelta=Vector2.zero;
                loadingCart=cartGo;
                UpdateLoadingCartRider(0f);
            }

            // Warm cream tip card (HOME_STATUS_CARD) matching Tutorial/Win/Lose cards so megaphone & text pop cleanly
            loadingTipPanel=Panel(loadingContent,"LOADING_TIP_PANEL",Cream);
            Stretch(loadingTipPanel,.065f,showStatusText?.040f:.058f,.935f,showStatusText?.142f:.160f);
            VisualSlot.Mark(loadingTipPanel,"LOADING_TIP_PANEL");
            var tipSpriteId=VisualSlot.Find("HOME_STATUS_CARD")!=null?"HOME_STATUS_CARD"
                :VisualSlot.Find("LOADING_TIP_PANEL")!=null?"LOADING_TIP_PANEL":VisualIds.Turn;
            bool creamCard=tipSpriteId=="HOME_STATUS_CARD";
            SkinPanel(loadingTipPanel.GetComponent<Image>(),tipSpriteId,creamCard?Cream:Pink);
            var icon=SpriteSlot(loadingTipPanel,"LOADING_TIP_ICON",
                creamCard?.062f:.038f,creamCard?.21f:.08f,creamCard?.182f:.165f,creamCard?.79f:.92f);
            loadingTip=Label(loadingTipPanel,"LOADING_TIP_TEXT",
                creamCard?TypographyPresetId.Tutorial:TypographyPresetId.LoadingTip,
                string.IsNullOrEmpty(initialTip)?"Get ready to beat your rival!":initialTip);
            if(creamCard)
            {
                typography.Apply(loadingTip,TypographyPresetId.Tutorial,
                    colorOverride:TypographyPalette.TextDarkBrown,
                    useOutlineOverride:false,
                    useShadowOverride:false,
                    maxSizeOverride:32f,
                    autoSizeOverride:true);
            }
            Stretch(loadingTip.rectTransform,
                icon.enabled?(creamCard?.190f:.175f):(creamCard?.08f:.06f),
                creamCard?.22f:.10f,
                creamCard?.922f:.945f,
                creamCard?.78f:.90f);
        }

        private void UpdateLoadingCartRider(float progress01,bool settled=false)
        {
            if(loadingCart==null)return;
            float x=Mathf.Lerp(.03f,.97f,Mathf.Clamp01(progress01));
            loadingCart.anchorMin=loadingCart.anchorMax=new Vector2(x,.5f);
            if(loadingBarTrack!=null&&loadingBarTrack.rect.height>1f)
            {
                float side=loadingBarTrack.rect.height*1.16f;
                loadingCart.sizeDelta=new Vector2(side,side);
            }
            if(feel.reducedMotion||settled||progress01<=.01f)
            {
                loadingCart.anchoredPosition=Vector2.zero;
                loadingCart.localRotation=Quaternion.identity;
                loadingCart.localScale=settled&&!feel.reducedMotion?Vector3.one*1.06f:Vector3.one;
                return;
            }
            float phase=Time.unscaledTime*11f;
            loadingCart.anchoredPosition=new Vector2(0f,Mathf.Abs(Mathf.Sin(phase))*4f);
            loadingCart.localRotation=Quaternion.Euler(0f,0f,Mathf.Sin(phase)*4.5f);
            loadingCart.localScale=Vector3.one;
        }

        private void CloseLoadingView()
        {
            if(loadingOverlay!=null)
            {
                loadingOverlay.gameObject.SetActive(false);
                Destroy(loadingOverlay.gameObject);
            }
            loadingView=null;
            loadingOverlay=null;
            loadingContent=null;
            loadingTipPanel=null;
            loadingBarTrack=null;
            loadingCart=null;
            loadingFill=null;
            loadingStatus=null;
            loadingTip=null;
            if(screen=="map"&&mapUnlockAnimating&&mapMotion==null)
                mapMotion=StartCoroutine(AnimateMapUnlock());
        }

        private void SetGameplayVisible(bool visible)
        {
            if(gameplayLayers==null)return;
            foreach(var layer in gameplayLayers)
                layer.gameObject.SetActive(visible&&(layer!=reaction||layout.CanPopIn));
        }
    }
}
