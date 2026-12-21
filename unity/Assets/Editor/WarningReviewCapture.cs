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
    [InitializeOnLoad]
    public static class WarningReviewCapture
    {
        const string Flag = "rush.warning.review";
        const int Width = 390, Height = 844, Fps = 30;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly int[] LevelIds = {2,15};
        static readonly int[] MoveCounts = {2,4};
        static MobilePrototype app;
        static Level scenario;
        static Camera renderCamera;
        static RenderTexture target;
        static Texture2D pixels;
        static string output;
        static int levelIndex, moveIndex, frame, lastFrame = -1;
        static double nextCapture, stableAt, started;
        static bool ready, stopping;

        static WarningReviewCapture()
        {
            if (!SessionState.GetBool(Flag,false)) return;
            output = SessionState.GetString(Flag+".output", "");
            stopping = SessionState.GetBool(Flag+".stopping",false);
            frame = SessionState.GetInt(Flag+".frames",0);
            EditorApplication.update += Tick;
        }

        [MenuItem("Supermarket Rush/QA Warning A-B Capture")]
        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args,"-warningReviewOutput");
            string folder = index >= 0 && index+1 < args.Length ? args[index+1] : EditorUtility.OpenFolderPanel("Warning review frames", "", "");
            if (string.IsNullOrEmpty(folder)) return;
            Directory.CreateDirectory(folder);
            SessionState.SetString(Flag+".output",folder);
            SessionState.SetBool(Flag,true);
            SessionState.SetBool(Flag+".stopping",false);
            SessionState.SetInt(Flag+".frames",0);
            // QA project slot keeps the owner's normal PlayerPrefs outside this capture.
            SessionState.SetString(Flag+".product",PlayerSettings.productName);
            PlayerSettings.productName = "SupermarketRush Warning Review";
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            SetGameViewSize();
            EditorApplication.isPlaying = true;
        }

        static void SetGameViewSize()
        {
            try
            {
                var asm=typeof(Editor).Assembly;
                var sizesType=asm.GetType("UnityEditor.GameViewSizes");
                var instance=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance",BindingFlags.Static|BindingFlags.Public).GetValue(null);
                var groupType=asm.GetType("UnityEditor.GameViewSizeGroupType");
                var group=sizesType.GetMethod("GetGroup",Any).Invoke(instance,new[]{Enum.Parse(groupType,"Standalone")});
                var groupClass=group.GetType();
                int count=(int)groupClass.GetMethod("GetBuiltinCount",Any).Invoke(group,null)+(int)groupClass.GetMethod("GetCustomCount",Any).Invoke(group,null);
                var sizeClass=asm.GetType("UnityEditor.GameViewSize");
                var type=asm.GetType("UnityEditor.GameViewSizeType");
                var size=Activator.CreateInstance(sizeClass,Any,null,new object[]{Enum.Parse(type,"FixedResolution"),Width,Height,"Warning Review"},null);
                groupClass.GetMethod("AddCustomSize",Any).Invoke(group,new[]{size});
                var view=EditorWindow.GetWindow(asm.GetType("UnityEditor.GameView"));
                view.GetType().GetProperty("selectedSizeIndex",Any).SetValue(view,count);
                view.Show();
            }
            catch(Exception e){ Debug.LogWarning("Warning QA GameView size: "+e.Message); }
        }

        static T Get<T>(object o,string name) => (T)o.GetType().GetField(name,Any).GetValue(o);
        static void Set(object o,string name,object value) => o.GetType().GetField(name,Any).SetValue(o,value);
        static object Call(object o,string name,params object[] args) => o.GetType().GetMethod(name,Any).Invoke(o,args);

        static void Tick()
        {
            try
            {
                if (!EditorApplication.isPlaying) { if (stopping) Finish(); return; }
                if (started==0) started=EditorApplication.timeSinceStartup;
                if (EditorApplication.timeSinceStartup-started>150) throw new Exception("capture timeout");
                if (app==null) app=UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();
                if (app==null || Get<string>(app,"screen")=="loading") return;
                if (!ready)
                {
                    var canvas=Get<Canvas>(app,"canvas");
                    if (canvas==null) return;
                    renderCamera=new GameObject("Warning Review Camera").AddComponent<Camera>();
                    renderCamera.clearFlags=CameraClearFlags.SolidColor;
                    renderCamera.backgroundColor=Color.black;
                    renderCamera.orthographic=true;
                    renderCamera.nearClipPlane=.01f;
                    renderCamera.farClipPlane=10f;
                    renderCamera.enabled=false;
                    target=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32);
                    pixels=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                    renderCamera.targetTexture=target;
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera=renderCamera;
                    canvas.planeDistance=1f;
                    Application.targetFrameRate=Fps;
                    QualitySettings.vSyncCount=0;
                    Get<FeelSettings>(app,"feel").reducedMotion=false;
                    Set(app,"enableSound",false);
                    ready=true;
                    BeginScenario();
                    return;
                }
                if (lastFrame==Time.frameCount) return;
                lastFrame=Time.frameCount;
                double now=Time.unscaledTimeAsDouble;
                if (now>=nextCapture)
                {
                    Capture();
                    nextCapture+=1.0/Fps;
                    if (now-nextCapture>.15) nextCapture=now;
                }
                if (Get<bool>(app,"busy")){stableAt=0;return;}
                if (stableAt==0) stableAt=now;
                if (now-stableAt<1.45) return;
                if (moveIndex < MoveCounts[levelIndex])
                {
                    var move=scenario.expectedSolution[moveIndex++];
                    Call(app,"TryMove",move);
                    stableAt=0;
                }
                else if (++levelIndex < LevelIds.Length) BeginScenario();
                else StopCapture();
            }
            catch(Exception e)
            {
                Debug.LogError("Warning QA failed: "+e);
                File.WriteAllText(Path.Combine(output,"FAILED.txt"),e.ToString());
                StopCapture();
            }
        }

        static void BeginScenario()
        {
            var catalog=LevelLoader.Load();
            scenario=catalog.levels.Single(l=>l.id==LevelIds[levelIndex]);
            // Build the normal HUD then suppress progress recording during synthetic QA moves.
            Set(app,"debugPlayMode",false);
            Call(app,"ShowAttempt",scenario.id-1,scenario,RuleEngine.Start(scenario),"normal");
            Set(app,"debugPlayMode",true);
            moveIndex=0;
            stableAt=0;
            nextCapture=Time.unscaledTimeAsDouble;
            Debug.Log("Warning QA start L"+scenario.id+" Screen "+Screen.width+"x"+Screen.height);
        }

        static void Capture()
        {
            Canvas.ForceUpdateCanvases();
            renderCamera.Render();
            var previous=RenderTexture.active;
            RenderTexture.active=target;
            pixels.ReadPixels(new Rect(0,0,Width,Height),0,0);
            pixels.Apply();
            RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(output,$"frame-{frame++:00000}.jpg"),pixels.EncodeToJPG(90));
        }

        static void Finish()
        {
            EditorApplication.update-=Tick;
            SessionState.SetBool(Flag,false);
            PlayerSettings.productName=SessionState.GetString(Flag+".product","unity");
            if(!File.Exists(Path.Combine(output,"FAILED.txt"))) File.WriteAllText(Path.Combine(output,"DONE.txt"),$"{frame} frames");
            if(Environment.GetCommandLineArgs().Contains("-warningReviewOutput")) EditorApplication.Exit(File.Exists(Path.Combine(output,"FAILED.txt"))?1:0);
        }

        static void StopCapture()
        {
            stopping=true;
            SessionState.SetInt(Flag+".frames",frame);
            SessionState.SetBool(Flag+".stopping",true);
            EditorApplication.isPlaying=false;
        }
    }
}
