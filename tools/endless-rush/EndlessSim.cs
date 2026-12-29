using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using SupermarketRush.Core.EndlessRush;

// Endless Rush balancing: plays the real EndlessRushSession with bots. Bots see only what a player sees: the board, the published
// raid cells, the countdown and the energy. They never see the seed, the coming items or the next raid.
// Bot figures compare tunings; they are not forecasts of real players.
static class EndlessSim
{
    enum Bot { Random, Casual, Greedy, Combo, Careful, Planner, Miser }
    const int MoveCap=600; // about 35 minutes of play
    static readonly ParallelOptions Cores=new ParallelOptions{MaxDegreeOfParallelism=Math.Max(1,Environment.ProcessorCount-2)};
    static double plannerStock=20;
    const char E=EndlessSnapshot.Empty;

    sealed class Run
    {
        public int Turns,Score,Sales,Raids,RaidsAllSaved,Stolen,Published,Waves,Multi,MaxWave,SaleItems,SaleBurn,RaidWithSale,Occupied,OccupiedN;
        public int NearLoss,Rescued,RescuedBySale,FirstSale,MovesSum,DeadAfterSale,FlatScore,StepScore;
        public bool Capped,RaidKill; public EndlessLossReason Loss; public int ChargeAtEnd; public int[] WaveCount=new int[12];
        public int Digest;
    }

    // ---- What a player can work out alone: their own swap, its cascade and the raid due this move ----
    struct Look { public char[] Board; public int Points,Cleared,Waves,First; }
    static Look Preview(char[] board,EndlessMotion m,EndlessSnapshot s)
    {
        var b=EndlessRushRules.Swapped(board,m.From,m.To);var look=new Look();int[] hit;
        while((hit=EndlessRushRules.Matches(b)).Length>0)
        {
            look.Waves++;if(look.Waves==1)look.First=hit.Length;
            look.Points+=EndlessRushScore.Wave(hit.Length,look.Waves);look.Cleared+=hit.Length;
            foreach(int i in hit)b[i]=E;b=EndlessRushRules.Gravity(b);
        }
        if(s!=null&&s.RaidMovesLeft==1)
        {
            foreach(int i in s.RaidCells)b[i]=E;b=EndlessRushRules.Gravity(b);
            while((hit=EndlessRushRules.Matches(b)).Length>0){foreach(int i in hit)b[i]=E;b=EndlessRushRules.Gravity(b);}
        }
        look.Board=b;return look;
    }
    static EndlessMotion Pick(Bot bot,EndlessSnapshot s,Random rnd)
    {
        var board=s.Board.ToArray();var moves=EndlessRushRules.ValidMoves(board);
        if(bot==Bot.Random)return moves[rnd.Next(moves.Length)];
        // A casual player spots about half of the matches and mostly takes the biggest one they see.
        if(bot==Bot.Casual){var seen=moves.Where(_=>rnd.NextDouble()<.5).ToArray();if(seen.Length>0)moves=seen;}
        bool saleNow=s.SaleCharge+1>=s.SaleThreshold;
        double best=double.NegativeInfinity;var choice=moves[0];
        foreach(var m in moves)
        {
            var look=Preview(board,m,s);double value;
            switch(bot)
            {
                case Bot.Greedy:value=look.First;break;
                case Bot.Casual:value=look.First*10+rnd.NextDouble()*15;break;
                case Bot.Combo:value=look.Points;break;
                case Bot.Careful:value=Value(look,saleNow,0,10);break;
                case Bot.Planner:value=Value(look,saleNow,saleNow?0:s.SaleThreshold-s.SaleCharge-1,plannerStock);break;
                default:value=Value(look,saleNow,saleNow?0:s.SaleThreshold-s.SaleCharge-1,60);break;
            }
            value+=rnd.NextDouble()*1e-3;
            if(value>best){best=value;choice=m;}
        }
        return choice;
    }
    // Points now, stay alive until the next sale, keep goods on the shelf (stock = worth of one item left). Planner and Miser also
    // read their next move; Miser gives up points to last as long as possible, the check that dodging combos is not the best way to play.
    static double Value(Look look,bool saleNow,int movesToSale,double stock)
    {
        int left=look.Board.Count(c=>c!=E);
        if(saleNow)return look.Points+left*stock;
        var next=EndlessRushRules.ValidMoves(look.Board);
        if(next.Length==0)return look.Points-5000;
        double value=look.Points+left*stock+Math.Min(next.Length,6)*60;
        if(movesToSale>1&&next.Length<=6)
        {
            // Few moves left: check that one of them still leads somewhere.
            int follow=next.Max(m=>EndlessRushRules.ValidMoves(Preview(look.Board,m,null).Board).Length);
            value+=follow==0?-1500:Math.Min(follow,6)*20;
        }
        return value;
    }

