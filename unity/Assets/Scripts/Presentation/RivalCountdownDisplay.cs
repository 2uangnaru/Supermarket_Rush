using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;

namespace SupermarketRush.Presentation
{
    // Read-only presentation of the next Rival action. Pending events never become actual warnings here.
    public static class RivalCountdownDisplay
    {
        public const string Wait="WAIT", Safe="SAFE";

        public static string Text(Level level,State state,RivalClock clock)
        {
            if(state==null||state.Outcome!=Outcome.Playing)return Safe;
            var events=level.rivalEvents??Array.Empty<RivalEvent>();
            var active=new List<string>();
            bool pending=false,unknown=false;
            long earliest=long.MaxValue;

            for(int k=0;k<events.Length;k++)
            {
                var e=events[k];
                int activation=RuleEngine.Activation(level,state,k);
                if(activation==RivalStatus.Done)continue;
                if(activation>=0)
                {
                    active.Add(ActiveText(level,state,clock,e,k));
                    continue;
                }

                pending=true;
                long start=e.triggerTurn;
                if(RuleEngine.IsChained(e))
                {
                    int resolved=state.ResolvedTurns[e.after-1];
                    // A follow-up cannot precede its unresolved parent. The parent's warning carries the countdown.
                    if(resolved<0)continue;
                    start=Math.Max(start,(long)resolved+e.rest);
                }
                if(RuleEngine.IsTriggered(e))
                {
                    char item=e.activateItem[0];
                    int collected=level.goals.First(g=>g.item==e.activateItem).count-state.Remaining[item];
                    if(collected<e.activateCount){unknown=true;continue;}
                }
                // Activation takes place after the move. A hybrid with a zero floor still needs its next valid move.
                int floor=RuleEngine.IsTimed(e)&&!RuleEngine.IsImmediate(e)?Math.Max(1,e.countdown):e.countdown;
                earliest=Math.Min(earliest,start+floor-state.Turn);
            }

            if(active.Count>0)return string.Join(" / ",active);
            if(!pending)return Safe;
            return unknown||earliest==long.MaxValue?Wait:Moves(earliest);
        }

        private static string ActiveText(Level level,State state,RivalClock clock,RivalEvent e,int k)
        {
            int floor=RuleEngine.FloorMovesLeft(level,state,e);
            if(floor==int.MaxValue)return Wait;
            if(!RuleEngine.IsTimed(e))return Moves(floor);
            // A pending (or unsynchronised) clock must never display fabricated seconds.
            if(clock==null||!clock.Active(k))return Wait;
            if(!clock.Expired(k))
            {
                int seconds=(int)Math.Ceiling(clock.Remaining(k));
                return seconds+"s"+(floor>1?" · "+floor+"M":"");
            }
            if(floor>1)return Moves(floor);
            return RuleEngine.IsImmediate(e)&&floor==0?"NOW!":"NEXT MOVE";
        }

        private static string Moves(long count)
            =>count>0&&count<int.MaxValue?count+(count==1?" MOVE":" MOVES"):Wait;
    }
}
