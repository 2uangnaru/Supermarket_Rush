using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Mobile;
using SupermarketRush.Presentation;

namespace SupermarketRush.EditorTools
{
    // Play Mode smoke of the campaign coins, runnable in batchmode with a graphics device (no -nographics, no -quit):
    //   Unity -batchmode -projectPath <unity> -executeMethod SupermarketRush.EditorTools.CoinSmoke.Run
    //         [-coinShots <folder>] [-coinSize 390x844] [-coinReduced] -logFile <log>
    // Win reward and streak, the x2 ad (skipped, watched, not available), the revive and its limits, buying a booster, the last level.
    // Runs under its own product name, so saved progress and coins are never touched.
    [InitializeOnLoad]
    public static class CoinSmoke
    {
        const string Flag="rush.smoke.coin",Key="rush.progress.v1.production";
        static string Product=>"SupermarketRush Coin Smoke "+System.Diagnostics.Process.GetCurrentProcess().Id;
        const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static int stage,shot;static double started,at;static string failure="";
        static Camera eye;static RenderTexture target;static Texture2D pixels;
        static Queue<Move> line;static int before,index;static ReviveOffer offer;static State[] path;
        sealed class NoAds:IRewardedAds{public bool Ready=>false;public void Show(Action<bool> closed)=>throw new InvalidOperationException("shown while not ready");}

        static CoinSmoke()
        {
            if(!SessionState.GetBool(Flag,false))return;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=(msg,_,type)=>{if((type==LogType.Exception||type==LogType.Error)&&failure=="")failure=msg;};
        }

        [MenuItem("Supermarket Rush/Run Play Mode Smoke (coins)")]
        public static void Run()
        {
            var args=Environment.GetCommandLineArgs();
            string Arg(string name,string fallback){int i=Array.IndexOf(args,name);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
            SessionState.SetString(Flag+".shots",Arg("-coinShots",""));SessionState.SetString(Flag+".size",Arg("-coinSize","390x844"));
            SessionState.SetString(Flag+".product",PlayerSettings.productName);PlayerSettings.productName=Product;
            SessionState.SetBool(Flag+".background",PlayerSettings.runInBackground);PlayerSettings.runInBackground=true;
            PlayerPrefs.DeleteAll();PlayerPrefs.SetInt(IntroPlan.SeenKey,1);PlayerPrefs.SetInt("rush.motion.v1",args.Contains("-coinReduced")?1:0);
            foreach(var key in new[]{TutorialPlan.BasicsSeenKey,TutorialPlan.SaleSeenKey,TutorialPlan.RivalSeenKey,TutorialPlan.UndoSeenKey,TutorialPlan.ShuffleSeenKey,TutorialPlan.HammerSeenKey})PlayerPrefs.SetInt(key,1);
            PlayerPrefs.SetInt(Key,2);PlayerPrefs.SetInt(Key+".streak",0);PlayerPrefs.Save();
            SessionState.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.Production);
            SessionState.SetBool(Flag,true);
            var size=Size;
            try{PlayModeWindow.SetCustomRenderingResolution((uint)size[0],(uint)size[1],"Coin smoke");}catch(Exception e){Debug.LogWarning("Coin smoke view size: "+e.Message);}
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            EditorApplication.isPlaying=true;
        }

