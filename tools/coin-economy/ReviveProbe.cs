using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Tools;

// The shipping Revive.Find on real losing attempts: what it offers, how long it thinks, and whether its move really wins.
static class ReviveProbe
{
    public static int Run(string catalog,int losses)
    {
        var levels=TimedJson.LoadCanonical(catalog);var root=TimedJson.Parse(File.ReadAllText(catalog));
        var order=TimedJson.L(TimedJson.G(root,"progression")).Select(TimedJson.I).ToArray();var byId=levels.ToDictionary(l=>l.id);
        var ms=new List<double>();var steps=new List<int>();int undo=0,none=0,wrong=0,all=0,unknown=0,atOne=0;string slowest="";double worst=0;
        for(int n=1;n<=order.Length;n++)
        {
            var l=byId[order[n-1]];int seed=0;
            for(int k=0;k<losses&&seed<400;seed++)
            {
                var rnd=new Random(1000*n+seed);var path=new List<State>{RuleEngine.Start(l)};
                while(path[path.Count-1].Outcome==Outcome.Playing)
                {
                    // Half greedy, half random: loses often and still looks like play.
                    var s=path[path.Count-1];var moves=RuleEngine.ValidMoves(l,s.Board);var next=moves.Select(m=>RuleEngine.Advance(l,s,m)).ToArray();
                    path.Add(rnd.Next(2)==0?next[rnd.Next(next.Length)]:next.OrderBy(x=>x.Remaining.Values.Sum()).First());
                }
                if(path[path.Count-1].Outcome!=Outcome.Lose)continue;
                k++;all++;path.RemoveAt(path.Count-1);path.Reverse();
                var history=path.Select(s=>new Revive.Point{State=s}).ToArray();
                var clock=Stopwatch.StartNew();var offer=Revive.Find(l,history);double t=clock.Elapsed.TotalMilliseconds;
                ms.Add(t);if(t>worst){worst=t;slowest="Level "+n;}
                if(offer.UndoSaves)undo++;
                if(!offer.Available){none++;if(history.Length==1)atOne++;}
                else
                {
                    steps.Add(offer.Index+1);
                    if(Solver.Solve(l,RuleEngine.Advance(l,history[offer.Index].State,offer.Move)).WinningTerminalStates==0)wrong++;
                }
                for(int i=0;i<(offer.Available?offer.Index:history.Length-1);i++)if(Solver.Solve(l,history[i].State).Status!="unsolvable")unknown++;
            }
        }
        ms.Sort();Func<double,string> F=v=>v.ToString("0.0",CultureInfo.InvariantCulture);
        Console.WriteLine("Revive.Find on "+all+" losses: "+F(100.0*(all-none)/all)+"% get an offer, "+F(steps.Average())+" steps back on average (max "+steps.Max()+"), a plain Undo already saves "+F(100.0*undo/all)+"%, only the start of the level wins "+F(100.0*none/all)+"% ("+atOne+" lost on the first move)");
        Console.WriteLine("Thinking time ms p50 "+F(ms[ms.Count/2])+", p95 "+F(ms[ms.Count*95/100])+", max "+F(worst)+" ("+slowest+")");
        Console.WriteLine((wrong==0?"PASS":"FAIL")+" every offered move keeps a proven win; "+(unknown==0?"PASS":"FAIL")+" every board skipped on the way back is really lost");
        return wrong+unknown;
    }
}
