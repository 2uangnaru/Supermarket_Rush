using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SupermarketRush.Core;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;

namespace SupermarketRush.EditorTools
{
    // Play Mode smoke of the first-launch intro, runnable in batchmode with a graphics device (no -nographics, no -quit):
    //   Unity -batchmode -projectPath <unity> -executeMethod SupermarketRush.EditorTools.IntroSmoke.Run [-introMode full|skip|reduced]
    //         [-introShots <folder>] [-introSize 390x844] -logFile <log>
    // A player without any save boots into the video, reaches Level 1 through the SALE sign, can play, and never sees it again.
    // It runs under its own product name, so the developer's saved progress is never read or written, even if Unity is killed.
    // The sign is checked on rendered pixels: a missing picture must fail here, not in front of the player.
    [InitializeOnLoad]
    public static class IntroSmoke
    {
        const string Flag="rush.smoke.intro";
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        const string Product="SupermarketRush Intro Smoke";
        static int stage{get=>SessionState.GetInt(Flag+".stage",0);set=>SessionState.SetInt(Flag+".stage",value);}
        static string failure{get=>SessionState.GetString(Flag+".failure","");set=>SessionState.SetString(Flag+".failure",value);}
        static string mode=>SessionState.GetString(Flag+".mode","full");
        static string shots=>SessionState.GetString(Flag+".shots","");
        static double started;static Camera eye;static RenderTexture target;static Texture2D pixels;
        static int shot,lastFrame=-1;static double nextShot,videoStart,signStart,opened;static bool retried,broken,sawLoading,sawVideo,sawSkip,sawSign,sawRed;static float slowest;static int signFrames,signFrame;static double lastTime,skipShown=-1,opening=-1;

        static IntroSmoke()
        {
            if(!SessionState.GetBool(Flag,false))return;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=(msg,_,type)=>{if(broken&&!retried)return;if((type==LogType.Exception||type==LogType.Error)&&failure=="")failure=msg;};
        }

