using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Analytics;

namespace SupermarketRush.Checks
{
    // Timed rival rules, simulated clock, replay, analysis and designer. Shared by .NET, Mono and Unity runners.
    public static class TimedRivalChecks
    {
        public static int Run(LevelCatalog catalog,LevelCatalog timePack,Action<string> log)
        {
            int n=0;
            void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Timed: "+message);}
            void Throws(Action a,string message){try{a();}catch(ArgumentException){n++;return;}throw new InvalidOperationException("Timed: "+message);}
            Level L(int id)=>TimedRivalDesigner.Clone(catalog.levels.Single(x=>x.id==id));
            Level Timed(int id,string mode=RivalMode.Time,float seconds=8,string expiry=RivalMode.NextMove)
            {var l=L(id);var e=l.rivalEvents[0];e.mode=mode;e.timerSeconds=seconds;e.expiry=expiry;return l;}
            string Core(State s)=>s.Board+"|"+string.Join(",",s.Remaining.OrderBy(k=>k.Key).Select(k=>k.Key+":"+k.Value))+"|"+s.Turn+"|"+s.Stolen+"|"+s.Outcome;
            bool RivalAfterPlayer(TurnResult r)
            {
                bool rival=false;
                foreach(var f in r.Frames){if(f.Source=="rival")rival=true;else if(rival)return false;}
                return true;
            }
            bool WinBeforeRival(TurnResult r)
            {
                bool won=false;
                foreach(var f in r.Frames){if(won&&(f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss))return false;if(f.Remaining.Values.All(v=>v==0))won=true;}
                return true;
            }
            var none=new bool[1];var all=new[]{true};

            // 1. Turn levels are untouched: no timed state, flags are ignored, keys keep the legacy format.
            foreach(var l in catalog.levels)
            {
                var s=RuleEngine.Start(l);Check(s.TimedStatus==null,"legacy state has no timer status");
                foreach(var m in l.expectedSolution)
                {
                    var a=RuleEngine.Play(l,s,m);var b=RuleEngine.Play(l,s,m,new bool[l.rivalEvents.Length]);
                    Check(a.State.Key==b.State.Key&&a.Frames.Count==b.Frames.Count,"flags ignored for turn mode L"+l.id);
                    Check(RivalAfterPlayer(a)&&WinBeforeRival(a),"turn L"+l.id+" rival after player and never after a win");
                    s=a.State;
                }
            }
            // 2. Worst-case timing (null flags) equals turn mode with countdown = floor, for every rival level.
            foreach(var src in catalog.levels.Where(x=>x.rivalEvents.Length>0))
            {
                var t=Timed(src.id);var st=RuleEngine.Start(src);var tt=RuleEngine.Start(t);
                Check(Core(st)==Core(tt),"timed start equals turn start L"+src.id);
                foreach(var m in src.expectedSolution)
                {
                    var a=RuleEngine.Play(src,st,m);var b=RuleEngine.Play(t,tt,m);
                    Check(b.Valid&&Core(a.State)==Core(b.State),"worst-case timed replay equals turn replay L"+src.id);
                    Check(RivalAfterPlayer(b)&&WinBeforeRival(b),"timed L"+src.id+" rival after player and never after a win");
                    st=a.State;tt=b.State;
                }
                Check(tt.Outcome==Outcome.Win,"timed worst-case replay wins L"+src.id);
                var sa=Solver.Solve(src,null,200000);var sb=Solver.Solve(t,null,200000);
                Check(sa.Status==sb.Status&&sa.MinMoves==sb.MinMoves,"solver agrees under worst-case timing L"+src.id);
            }
            // 3. Hybrid timing on L7 (trigger 0, floor 2).
            {
                var l=Timed(7);var s=RuleEngine.Start(l);
                Check(s.TimedStatus[0]==0&&RuleEngine.Warnings(l,s).Length==1,"active from turn 0");
                Check(RuleEngine.FloorMovesLeft(l,s,l.rivalEvents[0])==2,"floor counts guaranteed moves");
                var m=l.expectedSolution;
                var a=RuleEngine.Play(l,s,m[0],none);var b=RuleEngine.Play(l,a.State,m[1],none);
                Check(!a.Frames.Concat(b.Frames).Any(f=>f.Source=="rival"),"no grab while the timer runs, even past the floor");
                Check(b.State.Outcome!=Outcome.Playing||(b.State.TimedStatus[0]==0&&RuleEngine.Warnings(l,b.State).Length==1),"threat stays announced until the rival acts");
                if(b.State.Outcome==Outcome.Playing)
                {
                    var c=RuleEngine.Play(l,b.State,RuleEngine.ValidMoves(l,b.State.Board)[0],all);
                    Check(c.Frames.Any(f=>f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss)||c.State.Outcome==Outcome.Win,"rival acts right after the first move input after time out");
                    Check(c.State.Outcome==Outcome.Win||c.State.TimedStatus[0]==RivalStatus.Done,"event done after acting");
                    Check(RivalAfterPlayer(c),"the late move resolves fully before the rival acts");
                }
                var d=RuleEngine.Play(l,s,m[0],all);
                Check(!d.Frames.Any(f=>f.Source=="rival"),"time out before the floor: rival waits for the guaranteed moves");
                var e=RuleEngine.Play(l,d.State,m[1],all);
                Check(e.Frames.Any(f=>f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss)||e.State.Outcome==Outcome.Win,"rival acts after the floor move");
                Check(!RuleEngine.Expire(l,s,0).Valid,"next-move expiry never acts without a move");
            }
            // 4. Immediate expiry acts on an idle board once the floor is met, without consuming a turn.
            {
                var l=Timed(7,expiry:RivalMode.Immediate);var s=RuleEngine.Start(l);
                Check(!RuleEngine.Expire(l,s,0).Valid&&!RuleEngine.CanExpire(l,s,0),"immediate waits for the floor");
                var a=RuleEngine.Play(l,s,l.expectedSolution[0],none).State;var b=RuleEngine.Play(l,a,l.expectedSolution[1],none).State;
                if(b.Outcome==Outcome.Playing)
                {
                    Check(RuleEngine.CanExpire(l,b,0),"floor met: expiry allowed");
                    var x=RuleEngine.Expire(l,b,0);
                    Check(x.Valid&&x.State.Turn==b.Turn&&x.Frames[0].Source=="rival"&&x.State.TimedStatus[0]==RivalStatus.Done,"expiry grabs without a move");
                    Check(!RuleEngine.Expire(l,x.State,0).Valid,"expiry happens once");
                    Check(x.State.Stolen-b.Stolen==x.Frames.Where(f=>f.Kind==FrameKind.Grab).Sum(f=>f.Cells.Length),"expiry stolen count");
                }
            }
            // 5. Triggered activation: the threat appears only after the condition is met by a resolved turn.
            {
                var l=Timed(7,RivalMode.Triggered);var e=l.rivalEvents[0];
                e.activateItem=l.goals.First(g=>g.item!=e.target).item;e.activateCount=1;
                RuleEngine.Validate(l);var s=RuleEngine.Start(l);
                Check(s.TimedStatus[0]==RivalStatus.Pending&&RuleEngine.Warnings(l,s).Length==0,"triggered starts silent");
                var item=e.activateItem[0];int goal=l.goals.First(g=>g.item[0]==item).count;
                var path=Solver.Solve(l,null,200000).Solution;
                foreach(var m in path)
                {
                    var r=RuleEngine.Play(l,s,m,none);s=r.State;
                    if(s.Outcome!=Outcome.Playing)break;
                    bool met=goal-s.Remaining[item]>=e.activateCount;
                    Check(met==(s.TimedStatus[0]!=RivalStatus.Pending),"activation follows the collected count");
                    if(met){Check(RuleEngine.Warnings(l,s).Length==1||s.TimedStatus[0]==RivalStatus.Done,"announced once active");break;}
                }
            }
            // 6. Validation keeps timer data explicit.
            {
                var a=L(7);a.rivalEvents[0].timerSeconds=8;Throws(()=>RuleEngine.Validate(a),"turn mode rejects a timer");
                var b=Timed(7,seconds:2);Throws(()=>RuleEngine.Validate(b),"timer below minimum");
                var c=Timed(7,expiry:"later");Throws(()=>RuleEngine.Validate(c),"unknown expiry");
                var d=Timed(7,RivalMode.Triggered);Throws(()=>RuleEngine.Validate(d),"triggered needs a goal item");
                var e=Timed(7,"realtime");Throws(()=>RuleEngine.Validate(e),"unknown mode");
                var f=Timed(7);f.rivalEvents[0].activateItem="T";f.rivalEvents[0].activateCount=1;Throws(()=>RuleEngine.Validate(f),"activation only in triggered mode");
            }
            // 7. Simulated clock: active time only, announce period, single expiry report, sampling at input.
            {
                var l=Timed(7);var s=RuleEngine.Start(l);var clock=new RivalClock(l);clock.Sync(s);
                Check(clock.Active(0)&&clock.Remaining(0)==8&&clock.Announcing(0),"full time shown while announcing");
                Check(clock.Tick(5,false).Count==0&&clock.ElapsedSeconds(0)==0,"paused or busy time never counts");
                Check(clock.Tick(9.4,true).Count==0&&!clock.Expired(0),"announce + timer not yet elapsed");
                Check(!clock.ExpiredFlags()[0],"input just before zero is in time");
                var hit=clock.Tick(0.2,true);Check(hit.Count==1&&hit[0]==0&&clock.Expired(0)&&clock.Remaining(0)==0,"expiry reported");
                Check(clock.Tick(1,true).Count==0,"expiry reported once");
                var next=RuleEngine.Play(l,s,l.expectedSolution[0],clock.ExpiredFlags()).State;clock.Sync(next);
                Check(clock.Expired(0),"timer keeps running across moves of the same threat");
            }
            // 8. Replay determinism through the same code path as the runtime.
            {
                var l=Timed(7);var moves=Solver.Solve(l,null,200000).Solution;
                List<TimedInput> Inputs(double sec)=>moves.Select(m=>new TimedInput(sec,m)).ToList();
                var log1=new List<TimedReplayStep>();var log2=new List<TimedReplayStep>();
                var r1=TimedReplay.Run(l,Inputs(3),log1);var r2=TimedReplay.Run(l,Inputs(3),log2);
                Check(r1.Key==r2.Key&&log1.Count==log2.Count&&log1.Zip(log2,(x,y)=>x.Kind==y.Kind&&x.Turn==y.Turn&&x.Stolen==y.Stolen).All(x=>x),"replay is deterministic");
                var slow=TimedReplay.Run(l,Inputs(20));var turn=Replay(catalog.levels.Single(x=>x.id==7),moves);
                Check(Core(slow)==Core(turn),"a player slower than the timer gets exactly the turn-mode game");
                var li=Timed(7,expiry:RivalMode.Immediate);var logI=new List<TimedReplayStep>();
                TimedReplay.Run(li,new[]{new TimedInput(1,moves[0]),new TimedInput(1,moves[1]),new TimedInput(30,moves.Length>2?moves[2]:moves[1])},logI);
                Check(logI.Count(x=>x.Kind=="expire")<=1,"immediate expiry recorded at most once");
            }
            // 9. Packs compose without editing the approved catalog.
            {
                var extra=new LevelCatalog{schemaVersion=2,levels=new[]{L(7)},progression=new[]{1,2,107}};
                extra.levels[0].id=107;
                var c=LevelPacks.Compose(catalog,extra);
                Check(c.levels.Length==catalog.levels.Length+1&&c.levels[2].id==107&&c.levels[3].id==3,"progression inserts pack levels");
                Check(catalog.levels.Length==15&&catalog.levels[2].id==3,"base catalog untouched");
                var dup=new LevelCatalog{schemaVersion=2,levels=new[]{L(7)}};
                Throws(()=>LevelPacks.Compose(catalog,dup),"duplicate ids rejected");
            }
            // 10. Analytics for timed threats.
            {
                var events=new List<PlaytestEvent>();long tick=0;
                var l=Timed(7,expiry:RivalMode.Immediate);var tr=new PlaytestTracker("timed",events.Add,()=>tick);var s=RuleEngine.Start(l);
                tr.Begin(l,s);
                Check(events.Any(e=>e.name=="rival_timer_start"&&e.timerMs==8000&&e.quantity==2&&e.mode==RivalMode.Time),"timer start announced");
                var a=RuleEngine.Play(l,s,l.expectedSolution[0],none);tr.Commit(a,0,none);
                var b=RuleEngine.Play(l,a.State,l.expectedSolution[1],none);tr.Commit(b,0,none);
                if(b.State.Outcome==Outcome.Playing)
                {
                    tr.TimerExpired(l,0);var x=RuleEngine.Expire(l,b.State,0);tr.CommitRival(x);
                    Check(events.Any(e=>e.name=="rival_timer_expire")&&events.Count(e=>(e.name=="rival_grab"||e.name=="rival_miss")&&e.source=="timer")==1,"expiry grab tracked");
                    Check(events.Last(e=>e.name=="swap_valid").turn==b.State.Turn,"expiry does not consume a turn");
                }
                Check(events.All(e=>e.schema==2),"schema 2");
            }
            // 11. Time analysis: consistency with turn mode and determinism.
            {
                var l=Timed(7);var opt=new TimeAnalysisOptions();
                var r1=TimeAnalysis.Analyze(l,PlayerProfile.Defaults,opt);var r2=TimeAnalysis.Analyze(l,PlayerProfile.Defaults,opt);
                Check(r1.Status=="ok"&&r1.LogicalWorst&&r1.RobustAnyTiming,"L7 timed robust");
                Check(r1.Profiles.Zip(r2.Profiles,(x,y)=>x.Win==y.Win&&x.Clutch==y.Clutch).All(x=>x),"analysis deterministic");
                var turn=TimeAnalysis.Analyze(catalog.levels.Single(x=>x.id==7),PlayerProfile.Defaults,opt);
                var baseline=TimeAnalysis.Analyze(l,PlayerProfile.Defaults,new TimeAnalysisOptions{TurnBaseline=true});
                Check(turn.Profiles.Zip(baseline.Profiles,(x,y)=>Math.Abs(x.Win-y.Win)<1e-9).All(x=>x),"turn baseline equals the turn level");
                Check(r1.Profiles.All(p=>p.PerfectWin>=p.Win-1e-9&&p.Win>=0&&p.Win<=1+1e-9),"probabilities bounded");
                Check(r1.Profiles.All(p=>p.Win>=baseline.Get(p.Profile).Win-0.03),"floor = turn countdown keeps every profile near turn mode");
                Check(Math.Abs(TimeAnalysis.RescueMargin(PlayerProfile.Defaults[4],60,1,6)-1)<1e-3&&TimeAnalysis.RescueMargin(PlayerProfile.Defaults[0],3,4,6)<0.05,"rescue margin bounds");
            }
            // 12. Designer: keeps the timer only where it adds tension without unfairness.
            {
                var ok=TimedRivalDesigner.Recommend(L(7),0,TimedIntent.Tension);
                Check(ok.UseTimer&&ok.Best.Floor>=ok.RequiredDepth&&ok.Best.Report.RobustAnyTiming,"L7 accepts a fair timer");
                var applied=ok.Apply(L(7));RuleEngine.Validate(applied);Check(RuleEngine.IsTimed(applied.rivalEvents[0]),"apply sets the timer");
                var no=TimedRivalDesigner.Recommend(L(4),0,TimedIntent.Tension);
                Check(!no.UseTimer&&no.Rationale.Length>0,"L4 tight gravity rescue keeps turn mode");
                var intro=TimedRivalDesigner.Recommend(L(7),0,TimedIntent.Intro);
                Check(intro.Candidates.Where(c=>c.Expiry==RivalMode.Immediate).All(c=>!c.Pass),"intro never uses immediate expiry");
                Check(intro.Candidates.Where(c=>c.Pass).All(c=>c.Report.Profiles[0].PostTimeoutRecoverability>=0.30),"intro timers are forgiving after time out");
            }
            // 13. Time rival pack (when provided): valid, replayable, robust and inside its designer gates.
            if(timePack!=null)
            {
                Check(timePack.schemaVersion==LevelPacks.TimeRivalSchema,"pack schema");
                var composed=LevelPacks.Compose(catalog,timePack);Check(composed.levels.Length==catalog.levels.Length+timePack.levels.Length,"pack composes");
                foreach(var l in timePack.levels)
                {
                    RuleEngine.Validate(l);Check(l.id>100,"pack ids above the prototype range");
                    var s=RuleEngine.Start(l);
                    foreach(var m in l.expectedSolution){var r=RuleEngine.Play(l,s,m);Check(r.Valid,"pack replay L"+l.id);s=r.State;}
                    Check(s.Outcome==Outcome.Win,"pack replay wins L"+l.id);
                    var sol=Solver.Solve(l,null,200000);
                    Check(sol.States==l.verification.states&&sol.MinMoves==l.verification.minMoves&&sol.WinningTerminalStates==l.verification.winningTerminalStates&&
                        sol.ValidFirstMoves==l.verification.validFirstMoves&&sol.WinningStealCounts.SequenceEqual(l.verification.winningStealCounts),"pack verification L"+l.id);
                    if(l.rivalEvents.Any(RuleEngine.IsTimed))
                    {
                        var r=TimeAnalysis.Analyze(l,Array.Empty<PlayerProfile>());
                        Check(r.Status=="ok"&&r.RobustAnyTiming,"pack timed level winnable for every timing L"+l.id);
                    }
                }
            }
            log("PASS timed rival: "+n+" assertions");
            return n;

            State Replay(Level l,IEnumerable<Move> moves){var s=RuleEngine.Start(l);foreach(var m in moves){if(s.Outcome!=Outcome.Playing)break;s=RuleEngine.Play(l,s,m).State;}return s;}
        }
    }
}
