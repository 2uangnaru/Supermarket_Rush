using System;
using System.Linq;
using System.Collections.Generic;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Checks
{
    public static class RivalCountdownChecks
    {
        public static int Run((string name,LevelCatalog catalog)[] catalogs,LevelCatalog production,
            LevelCatalog prototype,LevelCatalog timePack,Action<string> log)
        {
            int n=0,levels=0;
            void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Rival countdown: "+message);}
            string Text(Level l,State s,RivalClock c=null)=>RivalCountdownDisplay.Text(l,s,c);
            RivalClock Clock(Level l,State s)
            {
                if(!(l.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed))return null;
                var c=new RivalClock(l);c.Sync(s);return c;
            }
            void ValidateDisplay(Level l,State s,RivalClock clock)
            {
                string key=s.Key;
                var warnings=RuleEngine.Warnings(l,s);
                var text=Text(l,s,clock);
                Check(!string.IsNullOrWhiteSpace(text)&&!text.Contains(int.MaxValue.ToString())&&!text.Contains("-"),
                    "L"+l.id+" valid visible text at T"+s.Turn);
                if(s.Outcome==Outcome.Playing)
                {
                    bool pending=(l.rivalEvents??Array.Empty<RivalEvent>()).Any(e=>RuleEngine.ThreatPending(l,s,e));
                    Check((text==RivalCountdownDisplay.Safe)==!pending,"L"+l.id+" SAFE exactly when all events are done");
                    if(!warnings.Any(RuleEngine.IsTimed))Check(!text.Contains("s"),"L"+l.id+" no inactive timer seconds");
                }
                var cells=RivalCountdownDisplay.Cells(l,s,clock);
                Check(cells.Select(c=>c.Cell).SequenceEqual(warnings.SelectMany(e=>RuleEngine.Zone(l,s,e)).Distinct().OrderBy(c=>c)),
                    "L"+l.id+" marks exactly the announced cells at T"+s.Turn);
                Check(cells.All(c=>c.Empty==(s.Board[c.Cell]=='.')&&c.Moves>=0&&c.Moves<int.MaxValue),"L"+l.id+" cell state");
                Check(cells.Any(c=>c.Urgent)==warnings.Any(e=>RivalCountdownDisplay.Urgent(l,s,clock,e)),"L"+l.id+" cells and tag turn urgent together");
                if(warnings.Length==1&&!RuleEngine.IsTimed(warnings[0]))
                    Check(cells.All(c=>text==c.Text+(c.Moves==1?" MOVE":" MOVES")&&c.Urgent==(c.Moves==1)),"L"+l.id+" cell number matches the tag, red on the last move");
                Check(key==s.Key&&warnings.SequenceEqual(RuleEngine.Warnings(l,s)),"display is read-only");
            }

            foreach(var (name,catalog) in catalogs)
            foreach(var l in catalog.levels)
            {
                levels++;
                var s=RuleEngine.Start(l);var clock=Clock(l,s);
                ValidateDisplay(l,s,clock);
                foreach(var m in l.expectedSolution)
                {
                    var invalid=RuleEngine.Play(l,s,new Move(1,1,1,1));
                    Check(!invalid.Valid&&ReferenceEquals(invalid.State,s)&&Text(l,invalid.State,clock)==Text(l,s,clock),
                        name+" L"+l.id+" invalid swap leaves countdown unchanged");
                    var turn=RuleEngine.Play(l,s,m);
                    Check(turn.Valid&&turn.State.Turn==s.Turn+1,name+" L"+l.id+" one turn per match/cascade");
                    s=turn.State;clock?.Sync(s);
                    ValidateDisplay(l,s,clock);
                }
                Check(s.Outcome==Outcome.Win,name+" L"+l.id+" sample replay wins");
            }

            var ordered=ProductionCatalog.Order(production).levels;
            var l2=ordered[1];var start=RuleEngine.Start(l2);
            Check(Text(l2,start)=="2 MOVES"&&RuleEngine.Warnings(l2,start).Length==0,"Level 2 pending countdown, red zone still hidden");
            var first=RuleEngine.Play(l2,start,l2.expectedSolution[0]).State;
            Check(Text(l2,first)=="1 MOVE"&&RuleEngine.Warnings(l2,first).Length==1,"Level 2 warning at move 1");
            Check(RivalCountdownDisplay.Cells(l2,start,null).Count==0,"Level 2 marks no cell before the warning");
            var marks=RivalCountdownDisplay.Cells(l2,first,null);
            Check(marks.Count==4&&marks.All(c=>c.Urgent&&c.Text=="1"),"Level 2 marks four cells for the last move");
            var grab=RuleEngine.Play(l2,first,l2.expectedSolution[1]);
            Check(grab.Frames.Any(f=>f.Kind==FrameKind.Grab)&&Text(l2,grab.State)==RivalCountdownDisplay.Safe,
                "Level 2 takes on move 2, then SAFE");
            Check(Text(l2,first)=="1 MOVE"&&Text(l2,RuleEngine.Start(l2))=="2 MOVES","Undo/restart derives count from restored state");
            Check(Text(ordered[2],RuleEngine.Start(ordered[2]))=="2 MOVES","Level 3 initial");
            Check(Text(ordered[4],RuleEngine.Start(ordered[4]))==RivalCountdownDisplay.Safe,"Level 5 no AI");
            Check(Text(ordered[5],RuleEngine.Start(ordered[5]))=="3 MOVES"&&RuleEngine.Warnings(ordered[5],RuleEngine.Start(ordered[5])).Length==0,
                "Level 6 counts two warning moves plus one trigger move");

            var l11=ordered[10];var s11=RuleEngine.Start(l11);var c11=Clock(l11,s11);
            Check(Text(l11,s11,c11)=="10s · 2M","Level 11 original hybrid timer format");
            Check(RivalCountdownDisplay.Cells(l11,s11,c11).All(c=>!c.Urgent&&c.Text=="2"),"Level 11 cells show the guaranteed moves");
            c11.Tick(RivalClock.AnnounceSeconds+2,true);
            var before=Text(l11,s11,c11);
            c11.Tick(30,false);
            Check(Text(l11,s11,c11)==before&&before=="8s · 2M","paused clock does not tick");
            var clockSnapshot=c11.Snapshot();var resumed=Clock(l11,s11);resumed.Restore(s11,clockSnapshot);
            Check(Text(l11,s11,resumed)==before,"resume/Undo restore timer seconds");
            resumed.Tick(4.9,true);
            Check(RivalCountdownDisplay.Cells(l11,s11,resumed).All(c=>!c.Urgent),"cells stay calm above three seconds");
            resumed.Tick(.2,true);
            Check(RivalCountdownDisplay.Cells(l11,s11,resumed).All(c=>c.Urgent&&c.Text=="2"),"cells turn urgent with the timer, not with the moves");
            resumed.Tick(20,true);
            Check(Text(l11,s11,resumed)=="2 MOVES","expired hybrid retains move floor");

            var pendingTimer=TimedRivalDesigner.Clone(l2);
            var e=pendingTimer.rivalEvents[0];e.mode=RivalMode.Time;e.timerSeconds=6;e.countdown=0;
            e.triggerTurn=2;e.expiry=RivalMode.NextMove;
            var ps=RuleEngine.Start(pendingTimer);var pc=Clock(pendingTimer,ps);pc.Tick(100,true);
            Check(Text(pendingTimer,ps,pc)=="3 MOVES"&&!pc.Active(0),"pending floor-zero hybrid waits for its first move after activation");
            e.expiry=RivalMode.Immediate;
            Check(Text(pendingTimer,ps,pc)=="2 MOVES","pending floor-zero true timer can act on activation turn");
            e.mode=RivalMode.Triggered;e.activateItem=l2.goals[0].item;e.activateCount=1;e.triggerTurn=0;
            ps=RuleEngine.Start(pendingTimer);pc=Clock(pendingTimer,ps);pc.Tick(100,true);
            Check(Text(pendingTimer,ps,pc)==RivalCountdownDisplay.Wait&&!pc.Active(0)&&RuleEngine.Warnings(pendingTimer,ps).Length==0,
                "item-triggered pending event uses WAIT and no timer");
            e.mode=RivalMode.Time;e.activateItem=null;e.activateCount=0;e.triggerTurn=int.MaxValue;e.countdown=1;
            ps=RuleEngine.Start(pendingTimer);
            Check(Text(pendingTimer,ps,Clock(pendingTimer,ps))==RivalCountdownDisplay.Wait,"unrepresentable future count uses WAIT");

            var overlap=TimedRivalDesigner.Clone(l2);var near=overlap.rivalEvents[0];var far=TimedRivalDesigner.Clone(l2).rivalEvents[0];
            near.triggerTurn=far.triggerTurn=0;near.countdown=1;far.countdown=3;overlap.rivalEvents=new[]{far,near};
            var os=RuleEngine.Start(overlap);
            Check(RuleEngine.Warnings(overlap,os).Length==2&&RivalCountdownDisplay.Cells(overlap,os,null).All(c=>c.Urgent&&c.Text=="1"),
                "a cell in two zones shows the nearer threat once");
            near.mode=RivalMode.Time;near.timerSeconds=6;near.expiry=RivalMode.Immediate;near.countdown=0;overlap.rivalEvents=new[]{near};
            os=RuleEngine.Start(overlap);var oc=Clock(overlap,os);
            Check(RivalCountdownDisplay.Cells(overlap,os,oc).All(c=>!c.Urgent&&c.Text=="!"),"a true timer without guaranteed moves shows no invented number");
            near.expiry=RivalMode.NextMove;
            Check(RivalCountdownDisplay.Cells(overlap,os,oc).All(c=>c.Text=="1"),"a floor-zero hybrid still waits for the next move");

            var chain=timePack.levels.Single(l=>l.id==112);var cs=RuleEngine.Start(chain);var cc=Clock(chain,cs);
            foreach(var m in chain.expectedSolution.Take(2)){cs=RuleEngine.Play(chain,cs,m).State;cc.Sync(cs);}
            Check(RuleEngine.Warnings(chain,cs).Length==0&&!cc.Active(1)&&Text(chain,cs,cc)=="2 MOVES",
                "follow-up rest plus countdown appears between two warnings");
            cs=RuleEngine.Play(chain,cs,chain.expectedSolution[2]).State;cc.Sync(cs);
            Check(cc.Active(1)&&Text(chain,cs,cc)=="6s","follow-up timer begins at actual activation");

            var retarget=prototype.levels.Single(l=>l.id==15);var rs=RuleEngine.Start(retarget);
            rs=RuleEngine.Play(retarget,rs,retarget.expectedSolution[0]).State;
            Check(Text(retarget,rs)=="1 MOVE","original warning at one move");
            var replacement=RuleEngine.Play(retarget,rs,retarget.expectedSolution[1]);
            Check(replacement.State.RetargetTurn(0)==2&&Text(retarget,replacement.State)=="2 MOVES"&&
                !replacement.Frames.Any(f=>f.Kind==FrameKind.Grab),"retarget resets tag without grabbing");
            var attempt=new AttemptReplay{levelId=retarget.id};
            foreach(var m in retarget.expectedSolution.Take(2))attempt.AddMove(m,null);
            Check(Text(retarget,attempt.Restore(retarget))=="2 MOVES","replay reproduces replacement count");
            rs=RuleEngine.Play(retarget,replacement.State,retarget.expectedSolution[2]).State;
            Check(Text(retarget,rs)=="1 MOVE","new warning decreases once");
            Check(Text(retarget,RuleEngine.Play(retarget,rs,retarget.expectedSolution[3]).State)==RivalCountdownDisplay.Safe,
                "replacement finishes and displays SAFE");
            var timedRetarget=TimedRivalDesigner.Clone(prototype.levels.Single(l=>l.id==7));
            var timedEvent=timedRetarget.rivalEvents[0];
            timedEvent.mode=RivalMode.Time;timedEvent.timerSeconds=8;timedEvent.expiry=RivalMode.NextMove;
            var ts=RuleEngine.Start(timedRetarget);var tc=Clock(timedRetarget,ts);
            tc.Tick(RivalClock.AnnounceSeconds+8,true);
            var snapshot=tc.Snapshot();
            var tn=RuleEngine.Play(timedRetarget,ts,timedRetarget.expectedSolution[0],tc.ExpiredFlags()).State;tc.Sync(tn);
            Check(tn.RetargetTurn(0)==1&&Text(timedRetarget,tn,tc)=="8s · 2M"&&!tc.Expired(0),
                "timed replacement starts the entire timer again");
            tc.Restore(ts,snapshot);
            Check(Text(timedRetarget,ts,tc)=="2 MOVES","Undo restores the previous warning and expired timer");

            // Explore all reachable production states, including branches that do not follow the sample replay.
            int visited=0;
            foreach(var l in ordered)
            {
                var q=new List<State>{RuleEngine.Start(l)};var seen=new HashSet<string>{q[0].Key};
                for(int i=0;i<q.Count;i++)
                {
                    var s=q[i];ValidateDisplay(l,s,Clock(l,s));visited++;
                    if(s.Outcome!=Outcome.Playing)continue;
                    foreach(var m in RuleEngine.ValidMoves(l,s.Board))
                    {
                        var next=RuleEngine.Advance(l,s,m);
                        if(seen.Add(next.Key))q.Add(next);
                    }
                }
            }
            log?.Invoke("Rival countdown PASS: "+n+" assertions, "+levels+" catalog levels, "+visited+" production states");
            return n;
        }
    }
}
