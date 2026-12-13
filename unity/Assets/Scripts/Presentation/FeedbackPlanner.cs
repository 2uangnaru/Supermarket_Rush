using System;
using System.Linq;
using System.Collections.Generic;
using SupermarketRush.Core;

namespace SupermarketRush.Presentation
{
    public struct CollectionFlight
    {
        public int Cell;
        public char Item;
        public CollectionFlight(int cell,char item){Cell=cell;Item=item;}
    }
    // Visual-only cues derived from authoritative trace, never grant or remove stock.
    public static class FeedbackPlanner
    {
        public const string FlightLayer="FX_01", MatchPulse="FX_02", HandSecond="HAND_03";
        public const string SwapSound="SFX_01", InvalidSound="SFX_02", MatchSound="SFX_03",
            SquareSound="SFX_04", GrabSound="SFX_05", MissSound="SFX_06", ComboSound="SFX_07",
            WinSound="SFX_08", LoseSound="SFX_09";
        public const string SoldOutSound="SFX_10";
        public const float HandRetreatAt=.65f;
        public static string GoalSlot(char item)=>"GOAL_"+VisualIds.Grocery(item);
        public static CollectionFlight[] Flights(string before,IReadOnlyDictionary<char,int> remaining,Frame frame)
        {
            if(frame.Kind!=FrameKind.Match)return Array.Empty<CollectionFlight>();
            var credits=remaining.ToDictionary(p=>p.Key,p=>Math.Max(0,p.Value-frame.Remaining[p.Key]));
            var flights=new List<CollectionFlight>();
            foreach(int i in frame.Cells.OrderBy(x=>x))
            {
                char item=before[i];
                if(credits.TryGetValue(item,out int n)&&n>0)
                {flights.Add(new CollectionFlight(i,item));credits[item]=n-1;}
            }
            if(credits.Values.Any(v=>v!=0))throw new InvalidOperationException("Collection trace does not reconcile.");
            return flights.ToArray();
        }
        public static int[] SoldOutAtGrab(string before,TurnResult result,int gravityFrame)
        {
            var gravity=result.Frames[gravityFrame].Board;
            return Enumerable.Range(0,before.Length)
                .Where(cell=>before[cell]!='.'&&gravity[cell]=='.'&&result.State.IsSoldOut(cell)&&
                    result.Frames.Skip(gravityFrame+1).All(frame=>frame.Board[cell]=='.'))
                .ToArray();
        }
        public static string FrameSound(string animation)
        {
            switch(animation)
            {
                case VisualIds.Swap:return SwapSound;
                case VisualIds.Invalid:return InvalidSound;
                case VisualIds.Match:return MatchSound;
                case VisualIds.Square:return SquareSound;
                case VisualIds.Grab:return GrabSound;
                case VisualIds.Miss:return MissSound;
                default:return null;
            }
        }
        public static string ReactionSound(ReactionKind kind)
        {
            switch(kind)
            {
                case ReactionKind.Combo:case ReactionKind.Fever:return ComboSound;
                case ReactionKind.Win:return WinSound;
                case ReactionKind.Lose:return LoseSound;
                default:return null;
            }
        }
        public static bool Haptic(ReactionPlan plan)=>plan.Kind==ReactionKind.Win||
            (plan.Intensity>=2&&(plan.Kind==ReactionKind.RivalMiss||plan.Kind==ReactionKind.RivalGrab||plan.Kind==ReactionKind.Fever));
        // 0 -> approach -> hold -> retreat. Value is normalized displacement from contact point.
        public static float HandOffset(float progress)
        {
            float p=Math.Max(0,Math.Min(1,progress));
            if(p<.35f)return 1-p/.35f;
            if(p<HandRetreatAt)return 0;
            return (p-HandRetreatAt)/(1-HandRetreatAt);
        }
    }
}
