using System;
using System.Linq;
using System.Collections.Generic;

namespace SupermarketRush.Core
{
    public enum Lesson { None, Swap, Square, RivalWarning, DirectRescue, GravityRescue, CriticalRescue, Collect, Retry, TimedWarning }
    public sealed class TutorialCue
    {
        public readonly Lesson Lesson;
        public readonly string Text;
        public readonly Move SuggestedMove;
        public readonly int[] Cells;
        internal TutorialCue(Lesson lesson,string text,Level level,Move move=null)
        {
            Lesson=lesson;Text=text;SuggestedMove=move;
            Cells=move==null?Array.Empty<int>():new[]{RuleEngine.Index(level,move.r1,move.c1),RuleEngine.Index(level,move.r2,move.c2)};
        }
    }
    // Presentation advice only. No forced moves, board mutations, timer or extra gameplay rules.
    public static class TutorialGuide
    {
        private sealed class Candidate
        {
            public Move Move;
            public State Next;
            public bool Preferred;
        }
        private static bool HasSquare(Level l,string board)
        {
            for(int r=0;r<l.rows-1;r++)for(int c=0;c<l.columns-1;c++)
            {
                int i=r*l.columns+c;char v=board[i];
                if(v!='.'&&board[i+1]==v&&board[i+l.columns]==v&&board[i+l.columns+1]==v)return true;
            }
            return false;
        }
        private static int ZoneCount(Level l,string b,RivalEvent e)
            =>e.zone.Count(p=>b[RuleEngine.Index(l,p.row,p.column)]==e.target[0]);

        private static Candidate Inspect(Level l,State s,Move m,Lesson lesson,RivalEvent threat)
        {
            if(lesson!=Lesson.Square&&lesson!=Lesson.DirectRescue&&lesson!=Lesson.GravityRescue)
                return new Candidate{Move=m,Next=RuleEngine.Advance(l,s,m),Preferred=true};

            var turn=RuleEngine.Play(l,s,m);
            var c=new Candidate{Move=m,Next=turn.State};
            if(lesson==Lesson.Square)
            {
                c.Preferred=HasSquare(l,turn.Frames[0].Board);
                return c;
            }
            char target=threat.target[0];
            string playerEnd=s.Board;
            bool collected=false,gravity=false;
            foreach(var frame in turn.Frames)
            {
                if(frame.Source!="player")break;
                playerEnd=frame.Board;
                collected|=frame.Counts.ContainsKey(target);
                gravity|=frame.Kind==FrameKind.Gravity;
            }
            c.Preferred=(lesson==Lesson.DirectRescue?collected:!collected&&gravity)&&
                ZoneCount(l,playerEnd,threat)<ZoneCount(l,s.Board,threat);
            return c;
        }
        private static bool Same(Move a,Move b)=>a!=null&&b!=null&&
            ((a.r1==b.r1&&a.c1==b.c1&&a.r2==b.r2&&a.c2==b.c2)||
             (a.r1==b.r2&&a.c1==b.c2&&a.r2==b.r1&&a.c2==b.c1));
        public static TutorialCue GetCue(Level level,State state,int invalidAttempts=0,bool explicitHint=false,int budget=6000)
        {
            var search=PlanCue(level,state,invalidAttempts,explicitHint,out var cue,budget);
            if(search==null)return cue;
            return search.First(result=>result!=null);
        }

        internal static IEnumerable<TutorialCue> PlanCue(Level level,State state,int invalidAttempts,bool explicitHint,
            out TutorialCue cue,int budget=6000)
        {
            if(level==null||state==null)throw new ArgumentNullException();
            if(budget<1)throw new ArgumentOutOfRangeException(nameof(budget));
            if(state.Outcome==Outcome.Win){cue=new TutorialCue(Lesson.None,"",level);return null;}
            if(state.Outcome==Outcome.Lose){cue=new TutorialCue(Lesson.Retry,"Try a different shopping route.",level);return null;}
            var warning=RuleEngine.Warnings(level,state).FirstOrDefault();
            Lesson lesson=Lesson.Collect;string text="Collect the remaining items.";
            bool reveal=explicitHint||invalidAttempts>=2;
            if(level.id==1&&state.Turn==0){lesson=Lesson.Swap;text="Swipe two items to match 3.";reveal=true;}
            else if(level.id==2&&state.Turn==0){lesson=Lesson.Square;text="Make a square of 4 items.";reveal=true;}
            else if(level.id==2&&warning!=null){lesson=Lesson.RivalWarning;text="The rival will take items in red.";}
            else if(level.id==3&&warning!=null){lesson=Lesson.DirectRescue;text="Match the threatened items first.";reveal|=state.Turn==0;}
            else if(level.id==4&&warning!=null){lesson=Lesson.GravityRescue;text="Match below to drop items out of red.";reveal|=state.Turn==0;}
            else if(level.id==5&&warning!=null){lesson=Lesson.CriticalRescue;text="Plan your rescue before the rival grabs.";}
            else if(warning!=null&&RuleEngine.IsTimed(warning)&&state.Turn==RuleEngine.Activation(level,state,Array.IndexOf(level.rivalEvents,warning))&&!reveal)
            {cue=new TutorialCue(Lesson.TimedWarning,"Clock is ticking: save the red items before time runs out.",level);return null;}
            else if(level.id>5&&!reveal){cue=new TutorialCue(Lesson.None,"",level);return null;}
            cue=new TutorialCue(lesson,text,level);
            return reveal?FindHint(level,state,warning,lesson,text,budget):null;
        }

        private static IEnumerable<TutorialCue> FindHint(Level level,State state,RivalEvent warning,Lesson lesson,string text,int budget)
        {
            var candidates=new List<Candidate>();
            foreach(var move in RuleEngine.ValidMoves(level,state.Board))
            {
                candidates.Add(Inspect(level,state,move,lesson,warning));
                yield return null;
            }
            var authored=state.Turn==0?level.expectedSolution?.FirstOrDefault():null;
            // Only certify suggestions leading to victory. The authored first move breaks ties,
            // but is revalidated against the live state; it never restricts input.
            var ordered=candidates.OrderByDescending(c=>c.Preferred).ThenByDescending(c=>Same(c.Move,authored));
            int remainingBudget=budget;
            foreach(var c in ordered)
            {
                if(c.Next.Outcome==Outcome.Lose)continue;
                bool winning=c.Next.Outcome==Outcome.Win;
                var replay=level.expectedSolution;
                if(!winning&&replay!=null&&state.Turn<replay.Length&&Same(c.Move,replay[state.Turn]))
                {
                    var current=c.Next;
                    for(int i=current.Turn;i<replay.Length&&current?.Outcome==Outcome.Playing;i++)
                    {
                        current=RuleEngine.Advance(level,current,replay[i]);
                        yield return null;
                    }
                    winning=current?.Outcome==Outcome.Win;
                }
                if(!winning&&remainingBudget>0)
                {
                    foreach(var result in Solver.Search(level,c.Next,remainingBudget,true))
                    {
                        if(result==null){yield return null;continue;}
                        remainingBudget-=result.States;
                        winning=result.Solution!=null;
                    }
                }
                if(!winning)continue;
                yield return c.Preferred?new TutorialCue(lesson,text,level,c.Move):
                    new TutorialCue(Lesson.Collect,"Try this match to keep shopping.",level,c.Move);
                yield break;
            }
            yield return new TutorialCue(lesson,text+" Think ahead.",level);
        }
    }
}