    static Run Play(int seed,int best,EndlessRushConfig config,Bot bot)
    {
        var session=new EndlessRushSession(seed,best,config);var run=new Run();var rnd=new Random(seed*31+(int)bot);
        int digest=17;bool near=false;
        while(!session.Current.IsOver&&run.Turns<MoveCap)
        {
            var s=session.Current;run.Turns++;
            var move=Pick(bot,s,rnd);
            int options=EndlessRushRules.ValidMoves(s.Board.ToArray()).Length;run.MovesSum+=options;
            run.Occupied+=s.Board.Count(c=>c!=E);run.OccupiedN++;
            near=options<=1;if(near)run.NearLoss++;
            var result=session.TrySwap(move.From,move.To);
            if(!result.Accepted)throw new InvalidOperationException("Bot played an illegal move");
            char[] before=null;bool sale=false,raid=false,aliveBeforeRaid=false;int waves=0;
            foreach(var f in result.Frames)
            {
                switch(f.Kind)
                {
                    case EndlessFrameKind.Match:
                        if(f.Combo>0)
                        {
                            waves=f.Combo;run.FlatScore+=f.Cells.Count*10;
                            run.StepScore+=(int)(f.Cells.Count*10*Math.Min(3,1+.5*(f.Combo-1)));
                        }
                        else if(sale)run.SaleBurn+=f.Cells.Count;
                        break;
                    case EndlessFrameKind.Raid:
                        raid=true;run.Raids++;run.Published+=s.RaidCells.Count;run.Stolen+=f.Cells.Count;if(f.Cells.Count==0)run.RaidsAllSaved++;
                        aliveBeforeRaid=EndlessRushRules.ValidMoves(before).Length>0;break;
                    case EndlessFrameKind.Sale:
                        sale=true;run.Sales++;run.SaleItems+=f.Cells.Count;if(raid)run.RaidWithSale++;if(run.FirstSale==0)run.FirstSale=run.Turns;
                        if(EndlessRushRules.ValidMoves(before).Length==0)run.RescuedBySale++;break;
                }
                before=f.After.Board.ToArray();
            }
            run.WaveCount[Math.Min(waves,11)]++;run.Waves+=waves;if(waves>1)run.Multi++;run.MaxWave=Math.Max(run.MaxWave,waves);
            if(near&&!session.Current.IsOver)run.Rescued++;
            if(session.Current.IsOver){run.RaidKill=raid&&!sale&&aliveBeforeRaid;if(sale)run.DeadAfterSale=1;}
            unchecked{digest=digest*31+session.Current.Score;foreach(char c in session.Current.Board)digest=digest*31+c;}
        }
        run.Score=session.Current.Score;run.Loss=session.Current.Loss;run.Capped=!session.Current.IsOver;run.ChargeAtEnd=session.Current.SaleCharge;run.Digest=digest;
        return run;
    }
    static Run[] Batch(int seeds,EndlessRushConfig config,Bot bot,int first=1)
    {
        var runs=new Run[seeds];Parallel.For(0,seeds,Cores,i=>runs[i]=Play(first+i,0,config,bot));return runs;
    }
    static double Pct(IEnumerable<int> v,double p){var a=v.OrderBy(x=>x).ToArray();return a[(int)((a.Length-1)*p)];}
    static string F(double v,string f="0.0")=>v.ToString(f,CultureInfo.InvariantCulture);
    static double Share(Run[] r,Func<Run,bool> f)=>100.0*r.Count(f)/r.Length;
    static double Per(Run[] r,Func<Run,int> a,Func<Run,int> b)=>r.Sum(a)/Math.Max(1.0,r.Sum(b));