        static int[] Size=>SessionState.GetString(Flag+".size","390x844").Split('x').Select(int.Parse).ToArray();
        static T Get<T>(object o,string name)=>(T)o.GetType().GetField(name,Any).GetValue(o);
        static void Put(MobilePrototype app,string name,object value)=>typeof(MobilePrototype).GetField(name,Any).SetValue(app,value);
        static object Call(object o,string name,params object[] a)=>o.GetType().GetMethod(name,Any).Invoke(o,a);
        static void Check(bool ok,string m){if(!ok&&failure=="")failure="stage "+stage+": "+m;}
        static State Now(MobilePrototype app)=>Get<State>(app,"state");
        static bool Busy(MobilePrototype app)=>Get<bool>(app,"busy");
        static int Coins(MobilePrototype app)=>Get<CoinWallet>(app,"wallet").Balance;
        static int Saved=>PlayerPrefs.GetInt(CoinRules.SaveKey,-1);
        static int Left(MobilePrototype app,Booster b)=>Get<BoosterInventory>(app,"boosters").Left(b);
        static Level At(MobilePrototype app,int i)=>Get<LevelCatalog>(app,"catalog").levels[i];
        static void SetCoins(MobilePrototype app,int coins){PlayerPrefs.SetInt(CoinRules.SaveKey,coins);app.EditorReloadCoins();}
        static Button Find(MobilePrototype app,string id)=>Get<Canvas>(app,"canvas").GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==id);
        static void Press(MobilePrototype app,string id){var b=Find(app,id);Check(b!=null,"no button "+id);b?.onClick.Invoke();at=Time.unscaledTimeAsDouble;}
        static string Text(MobilePrototype app,string id)=>System.Text.RegularExpressions.Regex.Replace(
            Get<Canvas>(app,"canvas").GetComponentsInChildren<VisualSlot>().FirstOrDefault(v=>v.Id==id)?.GetComponentInChildren<TMP_Text>()?.text??"(none)","<[^>]*>","");
        static void Next(int to){stage=to;at=Time.unscaledTimeAsDouble;}
        static Image Slot(MobilePrototype app,Booster b)=>
            Get<Canvas>(app,"canvas").GetComponentsInChildren<VisualSlot>(true).First(v=>v.Id==new[]{VisualIds.BoosterLeft,VisualIds.BoosterCenter,VisualIds.BoosterRight}[(int)b]).GetComponent<Image>();

