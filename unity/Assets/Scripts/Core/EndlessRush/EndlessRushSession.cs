using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.EndlessRush
{
    // One Endless Rush run. Deterministic: the same seed, record, tuning and swaps always give the same frames.
    // Order of one valid move: swap, player match/gravity/cascade, due raid (+ settling), due FLASH SALE (+ settling),
    // then the settled board: warning countdown or a new warning, and only there the game-over check.
    public sealed class EndlessRushSession : IEndlessRushSession
    {
        private readonly EndlessRushConfig config;
        private readonly int bestAtStart;
        // Separate streams: raid targets never shift which items a sale brings, and the reverse.
        private readonly EndlessRushRandom stock,raids;
        private char[] board;
        private int score,charge,turn,raidMovesLeft,raidsDone,salesDone,nextRaid;
        private int[] raidCells=Array.Empty<int>();

        public EndlessSnapshot Current { get; private set; }

        public EndlessRushSession(int seed,int bestAtStart,EndlessRushConfig config=null)
            :this(seed,bestAtStart,config,null){}
        // A set starting board, for checks and scripted situations. It must be settled and playable.
        public EndlessRushSession(int seed,int bestAtStart,EndlessRushConfig config,string startBoard)
        {
            if(bestAtStart<0)throw new ArgumentOutOfRangeException(nameof(bestAtStart));
            this.config=config??EndlessRushConfig.Default;this.bestAtStart=bestAtStart;
            stock=new EndlessRushRandom(seed,1);raids=new EndlessRushRandom(seed,2);
            board=startBoard==null?EndlessRushRules.InitialBoard(stock):startBoard.ToCharArray();
            if(board.Length!=EndlessSnapshot.Count||EndlessRushRules.Matches(board).Length>0||EndlessRushRules.Falls(board).Length>0||
                EndlessRushRules.ValidMoves(board).Length==0)throw new ArgumentException("Starting board must be settled and playable");
            score=(int)((long)bestAtStart*this.config.HeadStartPercent/100);
            nextRaid=this.config.FirstRaid;
            Announce();
            Current=Snapshot();
        }

        public EndlessMove TrySwap(int from,int to)
        {
            if(Current.IsOver||!EndlessRushRules.IsLegal(board,from,to))
                return new EndlessMove(false,Array.Empty<EndlessFrame>(),Current);
            var frames=new List<EndlessFrame>();
            void Emit(EndlessFrameKind kind,int[] cells,int combo=0,EndlessMotion[] motions=null)
                =>frames.Add(new EndlessFrame(kind,Snapshot(),cells,combo,motions));

            turn++;
            board=EndlessRushRules.Swapped(board,from,to);
            Emit(EndlessFrameKind.Swap,new[]{Math.Min(from,to),Math.Max(from,to)});
            Settle(true);

            bool counting=raidMovesLeft>1;
            if(raidMovesLeft==1)
            {
                // The published cells, whatever sits there now. An empty cell is skipped and nothing is chosen instead.
                var stolen=raidCells.Where(i=>board[i]!=EndlessSnapshot.Empty).ToArray();
                foreach(int i in stolen)board[i]=EndlessSnapshot.Empty;
                raidCells=Array.Empty<int>();raidMovesLeft=0;
                nextRaid=turn+config.PeriodAfter(++raidsDone);
                Emit(EndlessFrameKind.Raid,stolen); // No cells = every target was saved.
                if(stolen.Length>0){Fall();Settle(false);}
            }

            if(charge>=config.SaleThreshold)
            {
                var landed=EndlessRushRules.Restock(board,config.ItemsAfter(salesDone++),config.CleanRestock,stock);
                charge=0;
                Emit(EndlessFrameKind.Sale,landed);
                Settle(false);
            }

            if(counting)raidMovesLeft--; // The countdown changes on the settled board, together with the Stable frame.
            bool over=EndlessRushRules.ValidMoves(board).Length==0;
            if(!over)Announce();
            Current=Snapshot(!over?EndlessLossReason.None:
                EndlessRushRules.OutOfStock(board)?EndlessLossReason.SoldOut:EndlessLossReason.NoMoves);
            frames.Add(new EndlessFrame(EndlessFrameKind.Stable,Current,Array.Empty<int>()));
            return new EndlessMove(true,frames,Current);

            void Fall()
            {
                var falls=EndlessRushRules.Falls(board);
                board=EndlessRushRules.Gravity(board);
                Emit(EndlessFrameKind.Gravity,falls.Select(m=>m.To).OrderBy(i=>i).ToArray(),0,falls);
            }
            // Only the chain the player's own swap started scores and charges. What a raid or a sale sets off just clears.
            void Settle(bool player)
            {
                int[] matched;
                for(int wave=1;(matched=EndlessRushRules.Matches(board)).Length>0;wave++)
                {
                    foreach(int i in matched)board[i]=EndlessSnapshot.Empty;
                    if(player)
                    {
                        if(wave==1)charge++;
                        score=EndlessRushScore.Add(score,EndlessRushScore.Wave(matched.Length,wave));
                    }
                    Emit(EndlessFrameKind.Match,matched,player?wave:0);
                    Fall();
                }
            }
        }

        private void Announce()
        {
            if(raidMovesLeft>0||turn!=nextRaid-EndlessRushConfig.WarningMoves)return;
            raidCells=EndlessRushRules.RaidTargets(board,config.RaidItems,raids);
            if(raidCells.Length>0)raidMovesLeft=EndlessRushConfig.WarningMoves;
        }
        private EndlessSnapshot Snapshot(EndlessLossReason loss=EndlessLossReason.None)
            =>new EndlessSnapshot(board,score,bestAtStart,charge,config.SaleThreshold,turn,raidCells,raidMovesLeft,loss);
    }
}
