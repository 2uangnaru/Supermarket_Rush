using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    // First-launch intro video, then the SALE sign fills the screen and parts in the middle to reveal Level 1 (docs/INTRO_VIDEO.md).
    // Level 1 is already built and waits behind the video, so the reveal never loads anything.
    public sealed partial class MobilePrototype
    {
#if UNITY_EDITOR
        // Editor only: the Supermarket Rush menu asks for one replay of the intro on the next Play.
        public const string IntroReplayPref="rush.intro.replay";
#endif
        private const float IntroVolume=.85f;
        private RectTransform introView;
        private RawImage introScreen;
        private IntroSignGraphic introSign;
        private Image introShade;
        private VideoPlayer introVideo;
        private RenderTexture introFrame;
        private Material introGrade;
        private GameObject introSkip;
        private CanvasGroup introSkipFade;
        private bool introEnded,introFailed,introSkipped,introPlaying;
        private float introWait,introArrival;
        // Editor capture only: a fixed step per picture, so a slow recording still shows the real motion.
        private static float introFixedStep=0;

        private bool WantsIntro()
        {
            if(debugPlayMode||includeFlashSalePack||includeTimeRivalPack)return false;
            bool replay=false;
#if UNITY_EDITOR
            replay=UnityEditor.EditorPrefs.GetBool(IntroReplayPref,false);
            UnityEditor.EditorPrefs.DeleteKey(IntroReplayPref);
#endif
            if(ActiveCatalogChoice!=CatalogChoice.Production&&!replay)return false; // Playtest catalogs keep their own saves.
            // Asked before anything is loaded, so it reads the save slots directly: the old default and the current one.
            int best=Mathf.Max(progress?.Cleared??0,Mathf.Max(PlayerPrefs.GetInt(SaveKey,0),PlayerPrefs.GetInt(SaveKey+".production",0)));
            return IntroPlan.ShouldPlay(PlayerPrefs.GetInt(IntroPlan.SeenKey,0)!=0,best,replay);
        }

        // Built behind Loading, so the video is ready by the time Loading is done.
        private bool OpenIntro()
        {
            var clip=Resources.Load<VideoClip>("Video/"+IntroPlan.Video);
            if(clip==null)return false;
            BuildIntro(clip);
            return true;
        }
        private void PrepareIntroLevel()
        {
            ShowAttempt(0,catalog.levels[0],RuleEngine.Start(catalog.levels[0]),"normal");
            tracker?.Pause();
            SetGameplayVisible(false);
        }

        private void BuildIntro(VideoClip clip)
        {
            introEnded=introFailed=introSkipped=introPlaying=false;introWait=introArrival=0;
            introView=Panel(canvas.GetComponent<RectTransform>(),IntroPlan.Video,Color.clear);
            Stretch(introView,0,0,1,1);
            VisualSlot.Mark(introView,IntroPlan.Video);
            introView.GetComponent<Image>().raycastTarget=true;

            introShade=Panel(introView,"INTRO_SHADE",Color.black).GetComponent<Image>();
            Stretch(introShade.rectTransform,0,0,1,1);

            introFrame=new RenderTexture((int)clip.width,(int)clip.height,0){name=IntroPlan.Video};
            introScreen=Panel(introView,"INTRO_SCREEN",Color.clear,false).gameObject.AddComponent<RawImage>();
            // Same picture as the first video frame, so the start of playback is invisible.
            var poster=VisualSlot.Find(IntroPlan.Poster)?.texture;
            introScreen.texture=poster!=null?poster:Texture2D.blackTexture;introScreen.raycastTarget=false;
            introScreen.material=introGrade=IntroGrade();
            Stretch(introScreen.rectTransform,0,0,1,1);
            var cover=introScreen.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectRatio=IntroPlan.VideoAspect;cover.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;

            introSign=Panel(introView,IntroPlan.Sign,Color.clear,false).gameObject.AddComponent<IntroSignGraphic>();
            Stretch(introSign.rectTransform,0,0,1,1);
            introSign.Bind(VisualSlot.Find(IntroPlan.Sign)?.texture);
            VisualSlot.Mark(introSign,IntroPlan.Sign);
            introSign.material=introGrade; // The sign continues the video, so it wears the same colours.
            introSign.enabled=false;

            var safeArea=Panel(introView,"IntroSafeArea",Color.clear,false);
            Stretch(safeArea,0,0,1,1);
            introView.gameObject.AddComponent<MobileResponsiveLayout>().ConfigureSafeArea(safeArea);
            // The game's own small pink label. The touch area around it is much larger than the label.
            var touch=Panel(safeArea,IntroPlan.Skip,Color.clear);
            Stretch(touch,.70f,.90f,1,1);
            touch.GetComponent<Image>().raycastTarget=true;
            var pill=Panel(touch,"Pill",Pink);
            pill.anchorMin=pill.anchorMax=pill.pivot=new Vector2(.90f,.62f);
            pill.sizeDelta=new Vector2(262,72);pill.anchoredPosition=Vector2.zero;
            var plate=pill.GetComponent<Image>();VisualSlot.Skin(plate,"RIVAL_COUNTDOWN_BG",Pink,true);
            VisualSlot.Mark(plate,IntroPlan.Skip);
            // Same lettering as PLAY, NEXT LEVEL and RETRY, with the red edge that belongs to the pink plate.
            var word=Label(pill,"Label",TypographyPresetId.PrimaryButton,"Skip",outline:TypographyPalette.OutlineRed);
            typography.Apply(word,TypographyPresetId.PrimaryButton,outlineOverride:TypographyPalette.OutlineRed,
                shadowOverride:TypographyPalette.ShadowRed,contentHint:"Skip");
            Stretch(word.rectTransform,.08f,.06f,.92f,.98f);
            var tap=touch.gameObject.AddComponent<Button>();tap.targetGraphic=plate;tap.onClick.AddListener(SkipIntro);
            introSkipFade=safeArea.gameObject.AddComponent<CanvasGroup>();introSkipFade.alpha=0;
            introSkip=safeArea.gameObject;introSkip.SetActive(false);

            var voice=introView.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;voice.spatialBlend=0;voice.volume=IntroVolume;voice.mute=!enableSound;
            introVideo=introView.gameObject.AddComponent<VideoPlayer>();
            introVideo.playOnAwake=false;introVideo.isLooping=false;introVideo.skipOnDrop=true;introVideo.waitForFirstFrame=true;
            introVideo.renderMode=VideoRenderMode.RenderTexture;introVideo.targetTexture=introFrame;
            introVideo.audioOutputMode=VideoAudioOutputMode.AudioSource;
            introVideo.controlledAudioTrackCount=1;introVideo.EnableAudioTrack(0,true);introVideo.SetTargetAudioSource(0,voice);
            introVideo.source=VideoSource.VideoClip;introVideo.clip=clip;
            introVideo.errorReceived+=(_,message)=>{Debug.LogWarning("Intro video skipped: "+message);introFailed=true;};
            introVideo.loopPointReached+=_=>introEnded=true;
            introVideo.Prepare();
        }

        // Loading dissolves into the first picture of the video: its bar and characters go first, then its background.
        // The camera is still gliding in when the film begins to move and the sound rises, so nothing starts with a jolt.
        private IEnumerator DissolveIntoIntro()
        {
            // Marked before playing: a device that cannot play the video must not try again on every launch.
            PlayerPrefs.SetInt(IntroPlan.SeenKey,1);PlayerPrefs.Save();
            // The full bar waits for the video if it is not ready yet.
            while(!introVideo.isPrepared&&!introFailed)
            {
                introWait+=Mathf.Min(Time.unscaledDeltaTime,.1f);
                if(introWait>IntroPlan.PrepareTimeout)introFailed=true;
                yield return null;
            }
            if(introFailed){CloseIntro();yield break;} // No video on this device: Loading opens Level 1 as usual.
            introView.SetAsLastSibling();loadingOverlay.SetAsLastSibling();
            var front=loadingContent.gameObject.AddComponent<CanvasGroup>();
            var all=loadingOverlay.gameObject.AddComponent<CanvasGroup>();
            for(float t=0;t<IntroPlan.Dissolve;t+=IntroDelta())
            {
                front.alpha=IntroPlan.LoadingFront(t);all.alpha=IntroPlan.LoadingBack(t);
                if(all.alpha<1)TickIntroArrival();
                if(t>=IntroPlan.DissolvePlay)StartIntroVideo();
                yield return null;
            }
            CloseLoadingView();
            yield return WaitForIntro();
        }
        private void StartIntroVideo()
        {
            if(introPlaying)return;
            var voice=introVideo.GetTargetAudioSource(0);voice.mute=!enableSound;voice.volume=0;
            introPlaying=true;introVideo.Play();
        }
        // The gentle camera move and the rising sound that carry Loading into the film.
        private void TickIntroArrival()
        {
            introArrival+=IntroDelta();
            introScreen.rectTransform.localScale=Vector3.one*(feel.reducedMotion?1:IntroPlan.ArrivalZoom(introArrival));
            if(!introPlaying)return;
            // The film takes over from the still picture on its first frame, even while Loading is still fading.
            if(introVideo.frame>=1)introScreen.texture=introFrame;
            introVideo.GetTargetAudioSource(0).volume=IntroVolume*IntroPlan.ArrivalSound((float)introVideo.time);
        }

        // The still first picture stays up until the video really runs, so nothing jumps and nothing is black.
        private IEnumerator WaitForIntro()
        {
            StartIntroVideo();
            while(introView!=null&&!introFailed)
            {
                TickIntroArrival();
                if(introScreen.texture==introFrame)yield break;
                introWait+=Mathf.Min(Time.unscaledDeltaTime,.1f);
                if(introWait>IntroPlan.PrepareTimeout)introFailed=true;
                yield return null;
            }
            // No video on this device: straight to Level 1.
            if(introView!=null)CloseIntro();
        }

        private IEnumerator PlayIntro()
        {
            float shown=0,still=0;double last=-1;bool warm=false;
            while(!introEnded&&!introFailed&&!introSkipped)
            {
                float delta=Mathf.Min(Time.unscaledDeltaTime,.1f);
                shown+=delta;
                if(introArrival<IntroPlan.ArrivalEnd||introVideo.time<IntroPlan.ArrivalEnd)TickIntroArrival();
                float film=(float)introVideo.time,length=(float)introVideo.length;
                float word=IntroPlan.SkipOpacity(Mathf.Max(shown,film),length-film,length);
                introSkipFade.alpha=word;
                if(introSkip.activeSelf!=word>0)introSkip.SetActive(word>0);
                // Some devices drop playback after a call or a trip to the home screen.
                still=introVideo.time>last||appPaused||!appFocused?0:still+delta;
                last=introVideo.time;
                if(still>IntroPlan.StallTimeout)introFailed=true;
                if(!warm&&introVideo.time>introVideo.length-IntroPlan.WarmUp){warm=true;SetGameplayVisible(true);}
                // Do not wait for the end event: it arrives a few frames late and the picture would stand still.
                if(introVideo.frameCount>0&&introVideo.frame>=(long)introVideo.frameCount-1)introEnded=true;
                yield return null;
            }
            introPlaying=false;
            introScreen.rectTransform.localScale=Vector3.one;
            introSkip.SetActive(false);
            introVideo.Pause();

            if(feel.reducedMotion||introSign.mainTexture==null)
            {
                SetGameplayVisible(true);
                var group=introView.gameObject.AddComponent<CanvasGroup>();
                for(float t=0;t<IntroPlan.ReducedFade;t+=Time.unscaledDeltaTime){group.alpha=1-t/IntroPlan.ReducedFade;yield return null;}
                CloseIntro();yield break;
            }

            activeAnimationId=IntroPlan.Transition;
            // The finished video ends on the sign itself. After Skip the sign drops in from above over any picture.
            bool skipped=!introEnded;
            if(!warm){SetGameplayVisible(true);Canvas.ForceUpdateCanvases();yield return null;}
            introSign.enabled=true;
            float enter=skipped?IntroPlan.Drop:IntroPlan.Cover,t0=0;
            var voice=introVideo.GetTargetAudioSource(0);
            while(t0<enter)
            {
                introSign.Present(skipped?0:t0,skipped,skipped?t0/enter:1,0);
                if(skipped)voice.volume=IntroVolume*(1-t0/enter);else PushVideo(t0);
                yield return null;
                t0+=IntroDelta();
            }
            introScreen.enabled=false;
            PlaySound(IntroPlan.Sound);
            // No pause here: the halves start to part on the frame the red fills the screen, and the push-in runs through.
            for(float o=t0-enter;o<IntroPlan.Open;o+=IntroDelta())
            {
                float p=o/IntroPlan.Open;
                introSign.Present(skipped?o:enter+o,skipped,1,p);
                introShade.color=new Color(0,0,0,.35f*(1-p)*(1-p));
                safe.localScale=Vector3.one*IntroPlan.Arrive(p);
                yield return null;
            }
            CloseIntro();
        }
        // The last picture keeps moving with the sign, as if the camera never stopped.
        private void PushVideo(float seconds)
        {
            var area=introView.rect;
            var sign=IntroPlan.SignAt(area.width,area.height,seconds);
            float zoom=IntroPlan.Zoom(seconds),videoHeight=IntroPlan.CoverWidth(area.width,area.height)/IntroPlan.VideoAspect;
            introScreen.rectTransform.localScale=Vector3.one*zoom;
            introScreen.rectTransform.anchoredPosition=new Vector2(0,-(sign.Center-area.height*.5f-zoom*(IntroPlan.SignCenter-.5f)*videoHeight));
        }
        // A slow frame while Level 1 comes back must not swallow the motion.
        private static float IntroDelta()=>introFixedStep>0?introFixedStep:Mathf.Min(Time.unscaledDeltaTime,1f/24);

        // The video was generated warmer and darker than the game; this lifts it to the game's bright pink daylight.
        private static Material IntroGrade()
        {
            var shader=Resources.Load<Shader>("Visuals/"+IntroPlan.Grade);
            if(shader==null||!shader.isSupported)return null;
            var m=new Material(shader){name=IntroPlan.Grade};
            m.SetVector("_Gain",new Vector4(IntroPlan.GradeRed,IntroPlan.GradeGreen,IntroPlan.GradeBlue,IntroPlan.GradeGamma));
            m.SetFloat("_Saturation",IntroPlan.GradeSaturation);
            return m;
        }

        private void SkipIntro(){if(introPlaying&&introSkip!=null&&introSkip.activeSelf)introSkipped=true;}

        private void PauseIntro(bool paused)
        {
            if(introVideo==null||!introPlaying)return;
            if(paused)introVideo.Pause();else introVideo.Play();
        }

        private void CloseIntro()
        {
            if(introView==null)return;
            introPlaying=false;
            safe.localScale=Vector3.one;
            SetGameplayVisible(true);
            introVideo.Stop();introVideo.targetTexture=null;
            introView.gameObject.SetActive(false);
            Destroy(introView.gameObject);
            introFrame.Release();Destroy(introFrame);
            if(introGrade!=null)Destroy(introGrade);
            introGrade=null;
            introView=null;introScreen=null;introSign=null;introShade=null;introVideo=null;introFrame=null;introSkip=null;introSkipFade=null;
            if(activeAnimationId==IntroPlan.Transition)activeAnimationId="";
            if(!appPaused)tracker?.Resume();
        }
    }
}
