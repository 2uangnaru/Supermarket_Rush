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
            var levels=journey.levels;int sale=Array.FindIndex(levels,RuleEngine.HasSale);
            Move Best(Level level,State state,bool charge)=>TutorialPlan.Suggest(level,state,charge).First(r=>r!=null).FirstOrDefault();

            Check(sale==3,"FLASH SALE starts on Level 4");
            for(int i=0;i<levels.Length;i++)
            {
                var expected=i==0?TutorialLesson.Basics:i==sale?TutorialLesson.Sale:TutorialLesson.None;
                Check(TutorialPlan.For(levels,i,i,false,false,false)==expected,"new player on Level "+(i+1));
                Check(TutorialPlan.For(levels,i,i+1,false,false,false)==TutorialLesson.None,"a cleared level teaches nothing, Level "+(i+1));
                Check(TutorialPlan.For(levels,i,i,true,true,false)==TutorialLesson.None,"no lesson twice, Level "+(i+1));
                Check(TutorialPlan.For(levels,i,levels.Length,true,true,true)==expected,"editor replay, Level "+(i+1));
            }
            Check(TutorialPlan.For(levels,-1,0,false,false,false)==TutorialLesson.None&&TutorialPlan.For(null,0,0,false,false,false)==TutorialLesson.None,"no level, no lesson");
            Check(TutorialPlan.SeenKey(TutorialLesson.Basics)!=TutorialPlan.SeenKey(TutorialLesson.Sale),"each lesson is remembered on its own");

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

            Check(TutorialPlan.SwipeAt(0,false).Alpha==0,"the hand fades in");
            for(int i=0;i<=400;i++)
            {
                float t=i*TutorialPlan.SwipePeriod/200;
                foreach(bool reduced in new[]{false,true})
                {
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
