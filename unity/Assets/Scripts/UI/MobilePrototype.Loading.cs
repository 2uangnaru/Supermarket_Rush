using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private RectTransform loadingView,loadingOverlay;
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
            if(loadingTip!=null&&progress.Cleared>=2)loadingTip.text="Use gravity to save items from your rival!";
        }

        private void BootDebug()
        {
            ReadStartupCatalog();
            ReadStartupPreferences();
            InitializeSession();
            Load(0,"debug_navigation");
        }

        private IEnumerator Boot() => PresentLoading(.85f,"Could not load the game","Retry",
            ()=>StartCoroutine(Boot()),ReadStartupCatalog,ReadStartupPreferences,ReadAttempt,
            PrepareMapArt,InitializeSession,ShowLevelMap);

        private void StartMapLevel(int index,bool resume=false)
        {
            if(loadingView!=null||busy||!progress.CanPlay(index+1))return;
            var nextLevel=catalog.levels[index];
            State attempt=null;
            CloseModal();
            screen="loading";
            StartCoroutine(PresentLoading(.68f,"Could not load the level","Back to map",ShowLevelMap,
                ()=>{
                    attempt=PrepareAttempt(nextLevel,resume);
                    if(attempt==null)throw new InvalidOperationException("Saved attempt could not be restored.");
                },
                ()=>ShowAttempt(index,nextLevel,attempt,resume?"resume":"normal",resume),
                Canvas.ForceUpdateCanvases));
        }

        private IEnumerator PresentLoading(float fillDuration,string failureText,string recoveryLabel,
            Action recover,params Action[] stages)
        {
            BuildLoadingView();
            int completed=0,percent=0;
            float displayed=0,openingTime=.12f;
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
                if(openingTime>0){openingTime-=delta;continue;}
                displayed=Mathf.MoveTowards(displayed,(float)completed/stages.Length,delta/fillDuration);
                loadingFill.fillAmount=displayed;
                int nextPercent=Mathf.FloorToInt(displayed*100);
                if(nextPercent==percent)continue;
                percent=nextPercent;
                typography.FormatLoadingStatus(loadingStatus,percent);
            }

            yield return new WaitForSecondsRealtime(.20f);
            if(!feel.reducedMotion)
            {
                var fade=loadingOverlay.gameObject.AddComponent<CanvasGroup>();
                for(float t=0;t<.16f;t+=Time.unscaledDeltaTime)
                {
                    fade.alpha=1-t/.16f;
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
                loadingStatus.text=failureText;
                ModalButton(loadingView,"LOADING_RETRY",recoveryLabel,.025f,.103f,()=>{
                    CloseLoadingView();
                    recover();
                },.25f,.75f);
                return false;
            }
        }

        private void BuildLoadingView()
        {
            var root=canvas.GetComponent<RectTransform>();
            loadingOverlay=Panel(root,"LoadingOverlay",Color.clear,false);
            Stretch(loadingOverlay,0,0,1,1);
            var background=Panel(loadingOverlay,"LOADING_BG_01",new Color32(109,51,161,255));
            Stretch(background,0,0,1,1);
            var backdrop=background.GetComponent<Image>();
            VisualSlot.Mark(backdrop,"LOADING_BG_01");
            VisualSlot.Skin(backdrop,VisualSlot.Find("LOADING_BG_01")!=null?"LOADING_BG_01":VisualIds.Background,backdrop.color);
            Cover(backdrop);
            backdrop.raycastTarget=true;

            loadingView=Panel(loadingOverlay,"LOADING_01",Color.clear,false);
            Stretch(loadingView,0,0,1,1);
            loadingOverlay.gameObject.AddComponent<MobileResponsiveLayout>().ConfigureSafeArea(loadingView);
            VisualSlot.Mark(loadingView,"LOADING_01");
            var logo=SpriteSlot(loadingView,"LOADING_LOGO",.095f,.755f,.905f,.98f);
            VisualSlot.Optional(logo,VisualIds.Logo);
            if(!logo.enabled) ModalText(loadingView,"LOADING_TITLE","Supermarket Rush",.76f,.96f,TypographyPresetId.DisplayTitle,76f);

            SpriteSlot(loadingView,"LOADING_CART_SHADOW",.065f,.270f,.94f,.357f);
            var character=SpriteSlot(loadingView,"LOADING_CHAR_01",.07f,.285f,.93f,.78f);
            if(!character.enabled) VisualSlot.Optional(character,"HOME_PLAYER_CART");
            loadingStatus=Label(loadingView,"LOADING_TEXT",TypographyPresetId.GameplayLabel,"",
                outline:TypographyPalette.OutlinePurple,color:TypographyPalette.TextCream,maxSize:54f);
            typography.Apply(loadingStatus,TypographyPresetId.GameplayLabel,
                outlineOverride:TypographyPalette.OutlinePurple,
                colorOverride:TypographyPalette.TextCream,
                shadowOverride:TypographyPalette.ShadowPurple,
                outlineWidthOverride:0.14f,
                faceDilateOverride:0.03f,
                maxSizeOverride:54f);
            typography.FormatLoadingStatus(loadingStatus,0);
            Stretch(loadingStatus.rectTransform,.10f,.223f,.90f,.285f);

            var track=Panel(loadingView,"LOADING_BAR_TRACK",Cream);
            Stretch(track,.085f,.145f,.915f,.202f);
            VisualSlot.Mark(track,"LOADING_BAR_TRACK");
            var trackImage=track.GetComponent<Image>();
            SkinPanel(trackImage,VisualIds.PlayerProgress,Cream);
            var fill=Panel(track,"LOADING_BAR_FILL",Blue);
            Stretch(fill,.065f,.22f,.935f,.78f);
            loadingFill=fill.GetComponent<Image>();
            VisualSlot.Mark(loadingFill,"LOADING_BAR_FILL");
            VisualSlot.Skin(loadingFill,VisualIds.PlayerProgress+"_FILL",Blue);
            loadingFill.type=Image.Type.Filled;
            loadingFill.fillMethod=Image.FillMethod.Horizontal;
            loadingFill.fillAmount=0;

            var tip=Panel(loadingView,"LOADING_TIP_PANEL",Pink);
            Stretch(tip,.085f,.07f,.915f,.128f);
            VisualSlot.Mark(tip,"LOADING_TIP_PANEL");
            SkinPanel(tip.GetComponent<Image>(),VisualSlot.Find("LOADING_TIP_PANEL")!=null?"LOADING_TIP_PANEL":VisualIds.Turn,Pink);
            var icon=SpriteSlot(tip,"LOADING_TIP_ICON",.035f,.04f,.18f,.96f);
            loadingTip=Label(tip,"LOADING_TIP_TEXT",TypographyPresetId.LoadingTip,"Get ready to beat your rival!");
            Stretch(loadingTip.rectTransform,icon.enabled?.19f:.06f,.10f,.94f,.90f);
        }

        private void CloseLoadingView()
        {
            loadingOverlay.gameObject.SetActive(false);
            Destroy(loadingOverlay.gameObject);
            loadingView=null;
            loadingOverlay=null;
            loadingFill=null;
            loadingStatus=null;
            loadingTip=null;
        }

        private void SetGameplayVisible(bool visible)
        {
            if(gameplayLayers==null)return;
            foreach(var layer in gameplayLayers)
                layer.gameObject.SetActive(visible&&(layer!=reaction||layout.CanPopIn));
        }
    }
}
