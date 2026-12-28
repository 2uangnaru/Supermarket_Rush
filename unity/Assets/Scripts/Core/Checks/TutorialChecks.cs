using System;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Checks
{
    // First-time lessons (24/12/2026): who sees them, and that the pointing hand always leads to a proven win.
    public static class TutorialChecks
    {
        public static int Run(LevelCatalog journey,Action<string> log)
        {
            int n=0;void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Tutorial: "+message);}
            var levels=journey.levels;int sale=TutorialPlan.First(levels,RuleEngine.HasSale),rival=TutorialPlan.First(levels,TutorialPlan.HasRival);
            Move Best(Level level,State state,bool charge)=>TutorialPlan.Suggest(level,state,charge).First(r=>r!=null).FirstOrDefault();

            Check(sale==3&&rival==1,"the Rival starts on Level 2, FLASH SALE on Level 4");
            for(int i=0;i<levels.Length;i++)
            {
                var expected=i==0?TutorialLesson.Basics:i==sale?TutorialLesson.Sale:i==rival?TutorialLesson.Rival:
                    i==5?TutorialLesson.Undo:i==11?TutorialLesson.Shuffle:i==20?TutorialLesson.Hammer:TutorialLesson.None;
                Check(TutorialPlan.For(levels,i,i,_=>false,false)==expected,"new player on Level "+(i+1));
                Check(TutorialPlan.For(levels,i,i+1,_=>false,false)==TutorialLesson.None,"a cleared level teaches nothing, Level "+(i+1));
                Check(TutorialPlan.For(levels,i,i,_=>true,false)==TutorialLesson.None,"no lesson twice, Level "+(i+1));
                Check(TutorialPlan.For(levels,i,levels.Length,_=>true,true)==expected,"editor replay, Level "+(i+1));
            }
            Check(TutorialPlan.For(levels,-1,0,_=>false,false)==TutorialLesson.None&&TutorialPlan.For(null,0,0,_=>false,false)==TutorialLesson.None,"no level, no lesson");
            var lessons=((TutorialLesson[])Enum.GetValues(typeof(TutorialLesson))).Where(l=>l!=TutorialLesson.None).ToArray();
            Check(lessons.Select(TutorialPlan.SeenKey).Distinct().Count()==lessons.Length,"each lesson is remembered on its own");

            foreach(char item in RuleEngine.Items)Check(TutorialPlan.Plural(item)!="items","a name for "+item);

            // Both lessons: following the hand wins, whatever legal move the player tries first.
            foreach(int index in new[]{0,sale})
            {
                var level=levels[index];var start=RuleEngine.Start(level);string at=" on Level "+(index+1);
                Check(level.goals.All(g=>start.Board.Count(c=>c==g.item[0])<=TutorialPlan.MaxHoles-3),"every wanted item can be lit"+at);
                foreach(var first in new Move[]{null}.Concat(RuleEngine.ValidMoves(level,start.Board)))
                {
                    var state=first==null?start:RuleEngine.Play(level,start,first).State;bool proven=false;
                    for(int turn=0;state.Outcome==Outcome.Playing&&turn<40;turn++)
                    {
                        bool charge=index==sale&&state.NextSaleWave==0;string before=state.Board;
                        var move=Best(level,state,charge);
                        Check(state.Board==before,"suggesting changes nothing"+at);
                        if(move==null){Check(!proven,"a proven win never runs out of advice"+at);break;} // A lost position: the hand stays away.
                        proven=true;
                        Check(RuleEngine.ValidMoves(level,state.Board).Any(m=>m.r1==move.r1&&m.c1==move.c1&&m.r2==move.r2&&m.c2==move.c2),"the hand shows a legal swap"+at);
                        var focus=TutorialPlan.Focus(level,state,move);var drag=TutorialPlan.Drag(level,state,move);
                        Check(focus.Length>=4&&focus.Length<=TutorialPlan.MaxHoles-1&&focus.Contains(drag.From)&&focus.Contains(drag.To)&&drag.From!=drag.To,"the lit cells hold the whole match"+at);
                        state=RuleEngine.Play(level,state,move).State;
                    }
                    if(proven)Check(state.Outcome==Outcome.Win,"following the hand wins"+at);
                    if(first==null)Check(proven,"the lesson has a move to show"+at);
                }
            }

            // Level 1 is one swipe that lines up exactly the wanted items.
            {
                var level=levels[0];var state=RuleEngine.Start(level);var move=Best(level,state,false);char want=level.goals[0].item[0];
                var drag=TutorialPlan.Drag(level,state,move);
                Check(state.Board[drag.From]==want,"the hand drags a wanted item");
                Check(TutorialPlan.Focus(level,state,move).Count(i=>state.Board[i]==want)==3,"three wanted items are lit");
                Check(RuleEngine.Play(level,state,move).State.Outcome==Outcome.Win,"Level 1 ends with that swipe");
            }
            // The SALE lesson explains itself: too few on the shelf, off-list matches, then the delivery.
            {
                var level=levels[sale];var state=RuleEngine.Start(level);char item=TutorialPlan.ShortItem(level,state);
                Check(item!='\0'&&state.Remaining[item]>state.Board.Count(c=>c==item),"the list needs more than the shelf holds");
                int moves=RuleEngine.SaleMovesLeft(level,state);
                Check(moves==2,"two off-list matches fill the SALE");
                for(int i=0;i<moves;i++)
                {
                    var turn=RuleEngine.Play(level,state,Best(level,state,true));var match=turn.Frames.First(f=>f.Kind==FrameKind.Match);
                    Check(match.Counts.Keys.All(c=>level.goals.All(g=>g.item[0]!=c)),"the highlighted match is off the list");
                    state=turn.State;
                }
                Check(state.NextSaleWave>0&&state.Outcome==Outcome.Playing,"the SALE starts and the level goes on");
            }

            // The Red Zone lesson: after every possible first move the advice is a proven win, or there is no win left to show.
            {
                var level=levels[rival];var start=RuleEngine.Start(level);int shown=0;
                Check(RuleEngine.Warnings(level,start).Length==0,"the first move on Level 2 is free");
                foreach(var first in RuleEngine.ValidMoves(level,start.Board))
                {
                    var state=RuleEngine.Play(level,start,first).State;
                    var warnings=RuleEngine.Warnings(level,state);if(state.Outcome!=Outcome.Playing)continue;
                    Check(warnings.Length==1&&RuleEngine.FloorMovesLeft(level,state,warnings[0])==1,"the red zone comes with one move left");
                    var move=TutorialPlan.Suggest(level,state,false,true).First(r=>r!=null).FirstOrDefault();
                    if(move==null){Check(Solver.Solve(level,state).Solution==null,"advice is missing although a win exists");continue;}
                    var cells=TutorialPlan.Focus(level,state,move).Union(RuleEngine.Zone(level,state,warnings[0])).ToArray();
                    Check(cells.Length<=TutorialPlan.MaxHoles-3,"the red zone and the match can be lit together");
                    var turn=RuleEngine.Play(level,state,move);
                    Check(turn.State.Outcome==Outcome.Win||Solver.Solve(level,turn.State).Solution!=null,"the advice keeps a win");
                    Check(turn.State.Outcome!=Outcome.Playing||RuleEngine.Warnings(level,turn.State).Length==0,"the Rival has come and gone");
                    shown++;
                }
                Check(shown>=5,"most first moves get a hand");
                // Following the hand from the start: the match empties needed tomatoes out of the red zone before she comes.
                var one=RuleEngine.Play(level,start,Best(level,start,false)).State;var best=TutorialPlan.Suggest(level,one,false,true).First(r=>r!=null).First();
                var zone=RuleEngine.Zone(level,one,RuleEngine.Warnings(level,one)[0]);var hit=RuleEngine.Play(level,one,best).Frames.First(f=>f.Kind==FrameKind.Match);
                Check(hit.Cells.Count(i=>zone.Contains(i)&&one.Remaining.TryGetValue(one.Board[i],out int left)&&left>0)>=2,"the hand takes needed items out of the red zone");
            }
            Check(TutorialPlan.TakenText(0).Contains("nothing")&&TutorialPlan.TakenText(1).Contains("1 item<")&&TutorialPlan.TakenText(3).Contains("3 items<"),"what the Rival took");

            // Undo on Level 6: the move the hand asks for collects something, keeps the game and the win, so skipping Undo costs nothing.
            {
                var level=levels[5];var start=RuleEngine.Start(level);var move=Best(level,start,false);
                Check(move!=null,"the Undo lesson has a move to show");
                var turn=RuleEngine.Play(level,start,move);
                Check(turn.State.Outcome==Outcome.Playing&&turn.State.Remaining.Values.Sum()<start.Remaining.Values.Sum(),"the shown move fills the list and the game goes on");
                Check(Solver.Solve(level,turn.State).Solution!=null,"a win is left without Undo");
                Check(TutorialPlan.Focus(level,start,move).Length<=TutorialPlan.MaxHoles-1,"the shown match can be lit");
            }
            // Shuffle on Level 12: it works on the very first board.
            Check(RuleEngine.Shuffle(levels[11],RuleEngine.Start(levels[11])).Valid,"Shuffle has a winnable layout at the start of Level 12");
            // Hammer on Level 21: at the start and after every possible first move, the hand shows a wanted item with a win after it.
            {
                var level=levels[20];var start=RuleEngine.Start(level);int shown=0;
                foreach(var first in new Move[]{null}.Concat(RuleEngine.ValidMoves(level,start.Board)))
                {
                    var state=first==null?start:RuleEngine.Play(level,start,first).State;string before=state.Board;
                    var cell=TutorialPlan.SuggestHit(level,state).First(r=>r!=null);
                    Check(state.Board==before,"suggesting an item changes nothing");
                    if(cell.Length==0){Check(first!=null,"the Hammer lesson has an item to show");continue;}
                    var hit=RuleEngine.Hammer(level,state,cell[0]);
                    Check(state.Remaining.TryGetValue(state.Board[cell[0]],out int left)&&left>0,"the hand shows a wanted item");
                    Check(hit.Valid&&(hit.State.Outcome==Outcome.Win||Solver.Solve(level,hit.State).Solution!=null),"the shown item keeps a win");
                    shown++;
                }
                Check(shown>=5,"most boards get a hand");
            }
            foreach(Booster b in Enum.GetValues(typeof(Booster)))
            {
                Check(TutorialPlan.BoosterOf(TutorialLesson.Undo+(int)b)==b,"the lesson of "+b);
                Check(new[]{TutorialPlan.UnlockText(b),TutorialPlan.TapText(b)}.All(t=>t.Contains(b.ToString()))&&TutorialPlan.UsedText(b,1).Contains("1 free "+b)&&!TutorialPlan.UsedText(b,0).Contains("0"),"the words of "+b);
            }
            Check(new[]{TutorialLesson.None,TutorialLesson.Basics,TutorialLesson.Sale,TutorialLesson.Rival}.All(l=>TutorialPlan.BoosterOf(l)==null),"the other lessons have no booster");

            Check(TutorialPlan.SwipeAt(0,false).Alpha==0,"the hand fades in");
            for(int i=0;i<=400;i++)
            {
                float t=i*TutorialPlan.SwipePeriod/200;
                foreach(bool reduced in new[]{false,true})
                {
                    var tap=TutorialPlan.TapAt(t,reduced);
                    Check(tap.Lift>=0&&tap.Lift<=1&&tap.Scale>=.9f&&tap.Scale<=1.2f&&(!reduced||tap.Lift==0&&tap.Scale==1),"tap in range");
                    var (move,scale,alpha)=TutorialPlan.SwipeAt(t,reduced);
                    Check(move>=0&&move<=1&&alpha>=0&&alpha<=1&&scale>=.9f&&scale<=1.2f,"swipe in range");
                    if(reduced)Check(scale==1&&alpha==1&&(move==0||move==1),"Reduced Motion: no travel, zoom or fade");
                }
            }
            log?.Invoke("Tutorial PASS: "+n+" assertions");
            return n;
        }
    }
}
