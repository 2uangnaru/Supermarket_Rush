using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Analytics;
using SupermarketRush.Presentation;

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
                var same=RuleEngine.ValidMoves(l,s.Board).Select(m=>RuleEngine.Play(l,s,m,clock.ExpiredFlags()).State)
                    .First(x=>x.Outcome==Outcome.Playing&&x.RetargetTurn(0)<0);
                clock.Sync(same);
                Check(clock.Expired(0),"timer keeps running across moves of the same threat");
                var next=RuleEngine.Play(l,s,l.expectedSolution[0],all).State;clock.Sync(next);
                Check(next.RetargetTurn(0)==next.Turn&&!clock.Expired(0)&&clock.Remaining(0)==8&&clock.Announcing(0),
                    "replacement warning restarts the full timer");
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
                Check(events.All(e=>e.schema==3),"schema 3");
            }
            // 11. Time analysis: consistency with turn mode and determinism.
            {
                var l=Timed(7);var opt=new TimeAnalysisOptions();
                var r1=TimeAnalysis.Analyze(l,PlayerProfile.Defaults,opt);var r2=TimeAnalysis.Analyze(l,PlayerProfile.Defaults,opt);
                Check(r1.Status=="ok"&&r1.LogicalWorst&&r1.RobustAnyTiming,"L7 timed robust");
                Check(r1.Profiles.Zip(r2.Profiles,(x,y)=>x.Win==y.Win&&x.LastSecond==y.LastSecond&&x.Overtime==y.Overtime).All(x=>x),"analysis deterministic");
                var turn=TimeAnalysis.Analyze(catalog.levels.Single(x=>x.id==7),PlayerProfile.Defaults,opt);
                var baseline=TimeAnalysis.Analyze(l,PlayerProfile.Defaults,new TimeAnalysisOptions{TurnBaseline=true});
                Check(turn.Profiles.Zip(baseline.Profiles,(x,y)=>Math.Abs(x.Win-y.Win)<1e-9).All(x=>x),"turn baseline equals the turn level");
                Check(r1.Profiles.All(p=>p.PerfectWin>=p.Win-1e-9&&p.Win>=0&&p.Win<=1+1e-9),"probabilities bounded");
                Check(r1.Profiles.All(p=>p.Win>=baseline.Get(p.Profile).Win-0.03),"floor = turn countdown keeps every profile near turn mode");
                Check(Math.Abs(TimeAnalysis.RescueMargin(PlayerProfile.Defaults[4],60,1,6)-1)<1e-3&&TimeAnalysis.RescueMargin(PlayerProfile.Defaults[0],3,4,6)<0.05,"rescue margin bounds");
            }
            // 12. Designer: keeps the timer only where it adds tension without unfairness.
            {
                var ok=TimedRivalDesigner.Recommend(L(9),0,TimedIntent.Tension);
                Check(ok.UseTimer&&ok.Best.Floor>=ok.RequiredDepth&&ok.Best.Report.RobustAnyTiming,"L9 accepts a fair timer");
                var applied=ok.Apply(L(9));RuleEngine.Validate(applied);Check(RuleEngine.IsTimed(applied.rivalEvents[0]),"apply sets the timer");
                var deferred=TimedRivalDesigner.Recommend(L(7),0,TimedIntent.Tension);
                Check(!deferred.UseTimer&&deferred.Rationale.Length>0,"L7 keeps turn mode when a replacement warning reduces timer tension");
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
            // 14. Timing families and floor 0 (true timing): the rival may act at turn 0 on an idle board.
            {
                Check(RuleEngine.Timing(L(7).rivalEvents[0])==RivalTiming.Turn&&RuleEngine.Timing(Timed(7).rivalEvents[0])==RivalTiming.Hybrid&&
                      RuleEngine.Timing(Timed(7,expiry:RivalMode.Immediate).rivalEvents[0])==RivalTiming.True,"timing families");
                var z=L(7);z.rivalEvents[0].countdown=0;Throws(()=>RuleEngine.Validate(z),"turn mode keeps countdown >= 1");
                var t=Timed(7,expiry:RivalMode.Immediate);t.rivalEvents[0].countdown=0;RuleEngine.Validate(t);var s=RuleEngine.Start(t);
                Check(RuleEngine.CanExpire(t,s,0)&&RuleEngine.FloorMovesLeft(t,s,t.rivalEvents[0])==0,"true floor 0: expiry allowed before any move");
                var x=RuleEngine.Expire(t,s,0);
                Check(x.Valid&&x.State.Turn==0&&x.Frames.All(f=>f.Source=="rival")&&x.State.TimedStatus[0]==RivalStatus.Done,"true floor 0 grabs at turn 0 without a move");
                var h=Timed(7);h.rivalEvents[0].countdown=0;RuleEngine.Validate(h);var hs=RuleEngine.Start(h);
                Check(!RuleEngine.Expire(h,hs,0).Valid,"hybrid floor 0 still waits for a move");
                var hm=RuleEngine.Play(h,hs,h.expectedSolution[0],all);
                Check(hm.State.Outcome==Outcome.Win||hm.Frames.Any(f=>f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss)||
                    hm.State.RetargetTurn(0)==hm.State.Turn,"hybrid floor 0 acts or reannounces an empty zone after the first late move");
                var r=TimeAnalysis.Analyze(t,Array.Empty<PlayerProfile>());Check(r.Status=="ok","analysis handles floor 0");
                var sol=Solver.Solve(t,null,200000);Check(sol.Status=="solvable"||sol.Status=="unsolvable","solver handles floor 0");
            }
            // 14b. The rival takes every item in its zone: time metrics count a grab as lost only when it takes a grocery
            // the list still needs. L7 top row is M C E E C, list C7 T3; (1,1) can only ever hold its milk or nothing.
            {
                var t=Timed(7,expiry:RivalMode.Immediate);t.rivalEvents[0].countdown=0;
                t.rivalEvents[0].zone=new[]{new Cell{row=1,column=1}};RuleEngine.Validate(t);var s=RuleEngine.Start(t);
                var off=RuleEngine.ExpireState(t,s,0);
                Check(off.Stolen==1&&!TimeAnalysis.TookNeeded(t,s,off,f=>RuleEngine.ExpireState(t,s,0,f),0),"grabbing off-list milk is not a lost grocery");
                var r=TimeAnalysis.Analyze(t,PlayerProfile.Defaults);
                Check(r.Profiles.All(p=>p.LostToClock==0)&&r.Profiles.Any(p=>p.TimePressure>0),"clock runs out on off-list milk: no loss to the clock");
                var listed=Timed(7,expiry:RivalMode.Immediate);listed.rivalEvents[0].countdown=0;
                listed.rivalEvents[0].zone=new[]{new Cell{row=1,column=2}};RuleEngine.Validate(listed);
                var need=RuleEngine.ExpireState(listed,s,0);
                Check(need.Stolen==1&&TimeAnalysis.TookNeeded(listed,s,need,f=>RuleEngine.ExpireState(listed,s,0,f),0),"grabbing a needed cheese is a lost grocery");
                // Two parallel events grab on the same move: a turn event takes the needed cheese at (1,2) while the
                // late timed event only takes off-list milk at (1,1). The loss belongs to the turn event, not the clock.
                var both=Timed(7);var clockEvent=both.rivalEvents[0];clockEvent.countdown=1;clockEvent.zone=new[]{new Cell{row=1,column=1}};
                both.rivalEvents=new[]{new RivalEvent{triggerTurn=0,countdown=1,capacity=1,target="C",zone=new[]{new Cell{row=1,column=2}}},clockEvent};
                RuleEngine.Validate(both);var bs=RuleEngine.Start(both);var late=new[]{true,true};bool sameMove=false;
                foreach(var m in RuleEngine.ValidMoves(both,bs.Board))
                {
                    var frames=new List<Frame>();var next=RuleEngine.Advance(both,bs,m,frames,late);
                    var grabs=frames.Where(f=>f.Kind==FrameKind.Grab).ToList();
                    if(grabs.Count!=2||!grabs.Any(f=>f.Event==0&&f.Counts.ContainsKey('C'))||
                       grabs.Any(f=>f.Event==1&&f.Counts.Keys.Any(c=>c!='M')))continue;
                    sameMove=true;
                    Check(TimeAnalysis.TookNeeded(both,bs,next,f=>RuleEngine.Advance(both,bs,m,f,late),0)&&
                          !TimeAnalysis.TookNeeded(both,bs,next,f=>RuleEngine.Advance(both,bs,m,f,late),1),
                        "same-move grabs: the needed cheese is the turn event's loss, not the clock's");
                    break;
                }
                Check(sameMove,"two parallel events grab on the same move");
            }
            // 15. Bounded-cognition bots: Beginner is limited by what it perceives, not just noisier than optimal.
            {
                var b=PlayerProfile.Defaults[0];var e=PlayerProfile.Defaults[PlayerProfile.Defaults.Length-1];
                Check(b.Kind==PolicyKind.Heuristic&&b.PlanDepth==1&&!b.SeesGravity&&!b.SeesCascade&&b.RedZoneAttention<1,"beginner has bounded perception");
                Check(e.Kind==PolicyKind.Optimal&&new PlayerProfile("X",3,0.1).Kind==PolicyKind.Optimal,"legacy profiles stay optimal");
                Check(PlayerProfile.Defaults.Skip(1).All(p=>p.MedianSeconds<=b.MedianSeconds),"beginner is the slowest");
                var l4=L(4);var noisyOptimal=new PlayerProfile("NoisyOptimal",b.MedianSeconds,b.Epsilon,b.Sigma);
                var sighted=PlayerProfile.Heuristic("Sighted",b.MedianSeconds,b.Epsilon,1,true,true,b.RedZoneAttention,b.Temperature,b.Sigma);
                var r=TimeAnalysis.Analyze(l4,new[]{b,sighted,noisyOptimal});
                Check(r.Get("Beginner").Win<r.Get("NoisyOptimal").Win-0.2,"beginner is far from the optimal policy with the same noise (gravity level)");
                // L4 needs a two-move gravity plan: perception alone (depth 1) is not enough, planning + perception is.
                double planner=TimeAnalysis.Analyze(l4,new[]{PlayerProfile.Heuristic("Planner",b.MedianSeconds,b.Epsilon,2,true,true,b.RedZoneAttention,b.Temperature,b.Sigma)}).Profiles[0].Win;
                Check(planner>r.Get("Beginner").Win+0.3&&planner>r.Get("Sighted").Win+0.3,"two-move planning with gravity perception solves the gravity rescue");
            }
            // 16. Rescue moments are split and never double counted.
            {
                var opt=new TimeAnalysisOptions();
                foreach(var l in new[]{Timed(7),Timed(7,expiry:RivalMode.Immediate)})
                {
                    var r=TimeAnalysis.Analyze(l,PlayerProfile.Defaults,opt);
                    Check(r.Profiles.All(p=>p.LastTurn==0),"last-turn rescue exists only in the turn baseline");
                    Check(r.Profiles.All(p=>p.LastSecond>=0&&p.Overtime>=0&&p.LastSecond+p.Overtime<=p.Saved+1e-9),"last-second and overtime are exclusive rescues");
                    Check(r.Profiles.All(p=>p.Activated>0.999),"time-activated threat is always active");
                }
                var bl=TimeAnalysis.Analyze(Timed(7),PlayerProfile.Defaults,new TimeAnalysisOptions{TurnBaseline=true});
                Check(bl.Profiles.All(p=>p.LastSecond==0&&p.Overtime==0&&p.LastTurn<=p.Saved+1e-9),"turn baseline only has last-turn rescues");
                var flash=Timed(7,RivalMode.Triggered);var fe=flash.rivalEvents[0];fe.activateItem=flash.goals.First(g=>g.item!=fe.target).item;
                fe.activateCount=flash.goals.First(g=>g.item==fe.activateItem).count;
                var fr=TimeAnalysis.Analyze(flash,PlayerProfile.Defaults,opt);
                Check(fr.Status=="ok"&&fr.Profiles.All(p=>p.Activated>=0&&p.Activated<=1+1e-9),"triggered activation share bounded");
            }
            // 17. Designer gates by timing family.
            {
                var t=Timed(7,expiry:RivalMode.Immediate);
                var j=TimedRivalDesigner.Evaluate(t,0,TimedIntent.Intro);
                Check(!j.Pass&&j.Fails.Any(f=>f.Contains("hybrid")),"intro rejects true timing");
                if(TimedRivalDesigner.Surplus(t,t.rivalEvents[0])<1)
                    Check(TimedRivalDesigner.Evaluate(t,0,TimedIntent.Tension).Fails.Any(f=>f.Contains("hàng dư")),"true timing needs surplus");
                var rec=TimedRivalDesigner.Recommend(L(7),0,TimedIntent.Tension,new TimedDesignOptions{Timers=new float[]{8},Expiries=new[]{RivalMode.Immediate}});
                Check(rec.Candidates.Any(c=>c.Floor==0&&c.Timing==RivalTiming.True),"true candidates start from floor 0");
                Check(rec.Candidates.All(c=>c.Floor<=rec.TurnCountdown),"floors stay within the turn countdown");
            }
            // 18. Reproducible generator: same request => same drafts; drafts are valid, verified and marked as drafts.
            {
                var q=new SupermarketRush.Core.Generation.GenerateRequest{Intent=SupermarketRush.Core.Generation.RescueIntent.Direct,Seed=7,Attempts=150,Want=1};
                var a=SupermarketRush.Core.Generation.DesignIntentGenerator.Generate(q);var b=SupermarketRush.Core.Generation.DesignIntentGenerator.Generate(q);
                Check(a.Count==b.Count&&a.Select(x=>SupermarketRush.Core.Generation.LevelGenerator.Fingerprint(x.Level))
                    .SequenceEqual(b.Select(x=>SupermarketRush.Core.Generation.LevelGenerator.Fingerprint(x.Level))),"generator deterministic");
                Check(a.Count==1,"direct turn draft found within budget");
                foreach(var g in a)
                {
                    RuleEngine.Validate(g.Level);Check(g.Level.designIntent.StartsWith("GENERATED-DRAFT",StringComparison.Ordinal),"draft is marked");
                    var s=RuleEngine.Start(g.Level);foreach(var m in g.Level.expectedSolution)s=RuleEngine.Play(g.Level,s,m).State;
                    Check(s.Outcome==Outcome.Win&&g.Level.verification.minMoves==g.Level.expectedSolution.Length,"draft solution verified");
                }
                var fs=SupermarketRush.Core.Generation.GenSpec.For(SupermarketRush.Core.Generation.RescueIntent.FlashSale);
                var rng=new SupermarketRush.Core.Generation.GenRng(3);Level f=null;
                for(int i=0;i<50&&f==null;i++)f=SupermarketRush.Core.Generation.MotifMethod.Propose(fs,rng);
                Check(f!=null,"flash sale motif proposes boards");
                RuleEngine.Validate(f);var fe=f.rivalEvents[0];
                Check(RuleEngine.IsTriggered(fe)&&f.goals.Length==2&&RuleEngine.Start(f).TimedStatus[0]==RivalStatus.Pending,"flash sale starts silent with a second order");
                Check(fe.zone.All(z=>z.row>f.rows-2),"flash sale zone sits at the bottom");
                var g7=SupermarketRush.Core.Generation.RescueGraph.Build(L(7));
                Check(g7.Complete&&g7.Root.Val==SupermarketRush.Core.Generation.GraphValue.Win,"rescue graph solves L7");
                var tr=RuleEngine.Play(L(7),RuleEngine.Start(L(7)),L(7).expectedSolution[0]);
                Check(SupermarketRush.Core.Generation.IdentityTracker.Track(L(7),RuleEngine.Start(L(7)).Board,tr,g7.ZoneSet()).Consistent,"identity tracking consistent");
            }
            // 19. A timed pickup can stamp its permanent vacancy while its later cascade settles more cells.
            {
                var l=new Level{id=990,rows=4,columns=4,name="Timed SOLD OUT",designIntent="regression",
                    board=new[]{"ESLC","LCSE","STEL","TMTL"},goals=new[]{new Goal{item="E",count=2}},
                    rivalEvents=new[]{new RivalEvent{triggerTurn=0,countdown=0,capacity=1,target="M",zone=new[]{new Cell{row=4,column=2}},
                        mode=RivalMode.Time,timerSeconds=5,expiry=RivalMode.Immediate}},expectedSolution=new Move[0]};
                RuleEngine.Validate(l);
                var s0=RuleEngine.Start(l);var clock=new RivalClock(l);clock.Sync(s0);
                Check(!Enumerable.Range(0,16).Any(s0.IsSoldOut),"no SOLD OUT before the timer");
                Check(clock.Tick(RivalClock.AnnounceSeconds+4.9,true).Count==0&&!clock.Expired(0),"timer still running");
                var beforeZero=clock.Snapshot();
                Check(clock.Tick(.2,false).Count==0&&!clock.Expired(0),"paused/background/modal time does not count");
                Check(clock.Tick(.2,true).SequenceEqual(new[]{0})&&RuleEngine.CanExpire(l,s0,0),"expiry reported once on an idle board");
                var atZero=clock.Snapshot();
                var x=RuleEngine.Expire(l,s0,0);
                Check(string.Join(",",x.Frames.Select(f=>f.Kind+":"+f.Source))=="Grab:rival,Gravity:rival,Match:rival,Gravity:rival",
                    "timed grab, gravity, cascade, gravity");
                var settled=x.State;
                var fresh=Enumerable.Range(0,16).Where(i=>settled.IsSoldOut(i)&&!s0.IsSoldOut(i)).ToArray();
                Check(fresh.SequenceEqual(new[]{0,1,2,5}),"SOLD OUT exactly on cells no item can refill");
                Check(FeedbackPlanner.SoldOutAtGrab(s0.Board,x,1).SequenceEqual(new[]{1}),
                    "Idle pickup immediately stamps its settled vacancy only");
                var holes=x.Frames.Where(f=>f.Kind==FrameKind.Grab||f.Kind==FrameKind.Match).SelectMany(f=>f.Cells).ToArray();
                Check(holes.Length==fresh.Length&&holes.All(i=>!settled.IsSoldOut(i)),"temporary grab/match holes are refilled, never stamped");
                Check(fresh.Any(i=>x.Frames[1].Board[i]!='.'),"stamp set is only known after the cascade settles");
                Check(RuleEngine.ValidMoves(l,settled.Board).All(m=>!settled.IsSoldOut(RuleEngine.Index(l,m.r1,m.c1))&&
                    !settled.IsSoldOut(RuleEngine.Index(l,m.r2,m.c2))),"solver skips SOLD OUT after a timed grab");
                Check(!RuleEngine.Play(l,settled,new Move(2,2,3,2)).Valid,"player cannot swap into a cell stamped by a timed grab");
                Check(settled.Outcome==Outcome.Playing&&settled.Turn==0&&settled.TimedStatus[0]==RivalStatus.Done,"idle grab consumes no turn");
                clock.Sync(settled);Check(!clock.Active(0),"clock stops after the grab");
                // Undo: the clock comes back with the state. Before zero -> same remaining time; at zero -> the same grab again.
                var u=new RivalClock(l);u.Restore(s0,beforeZero);
                Check(Math.Abs(u.Remaining(0)-.1)<1e-9&&!u.Expired(0),"undo restores the exact remaining time");
                u.Restore(s0,atZero);
                Check(u.Expired(0)&&RuleEngine.CanExpire(l,s0,0)&&RuleEngine.Expire(l,s0,0).State.Key==settled.Key,"undo at zero replays the same grab");
                u.Restore(s0,null);Check(u.Remaining(0)==5&&!u.Expired(0),"restart starts the timer fresh");
                // Saved attempt: the idle grab and later moves (with their expiry flags) rebuild the same board and stamps.
                var att=new AttemptReplay{levelId=l.id};att.AddExpire(0);att.SaveClock(clock);
                var rs=att.Restore(l);Check(rs!=null&&rs.Key==settled.Key&&fresh.All(rs.IsSoldOut),"resumed attempt replays the idle grab and its stamps");
                var m1=RuleEngine.ValidMoves(l,settled.Board).First();var p1=RuleEngine.Play(l,settled,m1,all);
                att.AddMove(m1,all);var rs2=att.Restore(l);
                Check(rs2!=null&&rs2.Key==p1.State.Key&&Enumerable.Range(0,16).Where(p1.State.IsSoldOut).All(rs2.IsSoldOut),"resumed attempt after a move keeps SOLD OUT");
                Check(new AttemptReplay{levelId=l.id,expiries=new List<int>{0}}.Restore(new Level{id=991})==null,"attempt for another level is rejected");
            }
            // 20. Hybrid attempt replay keeps the expiry flags: the same moves with different flags are different games.
            {
                var l=Timed(7);var s=RuleEngine.Start(l);var m0=l.expectedSolution[0];var m1=l.expectedSolution[1];
                var late=new AttemptReplay{levelId=l.id};late.AddMove(m0,all);late.AddMove(m1,all);
                var ontime=new AttemptReplay{levelId=l.id};ontime.AddMove(m0,none);ontime.AddMove(m1,none);
                var a=RuleEngine.Play(l,RuleEngine.Play(l,s,m0,all).State,m1,all).State;
                var b=RuleEngine.Play(l,RuleEngine.Play(l,s,m0,none).State,m1,none).State;
                Check(late.Restore(l)?.Key==a.Key&&ontime.Restore(l)?.Key==b.Key,"hybrid attempt restores with recorded flags");
                var legacy=new AttemptReplay{levelId=l.id,moves=new List<Move>{m0,m1}};
                var original=RuleEngine.Advance(l,RuleEngine.Advance(l,s,m0,era:RivalEra.Capacity),m1,era:RivalEra.Capacity);
                Check(legacy.Restore(l)?.Key==original?.Key,"legacy attempt without flags keeps its original rule");
                var current=new AttemptReplay{levelId=l.id};current.AddMove(m0,null);current.AddMove(m1,null);
                Check(current.Restore(l)?.Key==Replay(l,new[]{m0,m1}).Key,"current attempt without flags = worst case, same as solver");
                var broken=new AttemptReplay{levelId=l.id,moves=new List<Move>{m0,m1},expiredMasks=new List<int>{0}};
                Check(broken.Restore(l)==null,"misaligned flag list is rejected");
                var t=L(2);var tm=new AttemptReplay{levelId=t.id};tm.AddMove(t.expectedSolution[0],null);
                Check(tm.expiredMasks.Count==0&&tm.Restore(t)?.Key==Replay(t,t.expectedSolution.Take(1)).Key,"turn levels keep the legacy attempt format");
            }
            // 21. SOLD OUT invariants on every timed transition (moves with flags on/off, idle expiries) of the timed levels.
            {
                int transitions=0,timedGrabs=0,rivalCascades=0;
                var levels=new List<Level>{Timed(7),Timed(7,expiry:RivalMode.Immediate),Timed(12,expiry:RivalMode.Immediate)};
                if(timePack!=null)levels.AddRange(timePack.levels);
                foreach(var l in levels)
                {
                    int ev=l.rivalEvents?.Length??0;var off=new bool[ev];var on=Enumerable.Repeat(true,ev).ToArray();
                    bool ok=true;var seen=new HashSet<string>();var q=new Queue<State>();q.Enqueue(RuleEngine.Start(l));
                    void Visit(State prev,TurnResult r)
                    {
                        if(!r.Valid)return;transitions++;var s=r.State;int len=s.Board.Length;
                        var removals=r.Frames.Where(f=>f.Kind==FrameKind.Grab||f.Kind==FrameKind.Match).ToList();
                        ok&=Enumerable.Range(0,len).Where(prev.IsSoldOut).All(s.IsSoldOut);
                        ok&=removals.All(f=>f.Cells.All(i=>!prev.IsSoldOut(i)));
                        ok&=Enumerable.Range(0,len).Count(i=>s.IsSoldOut(i)&&!prev.IsSoldOut(i))==removals.Sum(f=>f.Cells.Length);
                        if(r.Frames.Any(f=>f.Kind==FrameKind.Grab)){timedGrabs++;if(r.Frames.Any(f=>f.Kind==FrameKind.Match&&f.Source=="rival"))rivalCascades++;}
                        if(seen.Count<400)q.Enqueue(s);
                    }
                    while(q.Count>0)
                    {
                        var s=q.Dequeue();if(s.Outcome!=Outcome.Playing||!seen.Add(s.Key))continue;
                        for(int k=0;k<ev;k++)if(RuleEngine.CanExpire(l,s,k))Visit(s,RuleEngine.Expire(l,s,k));
                        foreach(var m in RuleEngine.ValidMoves(l,s.Board)){Visit(s,RuleEngine.Play(l,s,m,off));Visit(s,RuleEngine.Play(l,s,m,on));}
                    }
                    Check(ok,"SOLD OUT invariants on timed level "+l.id);
                }
                Check(timedGrabs>0,"sweep exercises timed grabs");
                log("Timed x SOLD OUT sweep: "+transitions+" transitions, "+timedGrabs+" grabs, "+rivalCascades+" rival cascades");
            }
            // 22. Generator dedup ignores colour and the left-right mirror; whole play-through analysis is exact and stable.
            {
                var a=L(7);var swap=new Dictionary<char,char>{{'C','E'},{'E','C'},{'T','M'},{'M','T'}};
                char Sw(char c)=>swap.TryGetValue(c,out var v)?v:c;
                var p=TimedRivalDesigner.Clone(a);p.board=p.board.Select(r=>new string(r.Select(Sw).ToArray())).ToArray();
                foreach(var g in p.goals)g.item=Sw(g.item[0]).ToString();foreach(var e in p.rivalEvents)e.target=Sw(e.target[0]).ToString();
                var mir=TimedRivalDesigner.Clone(a);mir.board=mir.board.Select(r=>new string(r.Reverse().ToArray())).ToArray();
                foreach(var e in mir.rivalEvents)foreach(var z in e.zone)z.column=mir.columns+1-z.column;
                string K(Level l)=>SupermarketRush.Core.Generation.LevelGenerator.CanonicalFingerprint(l);
                Check(K(a)==K(p)&&K(a)==K(mir),"colour permutation and mirror are duplicates");
                Check(K(a)!=K(L(8))&&K(Timed(7))!=K(a),"different boards or timers are not duplicates");
                var q1=PlaythroughAnalysis.Analyze(L(1));var q4=PlaythroughAnalysis.Analyze(L(4));
                Check(q1.Complete&&q1.StartWinnable&&q1.Forgiveness==1&&q1.GreedyWin==1,"L1 is fully forgiving");
                Check(q4.Complete&&q4.GreedyWin<0.2&&q4.Forgiveness<0.6&&q4.TrapsOnSolution>=1,"L4 needs insight: greedy fails, hidden trap on the line");
                var again=PlaythroughAnalysis.Analyze(L(4));
                Check(again.Forgiveness==q4.Forgiveness&&again.TrapRate==q4.TrapRate&&again.Recovery==q4.Recovery,"playthrough analysis is deterministic");
                var t=Timed(7,expiry:RivalMode.Immediate);var slow=PlaythroughAnalysis.Analyze(t,true);var fast=PlaythroughAnalysis.Analyze(t,false);
                Check(slow.Complete&&fast.Complete&&slow.StartWinnable&&fast.StartWinnable,"slow and on-time playthrough graphs");
            }
            // 23. Multi-rival events: chained activation (after + rest), independent modes, no stacked timers.
            Level Chain(int id,RivalEvent second,Action<RivalEvent> first=null)
            {
                var l=L(id);first?.Invoke(l.rivalEvents[0]);
                l.rivalEvents=new[]{l.rivalEvents[0],second};RuleEngine.Validate(l);return l;
            }
            RivalEvent Copy(RivalEvent e,int countdown,int after,int rest)=>new RivalEvent{triggerTurn=0,countdown=countdown,capacity=e.capacity,target=e.target,
                zone=e.zone.Select(p=>new Cell{row=p.row,column=p.column}).ToArray(),after=after,rest=rest};
            // Every reachable transition (moves with flags off/on, idle expiries) up to a state cap.
            int Sweep(Level l,Action<State,State> visit,int cap=600)
            {
                int ev=l.rivalEvents.Length,count=0;var off=new bool[ev];var on=Enumerable.Repeat(true,ev).ToArray();
                var seen=new HashSet<string>();var q=new Queue<State>();q.Enqueue(RuleEngine.Start(l));
                while(q.Count>0&&seen.Count<cap)
                {
                    var s=q.Dequeue();if(s.Outcome!=Outcome.Playing||!seen.Add(s.Key))continue;
                    var next=new List<State>();
                    for(int k=0;k<ev;k++)if(RuleEngine.CanExpire(l,s,k))next.Add(RuleEngine.Expire(l,s,k).State);
                    foreach(var m in RuleEngine.ValidMoves(l,s.Board)){next.Add(RuleEngine.Play(l,s,m,off).State);next.Add(RuleEngine.Play(l,s,m,on).State);}
                    foreach(var x in next){visit(s,x);count++;q.Enqueue(x);}
                }
                return count;
            }
            var chains=new List<Level>();
            {
                var e7=L(7).rivalEvents[0];
                // Turn -> turn: the second threat starts rest moves after the first resolved, grabs countdown moves later.
                var tt=Chain(7,Copy(e7,1,1,1));chains.Add(tt);
                var s0=RuleEngine.Start(tt);
                Check(s0.TimedStatus!=null&&s0.TimedStatus[0]==RivalStatus.NotTimed&&s0.TimedStatus[1]==RivalStatus.Pending&&s0.ResolvedTurns.SequenceEqual(new[]{-1,-1}),"chained turn event is tracked, untracked first event stays fixed");
                Check(RuleEngine.Warnings(tt,s0).Length==1,"only the first threat is announced at the start");
                Check(catalog.levels.All(x=>x.rivalEvents.All(e=>e.after==0&&e.rest==0)&&RuleEngine.Start(x).ResolvedTurns==null&&!RuleEngine.Start(x).Key.Contains("|r")),
                    "original levels: no chain, no resolved-turn state, legacy key");
                bool ok=true;int activations=0,grabs=0;
                Sweep(tt,(a,b)=>
                {
                    int act=b.TimedStatus[1];
                    if(act>=0){activations++;ok&=b.ResolvedTurns[0]>=0&&act==Math.Max(0,b.ResolvedTurns[0]+1);}
                    if(b.ResolvedTurns[1]>=0&&a.ResolvedTurns[1]<0){grabs++;ok&=b.ResolvedTurns[1]==a.TimedStatus[1]+1&&b.TimedStatus[1]==RivalStatus.Done;}
                    ok&=RuleEngine.Warnings(tt,b).Length<=1||b.Outcome!=Outcome.Playing;
                });
                Check(ok&&activations>0&&grabs>0,"turn chain: activation = previous resolution + rest, grab = activation + countdown, one threat at a time");
                // True (idle, floor 0) -> hybrid: an idle expiry resolves #1 without a move, #2 starts after rest moves.
                var th=Chain(7,new RivalEvent{triggerTurn=0,countdown=1,capacity=e7.capacity,target=e7.target,zone=e7.zone,mode=RivalMode.Time,timerSeconds=6,
                    expiry=RivalMode.NextMove,after=1,rest=1},e=>{e.mode=RivalMode.Time;e.timerSeconds=5;e.expiry=RivalMode.Immediate;e.countdown=0;});
                chains.Add(th);
                var t0=RuleEngine.Start(th);var x=RuleEngine.Expire(th,t0,0);
                Check(x.Valid&&x.State.ResolvedTurns[0]==0&&x.State.TimedStatus[1]==RivalStatus.Pending,"idle expiry resolves #1 at turn 0; #2 waits for its rest");
                ok=true;int overlap=0;
                Sweep(th,(a,b)=>{if(b.TimedStatus[0]>=0&&b.TimedStatus[1]>=0)overlap++;if(b.TimedStatus[1]>=0)ok&=b.TimedStatus[1]==b.ResolvedTurns[0]+1;});
                Check(ok&&overlap==0,"timed chain never runs two timers at once");
                // Clock: one timer at a time; #2 starts fresh once it activates.
                var clock=new RivalClock(th);clock.Sync(t0);clock.Tick(RivalClock.AnnounceSeconds+5,true);
                Check(clock.Expired(0)&&!clock.Active(1),"clock: #1 expires, #2 not running");
                clock.Sync(x.State);var m=RuleEngine.ValidMoves(th,x.State.Board).First();var after1=RuleEngine.Play(th,x.State,m,new[]{true,false});
                clock.Sync(after1.State);
                Check(after1.State.Outcome!=Outcome.Playing||(clock.Active(1)&&clock.Remaining(1)==6&&!clock.Active(0)),"clock: #2 starts with its own full timer after the rest");
                // Unchained timers may overlap: analysis refuses them, the sequence gates flag them.
                var ov=Chain(7,new RivalEvent{triggerTurn=0,countdown=2,capacity=1,target=e7.target,zone=e7.zone,mode=RivalMode.Time,timerSeconds=7,expiry=RivalMode.NextMove},
                    e=>{e.mode=RivalMode.Time;e.timerSeconds=5;e.expiry=RivalMode.NextMove;});
                Check(TimeAnalysis.Analyze(ov,Array.Empty<PlayerProfile>()).Status=="overlap","two unchained timers are reported as overlap");
                var ovs=RivalSequenceAnalysis.Analyze(ov);
                Check(!ovs.Sequential&&SupermarketRush.Core.Generation.RivalChainGenerator.Gates(ovs,ov,null).Any(f=>f.Contains("two timers")),"sequence gates reject stacked timers");
                // Validation: chain only to an earlier event, rest needs a chain, bounded values.
                foreach(var (af,rs) in new[]{(2,0),(3,0),(-1,0),(0,1),(1,-1),(1,65)})
                {var bad=Chain(7,Copy(e7,1,1,0));bad.rivalEvents[1].after=af;bad.rivalEvents[1].rest=rs;Throws(()=>RuleEngine.Validate(bad),"invalid chain "+af+"/"+rs+" rejected");}
                var first=L(7);first.rivalEvents[0].after=1;Throws(()=>RuleEngine.Validate(first),"first event cannot chain to itself");
                // Solver/worst case stays deterministic with chains; keys differ from the unchained level.
                var sa=Solver.Solve(tt,null,200000);var sb=Solver.Solve(tt,null,200000);
                Check(sa.Status==sb.Status&&sa.States==sb.States&&sa.MinMoves==sb.MinMoves,"solver deterministic on chained levels");
            }
            // 24. Multi-event replay, undo and resume: idle expiry of #1, moves with per-event flags, the clock of #2.
            {
                var th=chains[1];var s=RuleEngine.Start(th);var clock=new RivalClock(th);clock.Sync(s);
                var att=new AttemptReplay{levelId=th.id};var states=new List<State>{s};var snaps=new List<double[]>{clock.Snapshot()};
                clock.Tick(RivalClock.AnnounceSeconds+5,true);var ex=RuleEngine.Expire(th,s,0);s=ex.State;clock.Sync(s);att.AddExpire(0);
                states.Add(s);snaps.Add(clock.Snapshot());
                for(int i=0;i<4&&s.Outcome==Outcome.Playing;i++)
                {
                    var flags=clock.ExpiredFlags();var m=RuleEngine.ValidMoves(th,s.Board)[i%RuleEngine.ValidMoves(th,s.Board).Count];
                    var r=RuleEngine.Play(th,s,m,flags);s=r.State;clock.Sync(s);att.AddMove(m,flags);clock.Tick(2.5,true);
                    states.Add(s);snaps.Add(clock.Snapshot());
                }
                att.SaveClock(clock);
                var back=att.Restore(th);Check(back!=null&&back.Key==s.Key,"resume rebuilds a multi-event attempt (idle grab + flagged moves)");
                var rc=new RivalClock(th);rc.Restore(back,att.ClockSnapshot());
                Check(Enumerable.Range(0,2).All(k=>Math.Abs(rc.ElapsedSeconds(k)-clock.ElapsedSeconds(k))<1e-9),"resume restores each event's timer");
                for(int i=states.Count-1;i>=0;i--)
                {
                    var u=new RivalClock(th);u.Restore(states[i],snaps[i]);
                    Check(Enumerable.Range(0,2).Count(u.Active)<=1,"undo step "+i+": at most one timer active");
                }
                var inputs=new[]{new TimedInput(RivalClock.AnnounceSeconds+6,RuleEngine.ValidMoves(th,RuleEngine.Start(th).Board).First())};
                var l1=new List<TimedReplayStep>();var l2=new List<TimedReplayStep>();
                var r1=TimedReplay.Run(th,inputs,l1);var r2=TimedReplay.Run(th,inputs,l2);
                Check(r1.Key==r2.Key&&l1.Count==l2.Count&&l1.First().Kind=="expire","timed replay of a chain is deterministic and starts with the idle grab");
            }
            // 25. SOLD OUT with several rival events: stamps only on settled empties after every grab of every event.
            {
                var levels=new List<Level>(chains);
                if(timePack!=null)levels.AddRange(timePack.levels.Where(x=>x.rivalEvents.Length>1));
                int transitions=0,grabs=0;bool ok=true;
                foreach(var l in levels)
                    transitions+=Sweep(l,(a,b)=>
                    {
                        int len=b.Board.Length;
                        ok&=Enumerable.Range(0,len).Where(a.IsSoldOut).All(b.IsSoldOut);
                        if(b.Stolen>a.Stolen)grabs++;
                    },400);
                Check(ok&&grabs>0,"SOLD OUT stays monotone across chained grabs");
                log("Multi-rival x SOLD OUT sweep: "+levels.Count+" levels, "+transitions+" transitions, "+grabs+" grabbing transitions");
            }
            // 26. Per-event analysis: one timed event = the aggregate; several = metrics split by event.
            {
                var t=Timed(7);var r=TimeAnalysis.Analyze(t);
                Check(r.Profiles.All(p=>p.For(0).LostToClock==p.LostToClock&&p.For(0).LastSecond==p.LastSecond&&p.For(0).TimePressure==p.TimePressure&&
                    (p.For(0).PostTimeoutRecoverability==p.PostTimeoutRecoverability||double.IsNaN(p.PostTimeoutRecoverability))),"single timed event: per-event metrics equal the aggregate");
                var th=chains[1];var rr=TimeAnalysis.Analyze(th);
                Check(rr.Status=="ok"&&rr.Profiles.All(p=>Math.Abs(p.Events[0].LostToClock+p.Events[1].LostToClock-p.LostToClock)<1e-9&&
                    Math.Abs(p.Events[0].Activated+p.Events[1].Activated-p.Activated)<1e-9),"two timed events: aggregates are sums of the per-event metrics");
                Check(rr.Profiles.All(p=>p.Events[0].Activated>0.999&&p.Events[1].Activated<=1+1e-9),"#1 always starts, #2 at most once");
                var j=TimedRivalDesigner.Evaluate(th,1,TimedIntent.Tension);
                Check(j.EventIndex==1&&j.Baseline!=null&&j.Baseline.Status=="ok","designer judges #2 against its own turn reference");
                var seq=RivalSequenceAnalysis.Analyze(chains[0]);
                Check(seq.Complete&&seq.Events.Length==2&&seq.Sequential&&seq.MaxActiveThreats<=1,"sequence analysis of a turn chain");
                var draft=new LevelDraft(L(7));int k2=draft.AddRival(0,3,'T',2);
                Check(k2==1&&draft.EventCount==2&&draft.Snapshot().rivalEvents[1].after==1&&draft.Snapshot().rivalEvents[1].rest==1,"editor adds a chained follow-up event");
                draft.ToggleZone(1,1,1);draft.SetRivalChain(1,1,2);draft.SetRivalTimer(1,RivalMode.Time,9,RivalMode.NextMove,'.',0);
                var d=draft.Snapshot();
                Check(d.rivalEvents[1].zone.Length==1&&d.rivalEvents[1].rest==2&&RuleEngine.IsTimed(d.rivalEvents[1])&&!RuleEngine.IsTimed(d.rivalEvents[0]),"each event edits independently");
                draft.Validate();draft.RemoveRival(0);
                Check(draft.EventCount==1&&draft.Snapshot().rivalEvents[0].after==0&&draft.Snapshot().rivalEvents[0].rest==0,"removing #1 unchains #2");
                draft.UndoEdit();Check(draft.EventCount==2,"undo restores the removed event");
            }
            // 27. Multi-event generator: same request => same drafts; each event chained, faced, costly, rescuable, distinct.
            {
                var q=new SupermarketRush.Core.Generation.GenerateRequest{Intent=SupermarketRush.Core.Generation.RescueIntent.Direct,Seed=5,Attempts=800,Want=1,Events=2,
                    TimedIntent=TimedIntent.Tension,FollowUpTimings=new[]{RivalTiming.Turn}};
                var a=SupermarketRush.Core.Generation.DesignIntentGenerator.Generate(q);var b=SupermarketRush.Core.Generation.DesignIntentGenerator.Generate(q);
                Check(a.Count==1&&a.Select(x=>SupermarketRush.Core.Generation.LevelGenerator.CanonicalFingerprint(x.Level))
                    .SequenceEqual(b.Select(x=>SupermarketRush.Core.Generation.LevelGenerator.CanonicalFingerprint(x.Level))),"multi-event generator deterministic");
                foreach(var g in a)
                {
                    var l=g.Level;RuleEngine.Validate(l);
                    Check(l.rivalEvents.Length==2&&l.rivalEvents[1].after==1,"two chained events");
                    var s=RuleEngine.Start(l);foreach(var m in l.expectedSolution)s=RuleEngine.Play(l,s,m).State;Check(s.Outcome==Outcome.Win,"multi draft solution verified");
                    Check(SupermarketRush.Core.Generation.RivalChainGenerator.Gates(g.Sequence,l,null).Count==0&&g.Sequence.Events.All(e=>e.ResolveTurn>=0),"every event is faced, costs something and is rescuable");
                }
                Check(SupermarketRush.Core.Generation.RivalChainGenerator.AutoEvents(new SupermarketRush.Core.Generation.GenerateRequest{TimedIntent=TimedIntent.Intro})==1&&
                    SupermarketRush.Core.Generation.RivalChainGenerator.AutoEvents(new SupermarketRush.Core.Generation.GenerateRequest{TimedIntent=TimedIntent.Climax})==3,"auto event count follows the intent");
            }
            // 28. Pack: multi-event levels exist, mix turn and time, stay sequential and arrive after the basics.
            if(timePack!=null)
            {
                var multi=timePack.levels.Where(x=>x.rivalEvents.Length>1).ToList();
                Check(multi.Count>=2&&multi.Any(x=>x.rivalEvents.Length>=3),"pack has multi-event levels, one with three or more events");
                Check(multi.Any(x=>x.rivalEvents.Any(RuleEngine.IsTimed)&&x.rivalEvents.Any(e=>!RuleEngine.IsTimed(e))),"a level mixes turn and timed events");
                foreach(var l in multi)
                {
                    var seq=RivalSequenceAnalysis.Analyze(l,400000);
                    Check(SupermarketRush.Core.Generation.RivalChainGenerator.Gates(seq,l,null).Count==0,"pack multi L"+l.id+" passes the sequence gates");
                    Check(l.rivalEvents.Select(e=>e.countdown).Distinct().Count()>1||l.rivalEvents.Where(RuleEngine.IsTimed).Select(e=>e.timerSeconds).Distinct().Count()>1,"pack multi L"+l.id+" varies countdowns or timers");
                    int pos=Array.IndexOf(timePack.progression,l.id);
                    Check(pos>=10,"pack multi L"+l.id+" comes after the first ten levels");
                }
                var closing=timePack.levels.Single(l=>l.id==113);
                var oldClosing=new AttemptReplay{levelId=113,moves=new List<Move>{
                    new Move(3,3,4,3),new Move(4,5,5,5),new Move(4,4,4,5),new Move(4,3,5,3),new Move(6,1,6,2)}};
                Check(oldClosing.Restore(closing)?.Outcome==Outcome.Win,"old Closing Time replay keeps the original zone and outcome");
                // L111 #2 timer retuned 6 -> 8 s. A clock that had run out under 6 s (idle, waiting for its guaranteed
                // move) stays out on Continue; a clock still running continues on 8 s; new saves record their timer.
                var after=timePack.levels.Single(l=>l.id==111);const int second=1;
                Check(after.rivalEvents[second].previousTimerSeconds==6&&after.rivalEvents[second].timerSeconds==8,"L111 keeps its pre-retune timer");
                var waiting=new AttemptReplay{levelId=111};var ws=RuleEngine.Start(after);
                foreach(var m in after.expectedSolution){if(ws.Timed[second]>=0)break;ws=RuleEngine.Play(after,ws,m).State;waiting.AddMove(m,null);}
                Check(ws.Outcome==Outcome.Playing&&ws.Timed[second]>=0&&!RuleEngine.CanExpire(after,ws,second),"L111 second clock waits for its guaranteed move");
                var resumed=new RivalClock(after);
                waiting.timerElapsed=new List<float>(new float[after.rivalEvents.Length]);waiting.timerLimits=new List<float>();
                waiting.timerElapsed[second]=7.6f;resumed.Restore(ws,waiting.ClockSnapshot(after));
                Check(resumed.Expired(second)&&resumed.Remaining(second)==0,"Continue keeps a clock that ran out on the old 6 s timer");
                Check(waiting.Restore(after)?.Key==ws.Key,"that save still rebuilds its board");
                waiting.timerElapsed[second]=5f;resumed.Restore(ws,waiting.ClockSnapshot(after));
                Check(!resumed.Expired(second)&&Math.Abs(resumed.Remaining(second)-4.5)<1e-4,"a clock still running continues on the new 8 s timer");
                waiting.SaveClock(resumed);
                Check(waiting.timerLimits.Count==after.rivalEvents.Length&&waiting.timerLimits[second]==8,"a saved clock records the timer it ran on");
                waiting.timerElapsed[second]=7.6f;resumed.Restore(ws,waiting.ClockSnapshot(after));
                Check(!resumed.Expired(second)&&Math.Abs(resumed.Remaining(second)-1.9)<1e-4,"a save made on the 8 s timer keeps its 1.9 s");
                Check(timePack.progression.Take(10).All(id=>id<=15||timePack.levels.First(x=>x.id==id).rivalEvents.Length<=1),"early levels keep one threat");
            }
            log("PASS timed rival: "+n+" assertions");
            return n;

            State Replay(Level l,IEnumerable<Move> moves){var s=RuleEngine.Start(l);foreach(var m in moves){if(s.Outcome!=Outcome.Playing)break;s=RuleEngine.Play(l,s,m).State;}return s;}
        }
    }
}
