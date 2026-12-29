using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;

namespace SupermarketRush.EditorTools
{
    // Play Mode smoke of the three boosters, runnable in batchmode with a graphics device (no -nographics, no -quit):
    //   Unity -batchmode -projectPath <unity> -executeMethod SupermarketRush.EditorTools.BoosterSmoke.Run
    //         [-boosterShots <folder>] [-boosterSize 390x844] [-boosterReduced] [-boosterLessons] -logFile <log>
    // Level 6: Undo in play and on the lose screen. Level 12: Shuffle, then Undo gives the use back. Level 21: Hammer.
    // -boosterLessons plays the three first-time lessons by following the hand instead.
    // Runs under its own product name, so saved progress is never touched; it changes no EditorPrefs either.
    [InitializeOnLoad]
    public static class BoosterSmoke
    {
        const string Flag="rush.smoke.booster",Key="rush.progress.v1.production";
        static string Product=>"SupermarketRush Booster Smoke "+System.Diagnostics.Process.GetCurrentProcess().Id;
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static int stage;static double started,at;static string failure="";
        static Camera eye;static RenderTexture target;static Texture2D pixels;static int shot;
        static State before;static Queue<Move> losing;static int timedIndex,clockEvent;static double clockBefore;static string shuffledFrom;static int picked,passes;

        static BoosterSmoke()
        {
            if(!SessionState.GetBool(Flag,false))return;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=(msg,_,type)=>{if((type==LogType.Exception||type==LogType.Error)&&failure=="")failure=msg;};
        }

        [MenuItem("Supermarket Rush/Run Play Mode Smoke (boosters)")]
        public static void Run()
        {
            var args=Environment.GetCommandLineArgs();
            string Arg(string name,string fallback){int i=Array.IndexOf(args,name);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
            SessionState.SetString(Flag+".shots",Arg("-boosterShots",""));SessionState.SetString(Flag+".size",Arg("-boosterSize","390x844"));
            SessionState.SetString(Flag+".product",PlayerSettings.productName);PlayerSettings.productName=Product;
            // Without this the whole game stands still whenever another window has the focus. Put back in Finish.
            SessionState.SetBool(Flag+".background",PlayerSettings.runInBackground);PlayerSettings.runInBackground=true;
            PlayerPrefs.DeleteAll();PlayerPrefs.SetInt(IntroPlan.SeenKey,1);PlayerPrefs.SetInt("rush.motion.v1",args.Contains("-boosterReduced")?1:0);
            bool lessons=args.Contains("-boosterLessons");SessionState.SetBool(Flag+".lessons",lessons);
            foreach(var key in new[]{TutorialPlan.BasicsSeenKey,TutorialPlan.SaleSeenKey,TutorialPlan.RivalSeenKey})PlayerPrefs.SetInt(key,1);
            if(!lessons)foreach(var key in new[]{TutorialPlan.UndoSeenKey,TutorialPlan.ShuffleSeenKey,TutorialPlan.HammerSeenKey})PlayerPrefs.SetInt(key,1);
            PlayerPrefs.SetInt(Key,5);PlayerPrefs.SetInt(Key+".streak",3);PlayerPrefs.Save();
            SessionState.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.Production);
            SessionState.SetBool(Flag,true);
            var size=Size;
            try{PlayModeWindow.SetCustomRenderingResolution((uint)size[0],(uint)size[1],"Booster smoke");}catch(Exception e){Debug.LogWarning("Booster smoke view size: "+e.Message);}
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            EditorApplication.isPlaying=true;
        }

        [MenuItem("Supermarket Rush/Replay Tutorial On Next Play/Level 6 (Undo)")]
        static void ReplayUndo()=>EditorPrefs.SetInt(MobilePrototype.TutorialReplayPref,5);
        [MenuItem("Supermarket Rush/Replay Tutorial On Next Play/Level 12 (Shuffle)")]
        static void ReplayShuffle()=>EditorPrefs.SetInt(MobilePrototype.TutorialReplayPref,6);
        [MenuItem("Supermarket Rush/Replay Tutorial On Next Play/Level 21 (Hammer)")]
        static void ReplayHammer()=>EditorPrefs.SetInt(MobilePrototype.TutorialReplayPref,7);

