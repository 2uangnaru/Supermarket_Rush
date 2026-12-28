using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.EndlessRush
{
    // Tuning of one run. Immutable. The defaults are the proposal measured in docs/ENDLESS_RUSH_LOGIC_REPORT.md.
    public sealed class EndlessRushConfig
    {
        public const int WarningMoves=2; // Fixed rule: every raid is published exactly two valid moves ahead.
        public static readonly EndlessRushConfig Default=new EndlessRushConfig();

        public int SaleThreshold { get; }  // valid moves per FLASH SALE
        public int SaleItems { get; }      // most items the first sales restock
        public int MinSaleItems { get; }   // smallest restock the run ever reaches
        public int SalesPerStep { get; }   // the restock shrinks by one item after this many sales (0 = never)
        public bool CleanRestock { get; }  // restocked items never complete a match by themselves
        public int RaidItems { get; }      // most cells one raid publishes
        public int FirstRaid { get; }      // valid move on which the first raid lands
        public int RaidPeriod { get; }     // valid moves between two raids at the start of a run
        public int MinRaidPeriod { get; }  // shortest period the run ever reaches
        public int RaidsPerStep { get; }   // the period drops by one after this many raids (0 = never)
        public int HeadStartPercent { get; } // PROPOSAL, off: starting score as a share of the previous record

        public EndlessRushConfig(int saleThreshold=4,int saleItems=20,int minSaleItems=14,int salesPerStep=4,bool cleanRestock=true,int raidItems=4,
            int firstRaid=10,int raidPeriod=6,int minRaidPeriod=4,int raidsPerStep=3,int headStartPercent=0)
        {
            if(saleThreshold<1||saleItems<1||saleItems>EndlessSnapshot.Count||minSaleItems<1||minSaleItems>saleItems||salesPerStep<0||raidItems<0||raidItems>4||
                firstRaid<WarningMoves||minRaidPeriod<=WarningMoves||raidPeriod<minRaidPeriod||raidsPerStep<0||
                headStartPercent<0||headStartPercent>50)throw new ArgumentException("Invalid Endless Rush tuning");
            SaleThreshold=saleThreshold;SaleItems=saleItems;MinSaleItems=minSaleItems;SalesPerStep=salesPerStep;CleanRestock=cleanRestock;RaidItems=raidItems;FirstRaid=firstRaid;
            RaidPeriod=raidPeriod;MinRaidPeriod=minRaidPeriod;RaidsPerStep=raidsPerStep;HeadStartPercent=headStartPercent;
        }
        // Valid moves from raid number "done" (1-based) to the next. Depends only on how many raids have landed: never on the
        // score, the record or the board, so the pressure is the same for everyone and never aims at a player about to win.
        public int PeriodAfter(int done)=>RaidsPerStep==0?RaidPeriod:Math.Max(MinRaidPeriod,RaidPeriod-done/RaidsPerStep);
        // Items the next sale may restock after "done" sales. Same principle: only the length of the run counts.
        public int ItemsAfter(int done)=>SalesPerStep==0?SaleItems:Math.Max(MinSaleItems,SaleItems-done/SalesPerStep);
    }

    // One wave: 10 per item, plus 10 for each item above three, times the wave number shown as COMBO xN.
    public static class EndlessRushScore
    {
        public const int PerItem=10,PerExtraItem=10;
        public static int Wave(int items,int combo)=>checked((items*PerItem+Math.Max(0,items-3)*PerExtraItem)*combo);
        public static int Add(int score,int points)=>score>int.MaxValue-points?int.MaxValue:score+points;
    }

    // SplitMix32: the same sequence on every platform and runtime (System.Random is not guaranteed to be).
    public sealed class EndlessRushRandom
    {
        private uint state;
        public EndlessRushRandom(int seed,uint stream){state=Mix(unchecked((uint)seed)+0x9E3779B9u)^Mix(stream);}
        public int Next(int bound)
        {
            if(bound<1)throw new ArgumentOutOfRangeException(nameof(bound));
            unchecked{state+=0x9E3779B9u;}
            return (int)(((ulong)Mix(state)*(ulong)bound)>>32);
        }
        private static uint Mix(uint z)
        {
            unchecked{z=(z^(z>>16))*0x85EBCA6Bu;z=(z^(z>>13))*0xC2B2AE35u;return z^(z>>16);}
        }
        public void Shuffle(int[] values)
        {
            for(int i=values.Length-1;i>0;i--){int j=Next(i+1);int t=values[i];values[i]=values[j];values[j]=t;}
        }
    }

    // Board rules of Endless Rush. Matching, gravity and legal swaps are the campaign's own RuleEngine, only called, never copied.
    public static class EndlessRushRules
    {
        private const int Size=EndlessSnapshot.Size,Count=EndlessSnapshot.Count;
        private const char Empty=EndlessSnapshot.Empty;
        private static readonly Level Shape=new Level{rows=Size,columns=Size};

        public static int[] Matches(char[] board)=>RuleEngine.Matches(board,Size,Size);
        public static char[] Gravity(char[] board)=>RuleEngine.Gravity(board,Size,Size);
        // Legal swaps as cell indices, From before To.
        public static EndlessMotion[] ValidMoves(char[] board)=>RuleEngine.ValidMoves(Shape,new string(board))
            .Select(m=>new EndlessMotion((m.r1-1)*Size+m.c1-1,(m.r2-1)*Size+m.c2-1)).ToArray();
        public static bool Adjacent(int from,int to)=>from>=0&&to>=0&&from<Count&&to<Count&&
            Math.Abs(from/Size-to/Size)+Math.Abs(from%Size-to%Size)==1;
        public static bool IsLegal(char[] board,int from,int to)
        {
            if(!Adjacent(from,to)||board[from]==Empty||board[to]==Empty||board[from]==board[to])return false;
            return Matches(Swapped(board,from,to)).Length>0;
        }
        public static char[] Swapped(char[] board,int from,int to)
        {
            var next=(char[])board.Clone();next[from]=board[to];next[to]=board[from];return next;
        }
        // Every item that drops and where it lands, by starting cell; the same packing as RuleEngine.Gravity.
        public static EndlessMotion[] Falls(char[] board)
        {
            var falls=new List<EndlessMotion>();
            for(int c=0;c<Size;c++)
                for(int r=Size-1,land=Size-1;r>=0;r--)
                    if(board[r*Size+c]!=Empty){if(r!=land)falls.Add(new EndlessMotion(r*Size+c,land*Size+c));land--;}
            return falls.OrderBy(m=>m.From).ToArray();
        }
        // No product has three items left: nothing could ever match again, whatever the arrangement.
        public static bool OutOfStock(char[] board)=>EndlessSnapshot.Products.All(p=>board.Count(c=>c==p)<3);

        // Full, no match waiting, at least one legal swap.
        public static char[] InitialBoard(EndlessRushRandom random)
        {
            for(;;)
            {
                var board=Enumerable.Repeat(Empty,Count).ToArray();
                // At most three products are blocked at any cell in this order, so one of the four always fits.
                for(int i=0;i<Count;i++)board[i]=Clean(board,i,random);
                if(ValidMoves(board).Length>0)return board;
            }
        }
        // A random product that completes no match at this cell, or Empty when all four would.
        private static char Clean(char[] board,int cell,EndlessRushRandom random)
        {
            var fits=new List<char>();
            foreach(char p in EndlessSnapshot.Products){board[cell]=p;if(Matches(board).Length==0)fits.Add(p);}
            board[cell]=Empty;
            return fits.Count==0?Empty:fits[random.Next(fits.Count)];
        }
        // Restocks a settled board in place and returns the filled cells. Items land on the lowest open cells first, so the board
        // stays packed and fills level; which columns get the last partial row is random.
        public static int[] Restock(char[] board,int items,bool clean,EndlessRushRandom random)
        {
            var open=Enumerable.Range(0,Count).Where(i=>board[i]==Empty).ToArray();
            random.Shuffle(open);
            var cells=open.OrderByDescending(i=>i/Size).Take(items).ToArray(); // OrderBy is stable: ties keep the shuffled order.
            var before=(char[])board.Clone();
            for(int attempt=0;clean&&attempt<20;attempt++)
            {
                int filled=0;
                while(filled<cells.Length&&(board[cells[filled]]=Clean(board,cells[filled],random))!=Empty)filled++;
                if(filled==cells.Length)return cells.OrderBy(i=>i).ToArray();
                Array.Copy(before,board,Count);
            }
            foreach(int i in cells)board[i]=EndlessSnapshot.Products[random.Next(EndlessSnapshot.Products.Length)];
            return cells.OrderBy(i=>i).ToArray();
        }
        // Up to "items" occupied cells, no two touching even by a corner. Looks only at which cells hold an item: never at the
        // product, the legal moves or the score. A sparse board gives fewer targets rather than a cluster.
        public static int[] RaidTargets(char[] board,int items,EndlessRushRandom random)
        {
            var stocked=Enumerable.Range(0,Count).Where(i=>board[i]!=Empty).ToArray();
            var best=new List<int>();
            for(int attempt=0;attempt<8&&best.Count<Math.Min(items,stocked.Length);attempt++)
            {
                random.Shuffle(stocked);
                var picked=new List<int>();
                foreach(int i in stocked)
                    if(picked.Count<items&&picked.All(p=>Math.Abs(p/Size-i/Size)>1||Math.Abs(p%Size-i%Size)>1))picked.Add(i);
                if(picked.Count>best.Count)best=picked;
            }
            return best.OrderBy(i=>i).ToArray();
        }
    }
}
