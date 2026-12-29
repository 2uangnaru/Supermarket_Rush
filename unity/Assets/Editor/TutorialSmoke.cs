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
    // Play Mode smoke of the first-time lessons, runnable in batchmode with a graphics device (no -nographics, no -quit):
    //   Unity -batchmode -projectPath <unity> -executeMethod SupermarketRush.EditorTools.TutorialSmoke.Run
    //         [-tutShots <folder>] [-tutSize 390x844] [-tutReduced] [-tutReplay] -logFile <log>
    // -tutReplay only checks the menu "Replay Tutorial": a player with progress lands on the SALE lesson and keeps that progress.
    // A new player gets the lesson on Level 1, on the first Rival level and on the first FLASH SALE level, follows the hand to a win and never sees them again.
    // Runs under its own product name, so the developer's saved progress is never read or written.
    [InitializeOnLoad]
    public static class TutorialSmoke
    {
        const string Flag="rush.smoke.tutorial",ProductBase="SupermarketRush Tutorial Smoke";
        // One save per editor process, so two runs side by side never touch each other.
        static string Product=>ProductBase+" "+System.Diagnostics.Process.GetCurrentProcess().Id;
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static int stage{get=>SessionState.GetInt(Flag+".stage",0);set=>SessionState.SetInt(Flag+".stage",value);}
        static string failure{get=>SessionState.GetString(Flag+".failure","");set=>SessionState.SetString(Flag+".failure",value);}
        static double started,at;static Camera eye;static RenderTexture target;static Texture2D pixels;static int shot,saleIndex,rivalIndex;

        static TutorialSmoke()
        {
            if(!SessionState.GetBool(Flag,false))return;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=(msg,_,type)=>{if((type==LogType.Exception||type==LogType.Error)&&failure=="")failure=msg;};
        }

        [MenuItem("Supermarket Rush/Run Play Mode Smoke (tutorial)")]
        public static void Run()
        {
            var args=Environment.GetCommandLineArgs();
            string Arg(string name,string fallback){int i=Array.IndexOf(args,name);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
            SessionState.SetString(Flag+".shots",Arg("-tutShots",""));SessionState.SetString(Flag+".size",Arg("-tutSize","390x844"));
            SessionState.SetString(Flag+".product",PlayerSettings.productName);PlayerSettings.productName=Product;
            SessionState.SetInt(Flag+".pref",EditorPrefs.GetInt(MobilePrototype.PlaytestCatalogPref,-1));
            EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.Production);
            EditorPrefs.DeleteKey(MobilePrototype.TutorialReplayPref);
            PlayerPrefs.DeleteAll();PlayerPrefs.SetInt(IntroPlan.SeenKey,1);PlayerPrefs.SetInt("rush.motion.v1",args.Contains("-tutReduced")?1:0);PlayerPrefs.Save();
            stage=0;failure="";SessionState.SetBool(Flag,true);
            if(args.Contains("-tutReplay"))
            {
                PlayerPrefs.SetInt("rush.progress.v1.production",9);PlayerPrefs.SetInt(TutorialPlan.SaleSeenKey,1);PlayerPrefs.Save();
                EditorPrefs.SetInt(MobilePrototype.TutorialReplayPref,2);stage=20;
            }
            var size=Size;
            try{PlayModeWindow.SetCustomRenderingResolution((uint)size[0],(uint)size[1],"Tutorial smoke");}catch(Exception e){Debug.LogWarning("Tutorial smoke view size: "+e.Message);}
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
        }

        static int[] Size=>SessionState.GetString(Flag+".size","390x844").Split('x').Select(int.Parse).ToArray();
        static T Get<T>(object o,string name)=>(T)o.GetType().GetField(name,Any).GetValue(o);
        static object Call(object o,string name,params object[] a)=>o.GetType().GetMethod(name,Any).Invoke(o,a);
        static void Fail(string m){if(failure=="")failure=m;}
        static void Log(string m)=>Debug.Log("[Tutorial smoke] "+m);
        static string Step(MobilePrototype app)=>Get<object>(app,"lessonStep").ToString();
        static bool Shown(MobilePrototype app)=>Get<bool>(app,"lessonReady")&&Get<CanvasGroup>(app,"lessonGroup")!=null&&Get<CanvasGroup>(app,"lessonGroup").alpha>=1;
        static float Age(MobilePrototype app)=>Get<float>(app,"lessonShown");
        static string Words(MobilePrototype app)=>System.Text.RegularExpressions.Regex.Replace(Get<TMPro.TMP_Text>(app,"lessonText").text,"<[^>]*>","");

        static void Shoot(MobilePrototype app,string name)
        {
            string folder=SessionState.GetString(Flag+".shots","");
            Canvas.ForceUpdateCanvases();eye.Render();
            var before=RenderTexture.active;RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();RenderTexture.active=before;
            if(folder=="")return;
            Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,(shot++).ToString("00")+"-"+name+".png"),pixels.EncodeToPNG());
        }
        static float Light(MobilePrototype app,int cell,bool item=false)
        {
            // The top left corner of the tile itself, away from the item on it, or the middle of the item.
            var tile=Get<System.Collections.Generic.List<UnityEngine.UI.Image>>(app,"tileImages")[cell].rectTransform;
            var p=eye.WorldToScreenPoint(tile.TransformPoint(item?Vector3.zero:new Vector3(tile.rect.width*-.36f,tile.rect.height*.36f,0)));
            float sum=0;int n=0,r=Mathf.Max(2,target.width/130);
            for(int y=-r;y<=r;y+=2)for(int x=-r;x<=r;x+=2){var c=pixels.GetPixel((int)p.x+x,(int)p.y+y);sum+=c.r+c.g+c.b;n++;}
            return sum/(3*n);
        }
        static Move Pointed(MobilePrototype app)
        {
            int a=Get<int>(app,"handFrom"),b=Get<int>(app,"handTo"),w=Get<Level>(app,"level").columns;
            if(a<0)return null;
            return new Move(a/w+1,a%w+1,b/w+1,b%w+1);
        }
        static void Play(MobilePrototype app)
        {
            var move=Pointed(app);if(move==null){Fail("no hand to follow");return;}
            Log(Step(app)+": \""+Words(app)+"\", hand "+move.r1+","+move.c1+" -> "+move.r2+","+move.c2);
            Call(app,"TryMove",move);at=Time.unscaledTimeAsDouble;
            if(!Get<bool>(app,"busy"))Fail("the move under the hand was refused");
        }
        static void Open(MobilePrototype app,int index)
        {
            var field=typeof(MobilePrototype).GetField("progress",Any);var all=Get<LevelCatalog>(app,"catalog").levels;
            field.SetValue(app,new ProgressFlow(all.Length,index));
            Call(app,"Load",index,"normal");at=Time.unscaledTimeAsDouble;
        }
        static bool Seen(string key)=>PlayerPrefs.GetInt(key,0)==1;

        static void Tick()
        {
            if(!EditorApplication.isPlaying){if(stage==0&&failure=="")return;Finish();return;}
            if(started==0)started=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-started>130)Fail("timeout at stage "+stage);
            if(failure!=""){EditorApplication.isPlaying=false;return;}
            var app=UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();if(app==null)return;
            try
            {
                double waited=Time.unscaledTimeAsDouble-at;
                switch(stage)
                {
                    case 0:
                    {
                        if(Get<string>(app,"screen")!="map"||Get<RectTransform>(app,"loadingView")!=null)return;
                        var size=Size;var canvas=Get<Canvas>(app,"canvas");
                        eye=new GameObject("Tutorial Smoke Camera").AddComponent<Camera>();eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;
                        eye.orthographic=true;eye.nearClipPlane=.01f;eye.farClipPlane=10;eye.enabled=false;
                        target=new RenderTexture(size[0],size[1],24,RenderTextureFormat.ARGB32);pixels=new Texture2D(size[0],size[1],TextureFormat.RGB24,false);
                        eye.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=eye;canvas.planeDistance=1;
                        saleIndex=TutorialPlan.First(Get<LevelCatalog>(app,"catalog").levels,RuleEngine.HasSale);rivalIndex=TutorialPlan.First(Get<LevelCatalog>(app,"catalog").levels,TutorialPlan.HasRival);
                        Open(app,0);stage=1;return;
                    }
                    case 1: // "Collect 3 tomatoes!"
                        if(!Shown(app)||Age(app)<.6f)return;
                        if(Step(app)!="Goal")Fail("Level 1 starts with "+Step(app));
                        Shoot(app,"level1-goal");
                        var board=Get<State>(app,"state").Board;char wanted=Get<Level>(app,"level").goals[0].item[0];
                        if(Light(app,board.IndexOf(wanted))<Light(app,Enumerable.Range(0,board.Length).First(i=>board[i]!=wanted))+.12f)Fail("the dimmed screen does not single out the wanted items");
                        if(Get<CanvasGroup>(app,"lessonGroup").blocksRaycasts)Fail("the lesson blocks touches");
                        stage=2;return;
                    case 2: // Settings opens over the lesson and closes back into it.
                        Call(app,"ShowSettings","game");stage=3;at=Time.unscaledTimeAsDouble;return;
                    case 3:
                        if(waited<.3)return;
                        if(Get<CanvasGroup>(app,"lessonGroup").alpha>0)Fail("the lesson shows over Settings");
                        Call(app,"BackFromSettings");stage=4;at=Time.unscaledTimeAsDouble;return;
                    case 4:
                        if(waited<.5||!Shown(app)||Step(app)!="Swipe"||Age(app)<.55f)return;
                        Shoot(app,"level1-swipe");Play(app);stage=5;return;
                    case 5:
                        if(waited<.1&&Get<CanvasGroup>(app,"lessonGroup").alpha>=1)return;
                        if(Get<bool>(app,"busy"))return;
                        if(Get<State>(app,"state").Outcome!=Outcome.Win)Fail("following the hand did not finish Level 1");
                        if(waited<1.5)return;
                        if(!Seen(TutorialPlan.BasicsSeenKey)&&Get<State>(app,"state").Outcome!=Outcome.Win)Fail("Level 1 lesson not remembered");
                        Open(app,0);if(Seen(TutorialPlan.BasicsSeenKey)&&Get<TutorialLesson>(app,"lesson")!=TutorialLesson.None)Fail("the Level 1 lesson came back");
                        for(int i=1;i<saleIndex;i++)if(i!=rivalIndex){Open(app,i);if(Get<TutorialLesson>(app,"lesson")!=TutorialLesson.None)Fail("a lesson on Level "+(i+1));}
                        Open(app,rivalIndex);stage=30;return;
                    case 6: // "You need 9 eggs. The shelf has only 8!"
                        if(!Shown(app)||Age(app)<.6f)return;
                        if(Step(app)!="Need")Fail("the SALE level starts with "+Step(app));
                        Log("\""+Words(app)+"\"");Shoot(app,"sale-need");stage=7;return;
                    case 7:
                        if(Get<State>(app,"state").NextSaleWave>0){if(Get<bool>(app,"busy")||!Shown(app)||Age(app)<.6f)return;
                            if(Step(app)!="Finish"||!Seen(TutorialPlan.SaleSeenKey))Fail("after the SALE: "+Step(app)+", remembered "+Seen(TutorialPlan.SaleSeenKey));
                            Log("\""+Words(app)+"\"");Shoot(app,"sale-finish");stage=8;at=Time.unscaledTimeAsDouble;return;}
                        if(Get<bool>(app,"busy")||!Shown(app)||Step(app)!="Charge"||Age(app)<.55f)return;
                        Shoot(app,"sale-charge");Play(app);return;
                    case 8: // The hand returns only when the player waits; following it always wins.
                        if(Get<bool>(app,"busy"))return;
                        if(Get<State>(app,"state").Outcome!=Outcome.Playing){stage=9;return;}
                        if(waited>12)Fail("no idle hint");
                        if(!Shown(app)||Step(app)!="Idle"||Age(app)<.55f)return;
                        if(waited<TutorialPlan.IdleHint)Fail("the idle hint came too early");
                        Shoot(app,"sale-idle");Play(app);return;
                    case 30: // The first move is the player's own: nothing on the screen yet.
                        if(waited<1.2)return;
                        if(Get<TutorialLesson>(app,"lesson")!=TutorialLesson.Rival||Get<CanvasGroup>(app,"lessonGroup").alpha>0)Fail("Level 2 does not start quietly");
                        Shoot(app,"rival-start");
                        Call(app,"TryMove",TutorialPlan.Suggest(Get<Level>(app,"level"),Get<State>(app,"state"),false).First(r=>r!=null).First());stage=31;return;
                    case 31: // "I'm taking everything in this zone!"
                    {
                        if(Get<bool>(app,"busy")||!Shown(app)||Age(app)<.6f)return;
                        if(Step(app)!="Danger")Fail("the red zone starts with "+Step(app));
                        Log("\""+Words(app)+"\"");Shoot(app,"rival-danger");
                        var now=Get<State>(app,"state");var lvl=Get<Level>(app,"level");var zone=RuleEngine.Zone(lvl,now,RuleEngine.Warnings(lvl,now)[0]);
                        // The zone paints its own dark tiles, so compare the same product inside and outside it.
                        int inside=zone.First(i=>now.Board[i]!='.'&&Enumerable.Range(0,now.Board.Length).Any(j=>now.Board[j]==now.Board[i]&&!zone.Contains(j)));
                        int outside=Enumerable.Range(0,now.Board.Length).First(j=>now.Board[j]==now.Board[inside]&&!zone.Contains(j));
                        if(Light(app,inside,true)<Light(app,outside,true)*1.4f)Fail("the dimmed screen does not single out the red zone: "+Light(app,inside,true)+" against "+Light(app,outside,true));
                        var countdownRoot=Get<RectTransform>(app,"rivalCountdownRoot");
                        if(countdownRoot!=null&&countdownRoot.gameObject.activeSelf)
                        {
                            var card=Get<RectTransform>(app,"lessonCard");var pill=Get<UnityEngine.UI.Image>(app,"warningBackdrop").rectTransform;var a=new Vector3[4];var b=new Vector3[4];card.GetWorldCorners(a);pill.GetWorldCorners(b);
                            // The card picture has a 28 px shadow margin.
                            if(a[0].y+27*card.lossyScale.y<b[1].y)Fail("the card covers the countdown");
                        }
                        stage=32;return;
                    }
                    case 32: // "1 move left! Grab what you need first!"
                        if(!Shown(app)||Step(app)!="Rescue"||Age(app)<.55f)return;
                        if(Seen(TutorialPlan.RivalSeenKey))Fail("remembered before the Rival came");
                        Shoot(app,"rival-rescue");Play(app);stage=33;return;
                    case 33: // "She took 3 items! Now finish your list."
                        if(Get<bool>(app,"busy")||!Shown(app)||Age(app)<.6f)return;
                        if(Step(app)!="Taken"||!Seen(TutorialPlan.RivalSeenKey))Fail("after the Rival: "+Step(app)+", remembered "+Seen(TutorialPlan.RivalSeenKey));
                        if(!Words(app).Contains(Get<State>(app,"state").Stolen+" item"))Fail("wrong count: "+Words(app));
                        Log("\""+Words(app)+"\"");Shoot(app,"rival-taken");stage=34;return;
                    case 34:
                        if(Get<bool>(app,"busy"))return;
                        if(Get<State>(app,"state").Outcome!=Outcome.Playing)
                        {
                            if(Get<State>(app,"state").Outcome!=Outcome.Win)Fail("following the hand lost Level 2");
                            if(waited<1.5)return;
                            Open(app,rivalIndex);if(Get<TutorialLesson>(app,"lesson")!=TutorialLesson.None)Fail("the Rival lesson came back");
                            Open(app,saleIndex);stage=6;return;
                        }
                        if(!Shown(app)||Step(app)!="Idle"||Age(app)<.55f)return;
                        Shoot(app,"rival-idle");Play(app);return;
                    case 20:
                        if(Get<RectTransform>(app,"loadingView")!=null||!Shown(app)||Age(app)<.4f)return;
                        if(Get<int>(app,"levelIndex")!=3||Get<TutorialLesson>(app,"lesson")!=TutorialLesson.Sale)Fail("the replay did not open the SALE lesson");
                        if(Get<ProgressFlow>(app,"progress").Cleared!=9)Fail("the replay changed the progress to "+Get<ProgressFlow>(app,"progress").Cleared);
                        Log("replay: \""+Words(app)+"\"");stage=10;EditorApplication.isPlaying=false;return;
                    case 9:
                        if(Get<State>(app,"state").Outcome!=Outcome.Win)Fail("following the hand lost the SALE level");
                        Open(app,saleIndex);if(Get<TutorialLesson>(app,"lesson")!=TutorialLesson.None)Fail("the SALE lesson came back");
                        stage=10;EditorApplication.isPlaying=false;return;
                }
            }
            catch(Exception e){Fail(e.GetType().Name+": "+(e.InnerException?.ToString()??e.ToString()));}
        }

        static void Finish()
        {
            EditorApplication.update-=Tick;
            if(PlayerSettings.productName==Product){PlayerPrefs.DeleteAll();PlayerPrefs.Save();}
            PlayerSettings.productName=SessionState.GetString(Flag+".product","unity");
            int pref=SessionState.GetInt(Flag+".pref",-1);
            if(pref<0)EditorPrefs.DeleteKey(MobilePrototype.PlaytestCatalogPref);else EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,pref);
            string why=failure!=""?failure:"stopped at stage "+stage;bool ok=failure==""&&stage==10;
            foreach(var k in new[]{".shots",".size",".product",".failure"})SessionState.EraseString(Flag+k);
            SessionState.EraseInt(Flag+".stage");SessionState.EraseInt(Flag+".pref");SessionState.EraseBool(Flag);
            Debug.Log(ok?"[Tutorial smoke] PASS":"[Tutorial smoke] FAIL: "+why);
            if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
        }
    }
}
