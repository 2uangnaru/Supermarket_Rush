using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    public sealed partial class MobilePrototype
    {
        private RectTransform loadingView,loadingBackdrop;
        private Image loadingFill;
        private Text loadingStatus,loadingTip;
        private RectTransform[] gameplayLayers;

        private void ReadStartupCatalog()
        {
            catalog=LevelLoader.Load();
            if(includeFlashSalePack) catalog=LevelLoader.WithFlashSalePack(catalog);
            else if(includeTimeRivalPack) catalog=LevelLoader.WithTimeRivalPack(catalog);
        }

        private void ReadStartupPreferences()
        {
            progress=new ProgressFlow(catalog.levels.Length,PlayerPrefs.GetInt(ProgressKey,0));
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

        private IEnumerator Boot()
        {
            BuildLoadingView();
            yield return null; // Present the screen before the first catalog read.
            Action[] stages={ReadStartupCatalog,ReadStartupPreferences,ReadAttempt,PrepareMapArt,InitializeSession};
            for(int i=0;i<stages.Length;i++)
            {
                if(!RunBootStage(stages[i])) yield break;
                loadingFill.fillAmount=(i+1f)/stages.Length;
                yield return null; // Let the frame present completed work before the next stage.
            }

            ShowLevelMap();
            loadingView.SetAsLastSibling();
            if(!feel.reducedMotion)
            {
                var fade=loadingView.gameObject.AddComponent<CanvasGroup>();
                for(float t=0;t<.16f;t+=Time.unscaledDeltaTime)
                {
                    fade.alpha=1-t/.16f;
                    yield return null;
                }
            }
            CloseLoadingView();
        }

        private bool RunBootStage(Action stage)
        {
            try { stage(); return true; }
            catch(Exception error)
            {
                Debug.LogException(error,this);
                loadingStatus.text="Could not load the game";
                ModalButton(loadingView,"LOADING_RETRY","Retry",.025f,.103f,()=>{
                    CloseLoadingView();
                    StartCoroutine(Boot());
                },.25f,.75f);
                return false;
            }
        }

        private void BuildLoadingView()
        {
            var root=canvas.GetComponent<RectTransform>();
            loadingBackdrop=Panel(root,"LOADING_BG_01",new Color32(109,51,161,255));
            loadingBackdrop.SetAsFirstSibling();
            Stretch(loadingBackdrop,0,0,1,1);
            var backdrop=loadingBackdrop.GetComponent<Image>();
            VisualSlot.Mark(backdrop,"LOADING_BG_01");
            VisualSlot.Skin(backdrop,VisualSlot.Find("LOADING_BG_01")!=null?"LOADING_BG_01":VisualIds.Background,backdrop.color);
            Cover(backdrop);

            loadingView=Panel(safe,"LOADING_01",Color.clear);
            Stretch(loadingView,0,0,1,1);
            loadingView.GetComponent<Image>().raycastTarget=true;
            VisualSlot.Mark(loadingView,"LOADING_01");
            var logo=SpriteSlot(loadingView,"LOADING_LOGO",.095f,.755f,.905f,.98f);
            VisualSlot.Optional(logo,VisualIds.Logo);
            if(!logo.enabled) ModalText(loadingView,"LOADING_TITLE","Supermarket Rush",.76f,.96f,Color.white,76);

            SpriteSlot(loadingView,"LOADING_CART_SHADOW",.065f,.270f,.94f,.357f);
            var character=SpriteSlot(loadingView,"LOADING_CHAR_01",.07f,.285f,.93f,.78f);
            if(!character.enabled) VisualSlot.Optional(character,"HOME_PLAYER_CART");
            loadingStatus=Label(loadingView,"LOADING_TEXT",Color.white,86);
            loadingStatus.text="Loading…";
            Stretch(loadingStatus.rectTransform,.10f,.223f,.90f,.285f);
            OutlineType(loadingStatus);
            loadingStatus.fontStyle=FontStyle.BoldAndItalic;

            var track=Panel(loadingView,"LOADING_BAR_TRACK",Cream);
            Stretch(track,.085f,.145f,.915f,.202f);
            VisualSlot.Mark(track,"LOADING_BAR_TRACK");
            VisualSlot.Skin(track.GetComponent<Image>(),VisualIds.PlayerProgress,Cream);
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
            VisualSlot.Skin(tip.GetComponent<Image>(),VisualSlot.Find("LOADING_TIP_PANEL")!=null?"LOADING_TIP_PANEL":VisualIds.Turn,Pink);
            var icon=SpriteSlot(tip,"LOADING_TIP_ICON",.025f,-.10f,.18f,1.15f);
            loadingTip=Label(tip,"LOADING_TIP_TEXT",Color.white,52);
            loadingTip.text="Get ready to beat your rival!";
            Stretch(loadingTip.rectTransform,icon.enabled?.18f:.04f,.08f,.96f,.92f);
            OutlineType(loadingTip);
            loadingTip.fontStyle=FontStyle.BoldAndItalic;
        }

        private void CloseLoadingView()
        {
            loadingView.gameObject.SetActive(false);
            Destroy(loadingView.gameObject);
            Destroy(loadingBackdrop.gameObject);
            loadingView=null;
            loadingBackdrop=null;
        }

        private void SetGameplayVisible(bool visible)
        {
            if(gameplayLayers==null)return;
            foreach(var layer in gameplayLayers)
                layer.gameObject.SetActive(visible&&(layer!=reaction||layout.CanPopIn));
        }
    }
}