        static int[] Size=>SessionState.GetString(Flag+".size","390x844").Split('x').Select(int.Parse).ToArray();
        static T Get<T>(object o,string name)=>(T)o.GetType().GetField(name,Any).GetValue(o);
        static object Call(object o,string name,params object[] a)=>o.GetType().GetMethod(name,Any).Invoke(o,a);
        static void Check(bool ok,string m){if(!ok&&failure=="")failure=m;}
        static void Log(string m)=>Debug.Log("[Booster smoke] "+m);
        static State Now(MobilePrototype app)=>Get<State>(app,"state");
        static bool Busy(MobilePrototype app)=>Get<bool>(app,"busy");
        static int Left(MobilePrototype app,Booster b)=>Get<BoosterInventory>(app,"boosters").Left(b);
        static int Saved(Booster b)=>PlayerPrefs.GetInt(Key+".booster."+b.ToString().ToLowerInvariant(),-1);
        static Image Slot(MobilePrototype app,Booster b)=>
            Get<Canvas>(app,"canvas").GetComponentsInChildren<VisualSlot>(true).First(v=>v.Id==new[]{VisualIds.BoosterLeft,VisualIds.BoosterCenter,VisualIds.BoosterRight}[(int)b]).GetComponent<Image>();
        static void Tap(MobilePrototype app,Booster b){Slot(app,b).GetComponent<Button>().onClick.Invoke();at=Time.unscaledTimeAsDouble;}
        static bool Locked(MobilePrototype app,Booster b)=>Slot(app,b).sprite==VisualSlot.Find(VisualIds.BoosterLocked);
        // "LV n" keeps clear of the button's rim on both sides and below, at every screen size.
        static void CheckLockText(MobilePrototype app,Booster b)
        {
            var icon=Slot(app,b).rectTransform;var text=icon.GetComponentsInChildren<TMPro.TMP_Text>().First(t=>t.name=="UnlockLevel");text.ForceMeshUpdate();
            var info=text.textInfo;var first=info.characterInfo[0];var last=info.characterInfo[info.characterCount-1];var r=icon.rect;
            Vector2 At(float x,float y){var p=icon.InverseTransformPoint(text.rectTransform.TransformPoint(new Vector3(x,y)));return new Vector2((p.x-r.xMin)/r.width,(p.y-r.yMin)/r.height);}
            Vector2 a=At(first.origin,first.baseLine),z=At(last.xAdvance,last.baseLine);
            Log(b+" lock text: left "+a.x.ToString("0.00")+", right "+(1-z.x).ToString("0.00")+", below "+a.y.ToString("0.00")+", size "+text.fontSize.ToString("0"));
            Check(info.lineCount==1&&!text.isTextOverflowing&&a.x>.12f&&z.x<.88f&&a.y>.14f,b+" unlock text leaves its button");
        }
        static void Next(int to){stage=to;at=Time.unscaledTimeAsDouble;}