    const string Head="tuning\tbot\tturns p10/p50/p90\tscore p50/p90\tsales\traids\tdead<8%\traidkill%\tcap%\tcombo2+%\tburn%\tmoves avg";
    static void Line(string name,Bot bot,Run[] r)=>Console.WriteLine(string.Join("\t",name,bot,
        F(Pct(r.Select(x=>x.Turns),.1),"0")+"/"+F(Pct(r.Select(x=>x.Turns),.5),"0")+"/"+F(Pct(r.Select(x=>x.Turns),.9),"0"),
        F(Pct(r.Select(x=>x.Score),.5),"0")+"/"+F(Pct(r.Select(x=>x.Score),.9),"0"),F(r.Average(x=>x.Sales)),F(r.Average(x=>x.Raids)),
        F(Share(r,x=>x.Turns<8&&!x.Capped)),F(Share(r,x=>x.RaidKill)),F(Share(r,x=>x.Capped)),F(100*Per(r,x=>x.Multi,x=>x.Turns)),
        F(100*Per(r,x=>x.SaleBurn,x=>x.SaleItems)),F(Per(r,x=>x.MovesSum,x=>x.Turns))));

    static void Report(int seeds,EndlessRushConfig config,Bot bot)
    {
        var r=Batch(seeds,config,bot);
        Console.WriteLine("== "+bot+", "+seeds+" seeds");
        Console.WriteLine("turns p10/p25/p50/p75/p90/max "+string.Join("/",new[]{.1,.25,.5,.75,.9,1}.Select(p=>F(Pct(r.Select(x=>x.Turns),p),"0")))+", capped at "+MoveCap+": "+F(Share(r,x=>x.Capped))+"%");
        Console.WriteLine("score p10/p25/p50/p75/p90/max "+string.Join("/",new[]{.1,.25,.5,.75,.9,1}.Select(p=>F(Pct(r.Select(x=>x.Score),p),"0"))));
        Console.WriteLine("sales/run "+F(r.Average(x=>x.Sales))+", items/sale "+F(Per(r,x=>x.SaleItems,x=>x.Sales))+", no sale "+F(Share(r,x=>x.Sales==0))+"%");
        Console.WriteLine("raids/run "+F(r.Average(x=>x.Raids))+", stolen/raid "+F(Per(r,x=>x.Stolen,x=>x.Raids),"0.00")+" of "+F(Per(r,x=>x.Published,x=>x.Raids),"0.00")+
            ", fully saved "+F(100*Per(r,x=>x.RaidsAllSaved,x=>x.Raids))+"%, same move as sale "+F(100*Per(r,x=>x.RaidWithSale,x=>x.Raids))+"%");
        Console.WriteLine("chain length share % "+string.Join(" ",Enumerable.Range(1,6).Select(w=>"x"+w+(w==6?"+":"")+"="+F(100.0*r.Sum(x=>w==6?x.WaveCount.Skip(6).Sum():x.WaveCount[w])/r.Sum(x=>x.Turns),"0.00")))+
            ", best chain p50/p90 "+F(Pct(r.Select(x=>x.MaxWave),.5),"0")+"/"+F(Pct(r.Select(x=>x.MaxWave),.9),"0"));
        Console.WriteLine("loss: NoMoves "+F(Share(r,x=>x.Loss==EndlessLossReason.NoMoves))+"%, SoldOut "+F(Share(r,x=>x.Loss==EndlessLossReason.SoldOut))+"%; raid took the last move "+F(Share(r,x=>x.RaidKill))+
            "%; right after a sale "+F(Share(r,x=>x.DeadAfterSale==1))+"%; energy at loss "+string.Join(" ",Enumerable.Range(0,config.SaleThreshold).Select(e=>e+":"+F(Share(r,x=>!x.Capped&&x.ChargeAtEnd==e),"0"))));
        Console.WriteLine("near loss (one legal move) "+F(r.Average(x=>x.NearLoss),"0.00")+"/run, survived "+F(100*Per(r,x=>x.Rescued,x=>x.NearLoss))+"%, runs with a survived one "+F(Share(r,x=>x.Rescued>0))+
            "%; sale revived a dead board "+F(r.Average(x=>x.RescuedBySale),"0.00")+"/run, in "+F(Share(r,x=>x.RescuedBySale>0))+"% of runs");
        Console.WriteLine("legal moves avg "+F(Per(r,x=>x.MovesSum,x=>x.Turns))+", stocked cells avg "+F(Per(r,x=>x.Occupied,x=>x.OccupiedN))+", points/move "+F(Per(r,x=>x.Score,x=>x.Turns)));
    }
    // A player replays: how often a run beats the record so far, with and without the proposed head start.
    static void Records(int players,int runsEach,Bot bot,params int[] percents)
    {
        foreach(int percent in percents)
        {
            var config=new EndlessRushConfig(headStartPercent:percent);var beat=new int[runsEach];var final=new int[players];var earned=new int[players];
            Parallel.For(0,players,Cores,p=>
            {
                int best=0,own=0;
                for(int k=0;k<runsEach;k++)
                {
                    var run=Play(100000+p*runsEach+k,best,config,bot);own=Math.Max(own,run.Score-(int)((long)best*percent/100));
                    if(run.Score>best){best=run.Score;System.Threading.Interlocked.Increment(ref beat[k]);}
                }
                final[p]=best;earned[p]=own;
            });
            Console.WriteLine(bot+" head start "+percent+"%: new record on run 2.."+runsEach+" = "+string.Join(" ",beat.Skip(1).Select(b=>F(100.0*b/players,"0")+"%"))+
                "; record after "+runsEach+" runs p50 "+F(Pct(final,.5),"0")+", really earned p50 "+F(Pct(earned,.5),"0"));
        }
    }
    static double Sd(double[] v){double m=v.Average();return Math.Sqrt(v.Sum(x=>(x-m)*(x-m))/v.Length);}
    // How often a better player's run outscores a weaker one's, for three scoring rules on the same runs.
    static void Scoring(int seeds)
    {
        foreach(var (name,score) in new (string,Func<Run,int>)[]{("flat 10/item",r=>r.FlatScore),("prototype x1 x1.5 .. x3",r=>r.StepScore),("chosen: wave x (10/item + 10/extra)",r=>r.Score)})
        {
            var by=new[]{Bot.Random,Bot.Casual,Bot.Combo,Bot.Careful,Bot.Planner}.ToDictionary(b=>b,b=>Batch(seeds,EndlessRushConfig.Default,b).Select(score).ToArray());
            double Beats(Bot a,Bot b)=>100.0*by[a].Sum(x=>by[b].Count(y=>x>y))/((double)seeds*seeds);
            Console.WriteLine(name+": median "+string.Join(" ",by.Select(k=>k.Key+"="+F(Pct(k.Value,.5),"0")))+"; Planner beats Casual "+F(Beats(Bot.Planner,Bot.Casual))+"%, Careful beats Random "+F(Beats(Bot.Careful,Bot.Random))+
                "%, Planner beats Combo "+F(Beats(Bot.Planner,Bot.Combo))+"%; spread (sd/mean) Careful "+F(Sd(by[Bot.Careful].Select(x=>(double)x).ToArray())/by[Bot.Careful].Average(),"0.00"));
        }
    }
    static void Compare(int seeds,IEnumerable<(string name,EndlessRushConfig config)> set)
    {
        Console.WriteLine(Head);
        foreach(var (name,config) in set)foreach(var bot in new[]{Bot.Casual,Bot.Careful,Bot.Planner,Bot.Miser})Line(name,bot,Batch(seeds,config,bot));
    }
    static int Main(string[] a)
    {
        int n=a.Length>1?int.Parse(a[1]):1000;if(a.Length>2)Cores.MaxDegreeOfParallelism=int.Parse(a[2]);
        switch(a.Length>0?a[0]:"report")
        {
            case "report":foreach(Bot b in Enum.GetValues(typeof(Bot)))Report(n,EndlessRushConfig.Default,b);break;
            // Each table changes one thing against the default tuning.
            case "sale":Compare(n,new[]{
                ("default 20>14 /4",new EndlessRushConfig()),("same, random restock",new EndlessRushConfig(cleanRestock:false)),
                ("20 flat",new EndlessRushConfig(minSaleItems:20,salesPerStep:0)),("20 flat, random",new EndlessRushConfig(minSaleItems:20,salesPerStep:0,cleanRestock:false)),
                ("16 flat",new EndlessRushConfig(saleItems:16,minSaleItems:16,salesPerStep:0)),
                ("20>14 /3",new EndlessRushConfig(salesPerStep:3)),("20>14 /5",new EndlessRushConfig(salesPerStep:5)),("20>12 /4",new EndlessRushConfig(minSaleItems:12)),
                ("3 energy",new EndlessRushConfig(saleThreshold:3)),("5 energy",new EndlessRushConfig(saleThreshold:5))});break;
            case "raid":Compare(n,new[]{
                ("no raid",new EndlessRushConfig(raidItems:0)),
                ("fixed 6",new EndlessRushConfig(minRaidPeriod:6)),("fixed 5",new EndlessRushConfig(raidPeriod:5,minRaidPeriod:5)),
                ("fixed 4",new EndlessRushConfig(raidPeriod:4,minRaidPeriod:4)),("fixed 3",new EndlessRushConfig(raidPeriod:3,minRaidPeriod:3)),
                ("default 6>4 /3",new EndlessRushConfig()),("6>3 /3",new EndlessRushConfig(minRaidPeriod:3)),("7>4 /3",new EndlessRushConfig(raidPeriod:7)),
                ("first at 6",new EndlessRushConfig(firstRaid:6)),("first at 8",new EndlessRushConfig(firstRaid:8)),("first at 9",new EndlessRushConfig(firstRaid:9)),("first at 11",new EndlessRushConfig(firstRaid:11))});break;
            case "records":foreach(var b in new[]{Bot.Casual,Bot.Careful,Bot.Planner})Records(n,10,b,0,10,20);break;
            // Which way of playing scores best: the same planner, valuing goods left on the shelf more and more.
            case "strategy":
                Console.WriteLine(Head);
                foreach(int step in new[]{3,4,5})foreach(double w in new double[]{0,10,20,30,40,60,100})
                {plannerStock=w;Line("20>14 /"+step+", stock "+w,Bot.Planner,Batch(n,new EndlessRushConfig(salesPerStep:step),Bot.Planner));}
                break;
            case "score":Scoring(n);break;
            // One row per run, read by tools/coin-economy.
            case "scores":foreach(Bot b in Enum.GetValues(typeof(Bot)))foreach(var r in Batch(n,EndlessRushConfig.Default,b))Console.WriteLine(b+"\t"+r.Score+"\t"+r.Turns);break;
            case "digest":{int d=17;foreach(Bot b in Enum.GetValues(typeof(Bot)))foreach(var r in Batch(n,EndlessRushConfig.Default,b))unchecked{d=d*31+r.Digest;}Console.WriteLine("digest "+d);break;}
            default:Console.WriteLine("report|sale|raid|ramp|strategy|records|score|scores|digest [seeds] [threads]");return 1;
        }
        return 0;
    }
}
