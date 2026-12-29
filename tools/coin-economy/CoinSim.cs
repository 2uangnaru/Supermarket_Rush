using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using SupermarketRush.Core;

// Coin economy (PROPOSAL, docs/COIN_ECONOMY.md). Every price and reward lives in Tuning, so a change is one line and one run.
// Win chances and Challenge scores are measured on the real engines with bots; how often a person pays is an assumption (Persona).
static class CoinSim
{
    public sealed class Tuning
    {
        public int Start=CoinRules.Start;
        public int[] Win=new[]{"Easy","Normal","Hard","SuperHard"}.Select(c=>CoinRules.Reward(new Level{difficultyClass=c})).ToArray();                // first clear: Easy, Normal, Hard, SuperHard
        public int StreakFrom=CoinRules.StreakFrom,StreakBonus=CoinRules.StreakBonus;         // every win from the third in a row on (same moment as MAIN_CHAR_WIN_STREAK)
        public int Revive=CoinRules.RevivePrice,Undo=CoinRules.Price(Booster.Undo),Shuffle=CoinRules.Price(Booster.Shuffle),Hammer=CoinRules.Price(Booster.Hammer);
        public int FreeRuns=3,Entry=20,Unlock=10;
        public int AdFrom=CoinRules.AdFrom,AdRevives=0;                // "watch an ad: x2 the coins of this win" from this level on; revives paid by an ad per day
        public int[] Mark={1500,3500,6000,9000,12500,16500,21000},Pay={15,20,35,45,55,65,85}; // points added up over the day
        public Tuning With(Action<Tuning> f){var t=(Tuning)MemberwiseClone();f(t);return t;}
    }
    sealed class Persona
    {
        public string Name,Bot;public int Model,Attempts,MaxPaid;public double Pays,Ads; // Pays = how often a loss that matters is bought back, Ads = how often the x2 ad is watched
    }
    static Persona P(string name,int maxPaid,double pays,double ads,int model=1,string bot="Casual")=>new Persona{Name=name,Model=model,Bot=bot,Attempts=12,MaxPaid=maxPaid,Pays=pays,Ads=ads};
    static readonly Persona[] People={
        P("Campaign, no ads",-1,1,0),P("Campaign, half the ads",-1,1,.5),P("Campaign, every ad",-1,1,1),
        P("Track, no ads",99,1,0),P("Track, half the ads",99,1,.5),P("Track, every ad",99,1,1),
        P("Relaxed, free runs, half",0,.5,.5),P("Relaxed, track, half",99,.5,.5),
        P("Weak, track, half",99,.7,.5,0,"Combo"),P("Skilled, track, half",99,.3,.5,2,"Planner")};
    static readonly string[] Classes={"Easy","Normal","Hard","SuperHard"};
    static string F(double v,string f="0")=>v.ToString(f,CultureInfo.InvariantCulture);
    static double Q(IEnumerable<double> v,double p){var a=v.OrderBy(x=>x).ToArray();return a[(int)((a.Length-1)*p)];}