        static void Shoot(string name)
        {
            string folder=SessionState.GetString(Flag+".shots","");if(folder=="")return;
            Canvas.ForceUpdateCanvases();eye.Render();
            var active=RenderTexture.active;RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();RenderTexture.active=active;
            Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,(shot++).ToString("00")+"-"+name+".png"),pixels.EncodeToPNG());
        }
        static void Open(MobilePrototype app,int index)
        {
            typeof(MobilePrototype).GetField("progress",Any).SetValue(app,new ProgressFlow(Get<LevelCatalog>(app,"catalog").levels.Length,index,3));
            Call(app,"Load",index,"normal");at=Time.unscaledTimeAsDouble;
        }
        // ---- Lessons ----
        static string Words(MobilePrototype app)=>System.Text.RegularExpressions.Regex.Replace(Get<TMPro.TMP_Text>(app,"lessonText").text,"<[^>]*>","");
        static string Step(MobilePrototype app)=>Get<object>(app,"lessonStep").ToString();
        static bool Seen(string key)=>PlayerPrefs.GetInt(key,0)==1;
        // True once this step has been on the screen for a moment; then its words, their fit and its picture are kept.
        static bool Said(MobilePrototype app,string step,string words)
        {
            if(Time.unscaledTimeAsDouble-at>14)Check(false,"no "+step+" step, still "+Step(app));
            if(Busy(app)||Step(app)!=step||!Get<bool>(app,"lessonReady")||Get<CanvasGroup>(app,"lessonGroup").alpha<1||Get<float>(app,"lessonShown")<.6f)return false;
            var text=Get<TMPro.TMP_Text>(app,"lessonText");text.ForceMeshUpdate();
            Log(step+": \""+Words(app)+"\", "+text.textInfo.lineCount+" lines, size "+text.fontSize.ToString("0"));
            Check(Words(app).Contains(words),step+" says "+Words(app));
            Check(text.textBounds.size.y<=text.rectTransform.rect.height+2&&text.textBounds.size.x<=text.rectTransform.rect.width+2,step+" text leaves the card");
            Shoot("level"+(Get<int>(app,"levelIndex")+1)+"-"+step.ToLowerInvariant());
            return true;
        }
        static bool HandOn(MobilePrototype app,RectTransform target)
        {
            var hand=Get<RectTransform>(app,"lessonHand");
            return hand.gameObject.activeInHierarchy&&target.rect.Contains((Vector2)target.InverseTransformPoint(hand.position));
        }
        static Move Pointed(MobilePrototype app)
        {
            int a=Get<int>(app,"handFrom"),b=Get<int>(app,"handTo"),w=Get<Level>(app,"level").columns;
            return a<0?null:new Move(a/w+1,a%w+1,b/w+1,b%w+1);
        }
        static int Needed(MobilePrototype app)=>Now(app).Remaining.Values.Sum();
        static void Taught(MobilePrototype app,Booster b,string key)
        {
            Check(Left(app,b)==1&&Saved(b)==1,"the "+b+" lesson does not leave exactly one free use: "+Left(app,b)+", saved "+Saved(b));
            Check(Seen(key),"the "+b+" lesson is not remembered");
            Open(app,BoosterRules.UnlockLevel(b)-1);Check(Get<TutorialLesson>(app,"lesson")==TutorialLesson.None,"the "+b+" lesson came back");
        }

        // The same pointer events a finger sends: down on one cell, up on the same cell (tap) or on another (swipe).
        static void Finger(MobilePrototype app,int from,int to)
        {
            var canvas=Get<Canvas>(app,"canvas");
            Vector2 At(int cell)=>eye.WorldToScreenPoint(Get<List<Image>>(app,"tileImages")[cell].rectTransform.position);
            var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,pointerId=-1,position=At(from),
                pointerPressRaycast=new RaycastResult{module=canvas.GetComponent<GraphicRaycaster>()}};
            app.PointerDown(from,e);e.position=At(to);app.PointerUp(e);at=Time.unscaledTimeAsDouble;
        }
        static Queue<Move> LosingLine(Level level)
        {
            for(int seed=0;seed<4000;seed++)
            {
                var random=new System.Random(seed);var s=RuleEngine.Start(level);var last=s;var line=new Queue<Move>();
                while(s.Outcome==Outcome.Playing){last=s;var all=RuleEngine.ValidMoves(level,s.Board);var m=all[random.Next(all.Count)];line.Enqueue(m);s=RuleEngine.Play(level,s,m).State;}
                // The lose screen offers Undo only when that board can still be won (29/12/2026).
                if(s.Outcome==Outcome.Lose&&line.Count>1&&Solver.Solve(level,last).Status=="solvable")return line;
            }
            return new Queue<Move>();
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying){if(stage==0&&failure==""&&EditorApplication.isPlayingOrWillChangePlaymode)return;if(started>0||failure!="")Finish();return;}
            if(started==0)started=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-started>120)Check(false,"timeout at stage "+stage);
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
                        if(Get<CatalogChoice>(app,"loadedCatalogChoice")!=CatalogChoice.Production){Check(false,"the run is not on the Production catalog");return;}
                        var size=Size;var canvas=Get<Canvas>(app,"canvas");
                        eye=new GameObject("Booster Smoke Camera").AddComponent<Camera>();eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;
                        eye.orthographic=true;eye.nearClipPlane=.01f;eye.farClipPlane=10;eye.enabled=false;
                        target=new RenderTexture(size[0],size[1],24,RenderTextureFormat.ARGB32);pixels=new Texture2D(size[0],size[1],TextureFormat.RGB24,false);
                        eye.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=eye;canvas.planeDistance=1;
                        if(SessionState.GetBool(Flag+".lessons",false)){Open(app,5);Next(100);return;}
                        Open(app,4);Next(1);return;
                    }
                    case 1: // Level 5: everything is still locked, and a tap on a locked slot does nothing.
                        if(waited<.5)return;
                        foreach(Booster b in Enum.GetValues(typeof(Booster))){Check(Locked(app,b),b+" is open on Level 5");CheckLockText(app,b);}
                        Shoot("level5-locked");before=Now(app);
                        foreach(Booster b in Enum.GetValues(typeof(Booster)))Tap(app,b);
                        Check(ReferenceEquals(before,Now(app))&&!Busy(app)&&!Get<bool>(app,"hammerArmed"),"a locked slot did something");
                        Open(app,5);Next(2);return;
                    case 2: // Level 6: Undo open but nothing to undo yet; the other two stay locked.
                        if(waited<.5)return;
                        Check(!Locked(app,Booster.Undo)&&Locked(app,Booster.Shuffle)&&Locked(app,Booster.Hammer),"Level 6 opens exactly Undo");
                        Check(Left(app,Booster.Undo)==2,"two free Undo uses");
                        Shoot("level6-start");before=Now(app);
                        Tap(app,Booster.Undo);Check(ReferenceEquals(before,Now(app))&&Left(app,Booster.Undo)==2,"Undo without a move spent something");
                        Call(app,"TryMove",new Move(3,3,3,4));Check(Busy(app),"the lesson move of Level 6 was refused");Next(3);return;
                    case 3:
                        if(Busy(app)||waited<1.5)return;
                        Check(Now(app).Turn==1,"one move played");Shoot("level6-after-move");
                        Tap(app,Booster.Undo);
                        Check(ReferenceEquals(before,Now(app))&&Left(app,Booster.Undo)==1&&Saved(Booster.Undo)==1,"Undo did not return the exact state for one saved use");
                        Next(4);return;
                    case 4:
                        if(waited<.6)return;
                        Shoot("level6-undone");losing=LosingLine(Get<Level>(app,"level"));Check(losing.Count>0,"no losing line on Level 6");Next(5);return;
                    case 5: // Play to a loss, then take it back from the lose screen.
                        if(Busy(app))return;
                        if(Now(app).Outcome==Outcome.Playing){before=Now(app);Call(app,"TryMove",losing.Dequeue());return;}
                        Check(Now(app).Outcome==Outcome.Lose&&PlayerPrefs.GetInt(Key+".streak",-1)==0,"the loss was not recorded");
                        if(Get<string>(app,"screen")!="result"){at=Time.unscaledTimeAsDouble;return;}
                        if(waited<2.5)return;
                        Shoot("level6-lose-screen");
                    {
                        var undo=Get<RectTransform>(app,"modal").GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="LOSE_05");
                        if(undo==null){Check(false,"no Undo on the lose screen");return;}
                        undo.onClick.Invoke();
                    }
                        Check(ReferenceEquals(before,Now(app))&&Get<string>(app,"screen")=="game"&&Get<RectTransform>(app,"modal")==null,"Undo did not leave the lose screen");
                        Check(PlayerPrefs.GetInt(Key+".streak",-1)==3&&Left(app,Booster.Undo)==0&&Saved(Booster.Undo)==0,"streak or uses wrong after undoing a loss");
                        Next(6);return;
                    case 6:
                        if(waited<1.6)return;
                        Check(Get<string>(app,"screen")=="game"&&Now(app).Outcome==Outcome.Playing,"the lose screen came back");
                        Shoot("level6-saved");
                    {
                        // Losing again without uses offers no Undo.
                        Call(app,"TryMove",RuleEngine.ValidMoves(Get<Level>(app,"level"),before.Board).First(m=>RuleEngine.Play(Get<Level>(app,"level"),before,m).State.Outcome==Outcome.Lose));
                    }
                        Next(7);return;
                    case 7:
                        if(Get<string>(app,"screen")!="result"){at=Time.unscaledTimeAsDouble;return;}
                        if(waited<1)return;
                        Check(Get<RectTransform>(app,"modal").GetComponentsInChildren<Button>().All(b=>b.name!="LOSE_05"),"Undo offered without a use");
                        typeof(MobilePrototype).GetField("boosters",Any).SetValue(app,new BoosterInventory());
                        Open(app,11);Next(8);return;
                    case 8: // Level 12: Shuffle.
                        if(waited<.5)return;
                        Check(!Locked(app,Booster.Undo)&&!Locked(app,Booster.Shuffle)&&Locked(app,Booster.Hammer),"Level 12 opens Shuffle");
                        Shoot("level12-start");before=Now(app);shuffledFrom=before.Board;Tap(app,Booster.Shuffle);Check(Busy(app),"Shuffle did not start");Next(9);return;
                    case 9:
                        if(Busy(app)){if(shot<8&&Now(app).Board!=shuffledFrom&&waited>.2)Shoot("level12-shuffling");return;}
                        if(waited<1)return;
                    {
                        var s=Now(app);
                        Check(s.Board!=shuffledFrom&&new string(s.Board.OrderBy(c=>c).ToArray())==new string(shuffledFrom.OrderBy(c=>c).ToArray())&&s.Turn==0,"Shuffle changed more than the layout");
                        Check(Solver.Solve(Get<Level>(app,"level"),s).Status=="solvable","the shuffled level cannot be won");
                        Check(Left(app,Booster.Shuffle)==1&&Saved(Booster.Shuffle)==1,"Shuffle did not spend one use");
                        Shoot("level12-shuffled");Tap(app,Booster.Undo);
                        Check(ReferenceEquals(before,Now(app))&&Left(app,Booster.Shuffle)==2&&Left(app,Booster.Undo)==1,"undoing a Shuffle did not give its use back");
                    }
                        Open(app,20);Next(10);return;
                    case 10: // Level 21: Hammer. Raise it, put it away, raise it again, tap an item.
                        if(waited<.5)return;
                        foreach(Booster b in Enum.GetValues(typeof(Booster)))Check(!Locked(app,b),b+" is locked on Level 21");
                        Tap(app,Booster.Hammer);Check(Get<bool>(app,"hammerArmed"),"the hammer did not go up");
                        Tap(app,Booster.Hammer);Check(!Get<bool>(app,"hammerArmed")&&Left(app,Booster.Hammer)==2,"the hammer was not put away for free");
                        Tap(app,Booster.Hammer);before=Now(app);Next(11);return;
                    case 11:
                        if(waited<.5)return;
                        Shoot("level21-hammer-up");
                    {
                        var level=Get<Level>(app,"level");char want=level.goals[0].item[0];
                        int cell=Enumerable.Range(0,before.Board.Length).First(i=>before.Board[i]==want&&RuleEngine.Hammer(level,before,i).Valid);
                        Finger(app,cell,cell);
                        Check(Busy(app)&&Left(app,Booster.Hammer)==1&&Saved(Booster.Hammer)==1,"the hammer did not hit");
                    }
                        Next(12);return;
                    case 12:
                        if(Busy(app)){if(waited>.12&&waited<.2)Shoot("level21-hit");return;}
                        if(waited<1.5)return;
                    {
                        var level=Get<Level>(app,"level");char want=level.goals[0].item[0];var s=Now(app);
                        Check(s.Turn==0&&s.Remaining[want]<before.Remaining[want]&&s.Stolen==before.Stolen,"the hammer took a turn or missed the list");
                        Check(!Get<bool>(app,"hammerArmed"),"the hammer stayed up");Shoot("level21-after");
                        // A swipe while the hammer is up is an ordinary move.
                        Tap(app,Booster.Hammer);var m=RuleEngine.ValidMoves(level,s.Board)[0];
                        Finger(app,RuleEngine.Index(level,m.r1,m.c1),RuleEngine.Index(level,m.r2,m.c2));
                        Check(Busy(app)&&!Get<bool>(app,"hammerArmed")&&Left(app,Booster.Hammer)==1,"a swipe with the hammer up was not a plain move");
                    }
                        Next(13);return;
                    case 13:
                        if(Busy(app)||waited<.3)return;
                        Check(Now(app).Turn==1,"the swipe did not play its move");
                        Open(app,timedIndex=Array.FindIndex(Get<LevelCatalog>(app,"catalog").levels,l=>(l.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed)));Next(14);return;
                    case 14: // The first timed level: Undo brings the clock back to the second of the move.
                        // The Rival's clock rightly stops without focus, and a batch window can lose it to whatever the desktop shows.
                        if(!Get<bool>(app,"appFocused"))Call(app,"OnApplicationFocus",true);
                        if(Busy(app)||waited<.3)return;
                    {
                        var level=Get<Level>(app,"level");var clock=Get<RivalClock>(app,"rivalClock");
                        int running=Array.FindIndex(level.rivalEvents,e=>clock.Active(RuleEngine.EventIndex(level,e)));
                        if(running<0)
                        {
                            Check(Now(app).Outcome==Outcome.Playing,"no timer started on Level "+(timedIndex+1));
                            var safe=RuleEngine.ValidMoves(level,Now(app).Board).FirstOrDefault(m=>RuleEngine.Play(level,Now(app),m).State.Outcome==Outcome.Playing);
                            Call(app,"TryMove",safe);at=Time.unscaledTimeAsDouble;return;
                        }
                        if(clock.ElapsedSeconds(running)<2)return;
                        before=Now(app);clockBefore=clock.ElapsedSeconds(running);clockEvent=running;
                        Call(app,"TryMove",RuleEngine.ValidMoves(level,before.Board).First(m=>RuleEngine.Play(level,before,m,clock.ExpiredFlags()).State.Outcome!=Outcome.Win));
                    }
                        Next(15);return;
                    case 15:
                        if(Busy(app)||waited<2)return;
                        Tap(app,Booster.Undo);
                        Check(ReferenceEquals(before,Now(app))&&Math.Abs(Get<RivalClock>(app,"rivalClock").ElapsedSeconds(clockEvent)-clockBefore)<.001,"Undo did not bring the clock back");
                        stage=99;EditorApplication.isPlaying=false;return;

                    case 100: // Level 6: what Undo does, on a lit button that is not greyed out.
                        if(!Said(app,"Unlock","New booster! Undo"))return;
                        Check(Slot(app,Booster.Undo).color==Color.white&&!Locked(app,Booster.Undo)&&Locked(app,Booster.Shuffle),"the new button does not look open");
                        Check(!Get<CanvasGroup>(app,"lessonGroup").blocksRaycasts,"the lesson blocks touches");Next(101);return;
                    case 101: // One move under the hand.
                        if(!Said(app,"Try","First, make this move"))return;
                        before=Now(app);picked=Needed(app);Call(app,"TryMove",Pointed(app));Next(102);return;
                    case 102: // The hand taps Undo.
                        if(!Said(app,"Tap","Tap Undo"))return;
                        Check(Needed(app)<picked,"the shown move collected nothing");Check(HandOn(app,Slot(app,Booster.Undo).rectTransform),"the hand is not on Undo");
                        Tap(app,Booster.Undo);Next(103);return;
                    case 103:
                        if(!Said(app,"Used","1 free Undo left"))return;
                        Check(ReferenceEquals(before,Now(app)),"the move is not back");Next(104);return;
                    case 104:
                        if(Step(app)!="Quiet"||Get<CanvasGroup>(app,"lessonGroup").alpha>0){Check(waited<6,"the lesson does not end");return;}
                        Taught(app,Booster.Undo,TutorialPlan.UndoSeenKey);Open(app,11);Next(105);return;
                    case 105: // Level 12: Shuffle right at the start.
                        if(!Said(app,"Unlock","New booster! Shuffle"))return;
                        Next(106);return;
                    case 106:
                        if(!Said(app,"Tap","Tap Shuffle"))return;
                        Check(HandOn(app,Slot(app,Booster.Shuffle).rectTransform),"the hand is not on Shuffle");
                        before=Now(app);Tap(app,Booster.Shuffle);Next(107);return;
                    case 107:
                        if(!Said(app,"Used","1 free Shuffle left"))return;
                        Check(before.Board!=Now(app).Board&&Now(app).Turn==0,"nothing was shuffled");
                        Taught(app,Booster.Shuffle,TutorialPlan.ShuffleSeenKey);Open(app,20);Next(108);return;
                    case 108: // Level 21: the Hammer, then an item. Putting it away goes one step back.
                        if(!Said(app,"Unlock","New booster! Hammer"))return;
                        Next(109);return;
                    case 109:
                        if(!Said(app,"Tap","Tap the Hammer"))return;
                        Check(HandOn(app,Slot(app,Booster.Hammer).rectTransform),"the hand is not on the Hammer");
                        Tap(app,Booster.Hammer);Next(110);return;
                    case 110:
                        if(!Said(app,"Pick","Now tap an item"))return;
                        Tap(app,Booster.Hammer);Next(111);return;
                    case 111:
                        if(!Said(app,"Tap","Tap the Hammer"))return;
                        Tap(app,Booster.Hammer);Next(112);return;
                    case 112:
                    {
                        if(!Said(app,"Pick","Now tap an item"))return;
                        var tiles=Get<List<Image>>(app,"tileImages");int cell=tiles.FindIndex(t=>t.rectTransform==Get<RectTransform>(app,"handTap"));
                        Check(cell>=0&&HandOn(app,tiles[cell].rectTransform),"the hand is not on an item");if(cell<0)return;
                        picked=Needed(app);Finger(app,cell,cell);Next(113);return;
                    }
                    case 113:
                        if(!Said(app,"Used","1 free Hammer left"))return;
                        Check(Needed(app)<picked&&Now(app).Turn==0,"the shown item was not collected");
                        Taught(app,Booster.Hammer,TutorialPlan.HammerSeenKey);
                        // A player who plays on instead: the hand asks a few times, then stays away for good and nothing is spent.
                        PlayerPrefs.DeleteKey(TutorialPlan.HammerSeenKey);Open(app,20);passes=0;Next(114);return;
                    case 114: // The lesson looks at the new board one frame after it settles.
                        if(Busy(app)||waited<.3||!ReferenceEquals(Get<State>(app,"lessonState"),Now(app)))return;
                        if(passes<=TutorialPlan.BoosterPasses)
                        {
                            Check(!Seen(TutorialPlan.HammerSeenKey)&&Step(app)!="Quiet","the lesson gave up after "+passes+" moves");
                            passes++;Call(app,"TryMove",TutorialPlan.Suggest(Get<Level>(app,"level"),Now(app),false).First(r=>r!=null).First());Next(114);return;
                        }
                        Check(Step(app)=="Quiet"&&Seen(TutorialPlan.HammerSeenKey)&&Left(app,Booster.Hammer)==1,"the lesson does not let the player be: "+Step(app));
                        stage=99;EditorApplication.isPlaying=false;return;
                }
            }
            catch(Exception e){Check(false,e.GetType().Name+": "+(e.InnerException?.ToString()??e.ToString()));}
        }

        static void Finish()
        {
            EditorApplication.update-=Tick;
            if(PlayerSettings.productName==Product){PlayerPrefs.DeleteAll();PlayerPrefs.Save();}
            PlayerSettings.productName=SessionState.GetString(Flag+".product","unity");
            PlayerSettings.runInBackground=SessionState.GetBool(Flag+".background",false);SessionState.EraseBool(Flag+".background");
            bool ok=failure==""&&stage==99;
            foreach(var k in new[]{".shots",".size",".product"})SessionState.EraseString(Flag+k);
            SessionState.EraseBool(Flag+".lessons");SessionState.EraseBool(Flag);SessionState.EraseInt(MobilePrototype.PlaytestCatalogPref);
            Debug.Log(ok?"[Booster smoke] PASS":"[Booster smoke] FAIL: "+(failure!=""?failure:"stopped at stage "+stage));
            if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
        }
    }
}
