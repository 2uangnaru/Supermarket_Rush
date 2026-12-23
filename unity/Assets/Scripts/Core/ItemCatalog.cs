using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // Global item registry (Fresh Market, ĐỀ XUẤT 22/12/2026). One char per product in level data, saves and analytics;
    // ids are append-only and never renumbered. Rules treat every item the same (a level whose items are renamed
    // consistently has the same solver result and the same strategy figures; ItemChecks verifies this), so which
    // items a level shows is a presentation and progression choice, made by ItemPlanner from the measured visuals below.
    public sealed class ItemInfo
    {
        public char Id; public string Visual, Name, Vietnamese; public bool FreshMarket;
        // CIELAB colour distance from the Rival warning floor tint (tile surface x threat tint).
        public int WarningContrast;
    }

    // A set of products released together. Adding one (docs/ITEM_DIRECTOR.md): sprites ITEM_13.., letters appended to
    // RuleEngine.Items, rows in All and Pairs printed by tools/measure-items.mjs, one line in Sets. Nothing else changes.
    public sealed class ItemSet { public string Name="",Items=""; }

    public static class ItemCatalog
    {
        public static readonly ItemInfo[] All =
        {
            I('T',"ITEM_01","Tomato","cà chua",false,84), I('M',"ITEM_02","Milk","sữa",false,59),
            I('C',"ITEM_03","Cheese","phô mai",false,115), I('E',"ITEM_04","Eggs","trứng",false,74),
            I('L',"ITEM_05","Lettuce","xà lách",false,128), I('S',"ITEM_06","Steak","thịt bò",false,56),
            I('G',"ITEM_07","Grapes","nho",true,8), I('R',"ITEM_08","Carrot","cà rốt",true,98),
            I('F',"ITEM_09","Fish","cá",true,75), I('D',"ITEM_10","ChickenDrumstick","đùi gà",true,70),
            I('B',"ITEM_11","Banana","chuối",true,118), I('O',"ITEM_12","Broccoli","súp lơ",true,108),
        };
        // Every approved level before Fresh Market uses exactly these four.
        public const string Base="TMCE";
        public const string Fresh="GRFDBO";
        // Release order: ItemDirector opens a set after every product of the sets before it has been shown.
        public static readonly ItemSet[] Sets={new ItemSet{Name="Classic",Items="TMCELS"},new ItemSet{Name="Fresh Market",Items="GRFDBO"}};
        // Two items above this are not placed in the same level. The base pool's own worst pair (cheese/eggs) is .43.
        public const double ConfusionMax=.45;
        // Below this an item reads poorly on the Rival warning floor; its first exposure must avoid Rival zones.
        public const int WarningContrastMin=30;

        static ItemInfo I(char id,string visual,string name,string vi,bool fresh,int warn)=>
            new ItemInfo{Id=id,Visual=visual,Name=name,Vietnamese=vi,FreshMarket=fresh,WarningContrast=warn};

        public static ItemInfo Get(char id)=>All.FirstOrDefault(x=>x.Id==id)??throw new ArgumentException("Unknown item "+id);

        // Visual confusion 0..1 between two item sprites, measured on the 512 px PNGs (22/12/2026):
        // .5 x (1 - mean CIELAB distance / 60) + .3 x hue histogram overlap + .2 x 24 px silhouette IoU.
        static readonly Dictionary<string,double> Pairs=Build(
            "CB",.88,"ED",.71,"MF",.70,"LO",.56,"TR",.53,"TS",.49,"ES",.47,"ER",.44,"SD",.44,"CE",.43,"CR",.43,"RB",.39,
            "EB",.39,"RD",.38,"TD",.37,"TE",.37,"SR",.30,"LB",.26,"CL",.22,"TL",.22,"SG",.21,"TC",.20,"TO",.19,"LG",.19,
            "CD",.19,"TG",.18,"GO",.18,"MG",.18,"CS",.18,"LR",.17,"EL",.17,"LS",.17,"SB",.16,"TB",.16,"CG",.15,"RO",.15,
            "GB",.15,"ME",.15,"SO",.15,"EO",.15,"MD",.15,"EG",.15,"TM",.15,"CO",.15,"ML",.14,"GR",.14,"MC",.14,"BO",.14,
            "MO",.13,"DB",.13,"MB",.13,"MS",.13,"LD",.11,"DO",.11,"SF",.11,"EF",.11,"FB",.11,"FO",.11,"GF",.10,"MR",.10,
            "LF",.10,"TF",.10,"CF",.10,"GD",.09,"FD",.09,"RF",.09);

        static Dictionary<string,double> Build(params object[] x)
        {
            var d=new Dictionary<string,double>();
            for(int i=0;i<x.Length;i+=2){var k=(string)x[i];d[k]=(double)x[i+1];d[new string(new[]{k[1],k[0]})]=(double)x[i+1];}
            return d;
        }

        public static double Confusion(char a,char b)=>a==b?1:Pairs.TryGetValue(new string(new[]{a,b}),out var v)?v:throw new ArgumentException("Unknown item pair "+a+b);
        public static bool Compatible(char a,char b)=>a!=b&&Confusion(a,b)<=ConfusionMax;
        // Worst pair inside a pool (0 for fewer than two items).
        public static double WorstPair(string pool)
        {
            double w=0;
            for(int i=0;i<pool.Length;i++)for(int j=i+1;j<pool.Length;j++)w=Math.Max(w,Confusion(pool[i],pool[j]));
            return w;
        }
    }
}
