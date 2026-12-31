using System;
using System.Linq;
using System.Collections.Generic;
using SupermarketRush.Core;

namespace SupermarketRush.Presentation
{
    // Stable IDs are part of the GD handoff contract. Do not rename to change art.
    public static class VisualIds
    {
        public const string Background="BG_01", Header="HUD_01", Title="HUD_02", Goals="HUD_03",
            Player="CHAR_01", Rival="CHAR_02", Warning="HUD_04", Tutorial="HUD_05",
            Board="BOARD_01", Tile="BOARD_02", RedZone="BOARD_03", Footer="HUD_06",
            Reaction="REACT_01", PlayerHand="HAND_01", RivalHand="HAND_02",
            PlayerPop="CHAR_03", RivalPop="CHAR_04", Result="HUD_07";
        public const string Logo="HUD_08", Settings="HUD_09", Turn="HUD_10", Versus="HUD_11",
            PlayerProgress="HUD_12", RivalProgress="HUD_13",
            BoosterLeft="HUD_14", BoosterCenter="HUD_15", BoosterRight="HUD_16";
        public const string BoardFrame="BOARD_04";
        public const string RedZoneOutgoing="BOARD_03_OUTGOING", RedZoneCount="BOARD_03_COUNT";
        // Timed rival: countdown bar inside HUD_04 and its expiry pulse (ANIM_13 belongs to the SOLD OUT stamp).
        public const string RivalTimer="HUD_17", TimerExpire="ANIM_14";
        public const string SoldOutTile="BOARD_SOLD_OUT_01", SoldOutWood="BOARD_SOLD_OUT_01_EmptyTile",
            SoldOutTool="BOARD_SOLD_OUT_01_StampTool", SoldOutImpact="FX_SOLD_OUT_Impact",
            SoldOutShadow="FX_SOLD_OUT_PressShadow", SoldOutDust="FX_SOLD_OUT_Dust";
        public const string Swap="ANIM_01", Invalid="ANIM_02", Match="ANIM_03",
            Square="ANIM_04", Gravity="ANIM_05", Cascade="ANIM_06", Grab="ANIM_07",
            Miss="ANIM_08", Dual="ANIM_09", Win="ANIM_10", Lose="ANIM_11", Collect="ANIM_12";
        public const string SoldOutPoses="BOARD_SOLD_OUT_01_StampPoses";
        public const string SoldOutFlightLayer="BOARD_SOLD_OUT_FlightLayer";
        public const string SoldOutStamp="ANIM_13", SoldOutImprint="BOARD_SOLD_OUT_01_Imprint";
        // FLASH SALE (ĐỀ XUẤT 12/12/2026): tracker pill, left-to-right sweep banner, restock drop. Do not reuse.
        public const string SaleTracker="HUD_18", SaleSweep="ANIM_17", SaleDrop="ANIM_18";
        // Final Gameplay UI Redesign (16/12/2026): additive slot IDs; existing IDs above remain immutable.
        public const string LevelBadge="HUD_LEVEL_BADGE",
            LevelBadgeEasy="LEVEL_BADGE_EASY", LevelBadgeNormal="LEVEL_BADGE_NORMAL",
            LevelBadgeHard="LEVEL_BADGE_HARD", LevelBadgeSuperHard="LEVEL_BADGE_SUPER_HARD",
            ShoppingListPanel="SHOPPING_LIST_PANEL", RivalCountdownBg="RIVAL_COUNTDOWN_BG",
            RivalCountdownBgUrgent="RIVAL_COUNTDOWN_BG_URGENT",
            RivalCountdownIconWarn="RIVAL_COUNTDOWN_ICON_WARN",
            RivalCountdownIconTimer="RIVAL_COUNTDOWN_ICON_TIMER",
            VsClashFx="HUD_11_CLASH_FX",
            BoosterShelf="BOOSTER_SHELF_WOOD", SettingsShelf="SETTINGS_SHELF_BLUE", BoosterShadow="BOOSTER_CONTACT_SHADOW",
            SaleBodyGray="FLASH_SALE_BODY_GRAY", SaleBodyGold="FLASH_SALE_BODY_GOLD",
            SaleBodyBroken="FLASH_SALE_BODY_BROKEN",
            SaleMask="FLASH_SALE_MASK", SaleFillEdge="FLASH_SALE_FILL_EDGE",
            VfxSaleBurst="VFX_SALE_ACTIVATION_BURST", VfxSaleTrail="VFX_SALE_ENERGY_TRAIL",
            VfxSaleStreak="VFX_SALE_REFILL_STREAK", VfxSaleSparkle="VFX_SALE_SPARKLE",
            VfxSaleSweepText="VFX_SALE_SWEEP_TEXT";
        // Boosters (28/12/2026): the slot before its unlock level, the uses-left badge, and the two board changes without a frame.
        public const string BoosterLocked="BOOSTER_LOCKED_01", BoosterCount="BOOSTER_COUNT_01", UndoReturn="ANIM_19", Shuffle="ANIM_20";
        // Coins (29/12/2026): the coin and its capsule, the balance, the win reward, the x2 ad button, the revive and the booster offer. ANIM_21 counts them.
        public const string Coin="UI_COIN_01", CoinPill="UI_COIN_PILL_01", Balance="COIN_BALANCE", MapCoins="MAP_COINS",
            DoubleCoins="WIN_06", WinCoins="WIN_07", ReviveButton="LOSE_06", BuyBooster="BUY_01", BuyButton="BUY_02", BuyClose="BUY_03", CoinCount="ANIM_21";
        // Popup Redesign (29/12/2026): additive IDs for 2-popup Lose flow (Continue? -> YOU LOSE!) and Settings Resume.
        public const string ReviveModal="REVIVE_01", ReviveClose="REVIVE_02", SettingsResume="SET_08",
            ButtonAmber="UI_BUTTON_AMBER", ButtonBlue="UI_BUTTON_BLUE", ModalInnerCard="UI_MODAL_INNER_CARD";
        public static string Grocery(char item)
        {
            switch(item){case 'T':return "ITEM_01";case 'M':return "ITEM_02";case 'C':return "ITEM_03";
                case 'E':return "ITEM_04";case 'L':return "ITEM_05";case 'S':return "ITEM_06";
                // Fresh Market (22/12/2026): new IDs only, ITEM_01-06 unchanged.
                case 'G':return "ITEM_07";case 'R':return "ITEM_08";case 'F':return "ITEM_09";
                case 'D':return "ITEM_10";case 'B':return "ITEM_11";case 'O':return "ITEM_12";default:return null;}
        }
        public static string ProgressCart(bool isRival,int tier)
        {
            int clamped=tier<0?0:(tier>3?3:tier);
            return (isRival?"HUD_13_CART_":"HUD_12_CART_")+clamped;
        }
        public static string Cell(int row,int col)=>"CELL_R"+row.ToString("00")+"_C"+col.ToString("00");
        public static readonly string[] SlotIds={Background,Header,Title,Goals,Player,Rival,Warning,Tutorial,
            Board,Tile,RedZone,Footer,Reaction,PlayerHand,RivalHand,PlayerPop,RivalPop,Result,
            Logo,Settings,Turn,Versus,PlayerProgress,RivalProgress,BoosterLeft,BoosterCenter,BoosterRight,BoardFrame,RivalTimer,SaleTracker,
            SoldOutTile,SoldOutWood,SoldOutTool,SoldOutImpact,SoldOutShadow,SoldOutDust,SoldOutImprint,
            "ITEM_01","ITEM_02","ITEM_03","ITEM_04","ITEM_05","ITEM_06",
            "ITEM_07","ITEM_08","ITEM_09","ITEM_10","ITEM_11","ITEM_12"};
    }
    [Serializable] public sealed class FeelSettings
    {
        public float swap=.18f, invalid=.38f, match=.24f, square=.28f, gravity=.28f,
            grab=.56f, miss=.34f, reaction=.75f, majorReaction=1.00f, collect=.40f,
            saleSweep=.34f, saleDrop=.38f, undo=.22f, shuffle=.46f, coinCount=.55f;
        public bool reducedMotion;
        public float Duration(string id)
        {
            float t;
            switch(id){case VisualIds.Swap:t=swap;break;case VisualIds.Invalid:t=invalid;break;
                case VisualIds.Match:t=match;break;case VisualIds.Square:t=square;break;
                case VisualIds.Gravity:t=gravity;break;case VisualIds.Grab:t=grab;break;
                case VisualIds.Miss:t=miss;break;case VisualIds.Collect:t=collect;break;
                case VisualIds.SaleSweep:t=saleSweep;break;case VisualIds.SaleDrop:t=saleDrop;break;
                case VisualIds.UndoReturn:t=undo;break;case VisualIds.Shuffle:t=shuffle;break;
                case VisualIds.CoinCount:t=coinCount;break;
                default:t=reaction;break;}
            return reducedMotion?0f:Clamp(t);
        }
        public float ReactionDuration(bool major)=>reducedMotion?0f:Clamp(major?majorReaction:reaction);
        private static float Clamp(float t)=>float.IsNaN(t)||float.IsInfinity(t)?0:Math.Max(0,Math.Min(1.2f,t));
    }
    public enum ReactionKind { None, Match, Combo, Fever, RivalGrab, RivalMiss, Win, Lose, Sale }
    public enum LevelDifficultyClass { Easy, Normal, Hard, SuperHard }
    public sealed class ReactionPlan
    {
        public ReactionKind Kind;
        public int ComboWaves, Intensity;
        public string Player, Rival, Caption;
        public bool PopIn => Intensity>=2;
    }
    public struct ItemMotion
    {
        public int From,To;
        public ItemMotion(int from,int to){From=from;To=to;}
    }
    // Consumes immutable frame snapshots. Never changes engine state or clocks.
    public static class FeelPlanner
    {
        public static string AnimationId(Level l,string before,Frame f)
        {
            switch(f.Kind)
            {
                case FrameKind.Swap:return VisualIds.Swap;
                case FrameKind.Gravity:return VisualIds.Gravity;
                case FrameKind.Grab:return VisualIds.Grab;
                case FrameKind.Miss:return VisualIds.Miss;
                case FrameKind.Sale:return VisualIds.SaleDrop;
                case FrameKind.Match:
                    var hit=new HashSet<int>(f.Cells);
                    for(int r=0;r<l.rows-1;r++)for(int c=0;c<l.columns-1;c++)
                    {
                        int i=r*l.columns+c;
                        if(hit.Contains(i)&&hit.Contains(i+1)&&hit.Contains(i+l.columns)&&hit.Contains(i+l.columns+1)
                            &&before[i]!='.'&&before[i]==before[i+1]&&before[i]==before[i+l.columns]&&before[i]==before[i+l.columns+1])
                            return VisualIds.Square;
                    }
                    return VisualIds.Match;
                default:throw new ArgumentOutOfRangeException();
            }
        }
        public static ItemMotion[] Motions(Level l,string before,Frame f)
        {
            if(f.Kind==FrameKind.Swap)return new[]{new ItemMotion(f.Cells[0],f.Cells[1]),new ItemMotion(f.Cells[1],f.Cells[0])};
            var result=new List<ItemMotion>();
            if(f.Kind!=FrameKind.Gravity)return result.ToArray();
            for(int c=0;c<l.columns;c++)
            {
                int dest=l.rows-1;
                for(int r=l.rows-1;r>=0;r--)
                {
                    int from=r*l.columns+c;
                    if(before[from]=='.')continue;
                    int to=dest--*l.columns+c;
                    if(f.Board[to]!=before[from])throw new ArgumentException("Invalid gravity snapshot.");
                    if(from!=to)result.Add(new ItemMotion(from,to));
                }
            }
            return result.ToArray();
        }
        // Shuffle: each item that changed cells, from a cell where that product stood to one where it stands now.
        public static ItemMotion[] ShuffleMotions(string before,string after)
        {
            var from=new Dictionary<char,Queue<int>>();
            for(int i=0;i<before.Length;i++)
            {
                if(before[i]==after[i]||before[i]=='.')continue;
                if(!from.TryGetValue(before[i],out var cells))from[before[i]]=cells=new Queue<int>();
                cells.Enqueue(i);
            }
            var result=new List<ItemMotion>();
            for(int i=0;i<after.Length;i++)
                if(before[i]!=after[i]&&after[i]!='.')result.Add(new ItemMotion(from[after[i]].Dequeue(),i));
            return result.ToArray();
        }
        // Restock drop: every landed item falls in from just above the board (row index + 1 cells), lowest first.
        public static ItemMotion[] SaleDrops(Level l,Frame f)
        {
            if(f.Kind!=FrameKind.Sale)return Array.Empty<ItemMotion>();
            return f.Cells.Select(i=>new ItemMotion(i-(i/l.columns+1)*l.columns,i)).ToArray();
        }
        // Tracker pill (HUD_18): "SALE IN 3 | 2 WAVES LEFT" (+ " | SOONER IF STUCK" with saleRescue early); empty when the level has no sale or no wave is left.
        public static string SaleTracker(Level l,State s,Func<char,string> name=null)
        {
            int left=RuleEngine.SaleWavesLeft(l,s);
            if(left==0||s.Outcome!=Outcome.Playing)return "";
            int moves=Math.Max(1,RuleEngine.SaleMovesLeft(l,s));
            string text=(left==1?"LAST SALE IN ":"SALE IN ")+moves+(left>1?" | "+left+" WAVES LEFT":"");
            if(l.saleVisibility==SaleRule.Items&&name!=null)
                text+=" | "+string.Join(" ",l.saleWaves[s.NextSaleWave].drops.SelectMany(d=>d.items).Distinct().Select(name));
            // Rescue levels say so up front: a dead board brings the wave now (no surprise, no hidden rule).
            if(l.saleRescue==SaleRule.RescueEarly)text+=" | SOONER IF STUCK";
            return text;
        }
        public static ReactionPlan Reaction(TurnResult t,int lastMajorTurn=-100)
        {
            if(!t.Valid)return Make(ReactionKind.None,0,0,"Ready","Watching","");
            int waves=t.Frames.Count(f=>f.Kind==FrameKind.Match&&f.Source=="player");
            if(t.State.Outcome==Outcome.Win)return Make(ReactionKind.Win,waves,3,"Win","Next time","SHOPPING COMPLETE");
            if(t.State.Outcome==Outcome.Lose)return Make(ReactionKind.Lose,waves,2,"Try again","Happy","TRY AGAIN");
            bool cooldown=t.State.Turn-lastMajorTurn<3;
            if(t.Frames.Any(f=>f.Kind==FrameKind.Grab))return Make(ReactionKind.RivalGrab,waves,cooldown?1:2,"Surprised","Got it","RIVAL GOT IT");
            if(t.Frames.Any(f=>f.Kind==FrameKind.Miss))return Make(ReactionKind.RivalMiss,waves,cooldown?1:2,"Relieved","Missed","NICE SAVE");
            // A restock is good news for the player and a setback for the rival; the sweep banner carries the words.
            if(t.Frames.Any(f=>f.Kind==FrameKind.Sale))return Make(ReactionKind.Sale,waves,1,"Excited","Surprised","");
            if(waves>=4)return Make(ReactionKind.Fever,waves,cooldown?1:3,"Excited","Amazed","SHOPPING FEVER");
            if(waves>=3)return Make(ReactionKind.Combo,waves,cooldown?1:2,"Happy","Surprised","AMAZING x"+waves);
            if(waves==2)return Make(ReactionKind.Combo,waves,1,"Happy","Surprised","NICE x2");
            return Make(ReactionKind.Match,waves,1,"Happy","Watching","");
        }
        private static ReactionPlan Make(ReactionKind kind,int waves,int intensity,string p,string r,string text)
            =>new ReactionPlan{Kind=kind,ComboWaves=waves,Intensity=intensity,Player=p,Rival=r,Caption=text};
    }
}
