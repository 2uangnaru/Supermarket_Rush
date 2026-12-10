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

        // States are settled. With no refill and swaps restricted to occupied cells,
        // each empty position is above its column's stock and cannot be filled again.
        public bool IsSoldOut(int cell) => Board[cell]=='.';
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
            bool[] hits=null;
            int count=0;
            for(int r=0;r<rows;r++) for(int c=0;c<cols;c++)
            {
                int i=r*cols+c; char v=b[i]; if(v=='.') continue;
                if(c+2<cols&&IsLine(b,i,1,v)){Mark(i);Mark(i+1);Mark(i+2);}
                if(r+2<rows&&IsLine(b,i,cols,v)){Mark(i);Mark(i+cols);Mark(i+2*cols);}
                if(r+1<rows&&c+1<cols&&IsSquare(b,i,cols,v))
                {Mark(i);Mark(i+1);Mark(i+cols);Mark(i+cols+1);}
            }
            if(count==0)return Array.Empty<int>();
            var matches=new int[count];
            for(int i=0,j=0;i<hits.Length;i++)
                if(hits[i])matches[j++]=i;
            return matches;

            void Mark(int index)
            {
                hits=hits??new bool[rows*cols];
                if(hits[index])return;
                hits[index]=true;
                count++;
            }
        }
        private static bool IsLine(char[] board,int start,int step,char value)
            =>board[start]==value&&board[start+step]==value&&board[start+2*step]==value;
        private static bool IsSquare(char[] board,int start,int columns,char value)
            =>board[start]==value&&board[start+1]==value&&board[start+columns]==value&&board[start+columns+1]==value;

        private static bool HasMatchAt(char[] board,int rows,int columns,int row,int column)
        {
            char item=board[row*columns+column];
            // A new match on a stable board must contain one of the swapped cells.
            for(int c=Math.Max(0,column-2);c<=Math.Min(column,columns-3);c++)
                if(IsLine(board,row*columns+c,1,item))return true;
            for(int r=Math.Max(0,row-2);r<=Math.Min(row,rows-3);r++)
                if(IsLine(board,r*columns+column,columns,item))return true;
            for(int r=Math.Max(0,row-1);r<=Math.Min(row,rows-2);r++)
                for(int c=Math.Max(0,column-1);c<=Math.Min(column,columns-2);c++)
                    if(IsSquare(board,r*columns+c,columns,item))return true;
            return false;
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
            var result=new List<Move>();
            var cells=board.ToCharArray();
            // Retain whole-board matching for callers inspecting an unresolved board.
            bool stable=Matches(cells,l.rows,l.columns).Length==0;
            FindMoves(l,cells,result,stable);
            return result;
        }
        private static bool FindMoves(Level level,char[] board,List<Move> moves=null,bool stable=true)
        {
            int rows=level.rows,columns=level.columns;
            for(int row=0;row<rows;row++)
                for(int col=0;col<columns;col++)
                {
                    if(col+1<columns&&Test(row,col,row,col+1)&&moves==null)return true;
                    if(row+1<rows&&Test(row,col,row+1,col)&&moves==null)return true;
                }
            return moves!=null&&moves.Count>0;

            bool Test(int row,int col,int nextRow,int nextCol)
            {
                int from=row*columns+col,to=nextRow*columns+nextCol;
                char first=board[from],second=board[to];
                if(first=='.'||second=='.'||first==second)return false;
                board[from]=second;board[to]=first;
                bool valid=stable
                    ?HasMatchAt(board,rows,columns,row,col)||HasMatchAt(board,rows,columns,nextRow,nextCol)
                    :Matches(board,rows,columns).Length>0;
                board[from]=first;board[to]=second;
                if(valid&&moves!=null)moves.Add(new Move(row+1,col+1,nextRow+1,nextCol+1));
                return valid;
            }
        }
        private static bool Won(Dictionary<char,int> g)=>g.Values.All(v=>v==0);
        private static State Verdict(Level l,char[] b,Dictionary<char,int> g,int t,int stolen)
        {
            string board=new string(b);
            if(Won(g))return new State(board,g,t,stolen,Outcome.Win,null);
            if(g.Any(p=>b.Count(c=>c==p.Key)<p.Value))return new State(board,g,t,stolen,Outcome.Lose,"stock");
            if(!FindMoves(l,b))return new State(board,g,t,stolen,Outcome.Lose,"dead-board");
            return new State(board,g,t,stolen,Outcome.Playing,null);
        }
        public static State Start(Level l)
        { Validate(l);return Verdict(l,string.Concat(l.board).ToCharArray(),l.goals.ToDictionary(g=>g.item[0],g=>g.count),0,0); }
        public static RivalEvent[] Warnings(Level l,State s)=>s.Outcome!=Outcome.Playing?Array.Empty<RivalEvent>():
            (l.rivalEvents??Array.Empty<RivalEvent>()).Where(e=>s.Turn>=e.triggerTurn&&s.Turn<e.triggerTurn+e.countdown).ToArray();

        private static char[] Resolve(Level l,char[] b,Dictionary<char,int> g,List<Frame> frames,string source,int[] matches=null)
        {
            matches=matches??Matches(b,l.rows,l.columns);
            while(matches.Length>0)
            {
                var counts=frames==null?null:new Dictionary<char,int>();
                foreach(int i in matches)
                {
                    char item=b[i];
                    if(counts!=null)counts[item]=counts.TryGetValue(item,out int count)?count+1:1;
                    if(g.TryGetValue(item,out int remaining))g[item]=Math.Max(0,remaining-1);
                    b[i]='.';
                }
                frames?.Add(new Frame(FrameKind.Match,b,g,source,matches,counts:counts));
                b=Gravity(b,l.rows,l.columns);
                frames?.Add(new Frame(FrameKind.Gravity,b,g,source));
                matches=Matches(b,l.rows,l.columns);
            }
            return b;
        }
        public static TurnResult Play(Level l,State s,Move m)
        {
            var frames=new List<Frame>();
            var next=Advance(l,s,m,frames);
            return new TurnResult(next!=null,next??s,frames);
        }
        internal static State Advance(Level l,State s,Move m,List<Frame> frames=null)
        {
            if(s.Outcome!=Outcome.Playing||m==null)return null;
            int i=Index(l,m.r1,m.c1),j=Index(l,m.r2,m.c2);
            if(i<0||j<0||Math.Abs(m.r1-m.r2)+Math.Abs(m.c1-m.c2)!=1||s.Board[i]=='.'||s.Board[j]=='.'||s.Board[i]==s.Board[j])return null;
            var b=s.Board.ToCharArray();char t=b[i];b[i]=b[j];b[j]=t;
            var matches=Matches(b,l.rows,l.columns);
            if(matches.Length==0)return null;
            var g=s.CopyGoal();
            frames?.Add(new Frame(FrameKind.Swap,b,g,"player",new[]{i,j}));
            b=Resolve(l,b,g,frames,"player",matches);int turn=s.Turn+1,stolen=s.Stolen;
            if(!Won(g))foreach(var e in l.rivalEvents??Array.Empty<RivalEvent>())
            {
                if(turn!=e.triggerTurn+e.countdown)continue;
                char target=e.target[0];int[] cells=e.zone.Select(p=>Index(l,p.row,p.column)).OrderBy(k=>k).Where(k=>b[k]==target).Take(e.capacity).ToArray();
                foreach(int k in cells)b[k]='.';stolen+=cells.Length;
                frames?.Add(new Frame(cells.Length>0?FrameKind.Grab:FrameKind.Miss,b,g,"rival",cells,target));
                if(cells.Length>0){b=Gravity(b,l.rows,l.columns);frames?.Add(new Frame(FrameKind.Gravity,b,g,"rival"));b=Resolve(l,b,g,frames,"rival");}
                if(Won(g))break;
            }
            return Verdict(l,b,g,turn,stolen);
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
            =>Search(l,initial,budget,false).Single();

        // A null step lets a caller pause between transitions. Full reports exhaust the same BFS.
        internal static IEnumerable<SearchResult> Search(Level l,State initial,int budget,bool stopAtFirstWin)
        {
            if(budget<1)throw new ArgumentOutOfRangeException(nameof(budget));
            initial=initial??RuleEngine.Start(l);
            var queue=new List<(State State,int Parent,Move Move,int Depth)>{(initial,-1,null,0)};
            var seen=new HashSet<string>{initial.Key};
            var steals=new HashSet<int>();
            var firstMoves=RuleEngine.ValidMoves(l,initial.Board);
            var result=new SearchResult{ValidFirstMoves=firstMoves.Count};
            for(int k=0;k<queue.Count;k++)
            {
                var node=queue[k];
                var s=node.State;
                if(s.Outcome==Outcome.Win)
                {
                    RecordWin(k);
                    if(stopAtFirstWin){yield return Complete("solvable");yield break;}
                    continue;
                }
                if(s.Outcome==Outcome.Lose)continue;
                var moves=k==0?firstMoves:RuleEngine.ValidMoves(l,s.Board);
                foreach(var move in moves)
                {
                    var next=RuleEngine.Advance(l,s,move);
                    if(seen.Add(next.Key))
                    {
                        if(queue.Count>=budget){yield return Complete("unknown");yield break;}
                        queue.Add((next,k,move,node.Depth+1));
                        if(stopAtFirstWin&&next.Outcome==Outcome.Win)
                        {
                            RecordWin(queue.Count-1);
                            yield return Complete("solvable");
                            yield break;
                        }
                    }
                    if(stopAtFirstWin)yield return null;
                }
            }
            yield return Complete(result.WinningTerminalStates>0?"solvable":"unsolvable");

            void RecordWin(int index)
            {
                result.WinningTerminalStates++;
                steals.Add(queue[index].State.Stolen);
                if(result.Solution!=null)return;
                var path=new Move[queue[index].Depth];
                for(int i=path.Length-1;i>=0;i--)
                {
                    var node=queue[index];
                    path[i]=node.Move;
                    index=node.Parent;
                }
                result.Solution=path;
                result.MinMoves=path.Length;
            }

            SearchResult Complete(string status)
            {
                result.Status=status;
                result.States=queue.Count;
                result.WinningStealCounts=steals.OrderBy(x=>x).ToArray();
                return result;
            }
        }
    }
}
