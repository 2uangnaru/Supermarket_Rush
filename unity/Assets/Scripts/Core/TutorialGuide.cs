using System;
using System.Linq;
using System.Collections.Generic;

namespace SupermarketRush.Core
{
    public enum Lesson { None, Swap, Square, RivalWarning, DirectRescue, GravityRescue, CriticalRescue, Collect, Retry }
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
            public TurnResult Turn;
            public bool Square, Direct, Gravity;
        }
        private static bool SquareAfterSwap(Level l,State s,Move m)
        {
            var b=s.Board.ToCharArray();
            int a=RuleEngine.Index(l,m.r1,m.c1),z=RuleEngine.Index(l,m.r2,m.c2);
            char t=b[a];b[a]=b[z];b[z]=t;
            for(int r=0;r<l.rows-1;r++)for(int c=0;c<l.columns-1;c++)
            {
                int i=r*l.columns+c;char v=b[i];
                if(v!='.'&&b[i+1]==v&&b[i+l.columns]==v&&b[i+l.columns+1]==v)return true;
            }
            return false;
        }
        private static int ZoneCount(Level l,string b,RivalEvent e)
            =>e.zone.Count(p=>b[RuleEngine.Index(l,p.row,p.column)]==e.target[0]);

        private static Candidate Inspect(Level l,State s,Move m,RivalEvent threat)
        {
            var turn=RuleEngine.Play(l,s,m);
            var c=new Candidate{Move=m,Turn=turn,Square=SquareAfterSwap(l,s,m)};
            if(threat==null)return c;
            char target=threat.target[0];
            var playerFrames=turn.Frames.Where(f=>f.Source=="player").ToArray();
            var playerEnd=playerFrames.LastOrDefault();
            int targetCollected=playerFrames.Where(f=>f.Kind==FrameKind.Match)
                .Sum(f=>f.Counts.TryGetValue(target,out int n)?n:0);
            c.Direct=targetCollected>0&&playerEnd!=null&&ZoneCount(l,playerEnd.Board,threat)<ZoneCount(l,s.Board,threat);
            c.Gravity=targetCollected==0&&playerEnd!=null&&playerFrames.Any(f=>f.Kind==FrameKind.Gravity)&&
                ZoneCount(l,playerEnd.Board,threat)<ZoneCount(l,s.Board,threat);
            return c;
        }
        private static bool Same(Move a,Move b)=>a!=null&&b!=null&&
            ((a.r1==b.r1&&a.c1==b.c1&&a.r2==b.r2&&a.c2==b.c2)||
             (a.r1==b.r2&&a.c1==b.c2&&a.r2==b.r1&&a.c2==b.c1));
        public static TutorialCue GetCue(Level level,State state,int invalidAttempts=0,bool explicitHint=false,int budget=6000)
        {
            if(level==null||state==null)throw new ArgumentNullException();
            if(budget<1)throw new ArgumentOutOfRangeException(nameof(budget));
            if(state.Outcome==Outcome.Win)return new TutorialCue(Lesson.None,"",level);
            if(state.Outcome==Outcome.Lose)return new TutorialCue(Lesson.Retry,"Try a different shopping route.",level);
            var warning=RuleEngine.Warnings(level,state).FirstOrDefault();
            Lesson lesson=Lesson.Collect;string text="Collect the remaining items.";
            bool reveal=explicitHint||invalidAttempts>=2;
            if(level.id==1&&state.Turn==0){lesson=Lesson.Swap;text="Swipe two items to match 3.";reveal=true;}
            else if(level.id==2&&state.Turn==0){lesson=Lesson.Square;text="Make a square of 4 items.";reveal=true;}
            else if(level.id==2&&warning!=null){lesson=Lesson.RivalWarning;text="The rival will take items in red.";}
            else if(level.id==3&&warning!=null){lesson=Lesson.DirectRescue;text="Match the threatened items first.";reveal|=state.Turn==0;}
            else if(level.id==4&&warning!=null){lesson=Lesson.GravityRescue;text="Match below to drop items out of red.";reveal|=state.Turn==0;}
            else if(level.id==5&&warning!=null){lesson=Lesson.CriticalRescue;text="Plan your rescue before the rival grabs.";}
            else if(level.id>5&&!reveal)return new TutorialCue(Lesson.None,"",level);
            if(!reveal)return new TutorialCue(lesson,text,level);

            var candidates=RuleEngine.ValidMoves(level,state.Board).Select(m=>Inspect(level,state,m,warning)).ToArray();
            var authored=state.Turn==0?level.expectedSolution?.FirstOrDefault():null;
            Func<Candidate,bool> preferred=c=>lesson==Lesson.Square?c.Square:
                lesson==Lesson.DirectRescue?c.Direct:lesson==Lesson.GravityRescue?c.Gravity:true;
            // Only certify suggestions leading to victory. The authored first move breaks ties,
            // but is revalidated against the live state; it never restricts input.
            var ordered=candidates.OrderByDescending(preferred).ThenByDescending(c=>Same(c.Move,authored)).ToArray();
            int remainingBudget=budget;
            foreach(var c in ordered)
            {
                if(c.Turn.State.Outcome==Outcome.Lose)continue;
                bool winning=c.Turn.State.Outcome==Outcome.Win;
                if(!winning&&remainingBudget>0)
                {
                    var result=Solver.Solve(level,c.Turn.State,remainingBudget);
                    remainingBudget-=result.States;
                    winning=result.Solution!=null;
                }
                if(!winning)continue;
                if(!preferred(c))return new TutorialCue(Lesson.Collect,"Try this match to keep shopping.",level,c.Move);
                return new TutorialCue(lesson,text,level,c.Move);
            }
            return new TutorialCue(lesson,text+" Think ahead.",level);
        }
    }
}
