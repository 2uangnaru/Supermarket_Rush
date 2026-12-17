using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SupermarketRush.Core;
using SupermarketRush.Presentation;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    // Play Mode smoke test of the Balanced candidate catalog picked through "Supermarket Rush > Playtest Catalog" (V5.2),
    // runnable in batchmode (no -quit; exit 0 = PASS):
    //   Unity -batchmode -projectPath <unity> -executeMethod SupermarketRush.EditorTools.PlayModeSmokeCandidate.Run -logFile <log>
    // Through the real input path (TryMove → Animate): New Game on a fresh candidate slot (no migration from the old or
    // production saves), Level 1 win and saved progress, Level 2 one move then Continue from the saved attempt and win,
    // Level 3 lose (progress unchanged), then the first FLASH SALE level with a landed restock. The production and
    // legacy keys must stay untouched. Touched PlayerPrefs and the EditorPrefs switch are restored afterwards.
    [InitializeOnLoad]
    public static class PlayModeSmokeCandidate
    {
        const string Flag="rush.smoke.v52", Backup="rush.smoke.v52.backup", PrefBackup="rush.smoke.v52.pref";
        static string slot{get=>SessionState.GetString(Flag+".slot","");set=>SessionState.SetString(Flag+".slot",value);}
        static string[] Keys=>new[]{"rush.progress.v1","rush.progress.v1.streak","rush.progress.v1.production","rush.progress.v1.production.streak",
            "rush.attempt.v1","rush.attempt.v1.production","rush.progress.v1"+slot,"rush.progress.v1"+slot+".streak","rush.attempt.v1"+slot};
        static double started;static int moveIndex;static List<Move> losing;static string boardAfterFirst;
        static int stage{get=>SessionState.GetInt(Flag+".stage",0);set=>SessionState.SetInt(Flag+".stage",value);}
        static int landed{get=>SessionState.GetInt(Flag+".landed",0);set=>SessionState.SetInt(Flag+".landed",value);}
        static string failure{get{var f=SessionState.GetString(Flag+".failure","");return f==""?null:f;}set=>SessionState.SetString(Flag+".failure",value??"");}
        static PlayModeSmokeCandidate()
        {
            if(!SessionState.GetBool(Flag,false))return;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=(msg,stack,type)=>{if((type==LogType.Exception||type==LogType.Error)&&failure==null)failure=msg;};
        }

        [MenuItem("Supermarket Rush/Run Play Mode Smoke (Balanced candidate)")]
        public static void Run()
        {
            var text=Resources.Load<TextAsset>(ProductionCatalog.CandidateResource);
            if(text==null){Debug.Log("[V5.2 smoke] FAIL: Resources/"+ProductionCatalog.CandidateResource+".json missing");if(Application.isBatchMode)EditorApplication.Exit(1);return;}
            var meta=JsonUtility.FromJson<CatalogMeta>(text.text);
            slot=ProductionCatalog.SlotSuffix(CatalogChoice.CandidateBalanced,meta.catalogVersion);
            SessionState.SetString(Backup,string.Join("\n",Keys.Select(k=>k+"\t"+(PlayerPrefs.HasKey(k)?(k.StartsWith("rush.attempt")?"s:"+PlayerPrefs.GetString(k):"i:"+PlayerPrefs.GetInt(k)):"-"))));
            SessionState.SetInt(PrefBackup,EditorPrefs.GetInt(MobilePrototype.PlaytestCatalogPref,-1));
            foreach(var k in Keys)PlayerPrefs.DeleteKey(k);
            // An existing player: old default 7 cleared, production 5 cleared. The candidate must start fresh anyway.
            PlayerPrefs.SetInt("rush.progress.v1",7);PlayerPrefs.SetInt("rush.progress.v1.production",5);PlayerPrefs.Save();
            EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.CandidateBalanced);
            stage=0;landed=0;failure=null;SessionState.SetBool(Flag,true);
            EditorSceneManager.OpenScene("Assets/Scenes/MobilePrototype.unity");
            EditorApplication.update+=Tick;
            EditorApplication.isPlaying=true;
        }

        static T Get<T>(object o,string name)=>(T)o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(o);
        static void Set(object o,string name,object v)=>o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).SetValue(o,v);
        static object Call(object o,string name,params object[] a)=>o.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,a);
        static void Log(string m)=>Debug.Log("[V5.2 smoke] "+m);
        static void Fail(string m){if(failure==null)failure=m;}
        static int Progress=>PlayerPrefs.GetInt("rush.progress.v1"+slot,-1);
        static bool Untouched=>PlayerPrefs.GetInt("rush.progress.v1",-1)==7&&PlayerPrefs.GetInt("rush.progress.v1.production",-1)==5&&!PlayerPrefs.HasKey("rush.attempt.v1.production");
        static bool Ready(MobilePrototype app)=>!Get<bool>(app,"busy")&&Get<string>(app,"screen")=="game";

        // Shortest move sequence to a loss (worst-case timing), for the Lose check.
        static string K(State s)=>s.Board+"|"+string.Join(",",s.Remaining.OrderBy(k=>k.Key).Select(k=>k.Key+":"+k.Value))+"|"+s.Turn+"|"+s.Stolen+"|"+(s.TimedStatus==null?"":string.Join(",",s.TimedStatus));
        static List<Move> LosingLine(Level l)
        {
            var start=RuleEngine.Start(l);var prev=new Dictionary<string,(string from,Move m)>{[K(start)]=(null,null)};
            var q=new Queue<State>();q.Enqueue(start);var states=new Dictionary<string,State>{[K(start)]=start};
            while(q.Count>0&&states.Count<200000)
            {
                var s=q.Dequeue();
                foreach(var m in RuleEngine.ValidMoves(l,s.Board))
                {
                    var t=RuleEngine.Play(l,s,m).State;if(prev.ContainsKey(K(t)))continue;
                    prev[K(t)]=(K(s),m);states[K(t)]=t;
                    if(t.Outcome==Outcome.Lose){var line=new List<Move>();for(var k=K(t);prev[k].from!=null;k=prev[k].from)line.Insert(0,prev[k].m);return line;}
                    if(t.Outcome==Outcome.Playing)q.Enqueue(t);
                }
            }
            return null;
        }

        static void Tick()
        {
            if(!EditorApplication.isPlaying){if(stage==0&&failure==null)return;Finish();return;}
            if(started==0)started=EditorApplication.timeSinceStartup;
            if(EditorApplication.timeSinceStartup-started>300)Fail("timeout at stage "+stage);
            if(failure!=null){EditorApplication.isPlaying=false;return;}
            var app=UnityEngine.Object.FindFirstObjectByType<MobilePrototype>();
            if(app==null)return;
            try
            {
                switch(stage)
                {
                    case 0:   // New Game on the candidate catalog
                    {
                        var catalog=Get<LevelCatalog>(app,"catalog");var screen=Get<string>(app,"screen");
                        if(catalog==null||screen=="loading")return;
                        var meta=Get<CatalogMeta>(app,"catalogMeta");
                        if(meta==null||meta.catalogVersion==null||!meta.catalogVersion.Contains("balanced"))Fail("candidate catalog not loaded: "+meta?.catalogVersion);
                        else if(catalog.levels.Length!=20||catalog.levels[0].id!=1||catalog.levels[2].id!=3)Fail("candidate catalog order");
                        else if(catalog.levels.Take(3).Any(RuleEngine.HasSale)||catalog.levels.Skip(3).Any(l=>!RuleEngine.HasSale(l)))Fail("SALE from Level 4 only");
                        else if(catalog.levels.Any(l=>string.IsNullOrEmpty(l.difficultyClass)||meta.For(l.id)?.measured!=l.difficultyClass))Fail("difficultyClass != official measured class");
                        else if(Progress>0||Get<ProgressFlow>(app,"progress").Cleared!=0)Fail("candidate slot inherited progress: key "+Progress+", cleared "+Get<ProgressFlow>(app,"progress").Cleared);
                        else if(!Untouched)Fail("legacy/production keys changed at boot");
                        Log("catalog "+meta?.catalogVersion+", slot "+slot+", new game (progress 0), legacy 7 and production 5 untouched");
                        var mapError=DifficultySmoke.CheckMap(app,out int baskets);
                        if(mapError!=null)Fail(mapError);else Log(baskets+" Checkout basket(s) follow the measured class");
                        Call(app,"Load",0,"normal",false);moveIndex=0;stage=1;return;
                    }
                    case 1:   // Level 1 win
                    {
                        if(!Ready(app))return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(state.Outcome!=Outcome.Playing||moveIndex>=level.expectedSolution.Length){stage=2;return;}
                        Call(app,"TryMove",level.expectedSolution[moveIndex++]);return;
                    }
                    case 2:
                    {
                        if(Get<bool>(app,"busy"))return;
                        if(Get<State>(app,"state").Outcome!=Outcome.Win)Fail("Level 1 not won");
                        else if(Progress!=1)Fail("Level 1 win not saved: "+Progress);
                        Log("Level 1 won, progress 1 saved");
                        Call(app,"Load",1,"normal",false);moveIndex=0;stage=3;return;
                    }
                    case 3:   // Level 2: one move, saved attempt
                    {
                        if(!Ready(app))return;
                        var level=Get<Level>(app,"level");
                        if(moveIndex==0){Call(app,"TryMove",level.expectedSolution[moveIndex++]);return;}
                        var state=Get<State>(app,"state");
                        if(state.Turn!=1)return;
                        if(!PlayerPrefs.HasKey("rush.attempt.v1"+slot))Fail("attempt not saved in the candidate slot");
                        boardAfterFirst=state.Board;
                        // Continue: drop the in-memory attempt, read it back from PlayerPrefs and resume the level.
                        Set(app,"savedAttempt",null);Call(app,"ReadAttempt");
                        if(Get<object>(app,"savedAttempt")==null)Fail("saved attempt could not be read back");
                        Set(app,"state",RuleEngine.Start(level));
                        Call(app,"Load",1,"resume",true);stage=4;return;
                    }
                    case 4:
                    {
                        if(!Ready(app))return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(moveIndex==1)
                        {
                            if(state.Turn!=1||state.Board!=boardAfterFirst)Fail("Continue did not restore the saved attempt (turn "+state.Turn+")");
                            else Log("Level 2 attempt saved after one move and restored by Continue");
                        }
                        if(state.Outcome!=Outcome.Playing||moveIndex>=level.expectedSolution.Length){stage=5;return;}
                        Call(app,"TryMove",level.expectedSolution[moveIndex++]);return;
                    }
                    case 5:
                    {
                        if(Get<bool>(app,"busy"))return;
                        if(Get<State>(app,"state").Outcome!=Outcome.Win)Fail("Level 2 not won after Continue");
                        else if(Progress!=2)Fail("Level 2 win not saved: "+Progress);
                        Log("Level 2 won after Continue, progress 2 saved");
                        var l3=Get<LevelCatalog>(app,"catalog").levels[2];losing=LosingLine(l3);
                        if(losing==null){Fail("no losing line on Level 3");return;}
                        Call(app,"Load",2,"normal",false);moveIndex=0;stage=6;return;
                    }
                    case 6:   // Level 3 lose
                    {
                        if(!Ready(app))return;
                        var state=Get<State>(app,"state");
                        if(moveIndex==0)
                        {
                            // Same id 3 as production Level 3 (Normal), but measured Easy in Balanced V5.2.
                            var l3=Get<Level>(app,"level");var badgeError=DifficultySmoke.CheckBadge(app,out var badge);
                            if(badgeError!=null)Fail(badgeError);
                            else if(l3.id!=3||badge!=LevelDifficultyClass.Easy||l3.GetDifficulty()!=LevelDifficulty.Normal)Fail("candidate Level 3 should show the Easy badge and the Normal basket, shows "+badge+" / "+l3.GetDifficulty());
                            Log("candidate Level 3: gameplay badge "+badge+", Checkout basket "+l3.GetDifficulty());
                        }
                        if(state.Outcome!=Outcome.Playing||moveIndex>=losing.Count){stage=7;return;}
                        Call(app,"TryMove",losing[moveIndex++]);return;
                    }
                    case 7:
                    {
                        if(Get<bool>(app,"busy"))return;
                        if(Get<State>(app,"state").Outcome!=Outcome.Lose)Fail("Level 3 losing line did not lose");
                        else if(Progress!=2)Fail("a loss changed progress: "+Progress);
                        Log("Level 3 lost in "+losing.Count+" moves, progress still 2");
                        // QA seed: unlock Level 4 (first FLASH SALE level) in the candidate slot only.
                        PlayerPrefs.SetInt("rush.progress.v1"+slot,3);PlayerPrefs.Save();
                        Set(app,"progress",new ProgressFlow(20,3,0));
                        Call(app,"Load",3,"normal",false);moveIndex=0;stage=8;return;
                    }
                    case 8:   // first FLASH SALE level
                    {
                        if(!Ready(app))return;
                        var level=Get<Level>(app,"level");var state=Get<State>(app,"state");
                        if(moveIndex==0)
                        {
                            Log("playing L"+level.id+" ("+level.name+", "+level.difficultyClass+"), "+level.saleWaves.Length+" wave(s)");
                            var badgeError=DifficultySmoke.CheckBadge(app,out var badge);
                            if(badgeError!=null)Fail(badgeError);else Log("L"+level.id+" gameplay badge "+badge+" = measured class");
                        }
                        if(state.Outcome!=Outcome.Playing||moveIndex>=level.expectedSolution.Length){stage=9;return;}
                        var move=level.expectedSolution[moveIndex++];
                        landed+=RuleEngine.Play(level,state,move).Frames.Where(f=>f.Kind==FrameKind.Sale).Sum(f=>f.Cells.Length);
                        Call(app,"TryMove",move);return;
                    }
                    case 9:
                    {
                        if(Get<bool>(app,"busy"))return;
                        if(Get<State>(app,"state").Outcome!=Outcome.Win)Fail("SALE level not won");
                        else if(landed<1)Fail("no restock landed on the winning path");
                        else if(Progress!=4)Fail("SALE win not saved: "+Progress);
                        else if(!Untouched)Fail("legacy/production keys changed by the candidate run");
                        Log("SALE level won, "+landed+" restocked item(s) landed, progress 4; legacy and production slots untouched");
                        stage=10;EditorApplication.isPlaying=false;return;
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
            bool ok=failure==null&&stage==10;string why=failure??"stopped at stage "+stage;
            SessionState.EraseBool(Flag);SessionState.EraseString(Backup);SessionState.EraseInt(PrefBackup);SessionState.EraseInt(Flag+".stage");
            SessionState.EraseInt(Flag+".landed");SessionState.EraseString(Flag+".failure");SessionState.EraseString(Flag+".slot");
            Debug.Log(ok?"[V5.2 smoke] PASS":"[V5.2 smoke] FAIL: "+why);
            if(Application.isBatchMode)EditorApplication.Exit(ok?0:1);
        }
    }
}