    // ---- Challenge: what one day costs and pays ----
    static Dictionary<string,(double Red,double Net,double[] After)> Challenge(Tuning t,Dictionary<string,(int Score,int Turns)[]> runs,bool detail)
    {
        var result=new Dictionary<string,(double,double,double[])>();
        foreach(var bot in new[]{"Combo","Casual","Random","Careful","Planner"})
        {
            var rnd=new Random(7);var data=runs[bot];int days=20000;var paid=new double[days];var net=new double[days];var time=new double[days];
            var after=new double[7];var low=new int[7];
            for(int d=0;d<days;d++)
            {
                int score=0,n=0,got=0,k=0,turns=0;
                while(k<t.Mark.Length)
                {
                    var r=data[rnd.Next(data.Length)];score+=r.Score;turns+=r.Turns;n++;
                    while(k<t.Mark.Length&&score>=t.Mark[k])got+=t.Pay[k++];
                    int p=n-t.FreeRuns;if(p>=0&&p<7){after[p]+=got-p*t.Entry;}
                }
                for(int p=Math.Max(0,n-t.FreeRuns)+1;p<7;p++)after[p]+=got-Math.Max(0,n-t.FreeRuns)*t.Entry;
                paid[d]=Math.Max(0,n-t.FreeRuns);net[d]=got-paid[d]*t.Entry;time[d]=turns*3.5/60;
            }
            Console.WriteLine(bot.PadRight(8)+" points/run "+F(data.Average(x=>x.Score))+" | whole track: paid runs p50 "+F(Q(paid,.5))+" (p90 "+F(Q(paid,.9))+"), net p10/p50/p90 "+F(Q(net,.1))+"/"+F(Q(net,.5))+"/"+F(Q(net,.9))+
                ", days in the red "+F(100.0*net.Count(x=>x<0)/days,"0.0")+"%, minutes p50 "+F(Q(time,.5))+(detail?" | average net after 0..6 paid runs "+string.Join(" ",after.Select(x=>F(x/days))):""));
            result[bot]=(100.0*net.Count(x=>x<0)/days,Q(net,.5),after.Select(x=>x/days).ToArray());
        }
        return result;
    }

    // ---- A month of one player ----
    sealed class Month{public double[] Wallet=new double[31],Earn=new double[6],Spend=new double[4];public double Losses,Wanted,Bought,DoneDay,Ads,AdRevives;}
    static Month Live(Tuning t,Persona who,CampaignProbe.Row[] levels,(int Score,int Turns)[] runs,Random rnd)
    {
        var m=new Month();int coins=t.Start,cleared=0,streak=0,fails=0,carry=0;var free=new int[3];for(int b=0;b<3;b++)free[b]=2;
        var open=new[]{6,12,21};var price=new[]{t.Undo,t.Shuffle,t.Hammer};m.Earn[0]=t.Start;m.DoneDay=31;
        void Win()
        {
            int pay=t.Win[Array.IndexOf(Classes,levels[cleared].Class)],bonus=++streak>=t.StreakFrom?t.StreakBonus:0;
            if(cleared+1>=t.AdFrom&&rnd.NextDouble()<who.Ads){coins+=pay+bonus;m.Earn[4]+=pay+bonus;m.Ads++;}
            coins+=pay+bonus;m.Earn[1]+=pay;m.Earn[2]+=bonus;cleared++;fails=0;
        }
        for(int day=1;day<=30;day++)
        {
            int adRevives=t.AdRevives;
            for(int a=0;a<who.Attempts&&cleared<levels.Length;a++)
            {
                var l=levels[cleared];if(rnd.NextDouble()<l.Win){Win();continue;}
                m.Losses++;bool matters=streak>=3||l.Class=="Hard"||l.Class=="SuperHard"||fails>=2;double L=Math.Max(1,l.Losses);bool saved=false;
                if(matters&&rnd.NextDouble()<who.Pays)
                {
                    // Free boosters first, the strongest one open; then a revive with coins; then a bought booster on a level lost three times.
                    double[] power={l.Undo/L,l.Shuffle/L,l.Hammer/L};int b=2;while(b>=0&&(cleared+1<open[b]||free[b]==0))b--;
                    if(b>=0){free[b]--;saved=rnd.NextDouble()<power[b];}
                    else
                    {
                        bool offered=rnd.NextDouble()>=l.Unsold/L;double works=l.Guided/Math.Max(1,l.Losses-l.Unsold);if(offered)m.Wanted++;
                        if(!offered){}
                        else if(adRevives>0&&who.Ads>0){adRevives--;m.AdRevives++;m.Bought++;saved=rnd.NextDouble()<works;}
                        else if(coins>=t.Revive){coins-=t.Revive;m.Spend[0]+=t.Revive;m.Bought++;saved=rnd.NextDouble()<works;}
                        if(!saved&&fails>=2&&cleared+1>=open[1]&&coins>=t.Hammer)
                        {int pick=cleared+1>=open[2]?2:1;coins-=price[pick];m.Spend[1]+=price[pick];saved=rnd.NextDouble()<power[pick];}
                    }
                }
                if(saved)Win();else{streak=0;fails++;}
            }
            if(cleared==levels.Length&&m.DoneDay==31)m.DoneDay=day;
            if(who.MaxPaid>=0&&cleared>=t.Unlock)
            {
                int score=carry,k=0,n=0;carry=0;
                while(k<t.Mark.Length)
                {
                    if(n>=t.FreeRuns){if(n-t.FreeRuns>=who.MaxPaid||coins<t.Entry)break;coins-=t.Entry;m.Spend[2]+=t.Entry;}
                    n++;score+=runs[rnd.Next(runs.Length)].Score;
                    while(k<t.Mark.Length&&score>=t.Mark[k]){coins+=t.Pay[k];m.Earn[3]+=t.Pay[k];k++;}
                }
                if(k<t.Mark.Length)carry=score-(k==0?0:t.Mark[k-1]); // points past the last mark open the next day
            }
            m.Wallet[day]=coins;
        }
        return m;
    }
    static Dictionary<string,double> Months(Tuning t,CampaignProbe.Row[][] levels,Dictionary<string,(int,int)[]> runs)
    {
        var canPay=new Dictionary<string,double>();
        foreach(var who in People)
        {
            var all=Enumerable.Range(0,2000).AsParallel().AsOrdered().Select(i=>Live(t,who,levels[who.Model],runs[who.Bot],new Random(i))).ToArray();
            Func<Func<Month,double>,double> A=f=>all.Average(f);
            Console.WriteLine(who.Name.PadRight(28)+" wallet p50 day 1/3/5/7/14/30 "+string.Join("/",new[]{1,3,5,7,14,30}.Select(d=>F(Q(all.Select(x=>x.Wallet[d]),.5))))+
                " | in: start "+F(A(x=>x.Earn[0]))+" wins "+F(A(x=>x.Earn[1]))+" streak "+F(A(x=>x.Earn[2]))+" track "+F(A(x=>x.Earn[3]))+" x2 "+F(A(x=>x.Earn[4]))+" ("+F(A(x=>x.Ads))+" ads)"+
                " | out: revive "+F(A(x=>x.Spend[0]))+" booster "+F(A(x=>x.Spend[1]))+" entry "+F(A(x=>x.Spend[2]))+
                " | losses "+F(A(x=>x.Losses))+", wanted a revive "+F(A(x=>x.Wanted),"0.0")+(t.AdRevives>0?" ("+F(A(x=>x.AdRevives),"0.0")+" by ad)":"")+", could pay "+F(100*A(x=>x.Bought)/Math.Max(.01,A(x=>x.Wanted)))+"% | campaign done day "+F(Q(all.Select(x=>x.DoneDay),.5)));
            canPay[who.Name]=100*A(x=>x.Bought)/Math.Max(.01,A(x=>x.Wanted));
        }
        return canPay;
    }

