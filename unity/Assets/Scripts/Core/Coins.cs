using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // Campaign coins (29/12/2026). Every price and reward of the game is here and tools/coin-economy reads the same numbers.
    // See docs/COIN_ECONOMY.md before changing one: they were balanced together, the x2 ad included.
    public static class CoinRules
    {
        public const string SaveKey="rush.coin.v1";
        public const int Start=150, RevivePrice=150, StreakFrom=3, StreakBonus=5;
        public const int AdFrom=5;     // The x2 ad is offered from this level on: the levels before it still teach.
        private static readonly int[] FirstClear={10,15,30,50}, BoosterPrices={60,100,100}; // Easy, Normal, Hard, Super Hard; Undo, Shuffle, Hammer.
        public static int Price(Booster b)=>BoosterPrices[(int)b];
        public static int Reward(Level level)
        {
            switch(level.GetDifficulty())
            {
                case LevelDifficulty.SuperHard:return FirstClear[3];
                case LevelDifficulty.Hard:return FirstClear[2];
                // GetDifficulty has no Easy: that class wears the NORMAL label but pays its own amount.
                default:return string.Equals(level.difficultyClass?.Trim(),"easy",StringComparison.OrdinalIgnoreCase)?FirstClear[0]:FirstClear[1];
            }
        }
        // number: where the level sits in the run, from 1. streak: consecutive wins, this one included.
        public static WinPayout Win(Level level,int number,int streak)=>new WinPayout(Reward(level),streak>=StreakFrom?StreakBonus:0,number>=AdFrom);
    }

    // What one first clear pays. The wallet credits it once and doubles it at most once.
    public sealed class WinPayout
    {
        public readonly int Base,Streak;
        public readonly bool AdOffered;
        public bool Credited{get;internal set;}
        public bool Doubled{get;internal set;}
        public int Total=>Base+Streak;
        public int Paid=>!Credited?0:Doubled?2*Total:Total;
        public bool CanDouble=>AdOffered&&Credited&&!Doubled;
        internal WinPayout(int reward,int streak,bool ad){Base=reward;Streak=streak;AdOffered=ad;}
    }

    public sealed class CoinWallet
    {
        private readonly Action<int> save;
        public int Balance{get;private set;}
        // saved: null for a player who has no wallet yet.
        public CoinWallet(int? saved=null,Action<int> save=null){Balance=saved.HasValue?Math.Max(0,saved.Value):CoinRules.Start;this.save=save;}
        public bool CanPay(int price)=>price>=0&&Balance>=price;
        public bool Pay(int price){if(!CanPay(price))return false;Set(Balance-price);return true;}
        public bool Credit(WinPayout win){if(win==null||win.Credited)return false;win.Credited=true;Set(Balance+win.Total);return true;}
        public bool Double(WinPayout win){if(win==null||!win.CanDouble)return false;win.Doubled=true;Set(Balance+win.Total);return true;}
        private void Set(int value){Balance=value;save?.Invoke(value);}
    }

    // What the lose screen can honestly offer.
    public sealed class ReviveOffer
    {
        public readonly int Index;      // Into the history given to Find; -1 when there is nothing worth selling.
        public readonly Move Move;      // One move from there with a proven win after it.
        public readonly bool UndoSaves; // The board a plain Undo returns to can still be won.
        public bool Available=>Index>=0;
        internal ReviveOffer(int index,Move move,bool undoSaves){Index=index;Move=move;UndoSaves=undoSaves;}
    }

    // Revive returns to the latest board that can still be won, proven by the solver without boosters.
    public static class Revive
    {
        public const int Budget=60000;
        // One earlier decision point of the attempt. An idle grab is the Rival's own move on an expired clock: never returned to.
        public struct Point{public State State;public bool IdleGrab;}

        // The point a plain Undo returns to. history: newest first.
        public static int UndoIndex(IReadOnlyList<Point> history)
        {
            int i=0;while(i<history.Count-1&&history[i].IdleGrab)i++;
            return history.Count==0?-1:i;
        }
        // The start of the level is never sold: Retry goes there for nothing.
        public static ReviveOffer Find(Level level,IReadOnlyList<Point> history)
        {
            int undo=UndoIndex(history),start=history.Count-1;
            for(int i=0;i<start;i++)
            {
                if(history[i].IdleGrab)continue;
                var found=Solver.Search(level,history[i].State,Budget,true).First(step=>step!=null);
                if(found.Status!="solvable"||found.Solution.Length==0)continue;
                return new ReviveOffer(i,found.Solution[0],i==undo);
            }
            return new ReviveOffer(-1,null,undo==start&&start>=0); // Every level can be won from its start.
        }
    }
}
