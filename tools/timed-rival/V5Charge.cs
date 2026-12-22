using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Tools
{
    // v5charge <catalog.json> <out.jsonl> <classifier> [ids=<id,id>] [default=Intent:Target]
    // FLASH SALE charge audit (ĐỀ XUẤT 22/12/2026): one JSON line per level with the V5 report (difficulty, quality,
    // tension, gates) and the ChargeReport (strategy win rates, moves, estimated time, sale reach and timing, win with and
    // without a wave, choice between Shopping List and SALE, starved / deadlock / grind). Levels without v5 metadata (packs)
    // are measured with default= (Territory:Normal) and their catalog position as display level; their gates are only
    // indicative. Exact over the RuleEngine graph: the same engine as the runtime.
    public static class V5Charge
    {
        public static int Run(string[] a)
        {
            V5Config.Classifier=a[3];
            var only=new HashSet<int>(a.Skip(4).Where(x=>x.StartsWith("ids=")).SelectMany(x=>x.Substring(4).Split(',')).Select(int.Parse));
            var def=(a.Skip(4).FirstOrDefault(x=>x.StartsWith("default="))??"default=Territory:Normal").Substring(8).Split(':');
            var root=TimedJson.Parse(File.ReadAllText(a[1]));var levels=TimedJson.LoadCanonical(a[1]);
            var sb=new StringBuilder();int pos=0;
            foreach(var x in TimedJson.L(TimedJson.G(root,"levels")))
            {
                pos++;int id=TimedJson.I(TimedJson.G(x,"id"));if(only.Count>0&&!only.Contains(id))continue;
                var l=levels.First(y=>y.id==id);
                var m=TimedJson.G(x,"v5");
                var intent=(V5Intent)Enum.Parse(typeof(V5Intent),m!=null?(string)TimedJson.G(m,"intent"):def[0]);
                var target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),m!=null?(string)TimedJson.G(m,"target"):def[1]);
                int display=m!=null?TimedJson.I(TimedJson.G(m,"display")):pos;
                var sw=Stopwatch.StartNew();
                var r=LevelEvaluator.Evaluate(l,intent,target,display,120000,false);
                var o=new List<string>{Q("id")+":"+id,Q("display")+":"+display,Q("name")+":"+Q(l.name),Q("intent")+":"+Q(intent.ToString()),Q("target")+":"+Q(target.ToString()),
                    Q("rows")+":"+l.rows,Q("cols")+":"+l.columns,Q("kinds")+":"+string.Concat(l.board).Where(c=>c!='.').Distinct().Count(),
                    Q("goal")+":"+Q(string.Join("+",l.goals.Select(g=>g.item+g.count))),Q("goalItems")+":"+l.goals.Sum(g=>g.count),
                    Q("targetShare")+":"+F(Share(l)),Q("rivals")+":"+(l.rivalEvents?.Length??0),
                    Q("rival")+":"+Q(string.Join(";",(l.rivalEvents??Array.Empty<RivalEvent>()).Select(e=>(RuleEngine.IsTimed(e)?"time":"turn")+" t"+e.triggerTurn+" c"+e.countdown+" z"+e.zone.Length))),
                    Q("sale")+":"+Q(string.Join(";",(l.saleWaves??Array.Empty<SaleWave>()).Select(w=>w.turn+":"+string.Join(",",w.drops.Select(dr=>"c"+dr.column+dr.items))))),
                    Q("solver")+":"+Q(r.Solver),Q("min")+":"+(r.MinMoves??-1),Q("states")+":"+r.States,
                    Q("difficulty")+":"+F(r.Difficulty),Q("quality")+":"+F(r.Quality),Q("tension")+":"+F(r.Tension),Q("measured")+":"+Q(r.Measured.ToString()),
                    Q("paths")+":"+F(r.PathDiversityLog10),Q("firstMoves")+":"+F(r.WinningFirstMoveRatio),Q("forgiveness")+":"+F(r.Forgiveness),
                    Q("hiddenTrap")+":"+F(r.HiddenTrapRate),Q("preSaleDeadlock")+":"+F(r.PreSaleDeadlockRate),
                    Q("hard")+":["+string.Join(",",r.HardFails.Select(Q))+"]",Q("intentFails")+":["+string.Join(",",r.IntentFails.Select(Q))+"]",
                    Q("experience")+":"+F(ChargeAnalysis.Experience(r)),Q("pass")+":"+(r.Pass?"true":"false"),Q("ms")+":"+sw.ElapsedMilliseconds};
                if(r.Charge!=null)foreach(var f in typeof(ChargeReport).GetFields().Where(f=>!f.IsLiteral))
                {
                    var v=f.GetValue(r.Charge);
                    o.Add(Q("c_"+f.Name)+":"+(v is double dv?F(dv):v is int iv?iv.ToString(CultureInfo.InvariantCulture):Q(v?.ToString()??"")));
                }
                sb.Append("{"+string.Join(",",o)+"}\n");
                Console.WriteLine("L"+id+" #"+display+" "+r.Measured+" D"+F(r.Difficulty)+" "+r.Solver+" "+sw.ElapsedMilliseconds+" ms");
            }
            File.WriteAllText(a[2],sb.ToString());
            return 0;
        }
        // Share of the board's items that are on the Shopping List.
        static double Share(Level l){var b=string.Concat(l.board).Where(c=>c!='.').ToList();return b.Count==0?0:b.Count(c=>l.goals.Any(g=>g.item[0]==c))/(double)b.Count;}
        static string F(double v)=>Math.Round(v,4).ToString(CultureInfo.InvariantCulture);
        static string Q(string s)=>"\""+(s??"").Replace("\\","\\\\").Replace("\"","\\\"")+"\"";
    }
}
