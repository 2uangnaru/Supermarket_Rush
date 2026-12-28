using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Analytics;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Checks
{
    // Boosters (28/12/2026): unlock levels, free uses, and the promises Hammer, Shuffle and Undo make on real levels.
    public static class BoosterChecks
    {
        public static int Run(LevelCatalog journey,Action<string> log)
        {
            int n=0;void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Booster: "+message);}
            var levels=journey.levels;var all=(Booster[])Enum.GetValues(typeof(Booster));
            string Sorted(string board)=>new string(board.OrderBy(c=>c).ToArray());

            // Unlocks run left to right, away from every other first-time lesson and never on a Hard level.
            Check(all.Select(BoosterRules.UnlockLevel).SequenceEqual(new[]{6,12,21}),"unlock levels 6, 12, 21");
            foreach(var b in all)
            {
                int at=BoosterRules.UnlockLevel(b);
                Check(!BoosterRules.Unlocked(b,at-2)&&BoosterRules.Unlocked(b,at-1)&&BoosterRules.Unlocked(b,levels.Length),b+" opens on its level and stays open");
                Check(levels[at-1].GetDifficulty()==LevelDifficulty.Normal,b+" does not open on a Hard level");
                Check(TutorialPlan.For(levels,at-1,at-1,false,false,false,false)==TutorialLesson.None,b+" shares its level with no other lesson");
                Check(!(levels[at-1].rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed),b+" opens without a running timer");
            }
            // Uses: two free ones, never below zero, and a saved count wins over the free ones.
            var fresh=new BoosterInventory();
            foreach(var b in all)
            {
                Check(fresh.Left(b)==2&&fresh.Spend(b)&&fresh.Spend(b)&&!fresh.Spend(b)&&fresh.Left(b)==0,"two free uses of "+b);
                fresh.Refund(b);Check(fresh.Left(b)==1,"a refund returns one use of "+b);
            }
            var saved=new BoosterInventory(b=>b==Booster.Undo?0:b==Booster.Shuffle?5:-3);
            Check(saved.Left(Booster.Undo)==0&&saved.Left(Booster.Shuffle)==5&&saved.Left(Booster.Hammer)==0,"saved uses are kept and never negative");

            // A loss taken back restores the streak; losing again still ends it.
            var flow=new ProgressFlow(50,7,4);
            flow.RecordResult(8,Outcome.Lose);Check(flow.ConsecutiveWins==0,"a loss ends the streak");
            flow.RevertLoss();Check(flow.ConsecutiveWins==4&&flow.Cleared==7,"Undo gives the streak back and clears nothing");
            flow.RecordResult(8,Outcome.Lose);Check(flow.ConsecutiveWins==0,"losing again ends it");
            flow.RevertLoss();Check(flow.RecordResult(8,Outcome.Win)&&flow.ConsecutiveWins==5&&flow.Cleared==8,"a win after Undo counts normally");

            // Tracking: boosters never count as moves, and a loss taken back lets the same attempt go on.
            {
                var level=levels[5];var start=RuleEngine.Start(level);var events=new List<PlaytestEvent>();
                var tracker=new PlaytestTracker("booster",events.Add,()=>0);tracker.Begin(level,start);
                var hit=Enumerable.Range(0,start.Board.Length).Select(i=>RuleEngine.Hammer(level,start,i)).First(r=>r.Valid&&r.State.Outcome==Outcome.Playing);
                tracker.BoosterUsed(Booster.Hammer,hit.State,hit.Frames);
                Check(events.Any(e=>e.name=="booster_use"&&e.item=="hammer"&&e.turn==0)&&events.Any(e=>e.name=="match"&&e.source==RuleEngine.BoosterSource),"a hammer hit is tracked");
                var line=new List<TurnResult>();
                for(int step=0;step<50&&(line.Count==0||line.Last().State.Outcome!=Outcome.Lose);step++)
                {
                    line.Clear();
                    for(var at=hit.State;at.Outcome==Outcome.Playing;at=line.Last().State)
                    {var moves=RuleEngine.ValidMoves(level,at.Board);line.Add(RuleEngine.Play(level,at,moves[(line.Count+1)*step%moves.Count]));}
                }
                foreach(var play in line)tracker.Commit(play,0);
                State s=line.Last().State,last=line.Count>1?line[line.Count-2].State:hit.State;
                Check(s.Outcome==Outcome.Lose&&events.Last().name=="level_end","the tracked line loses");
                tracker.BoosterUsed(Booster.Shuffle,last);Check(events.Last().name=="level_end","only Undo works after a loss");
                tracker.BoosterUsed(Booster.Undo,last);
                Check(events.Any(e=>e.name=="booster_use"&&e.item=="undo"&&e.reason=="after_loss")&&!events.Last().debug,"Undo after a loss is a real event");
                tracker.Commit(RuleEngine.Play(level,last,RuleEngine.ValidMoves(level,last.Board)[0]),0);
                Check(events.Last(e=>e.name=="swap_valid").turn==last.Turn+1,"the same attempt goes on");
            }

            int hammered=0,refused=0,shuffled=0,blocked=0;
            for(int i=0;i<levels.Length;i++)
            {
                var level=levels[i];string at=" on Level "+(i+1);var positions=new List<State>{RuleEngine.Start(level)};
                // A few settled positions along one fixed line of play, whether or not they are still winnable.
                for(int turn=0;turn<4;turn++)
                {
                    var last=positions[positions.Count-1];if(last.Outcome!=Outcome.Playing)break;
                    var moves=RuleEngine.ValidMoves(level,last.Board);
                    positions.Add(RuleEngine.Play(level,last,moves[(turn*7+i)%moves.Count]).State);
                }
                foreach(var s in positions)
                {
                    string before=s.Key;
                    for(int cell=0;cell<s.Board.Length;cell++)
                    {
                        var hit=RuleEngine.Hammer(level,s,cell);
                        Check(s.Key==before,"Hammer leaves the old state alone"+at);
                        if(s.Outcome!=Outcome.Playing||s.Board[cell]=='.'){Check(!hit.Valid,"Hammer needs an item and a running level"+at);continue;}
                        if(!hit.Valid){refused++;Check(ReferenceEquals(hit.State,s)&&hit.Frames.Count==0,"a refused Hammer changes nothing"+at);continue;}
                        hammered++;
                        var first=hit.Frames[0];char item=s.Board[cell];
                        Check(first.Kind==FrameKind.Match&&first.Cells.Length==1&&first.Cells[0]==cell&&first.Counts[item]==1,"Hammer picks exactly one item"+at);
                        if(s.Remaining.TryGetValue(item,out int need))Check(first.Remaining[item]==Math.Max(0,need-1),"Hammer collects a wanted item"+at);
                        Check(hit.Frames[1].Kind==FrameKind.Gravity&&hit.Frames.All(f=>f.Source==RuleEngine.BoosterSource&&f.SaleChargeCells.Length==0),"only gravity and cascades follow"+at);
                        Check(hit.State.Turn==s.Turn&&hit.State.Stolen==s.Stolen&&hit.State.SaleCharge==s.SaleCharge&&hit.State.NextSaleWave==s.NextSaleWave,"Hammer takes no turn, no rival action, no SALE charge"+at);
                        Check(hit.State.Outcome!=Outcome.Lose&&RuleEngine.Matches(hit.State.Board.ToCharArray(),level.rows,level.columns).Length==0,"Hammer never loses and leaves a settled board"+at);
                        for(int k=0;k<(level.rivalEvents?.Length??0);k++)
                        {
                            var e=level.rivalEvents[k];
                            if(RuleEngine.Activation(level,s,k)>=0&&hit.State.RetargetTurn(k)==s.RetargetTurn(k)&&hit.State.Outcome==Outcome.Playing)
                                Check(RuleEngine.FloorMovesLeft(level,hit.State,e)==RuleEngine.FloorMovesLeft(level,s,e),"Hammer leaves the countdown alone"+at);
                        }
                        // The frames replay onto the final board, as the animation needs.
                        string shown=s.Board;var goals=s.Remaining;
                        foreach(var f in hit.Frames){FeelPlanner.Motions(level,shown,f);FeedbackPlanner.Flights(shown,goals,f);shown=f.Board;goals=f.Remaining;}
                        Check(shown==hit.State.Board,"frames end on the final board"+at);
                    }
                    // Undo is the earlier State itself: it still plays on exactly as it did.
                    if(s.Outcome==Outcome.Playing)
                    {
                        var move=RuleEngine.ValidMoves(level,s.Board)[0];
                        Check(RuleEngine.Play(level,s,move).State.Key==RuleEngine.Play(level,s,move).State.Key&&s.Key==before,"a state can be returned to"+at);
                    }
                }
                foreach(var s in new[]{positions[0],positions[Math.Min(2,positions.Count-1)]}.Distinct())
                {
                    string before=s.Key;var result=RuleEngine.Shuffle(level,s);
                    Check(s.Key==before,"Shuffle leaves the old state alone"+at);
                    if(!result.Valid){blocked++;Check(ReferenceEquals(result.State,s),"a refused Shuffle changes nothing"+at);continue;}
                    shuffled++;var t=result.State;
                    Check(t.Board!=s.Board&&Sorted(t.Board)==Sorted(s.Board)&&Enumerable.Range(0,s.Board.Length).All(c=>(s.Board[c]=='.')==(t.Board[c]=='.')),"Shuffle keeps every item and every gap"+at);
                    Check(RuleEngine.Matches(t.Board.ToCharArray(),level.rows,level.columns).Length==0&&RuleEngine.ValidMoves(level,t.Board).Count>0,"no ready match, at least one move"+at);
                    Check(t.Outcome==Outcome.Playing&&t.Turn==s.Turn&&t.Stolen==s.Stolen&&t.SaleCharge==s.SaleCharge&&t.Remaining.All(p=>p.Value==s.Remaining[p.Key]),"Shuffle changes nothing but the layout"+at);
                    Check(Solver.Solve(level,t,BoosterRules.ShuffleBudget).Status!="unsolvable","a shuffled level can be won"+at);
                    Check(RuleEngine.Shuffle(level,s).State.Key==t.Key,"the same state always shuffles the same way"+at);
                    var motions=FeelPlanner.ShuffleMotions(s.Board,t.Board);var shown=s.Board.ToCharArray();
                    foreach(var m in motions)shown[m.To]=s.Board[m.From];
                    Check(new string(shown)==t.Board&&motions.Select(m=>m.From).Distinct().Count()==motions.Length,"every item flies to its new cell once"+at);
                }
                Check(RuleEngine.Shuffle(level,positions[0]).Valid,"a full shelf can be shuffled"+at);
            }
            Check(hammered>1000&&shuffled>=levels.Length,"boosters were really exercised");
            log?.Invoke("Booster checks passed: "+n+" ("+hammered+" hammer hits, "+refused+" refused, "+shuffled+" shuffles, "+blocked+" without a winnable layout).");
            return n;
        }
    }
}