        static void Shoot(string name)
        {
            string folder=SessionState.GetString(Flag+".shots","");if(folder=="")return;
            Canvas.ForceUpdateCanvases();eye.Render();
            var active=RenderTexture.active;RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();RenderTexture.active=active;
            Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,(shot++).ToString("00")+"-"+name+".png"),pixels.EncodeToPNG());
        }
        // Every shown word of the coin pieces stays inside its own box, and no two buttons of a dialog touch.
        static void CheckLayout(MobilePrototype app,string where)
        {
            Canvas.ForceUpdateCanvases();
            foreach(var id in new[]{VisualIds.MapCoins,VisualIds.Balance,VisualIds.WinCoins,VisualIds.DoubleCoins,VisualIds.ReviveButton,VisualIds.ReviveModal+"_TEXT",VisualIds.BuyBooster+"_TEXT",VisualIds.BuyBooster+"_SHORT",VisualIds.BuyButton,"WIN_04","WIN_05","LOSE_03"})
                foreach(var slot in Get<Canvas>(app,"canvas").GetComponentsInChildren<VisualSlot>().Where(v=>v.Id==id))
                    foreach(var text in slot.GetComponentsInChildren<TMP_Text>())
                    {
                        text.ForceMeshUpdate();var box=text.rectTransform.rect;
                        Check(!text.isTextOverflowing&&text.textBounds.size.x<=box.width+2&&text.textBounds.size.y<=box.height*1.25f,where+": \""+text.text+"\" leaves "+id+" at size "+text.fontSize.ToString("0"));
                    }
            var modal=Get<RectTransform>(app,"modal");if(modal==null)return;
            var screen=modal.rect;var boxes=modal.GetComponentsInChildren<Button>().Select(b=>(b.name,Box:RectOf((RectTransform)b.transform,modal))).ToArray();
            foreach(var (name,box) in boxes)
            {
                Check(box.xMin>=screen.xMin-1&&box.xMax<=screen.xMax+1&&box.yMin>=screen.yMin-1&&box.yMax<=screen.yMax+1,where+": "+name+" leaves the screen");
                foreach(var other in boxes)if(other.name!=name)Check(!box.Overlaps(other.Box),where+": "+name+" touches "+other.name);
            }
        }
        static Rect RectOf(RectTransform r,RectTransform root)
        {
            var c=new Vector3[4];r.GetWorldCorners(c);Vector2 a=root.InverseTransformPoint(c[0]),b=root.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
        }

        static void SetProgress(MobilePrototype app,int cleared,int streak)
        {
            Put(app,"progress",new ProgressFlow(Get<LevelCatalog>(app,"catalog").levels.Length,cleared,streak));
            PlayerPrefs.SetInt(Key,cleared);PlayerPrefs.SetInt(Key+".streak",streak);
        }
        // One move before the authored win, so a whole level need not be played.
        static void AlmostWin(MobilePrototype app,int i,int streak)
        {
            index=i;SetProgress(app,Math.Min(i,49),streak);PlayWinningMove(app);
        }
        static void PlayWinningMove(MobilePrototype app)
        {
            var level=At(app,index);var s=RuleEngine.Start(level);var solution=level.expectedSolution;
            foreach(var m in solution.Take(solution.Length-1))s=RuleEngine.Play(level,s,m).State;
            before=Coins(app);
            Call(app,"ShowAttempt",index,level,s,"normal");Call(app,"TryMove",solution[solution.Length-1]);at=Time.unscaledTimeAsDouble;
        }
        // A short losing line with a revive on offer; undo: whether one step back can still be won.
        static bool Lose(MobilePrototype app,int i,bool undo)
        {
            index=i;var level=At(app,i);
            for(int seed=0;seed<4000;seed++)
            {
                var random=new System.Random(seed);var s=RuleEngine.Start(level);var moves=new List<Move>();var states=new List<State>{s};
                while(s.Outcome==Outcome.Playing){var all=RuleEngine.ValidMoves(level,s.Board);var m=all[random.Next(all.Count)];moves.Add(m);s=RuleEngine.Play(level,s,m).State;states.Add(s);}
                if(s.Outcome!=Outcome.Lose||moves.Count>5)continue;
                states.RemoveAt(states.Count-1);states.Reverse();
                var found=Revive.Find(level,states.Select(x=>new Revive.Point{State=x}).ToArray());
                if(!found.Available||found.UndoSaves!=undo)continue;
                offer=found;path=states.ToArray();line=new Queue<Move>(moves);
                Call(app,"Load",i,"normal");at=Time.unscaledTimeAsDouble;return true;
            }
            Check(false,"no such losing line on Level "+(i+1));return false;
        }
        static bool Losing(MobilePrototype app,double waited)
        {
            if(Busy(app))return true;
            if(Now(app).Outcome==Outcome.Playing){Call(app,"TryMove",line.Dequeue());at=Time.unscaledTimeAsDouble;return true;}
            return Settling(app,waited);
        }
        static bool Settling(MobilePrototype app,double waited)
        {
            string s=Get<string>(app,"screen");
            if(s=="result"||s=="revive")return waited<2.4;
            at=Time.unscaledTimeAsDouble;return true;
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying){if(stage==0&&failure==""&&EditorApplication.isPlayingOrWillChangePlaymode)return;if(started>0||failure!="")Finish();return;}
            if(started==0)started=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-started>150)Check(false,"timeout");
            if(failure!=""){EditorApplication.isPlaying=false;return;}
            var app=UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();if(app==null)return;
            try
            {
                double waited=Time.unscaledTimeAsDouble-at;
                switch(stage)
                {
                    case 0: // Map: a new player owns 150.
                    {
                        if(Get<string>(app,"screen")!="map"||Get<RectTransform>(app,"loadingView")!=null)return;
                        var size=Size;var canvas=Get<Canvas>(app,"canvas");
                        eye=new GameObject("Coin Smoke Camera").AddComponent<Camera>();eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;
                        eye.orthographic=true;eye.nearClipPlane=.01f;eye.farClipPlane=10;eye.enabled=false;
                        target=new RenderTexture(size[0],size[1],24,RenderTextureFormat.ARGB32);pixels=new Texture2D(size[0],size[1],TextureFormat.RGB24,false);
                        eye.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=eye;canvas.planeDistance=1;
                        Next(1);return;
                    }
                    case 1:
                        if(waited<.8)return;
                        Check(Coins(app)==150&&Text(app,VisualIds.MapCoins)=="150","a new player does not see 150 coins: "+Text(app,VisualIds.MapCoins));
                        CheckLayout(app,"map");Shoot("map");AlmostWin(app,2,0);Next(2);return;
                    case 2: // Level 3: coins, no streak, no ad yet.
                        if(Busy(app)||Settling(app,waited))return;
                    {
                        int pay=CoinRules.Reward(At(app,2));
                        Check(Coins(app)==before+pay&&Saved==Coins(app),"Level 3 paid "+(Coins(app)-before)+", saved "+Saved);
                        Check(Text(app,VisualIds.WinCoins)=="+"+pay&&Text(app,VisualIds.Balance)==Coins(app).ToString(),"shown: "+Text(app,VisualIds.WinCoins)+" and "+Text(app,VisualIds.Balance));
                        Check(Find(app,VisualIds.DoubleCoins)==null&&Find(app,"WIN_03")!=null,"an ad before Level 5");
                        CheckLayout(app,"early win");Shoot("win-level3");
                        index=Array.FindIndex(Get<LevelCatalog>(app,"catalog").levels,l=>l.difficultyClass=="Hard");AlmostWin(app,index,4);
                    }
                        Next(3);return;
                    case 3: // A Hard level in a streak: everything of it can be doubled. First the ad is skipped.
                        if(Busy(app)||Settling(app,waited))return;
                        Check(Coins(app)==before+35&&Saved==before+35,"a Hard level in a streak paid "+(Coins(app)-before));
                        Check(Text(app,VisualIds.WinCoins)=="+35"&&Find(app,VisualIds.DoubleCoins)!=null&&Find(app,"WIN_04")!=null,"reward "+Text(app,VisualIds.WinCoins)+" or its buttons");
                        CheckLayout(app,"win with ad");Shoot("win-hard-streak");
                        Press(app,VisualIds.DoubleCoins);Next(4);return;
                    case 4:
                        if(waited<.8)return;
                        Shoot("test-ad");Check(Find(app,"AD_TEST_CLOSE")!=null,"no test ad");
                        Call(app,"NavigateBack");Check(Get<string>(app,"screen")=="result","Back leaves the win screen under an ad");
                        Press(app,"AD_TEST_CLOSE");Next(5);return;
                    case 5:
                        if(waited<.3)return;
                        Check(Coins(app)==before+35&&Saved==before+35&&Find(app,VisualIds.DoubleCoins)!=null&&Find(app,"AD_TEST_CLOSE")==null,"a skipped ad changed something");
                        Press(app,VisualIds.DoubleCoins);Next(6);return;
                    case 6:
                        if(waited<3.6)return;
                        Press(app,"AD_TEST_CLOSE");Next(7);return;
                    case 7:
                        if(waited<1.2)return;
                        Check(Coins(app)==before+70&&Saved==before+70,"the watched ad paid "+(Coins(app)-before-35));
                        Check(Text(app,VisualIds.WinCoins)=="+70"&&Text(app,VisualIds.Balance)==Coins(app).ToString()&&Find(app,VisualIds.DoubleCoins)==null,"after the ad: "+Text(app,VisualIds.WinCoins)+", "+Text(app,VisualIds.Balance));
                        CheckLayout(app,"win doubled");Shoot("win-doubled");
                        MobilePrototype.Ads=new NoAds();AlmostWin(app,index+1,1);Next(8);return;
                    case 8: // No ad available: the screen simply has no x2 button.
                        if(Busy(app)||Settling(app,waited))return;
                        Check(Find(app,VisualIds.DoubleCoins)==null&&Find(app,"WIN_04")!=null&&Coins(app)==before+CoinRules.Reward(At(app,index)),"x2 offered without an ad");
                        Shoot("win-no-ad");MobilePrototype.Ads=null;
                        SetProgress(app,14,4);SetCoins(app,200);if(Lose(app,14,false))Next(9);return;
                    case 9: // Lost: Popup 1 (Continue? Revive) opens first; no Undo on Lose.
                        if(Losing(app,waited))return;
                    {
                        Check(PlayerPrefs.GetInt(Key+".streak",-1)==0,"the loss was not saved");
                        Check(Get<string>(app,"screen")=="revive"&&Find(app,VisualIds.ReviveButton)!=null&&Find(app,"LOSE_05")==null,"expected Continue? revive popup first");
                        Next(10);
                    }
                        return;
                    case 10:
                        if(waited<.6)return;
                    {
                        CheckLayout(app,"revive offer");Shoot("lose-revive");
                        Press(app,VisualIds.ReviveButton);
                        Check(Now(app).Board==path[offer.Index].Board&&Now(app).Turn==path[offer.Index].Turn&&Now(app).Outcome==Outcome.Playing,"the revive went to another board");
                        Check(Coins(app)==50&&Saved==50&&PlayerPrefs.GetInt(Key+".streak",-1)==4&&Get<string>(app,"screen")=="game","coins or streak wrong after the revive");
                    }
                        Next(11);return;
                    case 11:
                        if(waited<1.1)return;
                    {
                        int w=Get<Level>(app,"level").columns,a=Get<int>(app,"handFrom"),b=Get<int>(app,"handTo");
                        var cells=new[]{(offer.Move.r1-1)*w+offer.Move.c1-1,(offer.Move.r2-1)*w+offer.Move.c2-1};
                        Check(cells.Contains(a)&&cells.Contains(b)&&Get<CanvasGroup>(app,"lessonGroup").alpha>=1,"the hand does not show the promised move");
                        Shoot("revived");Call(app,"TryMove",offer.Move);
                    }
                        Next(12);return;
                    case 12: // The hand goes; losing again offers no second revive.
                        if(Busy(app)||waited<.8)return;
                        Check(Get<CanvasGroup>(app,"lessonGroup").alpha<=0,"the hand stays after the move");
                        if(Now(app).Outcome==Outcome.Playing){var level=Get<Level>(app,"level");var all=RuleEngine.ValidMoves(level,Now(app).Board);
                            Call(app,"TryMove",all.OrderByDescending(m=>RuleEngine.Play(level,Now(app),m).State.Outcome==Outcome.Lose).ThenByDescending(m=>RuleEngine.Play(level,Now(app),m).State.Remaining.Values.Sum()).First());at=Time.unscaledTimeAsDouble-.8;return;}
                        Next(13);return;
                    case 13:
                        if(Settling(app,waited))return;
                        if(Now(app).Outcome==Outcome.Lose)Check(Find(app,VisualIds.ReviveButton)==null&&Find(app,"LOSE_03")!=null,"a second revive in one attempt");
                        else Debug.Log("[Coin smoke] the revived attempt could not be lost again");
                        SetProgress(app,14,0);SetCoins(app,120);if(Lose(app,14,true))Next(14);return;
                    case 14: // Not enough coins: Revive dimmed, does nothing; closing X opens Popup 2 (YOU LOSE!).
                        if(Losing(app,waited))return;
                    {
                        CheckLayout(app,"revive, too few coins");Shoot("lose-too-few-coins");var lost=Now(app);
                        Press(app,VisualIds.ReviveButton);
                        Check(ReferenceEquals(lost,Now(app))&&Coins(app)==120&&Get<string>(app,"screen")=="revive","a revive without the coins");
                        Press(app,VisualIds.ReviveClose);
                        Check(Get<string>(app,"screen")=="result"&&Find(app,"LOSE_03")!=null&&Find(app,"LOSE_05")==null,"closing Continue? did not open YOU LOSE!");
                        Put(app,"boosters",new BoosterInventory(b=>0));SetCoins(app,130);SetProgress(app,20,0);Call(app,"Load",20,"normal");
                    }
                        Next(15);return;
                    case 15: // Level 21, no uses left: every slot sells one.
                        if(waited<.6)return;
                        Check(Slot(app,Booster.Shuffle).GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="+"),"no + on an empty slot");
                        Shoot("empty-slots");
                        Slot(app,Booster.Undo).GetComponent<Button>().onClick.Invoke();Check(Get<string>(app,"screen")=="game","Undo sold with nothing to undo");
                        Slot(app,Booster.Shuffle).GetComponent<Button>().onClick.Invoke();Check(Get<string>(app,"screen")=="buy","no offer on an empty slot");Next(16);return;
                    case 16:
                        if(waited<.6)return;
                        CheckLayout(app,"offer");Shoot("buy-shuffle");Press(app,VisualIds.BuyButton);
                        Check(Coins(app)==30&&Saved==30&&Left(app,Booster.Shuffle)==1&&PlayerPrefs.GetInt(Key+".booster.shuffle",-1)==1&&Get<string>(app,"screen")=="game","the Shuffle was not bought");Next(17);return;
                    case 17:
                        if(waited<.6)return;
                        Shoot("bought");Slot(app,Booster.Hammer).GetComponent<Button>().onClick.Invoke();Next(18);return;
                    case 18:
                        if(waited<.5)return;
                        Check(Text(app,VisualIds.BuyBooster+"_TEXT")==TutorialPlan.BoosterText(Booster.Hammer)&&Text(app,VisualIds.BuyBooster+"_SHORT")=="Need 70 more coins",
                            "offer texts: "+Text(app,VisualIds.BuyBooster+"_TEXT")+" / "+Text(app,VisualIds.BuyBooster+"_SHORT"));
                        CheckLayout(app,"offer, too few coins");Shoot("buy-too-few-coins");Press(app,VisualIds.BuyButton);
                        Check(Coins(app)==30&&Left(app,Booster.Hammer)==0&&Get<string>(app,"screen")=="buy","sold without the coins");
                        Call(app,"NavigateBack");Check(Get<string>(app,"screen")=="game"&&Get<RectTransform>(app,"modal")==null,"Back does not close the offer");
                        AlmostWin(app,49,5);Next(19);return;
                    case 19: // The last level, then its replay.
                        if(Busy(app)||Settling(app,waited))return;
                        Check(Coins(app)==before+CoinRules.Reward(At(app,49))+5&&Find(app,VisualIds.DoubleCoins)!=null&&Find(app,"WIN_05")!=null,"the last level");
                        CheckLayout(app,"last win");Shoot("win-last-level");PlayWinningMove(app);Next(20);return;
                    case 20:
                        if(Busy(app)||Settling(app,waited))return;
                        Check(Coins(app)==before&&Text(app,VisualIds.WinCoins)=="(none)"&&Find(app,VisualIds.DoubleCoins)==null,"a replay paid coins");
                        Shoot("win-replay");stage=99;EditorApplication.isPlaying=false;return;
                }
            }
            catch(Exception e){Check(false,e.ToString());}
        }

        static void Finish()
        {
            EditorApplication.update-=Tick;
            if(PlayerSettings.productName==Product){PlayerPrefs.DeleteAll();PlayerPrefs.Save();} // Only ever this run's own save.
            PlayerSettings.productName=SessionState.GetString(Flag+".product","unity");
            PlayerSettings.runInBackground=SessionState.GetBool(Flag+".background",false);SessionState.EraseBool(Flag+".background");
            bool ok=failure==""&&stage==99;
            foreach(var k in new[]{".shots",".size",".product"})SessionState.EraseString(Flag+k);
            SessionState.EraseBool(Flag);SessionState.EraseInt(MobilePrototype.PlaytestCatalogPref);
            Debug.Log(ok?"[Coin smoke] PASS":"[Coin smoke] FAIL: "+(failure!=""?failure:"stopped at stage "+stage));
            if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
        }
    }
}
