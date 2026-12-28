using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Core.EndlessRush;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;

namespace SupermarketRush.EditorTools
{
    // Endless Rush played for real in Play Mode: the production engine behind the production UI, driven only by touches that go
    // through the EventSystem, so anything that covers a cell or a button fails the run. Batchmode with a graphics device:
    //   Unity -batchmode -projectPath <unity> -executeMethod SupermarketRush.EditorTools.EndlessRushPlaySmoke.Run
    //         [-erPart first|story|screens] [-erShots <folder>] -logFile <log>         (no -nographics, no -quit)
    // Without -erPart everything runs, about four minutes. The parts are independent, so copies of the project can run them side by side:
    // "first" is a new player and a restart of the game, "story" a run with every rare situation, "screens" cascades, sizes and the campaign.
    // Runs under its own product name, so the developer's saved progress and record are never read or written.
    [InitializeOnLoad]
    public static class EndlessRushPlaySmoke
    {
        const string Flag="rush.smoke.endless",ProductBase="SupermarketRush Endless Smoke";
        const string BestKey="rush.endless.best.v1",TutorialKey="rush.endless.tutorial.v1",SaleTutorialKey="rush.endless.sale-tutorial.v1",JourneyKey="rush.progress.v1.production";
        const int Cleared=12;
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static string Product=>ProductBase+" "+System.Diagnostics.Process.GetCurrentProcess().Id;
        static int session{get=>SessionState.GetInt(Flag+".session",0);set=>SessionState.SetInt(Flag+".session",value);}
        static string failure{get=>SessionState.GetString(Flag+".failure","");set=>SessionState.SetString(Flag+".failure",value);}
        static int savedBest{get=>SessionState.GetInt(Flag+".best",0);set=>SessionState.SetInt(Flag+".best",value);}
        static string Part=>SessionState.GetString(Flag+".part","all");
        static MobilePrototype app;static bool begun,done;static double started;
        static Camera eye;static RenderTexture target;static Texture2D pixels;static int shots;
        static Watched live;static readonly List<float> busyFrames=new List<float>(),locks=new List<float>();

        // The registered engine, unchanged; it only remembers the last move so the screen can be compared with it.
        sealed class Watched:IEndlessRushSession
        {
            readonly IEndlessRushSession engine;public EndlessMove Last;public int Asked;
            public Watched(IEndlessRushSession engine){this.engine=engine;}
            public EndlessSnapshot Current=>engine.Current;
            public EndlessMove TrySwap(int from,int to){Asked++;return Last=engine.TrySwap(from,to);}
        }

        static EndlessRushPlaySmoke()
        {
            if(!SessionState.GetBool(Flag,false))return;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=(message,stack,type)=>{if(type!=LogType.Log&&type!=LogType.Warning)Fail(message+"\n"+stack);};
        }