        [MenuItem("Supermarket Rush/Replay Intro Video On Next Play")]
        static void Replay(){EditorPrefs.SetBool(MobilePrototype.IntroReplayPref,true);EditorPrefs.SetInt(MobilePrototype.TutorialReplayPref,3);} // The whole first launch, lessons included.
        [MenuItem("Supermarket Rush/Replay Tutorial On Next Play/Level 1 (how to play)")]
        static void ReplayBasics()=>EditorPrefs.SetInt(MobilePrototype.TutorialReplayPref,1);
        [MenuItem("Supermarket Rush/Replay Tutorial On Next Play/Level 4 (FLASH SALE)")]
        static void ReplaySale()=>EditorPrefs.SetInt(MobilePrototype.TutorialReplayPref,2);
        [MenuItem("Supermarket Rush/Replay Tutorial On Next Play/Level 2 (Rival and Red Zone)")]
        static void ReplayRival()=>EditorPrefs.SetInt(MobilePrototype.TutorialReplayPref,4);
        [MenuItem("Supermarket Rush/Run Play Mode Smoke (first-launch intro)")]
        public static void Run()
        {
            string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0&&i+1<a.Length?a[i+1]:fallback;}
            SessionState.SetString(Flag+".fps",Arg("-introFixedFps","0"));
            SessionState.SetString(Flag+".dense",Arg("-introDense","0")); // Every picture of the whole video, to look at the cuts.
            SessionState.SetString(Flag+".mode",Arg("-introMode","full"));
            SessionState.SetString(Flag+".shots",Arg("-introShots",""));
            SessionState.SetString(Flag+".size",Arg("-introSize","390x844"));
            SessionState.SetString(Flag+".product",PlayerSettings.productName);
            PlayerSettings.productName=Product;
            SessionState.SetInt(Flag+".pref",EditorPrefs.GetInt(MobilePrototype.PlaytestCatalogPref,-1));
            EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.Production);
            EditorPrefs.DeleteKey(MobilePrototype.IntroReplayPref);
            PlayerPrefs.DeleteAll(); // Only this smoke's own product.
            PlayerPrefs.SetInt("rush.motion.v1",mode=="reduced"?1:0);
            PlayerPrefs.Save();
            stage=0;failure="";SessionState.SetBool(Flag,true);
            var size=Size;
            try{PlayModeWindow.SetCustomRenderingResolution((uint)size[0],(uint)size[1],"Intro smoke");}
            catch(Exception e){Debug.LogWarning("Intro smoke view size: "+e.Message);}
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            EditorApplication.update+=Tick;
            EditorApplication.isPlaying=true;
        }

        static T Get<T>(object o,string name)=>(T)o.GetType().GetField(name,Any).GetValue(o);
        static object Call(object o,string name,params object[] a)=>o.GetType().GetMethod(name,Any).Invoke(o,a);
        static void Fail(string m){if(failure=="")failure=m;}
        static void Log(string m)=>Debug.Log("[Intro smoke] "+m);

        static int[] Size=>SessionState.GetString(Flag+".size","390x844").Split('x').Select(int.Parse).ToArray();
        static bool Red(float x,float y){var c=pixels.GetPixelBilinear(x,y);return c.r>.6f&&c.r-c.g>.3f&&c.r-c.b>.3f;}

        static void Shoot(MobilePrototype app)
        {
            if(lastFrame==Time.frameCount)return;
            lastFrame=Time.frameCount;
            var canvas=Get<Canvas>(app,"canvas");if(canvas==null)return;
            if(eye==null)
            {
                var size=Size;
                eye=new GameObject("Intro Smoke Camera").AddComponent<Camera>();
                eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;eye.orthographic=true;
                eye.nearClipPlane=.01f;eye.farClipPlane=10;eye.enabled=false;
                target=new RenderTexture(size[0],size[1],24,RenderTextureFormat.ARGB32);pixels=new Texture2D(size[0],size[1],TextureFormat.RGB24,false);
                eye.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=eye;canvas.planeDistance=1;
                return;
            }
            var sign=Get<IntroSignGraphic>(app,"introSign");
            bool moving=sign!=null&&sign.enabled;
            // One picture a second, then every frame from the last seconds of the video until the board is open.
            var film=Get<UnityEngine.Video.VideoPlayer>(app,"introVideo");
            bool dense=stage==0&&SessionState.GetString(Flag+".shots","")!=""||SessionState.GetString(Flag+".dense","0")=="1"||moving||stage>=2||film!=null&&film.time>film.length-3;
            if(!dense&&Time.unscaledTimeAsDouble<nextShot)return;
            nextShot=Time.unscaledTimeAsDouble+1;
            Canvas.ForceUpdateCanvases();eye.Render();
            var before=RenderTexture.active;RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();RenderTexture.active=before;
            // Full cover: the middle of every edge region is sign red.
            if(moving&&Red(.5f,.04f)&&Red(.5f,.96f)&&Red(.02f,.2f)&&Red(.98f,.8f))sawRed=true;
            if(shots=="")return;
            Directory.CreateDirectory(shots);
            string tag=stage==0?"load-"+(Time.realtimeSinceStartupAsDouble-opening).ToString("0.00"):moving?"sign-"+(Time.unscaledTimeAsDouble-signStart).ToString("0.00"):"t-"+(Time.unscaledTimeAsDouble-videoStart).ToString("0.00");
            File.WriteAllBytes(Path.Combine(shots,(shot++).ToString("0000")+"-"+tag+".png"),pixels.EncodeToPNG());
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying){if(stage==0&&failure=="")return;Finish();return;}
            if(started==0)started=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-started>110)Fail("timeout at stage "+stage);
            if(failure!=""){EditorApplication.isPlaying=false;return;}
            var app=UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();
            if(app==null)return;
            try
            {
                var view=Get<RectTransform>(app,"introView");
                var video=Get<UnityEngine.Video.VideoPlayer>(app,"introVideo");
                var loading=Get<RectTransform>(app,"loadingView");
                switch(stage)
                {
                    case 0:
                        if(loading!=null)
                        {
                            if(!sawLoading){sawLoading=true;opening=Time.realtimeSinceStartupAsDouble;Log("Loading on frame "+Time.frameCount);}
                            if(view==null&&mode!="novideo")Fail("the intro is not waiting behind Loading");
                            // Two rare cases: this device cannot play the video, or the game data fails once and the player taps Retry.
                            if(mode=="novideo")typeof(MobilePrototype).GetField("introFailed",Any).SetValue(app,true);
                            if(Get<TMPro.TMP_Text>(app,"loadingStatus").gameObject.activeSelf)
                            {
                                if(mode!="retry"||retried){Fail("Loading shows a text: "+Get<TMPro.TMP_Text>(app,"loadingStatus").text);return;}
                                retried=true;Log("failure shown: "+Get<TMPro.TMP_Text>(app,"loadingStatus").text);
                                loading.GetComponentsInChildren<UnityEngine.UI.Button>().Single().onClick.Invoke();return;
                            }
                            var data=Get<LevelCatalog>(app,"catalog");
                            if(mode=="retry"&&!broken&&data!=null){broken=true;data.levels[0]=null;}
                            Shoot(app);return;
                        }
                        if(view==null&&mode=="novideo"&&sawLoading)
                        {
                            if(Get<string>(app,"screen")!="game"||!Get<RectTransform>(app,"board").gameObject.activeInHierarchy)Fail("Level 1 is not open without the video");
                            if((bool)Call(app,"WantsIntro"))Fail("the broken video would be tried again");
                            Log("no video: Loading opens Level 1");stage=9;EditorApplication.isPlaying=false;return;
                        }
                        if(view==null){if(Get<string>(app,"screen")!="loading")Fail("a new player did not get the intro (screen "+Get<string>(app,"screen")+")");return;}
                        if(!sawLoading)Fail("a new player did not see Loading");
                        if(mode=="retry"&&!retried)Fail("the failure was never shown");
                        Shoot(app);
                        if(Get<UnityEngine.UI.RawImage>(app,"introScreen").texture!=video.targetTexture)return; // Still on the first picture.
                        typeof(MobilePrototype).GetField("introFixedStep",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,
                            SessionState.GetString(Flag+".fps","0")=="0"?0f:1f/int.Parse(SessionState.GetString(Flag+".fps","0")));
                        videoStart=signStart=Time.unscaledTimeAsDouble;
                        if(Get<Level>(app,"level").id!=1)Fail("Level 1 is not waiting behind the intro");
                        if(PlayerPrefs.GetInt(IntroPlan.SeenKey,0)!=1)Fail("intro not remembered");
                        // Quitting halfway counts as seen: no progress yet, but the next launch must not play it again.
                        if((bool)Call(app,"WantsIntro"))Fail("the intro would play again after quitting halfway");
                        Log("screen "+Screen.width+"x"+Screen.height+", video "+video.width+"x"+video.height+", "+video.length.ToString("0.00")+" s, running "+(Time.realtimeSinceStartupAsDouble-opening).ToString("0.00")+" s after Loading appeared");
                        stage=1;return;
                    case 1:
                    {
                        Shoot(app);
                        if(view!=null)
                        {
                            sawVideo|=video.time>.5;lastTime=Math.Max(lastTime,video.time);
                            var skip=Get<GameObject>(app,"introSkip");if(skip.activeSelf&&!sawSkip){sawSkip=true;skipShown=video.time;Log("Skip appears at video "+skipShown.ToString("0.00")+" s");}
                            if(mode=="skip"&&!skip.activeSelf&&video.time>3)Call(app,"SkipIntro"); // Android Back too early does nothing.
                            if(mode=="skip"&&skip.activeSelf&&Get<CanvasGroup>(app,"introSkipFade").alpha>=IntroPlan.SkipAlpha)
                                skip.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
                            var sign=Get<IntroSignGraphic>(app,"introSign");
                            if(sawSign&&signFrame!=Time.frameCount){signFrame=Time.frameCount;signFrames++;if(signFrames>1)slowest=Mathf.Max(slowest,Time.unscaledDeltaTime);}
                            if(sign!=null&&sign.enabled&&!sawSign){sawSign=true;signStart=Time.unscaledTimeAsDouble;Log("sign starts at video "+lastTime.ToString("0.00")+" s, "+(signStart-videoStart).ToString("0.00")+" s after it began");}
                            return;
                        }
                        if(!sawVideo||!sawSkip)Fail("video "+sawVideo+", Skip shown "+sawSkip);
                        if(sawSign!=(mode!="reduced"))Fail("sign transition "+sawSign+" in mode "+mode);
                        if(sawSign&&!sawRed)Fail("the SALE sign never covered the screen");
                        if(mode!="skip"&&lastTime<13.5)Fail("video ended early at "+lastTime.ToString("0.00")+" s");
                        if(sawSkip&&skipShown<6.8)Fail("Skip appeared too early: "+skipShown.ToString("0.00")+" s");
                        if(mode=="skip"&&(lastTime<6.8||lastTime>10))Fail("Skip worked at the wrong time: "+lastTime.ToString("0.00")+" s");
                        if(Get<string>(app,"screen")!="game"||Get<RectTransform>(app,"board")==null||!Get<RectTransform>(app,"board").gameObject.activeInHierarchy)Fail("Level 1 is not open");
                        if(sawSign)Log("sign "+signFrames+" pictures, slowest "+(slowest*1000).ToString("0")+" ms");
                        Log("Level 1 open "+(Time.unscaledTimeAsDouble-(sawSign?signStart:videoStart)).ToString("0.00")+" s after the "+(sawSign?"sign":"video")+" started");
                        opened=Time.unscaledTimeAsDouble;nextShot=0;stage=2;return;
                    }
                    case 2:
                    {
                        Shoot(app);
                        if(Time.unscaledTimeAsDouble-opened<.5)return;
                        var state=Get<State>(app,"state");
                        if(state.Turn!=0)Fail("Level 1 did not start at turn 0");
                        Call(app,"TryMove",Get<Level>(app,"level").expectedSolution[0]);
                        stage=3;return;
                    }
                    case 3:
                        if(Get<bool>(app,"busy"))return;
                        if(Get<State>(app,"state").Turn!=1)Fail("the first move was not accepted");
                        if((bool)Call(app,"WantsIntro"))Fail("the intro would play again");
                        Log("first move played, intro will not repeat");
                        stage=9;EditorApplication.isPlaying=false;return;
                }
            }
            catch(Exception e){Fail(e.GetType().Name+": "+(e.InnerException?.Message??e.Message)+"\n"+e.StackTrace);}
        }

        static void Finish()
        {
            EditorApplication.update-=Tick;
            if(PlayerSettings.productName==Product){PlayerPrefs.DeleteAll();PlayerPrefs.Save();}
            PlayerSettings.productName=SessionState.GetString(Flag+".product","unity");
            int pref=SessionState.GetInt(Flag+".pref",-1);
            if(pref<0)EditorPrefs.DeleteKey(MobilePrototype.PlaytestCatalogPref);else EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,pref);
            string why=failure!=""?failure:"stopped at stage "+stage;bool ok=failure==""&&stage==9;
            foreach(var k in new[]{".fps",".dense",".mode",".shots",".size",".product",".failure"})SessionState.EraseString(Flag+k);
            SessionState.EraseInt(Flag+".stage");SessionState.EraseInt(Flag+".pref");SessionState.EraseBool(Flag);
            Debug.Log(ok?"[Intro smoke] PASS":"[Intro smoke] FAIL: "+why);
            if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
        }
    }
}
