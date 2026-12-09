using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    [Serializable] public class Goal { public string item; public int count; }
    [Serializable] public class Cell { public int row, column; }
    [Serializable] public class Move { public int r1,c1,r2,c2; public Move() {} public Move(int r,int c,int x,int y){r1=r;c1=c;r2=x;c2=y;} }
    [Serializable] public class RivalEvent { public int triggerTurn,countdown,capacity; public string target; public Cell[] zone; }
    [Serializable] public class Verification { public int states,winningTerminalStates,minMoves,validFirstMoves; public int[] winningStealCounts; }
    [Serializable] public class Level { public int id,rows,columns; public string name,designIntent; public string[] board; public Goal[] goals; public RivalEvent[] rivalEvents; public Move[] expectedSolution; public Verification verification; }
    [Serializable] public class LevelCatalog { public int schemaVersion; public Level[] levels; }
    public enum Outcome { Playing, Win, Lose }
    public enum FrameKind { Swap, Match, Gravity, Grab, Miss }

    public sealed class State
    {
        public readonly string Board;
        public readonly int Turn, Stolen;
        public readonly Outcome Outcome;
        public readonly string Reason;
        private readonly Dictionary<char,int> remaining;
        public IReadOnlyDictionary<char,int> Remaining => remaining;
        internal State(string board, Dictionary<char,int> goal, int turn, int stolen, Outcome outcome, string reason)
        { Board=board; remaining=new Dictionary<char,int>(goal); Turn=turn; Stolen=stolen; Outcome=outcome; Reason=reason; }
        internal Dictionary<char,int> CopyGoal() => new Dictionary<char,int>(remaining);
        internal string Key => Board+"|"+string.Join(",",remaining.OrderBy(k=>k.Key).Select(k=>k.Key+":"+k.Value))+"|"+Turn+"|"+Stolen;
    }

    public sealed class Frame
    {
        public readonly FrameKind Kind;
        public readonly string Board, Source;
        public readonly int[] Cells;
        public readonly char Target;
        public readonly IReadOnlyDictionary<char,int> Remaining, Counts;
        internal Frame(FrameKind kind, char[] board, Dictionary<char,int> goal, string source, int[] cells=null, char target='.', Dictionary<char,int> counts=null)
        { Kind=kind; Board=new string(board); Remaining=new Dictionary<char,int>(goal); Source=source;
          Cells=cells??Array.Empty<int>(); Target=target; Counts=counts??new Dictionary<char,int>(); }
    }
    public sealed class TurnResult
    {
        public readonly bool Valid;
        public readonly State State;
        public readonly IReadOnlyList<Frame> Frames;
        internal TurnResult(bool valid, State state, List<Frame> frames=null)
        { Valid=valid; State=state; Frames=frames??new List<Frame>(); }
    }

    // Pure, deterministic reference port. No Unity APIs, animation or random state.
    public static class RuleEngine
    {
        public const string Items="TMCELS";
        public static int Index(Level l,int r,int c) => r>=1&&r<=l.rows&&c>=1&&c<=l.columns?(r-1)*l.columns+c-1:-1;
        public static int[] Matches(char[] b,int rows,int cols)
        {
            var hits=new HashSet<int>();
            for(int r=0;r<rows;r++) for(int c=0;c<cols;c++)
            {
                int i=r*cols+c; char v=b[i]; if(v=='.') continue;
                if(c+2<cols&&b[i+1]==v&&b[i+2]==v){hits.Add(i);hits.Add(i+1);hits.Add(i+2);}
                if(r+2<rows&&b[i+cols]==v&&b[i+2*cols]==v){hits.Add(i);hits.Add(i+cols);hits.Add(i+2*cols);}
                if(r+1<rows&&c+1<cols&&b[i+1]==v&&b[i+cols]==v&&b[i+cols+1]==v)
                {hits.Add(i);hits.Add(i+1);hits.Add(i+cols);hits.Add(i+cols+1);}
            }
            return hits.OrderBy(i=>i).ToArray();
        }
        public static char[] Gravity(char[] b,int rows,int cols)
        {
            var result=(char[])b.Clone();
            for(int c=0;c<cols;c++)
            {
                int w=rows-1;
                for(int r=rows-1;r>=0;r--)if(b[r*cols+c]!='.')result[w--*cols+c]=b[r*cols+c];
                while(w>=0)result[w--*cols+c]='.';
            }
            return result;
        }
        public static void Validate(Level l)
        {
            if(l==null||l.rows<4||l.rows>8||l.columns<4||l.columns>8||l.board==null||
               l.board.Length!=l.rows||l.board.Any(r=>r==null||r.Length!=l.columns||r.Any(c=>c!='.'&&!Items.Contains(c))))
                throw new ArgumentException("Invalid board");
            var b=string.Concat(l.board).ToCharArray();
            if(Matches(b,l.rows,l.columns).Length>0||!b.SequenceEqual(Gravity(b,l.rows,l.columns)))throw new ArgumentException("Initial board must be stable");
            if(l.goals==null||l.goals.Length==0||l.goals.Any(g=>g==null||g.item==null||g.item.Length!=1||!Items.Contains(g.item[0])||g.count<1)||
               l.goals.Select(g=>g.item).Distinct().Count()!=l.goals.Length)throw new ArgumentException("Invalid goals");
            foreach(var e in l.rivalEvents??Array.Empty<RivalEvent>())
            {
                if(e==null||e.triggerTurn<0||e.countdown<1||e.capacity<1||e.target==null||e.target.Length!=1||!Items.Contains(e.target[0])||
                   e.zone==null||e.zone.Length==0||e.zone.Any(p=>p==null||Index(l,p.row,p.column)<0)||
                   e.zone.Select(p=>Index(l,p.row,p.column)).Distinct().Count()!=e.zone.Length)throw new ArgumentException("Invalid rival event");
            }
        }
        public static List<Move> ValidMoves(Level l,string board)
        {
            var result=new List<Move>(); var b=board.ToCharArray();
            for(int r=1;r<=l.rows;r++)for(int c=1;c<=l.columns;c++)
            { Test(r,c,r,c+1); Test(r,c,r+1,c); }
            return result;
            void Test(int r,int c,int x,int y)
            {
                int i=Index(l,r,c),j=Index(l,x,y);
                if(j<0||b[i]=='.'||b[j]=='.'||b[i]==b[j])return;
                var v=(char[])b.Clone(); char t=v[i];v[i]=v[j];v[j]=t;
                if(Matches(v,l.rows,l.columns).Length>0)result.Add(new Move(r,c,x,y));
            }
        }
        private static bool Won(Dictionary<char,int> g)=>g.Values.All(v=>v==0);
        private static State Verdict(Level l,char[] b,Dictionary<char,int> g,int t,int stolen)
        {
            string board=new string(b);
            if(Won(g))return new State(board,g,t,stolen,Outcome.Win,null);
            if(g.Any(p=>b.Count(c=>c==p.Key)<p.Value))return new State(board,g,t,stolen,Outcome.Lose,"stock");
            if(ValidMoves(l,board).Count==0)return new State(board,g,t,stolen,Outcome.Lose,"dead-board");
            return new State(board,g,t,stolen,Outcome.Playing,null);
        }
        public static State Start(Level l)
        { Validate(l);return Verdict(l,string.Concat(l.board).ToCharArray(),l.goals.ToDictionary(g=>g.item[0],g=>g.count),0,0); }
        public static RivalEvent[] Warnings(Level l,State s)=>s.Outcome!=Outcome.Playing?Array.Empty<RivalEvent>():
            (l.rivalEvents??Array.Empty<RivalEvent>()).Where(e=>s.Turn>=e.triggerTurn&&s.Turn<e.triggerTurn+e.countdown).ToArray();

        private static char[] Resolve(Level l,char[] b,Dictionary<char,int> g,List<Frame> frames,string source)
        {
            while(true)
            {
                int[] m=Matches(b,l.rows,l.columns);if(m.Length==0)return b;
                var counts=new Dictionary<char,int>();
                foreach(int i in m){char v=b[i];counts[v]=counts.TryGetValue(v,out int n)?n+1:1;if(g.ContainsKey(v))g[v]=Math.Max(0,g[v]-1);b[i]='.';}
                frames.Add(new Frame(FrameKind.Match,b,g,source,m,counts:counts));
                b=Gravity(b,l.rows,l.columns);frames.Add(new Frame(FrameKind.Gravity,b,g,source));
            }
        }
        public static TurnResult Play(Level l,State s,Move m)
        {
            var invalid=new TurnResult(false,s);
            if(s.Outcome!=Outcome.Playing||m==null)return invalid;
            int i=Index(l,m.r1,m.c1),j=Index(l,m.r2,m.c2);
            if(i<0||j<0||Math.Abs(m.r1-m.r2)+Math.Abs(m.c1-m.c2)!=1||s.Board[i]=='.'||s.Board[j]=='.'||s.Board[i]==s.Board[j])return invalid;
            var b=s.Board.ToCharArray();char t=b[i];b[i]=b[j];b[j]=t;
            if(Matches(b,l.rows,l.columns).Length==0)return invalid;
            var g=s.CopyGoal();var frames=new List<Frame>{new Frame(FrameKind.Swap,b,g,"player",new[]{i,j})};
            b=Resolve(l,b,g,frames,"player");int turn=s.Turn+1,stolen=s.Stolen;
            if(!Won(g))foreach(var e in l.rivalEvents??Array.Empty<RivalEvent>())
            {
                if(turn!=e.triggerTurn+e.countdown)continue;
                char target=e.target[0];int[] cells=e.zone.Select(p=>Index(l,p.row,p.column)).OrderBy(k=>k).Where(k=>b[k]==target).Take(e.capacity).ToArray();
                foreach(int k in cells)b[k]='.';stolen+=cells.Length;
                frames.Add(new Frame(cells.Length>0?FrameKind.Grab:FrameKind.Miss,b,g,"rival",cells,target));
                if(cells.Length>0){b=Gravity(b,l.rows,l.columns);frames.Add(new Frame(FrameKind.Gravity,b,g,"rival"));b=Resolve(l,b,g,frames,"rival");}
                if(Won(g))break;
            }
            return new TurnResult(true,Verdict(l,b,g,turn,stolen),frames);
        }
    }

    public sealed class SearchResult
    {
        public string Status; public int States,WinningTerminalStates,ValidFirstMoves;
        public int? MinMoves; public Move[] Solution; public int[] WinningStealCounts;
    }
    public static class Solver
    {
        public static SearchResult Solve(Level l,State initial=null,int budget=100000)
        {
            if(budget<1)throw new ArgumentOutOfRangeException(nameof(budget));
            initial=initial??RuleEngine.Start(l);
            var queue=new List<(State state,Move[] path)>{(initial,Array.Empty<Move>())};
            var seen=new HashSet<string>{initial.Key};var steals=new HashSet<int>();
            var result=new SearchResult{ValidFirstMoves=RuleEngine.ValidMoves(l,initial.Board).Count};
            for(int k=0;k<queue.Count;k++)
            {
                var node=queue[k];var s=node.state;
                if(s.Outcome==Outcome.Win){result.WinningTerminalStates++;steals.Add(s.Stolen);if(result.Solution==null){result.Solution=node.path;result.MinMoves=node.path.Length;}continue;}
                if(s.Outcome==Outcome.Lose)continue;
                foreach(var move in RuleEngine.ValidMoves(l,s.Board))
                {
                    var next=RuleEngine.Play(l,s,move).State;if(seen.Contains(next.Key))continue;
                    if(queue.Count>=budget){result.Status="unknown";result.States=queue.Count;result.WinningStealCounts=steals.OrderBy(x=>x).ToArray();return result;}
                    seen.Add(next.Key);queue.Add((next,node.path.Concat(new[]{move}).ToArray()));
                }
            }
            result.Status=result.WinningTerminalStates>0?"solvable":"unsolvable";result.States=queue.Count;result.WinningStealCounts=steals.OrderBy(x=>x).ToArray();return result;
        }
    }
}