        [MenuItem("Supermarket Rush/Endless Rush/Run Play Mode Smoke (real engine)")]
        public static void Run()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-erShots");
            SessionState.SetString(Flag+".shots",at>=0&&at+1<args.Length?args[at+1]:"");
            at=Array.IndexOf(args,"-erPart");SessionState.SetString(Flag+".part",at>=0&&at+1<args.Length?args[at+1]:"all");
            SessionState.SetString(Flag+".product",PlayerSettings.productName);PlayerSettings.productName=Product;
            SessionState.SetInt(Flag+".pref",EditorPrefs.GetInt(MobilePrototype.PlaytestCatalogPref,-1));
            EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.Production);
            PlayerPrefs.DeleteAll();PlayerPrefs.SetInt(IntroPlan.SeenKey,1);PlayerPrefs.SetInt(JourneyKey,Cleared);PlayerPrefs.Save();
            if(Part=="story"||Part=="screens"){PlayerPrefs.SetInt(TutorialKey,1);PlayerPrefs.SetInt(SaleTutorialKey,1);PlayerPrefs.Save();}
            failure="";savedBest=0;session=1;SessionState.SetBool(Flag,true);
            try{PlayModeWindow.SetCustomRenderingResolution(390,844,"Endless Rush smoke");}catch(Exception e){Debug.LogWarning("Endless smoke view size: "+e.Message);}
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying)
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode||!begun&&failure=="")return;
                if(failure==""&&done&&session==2){begun=done=false;EditorApplication.isPlaying=true;return;}
                Finish();return;
            }
            if(started==0)started=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-started>420)Fail("timeout");
            if(failure!=""||done){begun=true;EditorApplication.isPlaying=false;return;}
            if(app==null)app=UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();
            if(app==null)return;
            Set("appFocused",true);
            if(begun)return;
            begun=true;app.StartCoroutine(session==1?FirstSession():SecondSession());
        }

        // ---- helpers ----
        static FieldInfo Field(object o,string name)=>o.GetType().GetField(name,Any)??throw new MissingFieldException(name);
        static T Get<T>(object o,string name)=>(T)Field(o,name).GetValue(o);
        static T Get<T>(string name)=>Get<T>(app,name);
        static void Set(string name,object value)=>Field(app,name).SetValue(app,value);
        static object Call(string name,params object[] a)=>typeof(MobilePrototype).GetMethod(name,Any).Invoke(app,a);
        static void Fail(string m){if(failure=="")failure=m;}
        static void Need(bool ok,string m){if(!ok){Fail(m);throw new InvalidOperationException("[Endless smoke] "+m);}}
        static void Log(string m)=>Debug.Log("[Endless smoke] "+m);
        static string Screen=>Get<string>("screen");
        static string Modal=>Get<string>("erModalKind");
        static bool Busy=>Get<bool>("erBusy");
        static RectTransform Node(string name)
            =>Get<Canvas>("canvas").GetComponentsInChildren<RectTransform>(false).LastOrDefault(r=>r.name==name);
        static string Words(string name)=>Node(name)?.GetComponent<TMP_Text>()?.text;
        static int Objects=>UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;

        static void View(int w,int h)
        {
            try{PlayModeWindow.SetCustomRenderingResolution((uint)w,(uint)h,"Endless Rush smoke");}catch(Exception){}
            if(eye==null)
            {
                eye=new GameObject("Endless Smoke Camera").AddComponent<Camera>();eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;
                eye.orthographic=true;eye.nearClipPlane=.01f;eye.farClipPlane=10;eye.enabled=false;
            }
            target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);pixels=new Texture2D(w,h,TextureFormat.RGB24,false);eye.targetTexture=target;
            var canvas=Get<Canvas>("canvas");canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=eye;canvas.planeDistance=1;
            Canvas.ForceUpdateCanvases();
        }
        static void Shoot(string name)
        {
            string folder=SessionState.GetString(Flag+".shots","");if(folder=="")return;
            Canvas.ForceUpdateCanvases();eye.Render();
            var before=RenderTexture.active;RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();RenderTexture.active=before;
            Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,$"{session}{shots++:000}-{name}.png"),pixels.EncodeToPNG());
        }
        static IEnumerator Wait(float seconds){for(float t=0;t<seconds;t+=Time.unscaledDeltaTime)yield return null;}
        static IEnumerator Until(Func<bool> ready,string what)
        {
            for(float t=0;!ready();t+=Time.unscaledDeltaTime){Need(t<20,"waited too long for "+what);yield return null;}
        }

        // One finger, through the same raycasts and handlers as a real touch.
        static GameObject Touch(Vector2 down,Vector2 up)
        {
            var events=EventSystem.current;var hits=new List<RaycastResult>();
            var e=new PointerEventData(events){pointerId=0,button=PointerEventData.InputButton.Left,position=down,pressPosition=down};
            events.RaycastAll(e,hits);if(hits.Count==0)return null;
            e.pointerPressRaycast=e.pointerCurrentRaycast=hits[0];
            var pressed=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerDownHandler)??ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            e.position=up;
            if(pressed!=null)
            {
                ExecuteEvents.Execute(pressed,e,ExecuteEvents.pointerUpHandler);
                if((up-down).magnitude<10)ExecuteEvents.Execute(pressed,e,ExecuteEvents.pointerClickHandler);
            }
            return hits[0].gameObject;
        }
        static Vector2 At(RectTransform r)=>eye.WorldToScreenPoint(r.TransformPoint(r.rect.center));
        static void Tap(string name)
        {
            var r=Node(name);Need(r!=null,name+" is not on the screen "+Screen+"/"+Modal);
            Canvas.ForceUpdateCanvases();var hit=Touch(At(r),At(r));
            Need(hit!=null&&hit.transform.IsChildOf(r),name+" is covered by "+(hit==null?"nothing":hit.name));
        }
        static RectTransform Cell(int i)=>Get<RectTransform>("erGrid").Find($"ER_CELL_R{i/7+1:00}_C{i%7+1:00}") as RectTransform;
        static void Swipe(int from,int to)
        {
            Vector2 a=At(Cell(from)),b=At(Cell(to));var hit=Touch(a,Vector2.Lerp(a,b,.8f));
            Need(hit!=null&&hit.name=="ER_BOARD_INPUT","cell "+from+" is covered by "+(hit==null?"nothing":hit.name));
        }
        static void TapPair(int from,int to){Touch(At(Cell(from)),At(Cell(from)));Need(Get<int>("erSelected")==from,"tap did not select "+from);Touch(At(Cell(to)),At(Cell(to)));}

        // A cautious player: empties threatened cells first, then keeps the board alive, then likes cascades.
        static EndlessMotion Choose(EndlessSnapshot s)
        {
            var board=s.Board.ToArray();EndlessMotion best=default;int top=int.MinValue;
            foreach(var m in EndlessRushRules.ValidMoves(board))
            {
                var b=EndlessRushRules.Swapped(board,m.From,m.To);int waves=0;int[] hit;
                while((hit=EndlessRushRules.Matches(b)).Length>0){waves++;foreach(int i in hit)b[i]=EndlessSnapshot.Empty;b=EndlessRushRules.Gravity(b);}
                int rank=-1000*s.RaidCells.Count(i=>b[i]!=EndlessSnapshot.Empty)+10*EndlessRushRules.ValidMoves(b).Length+8*waves;
                if(rank>top){top=rank;best=m;}
            }
            return best;
        }
        struct Story{public int Seed,Turns,Score;public bool RaidAndSale,Rescued,AllSaved;}
        static bool Rescue(EndlessMove m)
        {
            for(int i=1;i<m.Frames.Count;i++)
                if(m.Frames[i].Kind==EndlessFrameKind.Sale&&EndlessRushRules.ValidMoves(m.Frames[i-1].After.Board.ToArray()).Length==0&&!m.Final.IsOver)return true;
            return false;
        }
        static bool Both(EndlessMove m)=>m.Frames.Any(f=>f.Kind==EndlessFrameKind.Raid&&f.Cells.Count>0)&&m.Frames.Any(f=>f.Kind==EndlessFrameKind.Sale);
        static bool Saved(EndlessMove m)=>m.Frames.Any(f=>f.Kind==EndlessFrameKind.Raid&&f.Cells.Count==0);
        // Looks for a seed whose ordinary run, with the shipped tuning, contains all the rare situations.
        static Story Search()
        {
            Story pick=default;int best=-1;var clock=System.Diagnostics.Stopwatch.StartNew();
            for(int seed=1;clock.Elapsed.TotalSeconds<25;seed++)
            {
                var s=new EndlessRushSession(seed,0);var story=new Story{Seed=seed};
                while(!s.Current.IsOver&&s.Current.Turn<70)
                {
                    var c=Choose(s.Current);var m=s.TrySwap(c.From,c.To);
                    story.RaidAndSale|=Both(m);story.Rescued|=Rescue(m);story.AllSaved|=Saved(m);
                }
                if(!s.Current.IsOver)continue;
                story.Turns=s.Current.Turn;story.Score=s.Current.Score;
                int value=(story.RaidAndSale?1:0)+(story.Rescued?1:0)+(story.AllSaved?1:0);
                if(value>best||value==best&&story.Turns<pick.Turns){best=value;pick=story;}
                if(best==3&&clock.Elapsed.TotalSeconds>8)break;
            }
            return pick;
        }

        static void CheckBoard(string where)
        {
            var s=live.Current;Need(ReferenceEquals(Get<EndlessSnapshot>("erDisplayed"),s),where+": the screen is not on the settled board");
            var cells=(IList)Field(app,"erCells").GetValue(app);
            for(int i=0;i<49;i++)
            {
                var c=cells[i];var product=Get<Image>(c,"Product");bool empty=s.Board[i]==EndlessSnapshot.Empty;
                Need(product.enabled==!empty,where+": item visibility at "+i);
                Need(empty||product.sprite==VisualSlot.Find((string)typeof(MobilePrototype).GetMethod("ERItem",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{s.Board[i]})),where+": wrong item at "+i);
                Need(product.rectTransform.anchoredPosition==Vector2.zero&&product.rectTransform.localScale==Vector3.one,where+": item out of its cell at "+i);
                Need(Get<Image>(c,"Stamp").enabled==empty,where+": SOLD OUT stamp at "+i);
                int warn=s.RaidCells.Contains(i)?s.RaidMovesLeft:0;
                Need(Get<Image>(c,"Badge").enabled==warn>0,where+": warning at "+i);
                Need(warn==0||Get<TMP_Text>(c,"Countdown").text==warn.ToString(),where+": countdown at "+i);
            }
            Need(Get<TMP_Text>("erCharge").text==$"{s.SaleCharge}/{s.SaleThreshold}",where+": charge reads "+Get<TMP_Text>("erCharge").text);
        }

        // Plays one move on the screen and compares every settled piece of it with the engine.
        static IEnumerator Move(EndlessMotion m,bool tap,HashSet<string> banners=null,string film=null,float every=.05f)
        {
            int turn=live.Current.Turn,asked=live.Asked,shown=Get<int>("erScoreShown");
            if(tap)TapPair(m.From,m.To);else Swipe(m.From,m.To);
            Need(live.Asked==asked+1&&live.Last.Accepted&&live.Current.Turn==turn+1,"turn "+turn+": the touch did not play the move");
            Need(PlayerPrefs.GetInt(BestKey,0)>=live.Current.Score,"the record is saved only after the animation");
            var frames=live.Last.Frames;int reached=-1;float clock=0,next=0;
            while(Busy)
            {
                Need(clock<20,"turn "+turn+": animation never ended");
                var now=Get<EndlessSnapshot>("erDisplayed");
                for(int k=Math.Max(reached,0);k<frames.Count;k++)if(ReferenceEquals(frames[k].After,now)){reached=k;break;}
                Need(reached<0||ReferenceEquals(frames[reached].After,now),"turn "+turn+": a frame shown out of order");
                int score=Get<int>("erScoreShown");Need(score>=shown&&score<=live.Current.Score,"turn "+turn+": count-up left its range");shown=score;
                var banner=Get<TMP_Text>("erFeedback");if(banners!=null&&banner.gameObject.activeSelf&&Get<float>("erBannerElapsed")<=clock+.001f)banners.Add(banner.text); // not one still fading from the move before
                if(film!=null&&clock>=next){Shoot(film);next+=every;}
                yield return null;clock+=Time.unscaledDeltaTime;
                if(film==null)busyFrames.Add(Time.unscaledDeltaTime);
            }
            if(film==null)locks.Add(clock);
            if(Modal=="")CheckBoard("turn "+(turn+1));
        }
        static IEnumerator CloseLesson(string expected,string button,string key)
        {
            Need(Modal==expected,"expected "+expected+", got '"+Modal+"'");yield return null;Tap(button);yield return null;
            Need(Modal=="","the popup did not close");Need(PlayerPrefs.GetInt(key,0)==1,expected+" is not remembered");
        }

        // ---- first session: a new player of the mode ----
        static IEnumerator FirstSession()
        {
            yield return Until(()=>Screen=="map"&&Get<RectTransform>("loadingView")==null,"the map");
            Need(EndlessRushProvider.IsReady,"no engine registered at startup");
            var factory=EndlessRushProvider.Create;Func<int,int,IEndlessRushSession> real=(seed,best)=>live=new Watched(factory(seed,best));
            EndlessRushProvider.Create=real;
            View(390,844);yield return Wait(.3f);
            if(Part=="all"||Part=="first")yield return NewPlayer();
            EndlessRushProvider.Create=real;if(Part=="all"||Part=="story")yield return Situations(factory,real);
            if(Part=="all"||Part=="screens")yield return Screens(factory);
            savedBest=4321;PlayerPrefs.SetInt(BestKey,savedBest);PlayerPrefs.Save();
            var held=locks.OrderBy(x=>x).ToArray();
            Log($"input locked per move: median {held[held.Length/2]:0.00}s, longest {held.Last():0.00}s over {held.Length} moves");
            session=Part=="all"||Part=="first"?2:3;done=true;
        }
        static IEnumerator NewPlayer()
        {
            // Navigation and the lock.
            foreach(string tab in new[]{"ER_NAV_MAP_SHOP","MAP_PLAY","ER_NAV_MAP_CHALLENGE"})Need(Node(tab)!=null,"map tab "+tab+" missing");
            Shoot("map");
            Set("endlessDeveloperUnlock",false);var journey=Get<ProgressFlow>("progress");
            Set("progress",new ProgressFlow(journey.Total,3));Tap("ER_NAV_MAP_CHALLENGE");yield return Wait(.2f);
            Need(Screen=="endless-lobby","Challenge did not open the lobby");
            Need(Get<RectTransform>("erBackdrop").name=="ER_LOBBY_BG_01"&&Node("ER_LOBBY_TITLE_PLATE")!=null&&Node("ER_LOBBY_REGISTER")==null,"lobby reference art and no duplicate empty register");Shoot("lobby-locked");
            Log("locked lobby button: "+Words("ER_LOBBY_PLAY_TEXT"));
            Need(!Node("ER_LOBBY_PLAY").GetComponent<Button>().interactable,"a locked mode can be entered: "+Words("ER_LOBBY_PLAY_TEXT"));
            Set("progress",journey);Call("ShowEndlessLobby");yield return Wait(.2f);
            foreach(string tab in new[]{"ER_NAV_SHOP","ER_NAV_PLAY","ER_NAV_CHALLENGE"})Need(Node(tab)!=null,"lobby tab "+tab+" missing");
            Need(Words("ER_LOBBY_PLAY_TEXT")=="PLAY"&&Words("ER_LOBBY_BEST_VAL")=="0","lobby of a new player");Shoot("lobby");

            // Run 1: any seed, first lessons, wrong swaps, hurried fingers, the app in the background.
            Tap("ER_LOBBY_PLAY");yield return Wait(.2f);
            Need(Screen=="endless-game"&&!Get<bool>("erPreview"),"PLAY did not open the real game");Shoot("tutorial");
            Call("NavigateBack");yield return null;Need(Modal=="","Back did not close the lesson");
            Need(PlayerPrefs.GetInt(TutorialKey,0)==1,"a lesson closed with Back comes back on the next run");
            CheckBoard("start");Need(live.Current.Board.All(c=>c!=EndlessSnapshot.Empty),"the first board is not full");
            yield return Wrong();
            yield return Move(Choose(live.Current),false,null,"swap",.02f);
            Need(Modal=="ER_SALE_TUTORIAL","no FLASH SALE lesson after the first charge");yield return Wait(.1f);Shoot("sale-tutorial");
            Call("NavigateBack");yield return null;
            Need(PlayerPrefs.GetInt(SaleTutorialKey,0)==1,"the SALE lesson closed with Back comes back after every move");
            yield return Hurry();yield return Background();
            yield return PlayOut("run 1",null);
            Need(Words("ER_RESULT_TITLE")=="NEW RECORD!","first result: "+Words("ER_RESULT_TITLE"));Shoot("result-first");
            Tap("ER_RETRY");yield return Wait(.1f);Need(Modal==""&&live.Current.Turn==0,"TRY AGAIN showed a lesson again: "+Modal);Call("ShowLevelMap");
        }
        static IEnumerator Situations(Func<int,int,IEndlessRushSession> factory,Func<int,int,IEndlessRushSession> real)
        {
            // A run left at once, so TRY AGAIN below has something to reset and the objects have something to be compared with.
            Call("ShowEndlessLobby");yield return null;Tap("ER_LOBBY_PLAY");yield return Wait(.1f);int objects=Objects;
            Get<FeelSettings>("feel").reducedMotion=true;yield return PlayOut("warm-up (reduced motion)",null);Get<FeelSettings>("feel").reducedMotion=false;

            // Run 2: a seed whose ordinary run has a raid and a sale on one move, a sale that revives a dead board and a fully saved raid.
            var story=Search();
            Log($"run 2 uses seed {story.Seed}: {story.Turns} moves, {story.Score} points, raid+sale {story.RaidAndSale}, revived {story.Rescued}, all saved {story.AllSaved}");
            Need(story.RaidAndSale&&story.Rescued&&story.AllSaved,"no seed with every situation");
            int bar=story.Score*3/5;PlayerPrefs.SetInt(BestKey,bar);
            EndlessRushProvider.Create=(seed,best)=>live=new Watched(factory(story.Seed,best));
            Tap("ER_RETRY");yield return Wait(.1f);
            Need(Screen=="endless-game"&&Modal=="","TRY AGAIN did not start a run, or showed a lesson again: "+Modal);
            Need(live.Current.Turn==0&&live.Current.Score==0&&live.Current.SaleCharge==0&&live.Current.BestAtStart==bar,"TRY AGAIN did not reset the run");
            Need(Get<TMP_Text>("erScore").text=="0"&&Get<TMP_Text>("erBest").text=="BEST "+bar.ToString("N0"),"the register did not reset");
            CheckBoard("retry");Need(Math.Abs(Objects-objects)<=4,$"objects after a retry: {objects} -> {Objects}");
            yield return PlayOut("run 2",story);
            Need(live.Current.Score==story.Score&&PlayerPrefs.GetInt(BestKey)==story.Score,"run 2 ended on another score");
            Need(Words("ER_RESULT_TITLE")=="NEW RECORD!","record result: "+Words("ER_RESULT_TITLE"));Shoot("result-record");

            // Run 3: Reduced Motion, no record.
            PlayerPrefs.SetInt(BestKey,999999);Get<FeelSettings>("feel").reducedMotion=true;EndlessRushProvider.Create=real;
            Tap("ER_RETRY");yield return Wait(.1f);yield return PlayOut("run 3 (reduced motion)",null);
            Need(Words("ER_RESULT_TITLE")!="NEW RECORD!"&&PlayerPrefs.GetInt(BestKey)==999999,"a lower score touched the record");Shoot("result-lower");
            Get<FeelSettings>("feel").reducedMotion=false;Call("ShowLevelMap");yield return Wait(.2f);

            // The fixture walk of the visual branch: every effect in both motion modes, without the engine and without saves.
            bool passed=false;Application.LogCallback heard=(m,_,__)=>passed|=m.StartsWith("[Endless Rush visual smoke] PASS");
            Application.logMessageReceived+=heard;EndlessRushVisualSmoke.Run();
            for(float t=0;!passed&&t<40;t+=Time.unscaledDeltaTime)yield return null;
            Application.logMessageReceived-=heard;Need(passed,"the visual fixture smoke did not pass");
        }
        static IEnumerator Screens(Func<int,int,IEndlessRushSession> factory)
        {
            // Seven waves through the real engine, twice: once filmed, once timed.
            var rows=(string[])typeof(MobilePrototype).GetField("ERPreviewComboBoard",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            EndlessRushProvider.Create=(seed,best)=>live=new Watched(new EndlessRushSession(7,best,null,string.Concat(rows)));
            foreach(bool filmed in new[]{true,false})
            {
                PlayerPrefs.SetInt(BestKey,500);
                Call("ShowEndlessLobby");yield return null;Tap("ER_LOBBY_PLAY");yield return Wait(.2f);
                var banners=new HashSet<string>();busyFrames.Clear();
                yield return Move(new EndlessMotion(30,31),false,banners,filmed?"combo7":null,.06f);
                Need(live.Last.Frames.Max(f=>f.Combo)==7,"the engine did not run seven waves");
                for(int w=2;w<=7;w++)Need(banners.Contains("COMBO x"+w+"!"),"COMBO x"+w+" not shown");
                yield return Settle();
                Need(Get<TMP_Text>("erScore").text==live.Current.Score.ToString("N0"),"seven waves: score "+Get<TMP_Text>("erScore").text);
                if(!filmed)Log($"seven waves: {locks.Last():0.00}s, {live.Current.Score} points, {Frames()}");
            }

            // Every size: whole board on the screen, every cell under the finger, no cut text. A size change in mid-move is safe.
            EndlessRushProvider.Create=(seed,best)=>live=new Watched(factory(20261228,best));PlayerPrefs.SetInt(BestKey,123456);
            foreach(var (w,h) in new[]{(320,568),(360,800),(390,844),(412,915),(540,1260),(1080,2340),(768,1024),(834,1194)})yield return Size(w,h);
            View(390,844);yield return Wait(.2f);

            // Leaving in the middle keeps the record; the campaign plays as before.
            Tap("ER_BACK");yield return Wait(.1f);Need(Modal=="ER_LEAVE","Back did not ask");Shoot("leave");
            Tap("ER_LEAVE_CONFIRM");yield return Wait(.1f);Need(Screen=="endless-lobby","LEAVE did not return to the lobby");
            Tap("ER_NAV_PLAY");yield return Wait(.3f);Need(Screen=="map","the Play tab did not return to the map");
            Need(Node("ER_CONTENT")==null&&Get<IEndlessRushSession>("erSession")==null,"the mode is still open behind the map");
            Need(Get<ProgressFlow>("progress").Cleared==Cleared,"Endless Rush changed the campaign progress");
            Tap("MAP_PLAY");yield return Until(()=>Screen=="game"&&!Get<bool>("busy")&&Get<RectTransform>("loadingView")==null,"the campaign level");
            var state=Get<State>("state");var level=Get<Level>("level");
            // The campaign screen must land exactly where the campaign engine, asked separately, says it should.
            var first=RuleEngine.ValidMoves(level,state.Board).Select(m=>(Move:m,After:RuleEngine.Play(level,state,m).State)).ToArray();
            Log($"campaign Level {Get<int>("levelIndex")+1}: {first.Length} first moves, {first.Count(m=>m.After.Outcome==Outcome.Lose)} of them lose at once by its own rules");
            var next=first.First(m=>m.After.Outcome==Outcome.Playing);
            Call("TryMove",next.Move);yield return Until(()=>!Get<bool>("busy"),"the campaign move");var now=Get<State>("state");
            Need(now.Board==next.After.Board&&now.Outcome==next.After.Outcome&&now.Turn==next.After.Turn,"the campaign plays differently after Endless Rush");Shoot("campaign-after");
            Call("ShowLevelMap");yield return Wait(.2f);
            Need(PlayerPrefs.GetInt(JourneyKey)==Cleared,"campaign save changed");
        }
        static string Frames()
        {
            var f=busyFrames.OrderBy(x=>x).ToArray();
            return f.Length==0?"no frames":$"{f.Length} frames, median {f[f.Length/2]*1000:0.0} ms, 99% {f[(int)(f.Length*.99)]*1000:0.0} ms, worst {f.Last()*1000:0.0} ms";
        }
        static IEnumerator Settle()
        {
            yield return Until(()=>Get<int>("erScoreShown")==Get<int>("erScoreTarget"),"the count-up");yield return Wait(.9f);
            Need(Get<HashSet<Image>>("erActiveFx").Count==0,"effects left behind: "+Get<HashSet<Image>>("erActiveFx").Count);
        }
        // Swaps that match nothing cost nothing.
        static IEnumerator Wrong()
        {
            var board=live.Current.Board.ToArray();var before=live.Current;
            int from=Enumerable.Range(0,48).First(i=>i%7<6&&!EndlessRushRules.IsLegal(board,i,i+1));
            Swipe(from,from+1);yield return Wait(.05f);Shoot("invalid");
            Need(!live.Last.Accepted&&ReferenceEquals(live.Current,before)&&!Busy,"a wrong swap was played");yield return Wait(.25f);CheckBoard("wrong swap");
        }
        // Fingers faster than the animation: one move at a time, nothing lost or doubled.
        static IEnumerator Hurry()
        {
            var m=Choose(live.Current);int turn=live.Current.Turn;Swipe(m.From,m.To);
            for(int i=0;Busy;i++)
            {
                Swipe(i*5%42,i*5%42+7);Touch(At(Node("ER_BACK")),At(Node("ER_BACK")));
                Need(live.Current.Turn==turn+1,"a touch during the animation was played");Need(Modal=="","a button worked during the animation");yield return null;
            }
            CheckBoard("hurried touches");
        }
        static IEnumerator Background()
        {
            var m=Choose(live.Current);Swipe(m.From,m.To);yield return Wait(.15f);Need(Busy,"nothing to pause");
            app.SendMessage("OnApplicationPause",true);yield return null;var shown=Get<EndlessSnapshot>("erDisplayed");
            yield return Wait(1);Need(Busy&&ReferenceEquals(shown,Get<EndlessSnapshot>("erDisplayed")),"the move went on in the background");
            app.SendMessage("OnApplicationPause",false);yield return Until(()=>!Busy,"the move after the pause");CheckBoard("pause");
        }
        static IEnumerator PlayOut(string name,Story? story)
        {
            int raids=0,sales=0,both=0,revived=0,saved=0,most=0,start=locks.Count,badge=-1;busyFrames.Clear();bool filmedRaid=false,filmedSale=false,seen1=false,seen2=false;
            while(!live.Current.IsOver)
            {
                var s=live.Current;Need(s.Turn<400,name+" does not end");
                if(s.RaidMovesLeft==2&&!seen2){seen2=true;Shoot("warning-2");}
                if(s.RaidMovesLeft==1&&!seen1){seen1=true;Shoot("warning-1");}
                bool reduced=Get<FeelSettings>("feel").reducedMotion,due=s.RaidMovesLeft==1,charged=s.SaleCharge==s.SaleThreshold-1;
                string film=story==null||reduced?null:due&&charged?"raid-sale":due&&!filmedRaid?"raid":charged&&!filmedSale?"sale":null;
                if(film=="raid")filmedRaid=true;if(film=="sale")filmedSale=true;
                var banners=new HashSet<string>();yield return Move(Choose(s),s.Turn%3==0,banners,film,.05f);
                var last=live.Last;
                if(last.Frames.Any(f=>f.Kind==EndlessFrameKind.Raid)){raids++;Need(last.Frames.First(f=>f.Kind==EndlessFrameKind.Raid).Cells.All(s.RaidCells.Contains),"raid outside the warning");}
                if(last.Frames.Any(f=>f.Kind==EndlessFrameKind.Sale)){sales++;if(!reduced)Need(banners.Contains("FLASH SALE!"),"no FLASH SALE banner");}
                if(Both(last))both++;if(Rescue(last)){revived++;Shoot("revived");}
                if(Saved(last)){saved++;if(!reduced)Need(banners.Contains("NICE SAVE!"),"no NICE SAVE for a fully saved raid");}
                else Need(!banners.Contains("NICE SAVE!"),"NICE SAVE for a raid that took something");
                int combo=last.Frames.Max(f=>f.Combo);most=Math.Max(most,combo);
                if(!reduced)for(int w=2;w<=combo;w++)Need(banners.Contains("COMBO x"+w+"!"),"COMBO x"+w+" not shown");
                Need(!banners.Contains("COMBO x"+(combo+1)+"!"),"a combo the engine did not score");
                if(live.Current.IsOver)break;
                yield return Until(()=>Get<int>("erScoreShown")==live.Current.Score,"the count-up");yield return null;
                Need(Get<TMP_Text>("erScore").text==live.Current.Score.ToString("N0"),"the register reads "+Get<TMP_Text>("erScore").text);
                bool record=Get<Image>("erRecord").gameObject.activeSelf;
                Need(record==(s.BestAtStart>0&&live.Current.Score>s.BestAtStart),$"{name} turn {live.Current.Turn}: NEW RECORD {record} at {live.Current.Score} against {s.BestAtStart}");
                if(record&&badge<0){badge=live.Current.Turn;Shoot("record");}
            }
            yield return Wait(.1f);var end=live.Current;
            Need(Screen=="endless-result"&&Modal=="ER_RESULT",name+": no result");
            Need(EndlessRushRules.ValidMoves(end.Board.ToArray()).Length==0,name+" ended with a move left");
            Need(Words("ER_RESULT_SCORE")==end.Score.ToString("N0")&&Words("ER_RESULT_BEST").EndsWith(end.BestScore.ToString("N0")),name+": result numbers");
            Need(PlayerPrefs.GetInt(BestKey,0)==Math.Max(end.BestAtStart,end.Score),name+": saved record");
            Need(PlayerPrefs.GetInt(JourneyKey)==Cleared,name+": campaign progress changed");
            if(story!=null)Need(both>0&&revived>0&&saved>0&&badge>0,$"run 2 missed a situation: {both}/{revived}/{saved}/{badge}");
            Log($"{name}: {end.Turn} moves, {end.Score} points, {end.Loss}; {raids} raids ({saved} fully saved), {sales} sales, {both} on one move, {revived} boards revived, best combo x{most}, record at move {badge}; {Frames()}");
        }
        static IEnumerator Size(int w,int h)
        {
            View(w,h);yield return Wait(.15f);Call("ShowEndlessLobby");yield return Wait(.15f);Shoot($"size-{w}x{h}-lobby");Text(w,h);
            Tap("ER_LOBBY_PLAY");yield return Wait(.15f);
            for(int n=0;n<9&&live.Current.RaidMovesLeft!=2;n++)yield return Move(Choose(live.Current),false);
            Vector2 low=At(Cell(42)),high=At(Cell(6));float half=(At(Cell(1))-At(Cell(0))).x*.5f;
            Need(low.x-half>=0&&low.y-half>=0&&high.x+half<=w&&high.y+half<=h,$"{w}x{h}: the board leaves the screen");
            Need(Mathf.Abs((At(Cell(1))-At(Cell(0))).x-(At(Cell(0))-At(Cell(7))).y)<.6f,$"{w}x{h}: cells are not square");
            var tray=Get<RectTransform>("erBoard");var grid=Get<RectTransform>("erGrid");
            Need(Mathf.Abs(grid.rect.width/tray.rect.width-.83f)<.005f,$"{w}x{h}: gold frame lip must stay visible");
            var corners=new Vector3[4];Get<RectTransform>("erRegisterRoot").GetWorldCorners(corners);float hudBottom=eye.WorldToScreenPoint(corners[0]).y;
            tray.GetWorldCorners(corners);float boardTop=eye.WorldToScreenPoint(corners[1]).y;
            Get<RectTransform>("erContent").GetWorldCorners(corners);float contentHeight=eye.WorldToScreenPoint(corners[1]).y-eye.WorldToScreenPoint(corners[0]).y;
            Need((hudBottom-boardTop)/contentHeight>.04f&&(hudBottom-boardTop)/contentHeight<.085f,$"{w}x{h}: oversized gap between score and board");
            for(int i=0;i<49;i++){Touch(At(Cell(i)),At(Cell(i)));if(live.Current.Board[i]!=EndlessSnapshot.Empty)Need(Get<int>("erSelected")==i,$"{w}x{h}: cell {i} not under the finger");Set("erSelected",-1);}
            Shoot($"size-{w}x{h}-game");Text(w,h);Log($"{w}x{h}: cell {half*2/w*100:0.0}% of the width");
            // Rotating or resizing in the middle of a move ends on the engine's board.
            var m=Choose(live.Current);Swipe(m.From,m.To);yield return Wait(.1f);View(w,h-40);yield return Until(()=>!Busy,"the move after a resize");CheckBoard("resize");
        }
        static void Text(int w,int h)
        {
            Canvas.ForceUpdateCanvases();
            foreach(var t in Get<RectTransform>("erRoot").GetComponentsInChildren<TMP_Text>(false))
            {
                t.ForceMeshUpdate();
                Need(!t.isTextTruncated&&!t.isTextOverflowing,$"{w}x{h}: '{t.text}' does not fit");
                for(int i=0;i<t.textInfo.characterCount;i++)
                {char c=t.textInfo.characterInfo[i].character;Need(c!='\u25A1'&&(c<=' '||t.textInfo.characterInfo[i].textElement!=null&&t.textInfo.characterInfo[i].textElement.unicode==c),$"'{t.name}' has no glyph for U+{(int)c:X4}");}
            }
        }

        // ---- second session: the game closed and opened again ----
        static IEnumerator SecondSession()
        {
            yield return Until(()=>Screen=="map"&&Get<RectTransform>("loadingView")==null,"the map after a restart");
            View(390,844);yield return Wait(.2f);var factory=EndlessRushProvider.Create;EndlessRushProvider.Create=(seed,best)=>live=new Watched(factory(seed,best));
            Need(Get<ProgressFlow>("progress").Cleared==Cleared,"campaign progress after a restart");
            Tap("ER_NAV_MAP_CHALLENGE");yield return Wait(.2f);
            Need(Words("ER_LOBBY_BEST_VAL")==savedBest.ToString("N0"),"record after a restart: "+Words("ER_LOBBY_BEST_VAL"));Shoot("lobby-restarted");
            Tap("ER_LOBBY_PLAY");yield return Wait(.2f);Need(Modal=="","a lesson came back after a restart: "+Modal);
            Need(live.Current.BestAtStart==savedBest,"the run does not start from the saved record");
            Tap("ER_SETTINGS");yield return Wait(.1f);Need(Modal=="ER_SETTINGS_MODAL","settings did not open");Shoot("settings");
            Tap("ER_SETTINGS_CLOSE");yield return Wait(.1f);yield return PlayOut("run after a restart",null);
            done=true;session=3;
        }

        static void Finish()
        {
            EditorApplication.update-=Tick;
            if(PlayerSettings.productName==Product){PlayerPrefs.DeleteAll();PlayerPrefs.Save();}
            PlayerSettings.productName=SessionState.GetString(Flag+".product","unity");
            int pref=SessionState.GetInt(Flag+".pref",-1);
            if(pref<0)EditorPrefs.DeleteKey(MobilePrototype.PlaytestCatalogPref);else EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,pref);
            string why=failure;bool ok=why==""&&session==3;
            foreach(var k in new[]{".shots",".product",".failure",".part"})SessionState.EraseString(Flag+k);
            foreach(var k in new[]{".session",".pref",".best"})SessionState.EraseInt(Flag+k);
            SessionState.EraseBool(Flag);
            Debug.Log(ok?"[Endless smoke] PASS":"[Endless smoke] FAIL: "+(why==""?"stopped early":why));
            if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
        }
    }
}