    static int Main(string[] a)
    {
        if(a.Length>1&&a[0]=="revive")return ReviveProbe.Run(a[1],a.Length>2?int.Parse(a[2]):20);
        if(a.Length<2){Console.WriteLine("coin-sim <catalog.json> <scores.tsv> [runs per level=1000]");return 1;}
        var runs=File.ReadLines(a[1]).Select(x=>x.Trim().Split('\t')).GroupBy(x=>x[0]).ToDictionary(g=>g.Key,g=>g.Select(x=>(int.Parse(x[1]),int.Parse(x[2]))).ToArray());
        var levels=CampaignProbe.Run(a[0],a.Length>2?int.Parse(a[2]):1000);var t=new Tuning();
        Console.WriteLine("== What a loss is worth (share of losses turned into a win)");
        for(int m=0;m<3;m++)foreach(var c in Classes)
        {
            var x=levels[m].Where(r=>r.Class==c).ToArray();double L=Math.Max(1,x.Sum(r=>r.Losses));
            Console.WriteLine(CampaignProbe.Names[m]+"\t"+c+"\tlevels "+x.Length+"\twin "+F(100*x.Average(r=>r.Win))+"%\tlosses/clear "+F(x.Average(r=>1/Math.Max(.01,r.Win)-1),"0.0")+"\tone step back is still winnable "+F(100*x.Sum(r=>r.UndoAlive)/L)+"%\tsteps back "+F(x.Sum(r=>r.StepsBack)/L,"0.0")+
                "\tundo "+F(100*x.Sum(r=>r.Undo)/L)+"%\tshuffle "+F(100*x.Sum(r=>r.Shuffle)/L)+"%\thammer "+F(100*x.Sum(r=>r.Hammer)/L)+"%\trevive "+F(100*x.Sum(r=>r.Revive)/L)+"%\trevive + one pointed move "+F(100*x.Sum(r=>r.Guided)/Math.Max(1,L-x.Sum(r=>r.Unsold)))+"%\tonly the start wins (no offer) "+F(100*x.Sum(r=>r.Unsold)/L)+"%");
        }
        for(int m=0;m<3;m++){double L=levels[m].Sum(r=>r.Losses);Console.WriteLine(CampaignProbe.Names[m]+" all levels, per loss: undo "+F(100*levels[m].Sum(r=>r.Undo)/L)+"% shuffle "+F(100*levels[m].Sum(r=>r.Shuffle)/L)+"% hammer "+F(100*levels[m].Sum(r=>r.Hammer)/L)+"% revive "+F(100*levels[m].Sum(r=>r.Revive)/L)+"% guided "+F(100*levels[m].Sum(r=>r.Guided)/(L-levels[m].Sum(r=>r.Unsold)))+"%, no offer (only the start wins) "+F(100*levels[m].Sum(r=>r.Unsold)/L)+"%, one step back winnable "+F(100*levels[m].Sum(r=>r.UndoAlive)/L)+"%");}
        Console.WriteLine("First clears pay "+levels[1].Sum(r=>t.Win[Array.IndexOf(Classes,r.Class)])+" in all; by level 8: "+levels[1].Take(7).Sum(r=>t.Win[Array.IndexOf(Classes,r.Class)]));
        Console.WriteLine("== Challenge, one day");var day=Challenge(t,runs,true);
        foreach(int fee in new[]{10,30,40}){Console.WriteLine("-- entry "+fee);Challenge(t.With(x=>x.Entry=fee),runs,false);}
        Console.WriteLine("== 30 days");var pay=Months(t,levels,runs);
        Console.WriteLine("-- rewards set before the x2 ad (10/20/40/70, streak 10)");Months(t.With(x=>{x.Win=new[]{10,20,40,70};x.StreakBonus=10;}),levels,runs);
        Console.WriteLine("-- plus one revive a day paid by an ad");Months(t.With(x=>x.AdRevives=1),levels,runs);
        Console.WriteLine("== Targets");int failed=0;
        void Need(bool ok,string what){if(!ok)failed++;Console.WriteLine((ok?"PASS ":"FAIL ")+what);}
        Need(t.Start>=t.Revive&&t.Start<2*t.Revive,"the starting coins buy exactly one revive");
        Need(day.Values.All(x=>x.Red<=5),"whoever finishes the track ends the day ahead, at least 95% of days for every bot");
        Need(Enumerable.Range(1,6).All(p=>day["Casual"].After[p]>day["Casual"].After[p-1]),"Casual: every paid run earns more than it costs, on average");
        Need(day["Planner"].Net>1.5*day["Casual"].Net,"playing better pays more (Planner nets over 1.5x Casual)");
        Need(t.Pay.Sum()<=2.5*t.Revive,"one day of Challenge never pays more than 2.5 revives ("+t.Pay.Sum()+")");
        Need(pay["Campaign, half the ads"]>=55&&pay["Campaign, half the ads"]<=85,"campaign coins with half of the x2 ads cover 55-85% of the revives a player wants");
        Need(pay["Campaign, no ads"]>=40&&pay["Track, no ads"]>=75,"a player who never watches an ad still covers 40% alone and 75% with the track");
        Need(pay["Campaign, every ad"]<=95,"watching every ad does not replace the Challenge (at most 95%)");
        Need(pay["Track, half the ads"]>=90,"track and half of the ads cover at least 90%");
        return failed;
    }
}
