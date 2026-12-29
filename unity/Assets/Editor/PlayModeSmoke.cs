using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Core;
using SupermarketRush.Presentation;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    // Play Mode smoke test of the default run (50-level journey), runnable in batchmode; RunPreviousV50 runs the same steps on
    // the V5.0 catalog (20 levels) with its pinned Level 5 and Level 6 stamp scenarios:
    //   Unity -batchmode -projectPath <unity> -executeMethod SupermarketRush.EditorTools.PlayModeSmoke.Run -logFile <log>
    // (no -quit: the test exits the editor itself with 0 = PASS, 1 = FAIL). It boots the real MobilePrototype scene,
    // checks the catalog, the save migration and fresh entry after exiting a level, then plays Level 4 through the real input path
    // (TryMove → Animate) and checks the win, saved progress, Level 5 restock stamps and Level 6 multi-cascade stamps. The editor's PlayerPrefs for the
    // touched keys are backed up and restored, so a developer's own progress is unchanged.
    [InitializeOnLoad]
    public static class PlayModeSmoke
    {
        const string Flag="rush.smoke.v5", Backup="rush.smoke.v5.backup", PrefBackup="rush.smoke.v5.pref";
        static bool previous{get=>SessionState.GetBool(Flag+".previous",false);set=>SessionState.SetBool(Flag+".previous",value);}
        static string slot{get=>SessionState.GetString(Flag+".slot",".production");set=>SessionState.SetString(Flag+".slot",value);}
        static string ProgressKey=>"rush.progress.v1"+slot;
        static string AttemptKey=>"rush.attempt.v1"+slot;
        static string[] Keys=>BaseKeys.Concat(new[]{ProgressKey,ProgressKey+".streak",ProgressKey+".character-state",AttemptKey}).Distinct().ToArray();
        // Journey levels played to a win through the real input path: a one-Rival, a multi-Rival, a new-product and the last level.
        static readonly List<int> tour=new List<int>();static int tourIndex;static int tourLanded;
        static readonly string[] BaseKeys={"rush.progress.v1","rush.progress.v1.streak","rush.progress.v1.production","rush.progress.v1.production.streak","rush.progress.v1.production.character-state","rush.attempt.v1","rush.attempt.v1.production"};
        static double started;static int moveIndex;static bool restarted,sawPreSaleStamps,sawHeldStamps,sawStampedSaleRefill;
        static readonly int[] SaleStampCells={10,16,22}; // Level 5, rows 2–4 of column 5.
        static string preSaleBoard;
        static int[] saleDropCells;
        static readonly Move[] LongCascadeMoves={new Move(2,1,3,1),new Move(2,2,2,3),new Move(5,4,5,5)};
        static int cascadeMoveIndex;
        static int[] earlyCascadeCells;
        static bool sawCascadeStamps,sawRivalStamps;
        // Survive the domain reloads around Play Mode.
        static int stage{get=>SessionState.GetInt(Flag+".stage",0);set=>SessionState.SetInt(Flag+".stage",value);}
        static int landed{get=>SessionState.GetInt(Flag+".landed",0);set=>SessionState.SetInt(Flag+".landed",value);}
        static string failure{get{var f=SessionState.GetString(Flag+".failure","");return f==""?null:f;}set=>SessionState.SetString(Flag+".failure",value??"");}
        static PlayModeSmoke()
        {
            if(!SessionState.GetBool(Flag,false))return;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=(msg,stack,type)=>{if((type==LogType.Exception||type==LogType.Error)&&failure==null)failure=msg;};
        }

        [MenuItem("Supermarket Rush/Run Play Mode Smoke (V5 default run)")]
        public static void Run()=>Begin(false);
        [MenuItem("Supermarket Rush/Run Play Mode Smoke (previous default V5.0)")]
        public static void RunPreviousV50()=>Begin(true);
        static void Begin(bool v50)
        {
            previous=v50;var choice=v50?CatalogChoice.PreviousV50:CatalogChoice.Production;
            var playable=LevelLoader.Generated(ProductionCatalog.ResourceFor(choice),out var playableMeta);
            slot=ProductionCatalog.SlotSuffix(choice,playableMeta.catalogVersion);
            // Back up the touched keys (value or absent) and seed an old-default player who cleared 3 levels.
            SessionState.SetString(Backup,string.Join("\n",Keys.Select(k=>k+"\t"+(PlayerPrefs.HasKey(k)?(k.StartsWith("rush.attempt")?"s:"+PlayerPrefs.GetString(k):"i:"+PlayerPrefs.GetInt(k)):"-"))));
            SessionState.SetInt(PrefBackup,EditorPrefs.GetInt(MobilePrototype.PlaytestCatalogPref,-1));
            EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,(int)choice);
            foreach(var k in Keys)PlayerPrefs.DeleteKey(k);
            PlayerPrefs.SetInt("rush.progress.v1",3);
            // Only the default run inherits legacy progress; another catalog starts in its own slot.
            if(v50)PlayerPrefs.SetInt(ProgressKey,3);
            var level=playable.levels[3];
            var legacyAttempt=new AttemptReplay{levelId=level.id};
            legacyAttempt.AddMove(level.expectedSolution[0],null);
            PlayerPrefs.SetString(AttemptKey,JsonUtility.ToJson(legacyAttempt));
            PlayerPrefs.Save();
            stage=0;landed=0;failure=null;SessionState.SetBool(Flag,true);
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            EditorApplication.update+=Tick;
            EditorApplication.isPlaying=true;
        }

        static T Get<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(o);
        static object Call(object o,string name,params object[] a)=>o.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,a);
        static void Log(string m)=>Debug.Log("[V5 smoke] "+m);
        static void Fail(string m){if(failure==null)failure=m;}

        static void CheckCountdown(MobilePrototype app,string expected)
        {
            var root=Get<RectTransform>(app,"rivalCountdownRoot");
            var text=Get<TMPro.TMP_Text>(app,"warning").text;
            var plain=System.Text.RegularExpressions.Regex.Replace(text,"<[^>]+>","");
            if(root.gameObject.activeSelf)
                Fail("Option 1 hides the horizontal Rival warning pill in normal gameplay");
            if(plain!=expected)
                Fail("Rival countdown state expected "+expected+", computed "+plain);
            if(expected==RivalCountdownDisplay.Safe&&Get<bool>(app,"rivalUrgent"))
                Fail("SAFE must not pulse");
            CheckThreatCells(app);
        }

        // Every announced cell carries its own number on screen, and nothing else does.
        static void CheckThreatCells(MobilePrototype app)
        {
            var expected=RivalCountdownDisplay.Cells(Get<Level>(app,"level"),Get<State>(app,"state"),Get<RivalClock>(app,"rivalClock"));
            var shown=Get<RectTransform>(app,"threatCountLayer").GetComponentsInChildren<TMPro.TMP_Text>(false).Select(t=>t.text).ToArray();
            int leaving=Get<List<CellWarning>>(app,"outgoingThreatCells").Count;
            if(!shown.Skip(leaving).SequenceEqual(expected.Select(c=>c.Text)))
                Fail("Threatened cells expected ["+string.Join(",",expected.Select(c=>c.Cell+":"+c.Text))+"], displayed ["+string.Join(",",shown)+"]");
        }

        static void CheckDiscardedRetunedAttempts(MobilePrototype app)
        {
            string attemptKey=AttemptKey,progressKey=ProgressKey;
            int cleared=PlayerPrefs.GetInt(progressKey),streak=PlayerPrefs.GetInt(progressKey+".streak");
            // Recorded first moves on the boards before the retarget balance commit.
            foreach(var (id,move) in new[]{(506,new Move(2,1,3,1)),(517,new Move(5,4,5,5)),(520,new Move(3,5,4,5))})
            {
                var old=new AttemptReplay{levelId=id,moves=new List<Move>{move},firstZoneGrabStep=1,firstZoneRetuneStep=1};
                PlayerPrefs.SetString(attemptKey,JsonUtility.ToJson(old));
                Call(app,"DiscardLegacyAttempt");
                if(PlayerPrefs.HasKey(attemptKey)||PlayerPrefs.GetInt(progressKey)!=cleared||PlayerPrefs.GetInt(progressKey+".streak")!=streak)
                    Fail("Legacy attempt cleanup L"+id+" changed player progression");
            }
        }

        static bool HasStamp(MobilePrototype app,int cell)
        {
            var stamp=Get<List<SoldOutStamp>>(app,"soldOutStamps")[cell];
            return stamp!=null&&stamp.gameObject.activeSelf;
        }

        static void CheckSettledStamps(MobilePrototype app,string board)
        {
            var tiles=Get<List<Image>>(app,"tileImages");
            for(int i=0;i<board.Length;i++)
            {
                bool empty=board[i]=='.';
                if(HasStamp(app,i)!=empty||tiles[i].raycastTarget==empty)
                    Fail("settled stamp/input mismatch at cell "+i);
            }
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying){if(stage==0&&failure==null)return;Finish();return;}
            if(started==0)started=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-started>180)Fail("timeout at stage "+stage);
            if(failure!=null){EditorApplication.isPlaying=false;return;}
            var app=UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();
            if(app==null)return;
            try
            {
                switch(stage)
                {
                    case 0:
                    {
                        var catalog=Get<LevelCatalog>(app,"catalog");var screen=Get<string>(app,"screen");
                        if(catalog==null||screen=="loading"||Get<RectTransform>(app,"loadingView")!=null)return;
                        var meta=Get<CatalogMeta>(app,"catalogMeta");
                        if(meta==null)Fail("the catalog did not load");
                        else if(catalog.levels.Length!=(previous?20:SupermarketRush.Checks.JourneyChecks.Levels)||catalog.levels[0].id!=1||catalog.levels[2].id!=3||!RuleEngine.HasSale(catalog.levels[3]))Fail("production catalog order");
                        else if(catalog.levels.Take(3).Any(RuleEngine.HasSale)||catalog.levels.Skip(3).Any(l=>!RuleEngine.HasSale(l)))Fail("SALE from Level 4 only");
                        else if(PlayerPrefs.GetInt(ProgressKey,-1)!=3)Fail("save migration: production progress "+PlayerPrefs.GetInt(ProgressKey,-1)+" != 3");
                        else if(PlayerPrefs.GetInt("rush.progress.v1",-1)!=3)Fail("legacy progress key modified");
                        else if(PlayerPrefs.HasKey(AttemptKey))Fail("legacy attempt still exists after boot");
                        else if(Get<RectTransform>(app,"mapChrome").Find("MAP_CONTINUE")!=null)Fail("Continue button present at boot");
                        if(previous)CheckDiscardedRetunedAttempts(app);
                        Log("catalog "+meta?.catalogVersion+" "+catalog.levels.Length+" levels, screen "+screen+", migrated progress 3");
                        var mapError=DifficultySmoke.CheckMap(app,out int baskets);
                        if(mapError!=null)Fail(mapError);else Log(baskets+" Checkout basket(s) follow the measured class");
                        Call(app,"SelectMapLevel",3);
                        stage=1;return;
                    }
                    case 1:
                    {
                        if(Get<bool>(app,"busy")||Get<string>(app,"screen")!="game"||Get<RectTransform>(app,"loadingView")!=null)return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(moveIndex==0)
                        {
                            var fresh=RuleEngine.Start(level);
                            if(state.Turn!=0||state.Board!=fresh.Board||state.NextSaleWave!=fresh.NextSaleWave||state.SaleCharge!=0||
                                state.Stolen!=0||!state.Remaining.OrderBy(k=>k.Key).SequenceEqual(fresh.Remaining.OrderBy(k=>k.Key)))
                                Fail("Play did not start a fresh level");
                            Log("playing L"+level.id+" ("+level.name+"), "+level.expectedSolution.Length+" moves, "+level.saleWaves.Length+" wave(s)");
                            var badgeError=DifficultySmoke.CheckBadge(app,out var badge);
                            if(badgeError!=null)Fail(badgeError);else Log("L"+level.id+" gameplay badge "+badge+" = measured class");
                        }
                        if(moveIndex==1&&!restarted)
                        {
                            if(state.Outcome!=Outcome.Playing||state.Turn!=1)Fail("expected an unfinished attempt");
                            else if(PlayerPrefs.HasKey(AttemptKey))Fail("unfinished attempt persisted");
                            Call(app,"ShowSettings","game");
                            Call(app,"ShowHome");
                            restarted=true;stage=13;return;
                        }
                        if(state.Outcome!=Outcome.Playing||moveIndex>=level.expectedSolution.Length){stage=2;return;}
                        var move=level.expectedSolution[moveIndex++];
                        var preview=RuleEngine.Play(level,state,move);
                        landed+=preview.Frames.Where(f=>f.Kind==FrameKind.Sale).Sum(f=>f.Cells.Length);
                        Call(app,"TryMove",move);
                        return;
                    }
                    case 13:
                    {
                        // Leaving a level goes through the return Loading screen (since 21/12/2026): judge the map once it is up.
                        if(Get<bool>(app,"busy")||Get<RectTransform>(app,"loadingView")!=null||Get<string>(app,"screen")=="loading"||Get<string>(app,"screen")=="game")return;
                        if(Get<string>(app,"screen")!="map"||PlayerPrefs.GetInt(ProgressKey,-1)!=3||PlayerPrefs.HasKey(AttemptKey)||
                            Get<RectTransform>(app,"mapChrome").Find("MAP_CONTINUE")!=null)Fail("exit did not return to level 4 Play");
                        Log("left the unfinished level: map, progress 3, no saved attempt");
                        Call(app,"SelectMapLevel",3);
                        moveIndex=0;landed=0;stage=1;return;
                    }
                    case 2:
                    {
                        if(Get<bool>(app,"busy"))return;
                        var state=Get<State>(app,"state");var level=Get<Level>(app,"level");
                        if(state.Outcome!=Outcome.Win)Fail("expected solution did not win in Play Mode: "+state.Outcome);
                        else if(landed<1)Fail("no restock landed on the winning path");
                        else if(PlayerPrefs.GetInt(ProgressKey,-1)!=4)Fail("win not saved: production progress "+PlayerPrefs.GetInt(ProgressKey,-1));
                        else if(PlayerPrefs.GetInt("rush.progress.v1",-1)!=3)Fail("legacy progress key modified by the production run");
                        Log("L"+level.id+" won in Play Mode, "+landed+" restocked item(s) landed, progress saved 4");
                        Call(app,"Load",1,"normal");stage=10;return;
                    }
                    case 10:
                    {
                        if(Get<bool>(app,"busy")||Get<string>(app,"screen")!="game")return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(level.id!=2||state.Turn!=0||RuleEngine.Warnings(level,state).Length!=0)Fail("Level 2 initial warning state");
                        CheckCountdown(app,"2 MOVES");
                        Call(app,"TryMove",level.expectedSolution[0]);stage=11;return;
                    }
                    case 11:
                    {
                        if(Get<bool>(app,"busy"))return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(state.Turn!=1||RuleEngine.Warnings(level,state).Length!=1)Fail("Level 2 warning activation");
                        CheckCountdown(app,"1 MOVE");
                        Call(app,"TryMove",level.expectedSolution[1]);stage=12;return;
                    }
                    case 12:
                    {
                        if(Get<bool>(app,"busy"))return;
                        var state=Get<State>(app,"state");
                        if(state.Turn!=2||state.Stolen!=4)Fail("Level 2 Rival pickup turn");
                        CheckCountdown(app,RivalCountdownDisplay.Safe);
                        // Level 3 (id 3): measured Normal by the V5.0 classifier, Easy by V5.2 (journey and Balanced candidate).
                        Call(app,"Load",2,"normal");stage=3;return;
                    }
                    case 3:
                    {
                        if(Get<bool>(app,"busy")||Get<string>(app,"screen")!="game")return;
                        var level=Get<Level>(app,"level");
                        var badgeError=DifficultySmoke.CheckBadge(app,out var badge);
                        if(level.id!=3)Fail("expected Level 3, got L"+level.id);
                        else if(badgeError!=null)Fail(badgeError);
                        else if(badge!=(previous?LevelDifficultyClass.Normal:LevelDifficultyClass.Easy)||level.GetDifficulty()!=LevelDifficulty.Normal)Fail("Level 3 shows the wrong badge: "+badge);
                        Log("production Level 3: gameplay badge "+badge+", Checkout basket "+level.GetDifficulty());
                        CheckSettledStamps(app,Get<State>(app,"state").Board);
                        CheckCountdown(app,"2 MOVES");
                        Get<FeelSettings>(app,"feel").reducedMotion=false;
                        if(!previous)
                        {
                            // Turn-based levels only: with a wall-clock timer the recorded line is the worst case, not this run.
                            var all=Get<LevelCatalog>(app,"catalog").levels;
                            var plain=Enumerable.Range(4,all.Length-4).Where(i=>!all[i].rivalEvents.Any(RuleEngine.IsTimed)).ToList();
                            tour.Clear();tour.Add(plain[0]);
                            foreach(var pick in new[]{plain.FirstOrDefault(i=>all[i].rivalEvents.Length>1),plain.FirstOrDefault(i=>string.Concat(all[i].board).Any(ch=>"GRFDBO".IndexOf(ch)>=0)),
                                plain.FirstOrDefault(i=>all[i].rows*all[i].columns>=35),
                                // Levels 31-50: the debut of the last product, a chained Super Hard, the final level.
                                plain.FirstOrDefault(i=>i>=SupermarketRush.Checks.JourneyChecks.Scheduled&&string.Concat(all[i].board).Contains("G")),
                                plain.LastOrDefault(i=>Get<CatalogMeta>(app,"catalogMeta").For(all[i].id).measured=="SuperHard"),plain.Last()})if(pick>0&&!tour.Contains(pick))tour.Add(pick);
                            tourIndex=0;stage=20;return;
                        }
                        Call(app,"Load",4,"normal");stage=4;return;
                    }
                    case 20:
                    {
                        if(Get<bool>(app,"busy"))return;
                        var catalog=Get<LevelCatalog>(app,"catalog");
                        if(tourIndex>=tour.Count)
                        {
                            // A save from the 30-level run: level 30 cleared, the map must offer level 31.
                            typeof(MobilePrototype).GetField("progress",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,new ProgressFlow(catalog.levels.Length,SupermarketRush.Checks.JourneyChecks.Scheduled));
                            Call(app,"ShowLevelMap");stage=22;return;
                        }
                        // In-memory QA unlock, so the level can be opened directly.
                        typeof(MobilePrototype).GetField("progress",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,new ProgressFlow(catalog.levels.Length,tour[tourIndex]));
                        moveIndex=0;tourLanded=0;Call(app,"Load",tour[tourIndex],"normal");stage=21;return;
                    }
                    case 22:
                    {
                        if(Get<bool>(app,"busy")||Get<string>(app,"screen")!="map"||Get<RectTransform>(app,"loadingView")!=null)return;
                        var mapError=DifficultySmoke.CheckMap(app,out int baskets);if(mapError!=null)Fail(mapError);
                        Call(app,"SelectMapLevel",SupermarketRush.Checks.JourneyChecks.Scheduled);stage=23;return;
                    }
                    case 23:
                    {
                        if(Get<bool>(app,"busy")||Get<string>(app,"screen")!="game"||Get<RectTransform>(app,"loadingView")!=null)return;
                        var level=Get<Level>(app,"level");
                        if(level.id!=931||Get<State>(app,"state").Turn!=0)Fail("a finished 30-level save did not open level 31: L"+level.id);
                        var badgeError=DifficultySmoke.CheckBadge(app,out var badge);if(badgeError!=null)Fail(badgeError);
                        Log("save with 30 levels cleared: map offers level 31, L"+level.id+" opens fresh, badge "+badge);
                        stage=9;EditorApplication.isPlaying=false;return;
                    }
                    case 21:
                    {
                        if(Get<bool>(app,"busy")||Get<RectTransform>(app,"loadingView")!=null)return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(moveIndex==0)
                        {
                            if(Get<string>(app,"screen")!="game")return;
                            if(state.Turn!=0||state.Board.Contains("."))Fail("Level "+(tour[tourIndex]+1)+" does not start full and fresh");
                            var badgeError=DifficultySmoke.CheckBadge(app,out _);if(badgeError!=null)Fail(badgeError);
                        }
                        CheckSettledStamps(app,state.Board);
                        if(state.Outcome!=Outcome.Playing||moveIndex>=level.expectedSolution.Length)
                        {
                            if(state.Outcome!=Outcome.Win)Fail("Level "+(tour[tourIndex]+1)+" recorded solution did not win: "+state.Outcome);
                            else if(tourLanded<1)Fail("Level "+(tour[tourIndex]+1)+" won without a restock");
                            Log("Level "+(tour[tourIndex]+1)+" L"+level.id+" won in "+moveIndex+" moves, "+tourLanded+" item(s) restocked, "+level.rivalEvents.Length+" Rival event(s), "+level.rows+"x"+level.columns);
                            tourIndex++;stage=20;return;
                        }
                        var move=level.expectedSolution[moveIndex++];
                        tourLanded+=RuleEngine.Play(level,state,move).Frames.Where(f=>f.Kind==FrameKind.Sale).Sum(f=>f.Cells.Length);
                        Call(app,"TryMove",move);return;
                    }
                    case 4:
                    {
                        if(Get<bool>(app,"busy")||Get<string>(app,"screen")!="game")return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(level.id!=505||state.Turn!=0)Fail("expected fresh production Level 5");
                        CheckCountdown(app,RivalCountdownDisplay.Safe);
                        CheckSettledStamps(app,state.Board);
                        Call(app,"TryMove",new Move(3,4,3,5));stage=5;return;
                    }
                    case 5:
                    {
                        if(Get<bool>(app,"busy"))return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        CheckSettledStamps(app,state.Board);
                        if(state.Turn!=1||state.SaleCharge!=0||RuleEngine.SaleWavesLeft(level,state)!=1||
                            !SaleStampCells.All(i=>state.CanRestock(i)&&HasStamp(app,i)))
                            Fail("Level 5 empty cells awaiting FLASH SALE must be stamped");
                        // The first clear finished C. It earned no energy. The next two swaps charge the sale.
                        Call(app,"TryMove",new Move(5,5,6,5));stage=51;return;
                    }
                    case 51:
                    {
                        if(Get<bool>(app,"busy"))return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        CheckSettledStamps(app,state.Board);
                        if(state.Turn!=2||state.SaleCharge!=1||RuleEngine.SaleMovesLeft(level,state)!=1)
                            Fail("Level 5 must be one charge short after the off-list match");
                        var move=new Move(2,1,3,1);
                        var preview=RuleEngine.Play(level,state,move);
                        int saleIndex=Array.FindIndex(preview.Frames.ToArray(),f=>f.Kind==FrameKind.Sale);
                        if(saleIndex<1){Fail("recorded Level 5 sale missing");return;}
                        preSaleBoard=preview.Frames[saleIndex-1].Board;
                        saleDropCells=preview.Frames[saleIndex].Cells;
                        Call(app,"TryMove",move);stage=6;return;
                    }
                    case 6:
                    {
                        if(Get<bool>(app,"busy"))
                        {
                            var animation=Get<string>(app,"activeAnimationId");
                            if(animation==VisualIds.SaleSweep)
                            {
                                CheckSettledStamps(app,preSaleBoard);
                                sawPreSaleStamps=true;
                            }
                            var groceries=Get<List<Image>>(app,"groceryImages");
                            if(animation==VisualIds.SaleDrop&&saleDropCells.All(i=>groceries[i].enabled))
                            {
                                if(saleDropCells.Any(i=>HasStamp(app,i)))sawHeldStamps=true;
                                if(saleDropCells.All(i=>!HasStamp(app,i)))sawStampedSaleRefill=true;
                            }
                            return;
                        }
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(!sawPreSaleStamps||!sawHeldStamps||!sawStampedSaleRefill||state.Turn!=3||state.SaleCharge!=0||RuleEngine.SaleWavesLeft(level,state)!=0||state.Remaining['M']!=5)
                            Fail("Level 5 FLASH SALE stamp presentation did not cover charge, descent and cascade");
                        CheckSettledStamps(app,state.Board);
                        Log("Level 5: all settled gaps stamped during sale sweep, marks held during descent and cleared at landing, cascade re-stamped empty cells");
                        // Unlock the next representative test level in the in-memory QA progression only.
                        var catalog=Get<LevelCatalog>(app,"catalog");
                        typeof(MobilePrototype).GetField("progress",BindingFlags.Instance|BindingFlags.NonPublic)
                            .SetValue(app,new ProgressFlow(catalog.levels.Length,5));
                        Call(app,"Load",5,"normal");stage=7;return;
                    }
                    case 7:
                    {
                        if(Get<bool>(app,"busy")||Get<string>(app,"screen")!="game")return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(level.id!=506)Fail("expected production Level 6 cascade scenario");
                        if(cascadeMoveIndex==0)CheckCountdown(app,"3 MOVES");
                        CheckSettledStamps(app,state.Board);
                        var move=LongCascadeMoves[cascadeMoveIndex++];
                        if(cascadeMoveIndex==LongCascadeMoves.Length)
                        {
                            var trace=RuleEngine.Play(level,state,move).Frames;
                            var firstGravity=trace.First(f=>f.Kind==FrameKind.Gravity);
                            earlyCascadeCells=Enumerable.Range(0,state.Board.Length)
                                .Where(i=>state.Board[i]!='.'&&firstGravity.Board[i]=='.').ToArray();
                            if(earlyCascadeCells.Length==0||trace.Count(f=>f.Kind==FrameKind.Match)<3||!trace.Any(f=>f.Kind==FrameKind.Grab))
                                Fail("Level 6 no longer reproduces the long cascade plus rival grab");
                            stage=8;
                        }
                        Call(app,"TryMove",move);return;
                    }
                    case 8:
                    {
                        if(Get<bool>(app,"busy"))
                        {
                            string animation=Get<string>(app,"activeAnimationId");
                            if(earlyCascadeCells.All(i=>HasStamp(app,i)))
                            {
                                if(animation==VisualIds.Match||animation==VisualIds.Square)sawCascadeStamps=true;
                                if(animation==VisualIds.Grab)sawRivalStamps=true;
                            }
                            return;
                        }
                        CheckSettledStamps(app,Get<State>(app,"state").Board);
                        if(!sawCascadeStamps||!sawRivalStamps)
                            Fail("settled gaps remained unstamped during a later cascade or rival grab");
                        Log("Level 6: early gravity gaps stamped before subsequent cascades and rival grab");
                        stage=9;EditorApplication.isPlaying=false;return;
                    }
                }
            }
            catch(Exception e){Fail(e.GetType().Name+": "+(e.InnerException?.Message??e.Message));}
        }

        static void Finish()
        {
            EditorApplication.update-=Tick;
            foreach(var line in SessionState.GetString(Backup,"").Split('\n'))
            {
                var p=line.Split('\t');if(p.Length!=2)continue;
                if(p[1]=="-")PlayerPrefs.DeleteKey(p[0]);
                else if(p[1].StartsWith("s:"))PlayerPrefs.SetString(p[0],p[1].Substring(2));
                else PlayerPrefs.SetInt(p[0],int.Parse(p[1].Substring(2)));
            }
            PlayerPrefs.Save();
            int pref=SessionState.GetInt(PrefBackup,-1);
            if(pref<0)EditorPrefs.DeleteKey(MobilePrototype.PlaytestCatalogPref);else EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,pref);
            bool ok=failure==null&&stage==9;string why=failure??"stopped at stage "+stage;
            SessionState.EraseBool(Flag);SessionState.EraseBool(Flag+".previous");SessionState.EraseString(Flag+".slot");SessionState.EraseString(Backup);SessionState.EraseInt(PrefBackup);SessionState.EraseInt(Flag+".stage");SessionState.EraseInt(Flag+".landed");SessionState.EraseString(Flag+".failure");
            Debug.Log(ok?"[V5 smoke] PASS":"[V5 smoke] FAIL: "+why);
            if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
        }
    }
}
