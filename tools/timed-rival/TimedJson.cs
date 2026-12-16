using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SupermarketRush.Core;

namespace SupermarketRush.Tools
{
    // Minimal JSON reader/writer for the Mono-built tool (no System.Text.Json on Unity's Mono). Not runtime code.
    // The writer reproduces JavaScript JSON.stringify(value,null,2) so files match tools/sync-unity-fixtures.mjs.
    public static class TimedJson
    {
        public static object Parse(string s){int i=0;return Val(s,ref i);}
        static void Ws(string s,ref int i){while(i<s.Length&&char.IsWhiteSpace(s[i]))i++;}
        static object Val(string s,ref int i)
        {
            Ws(s,ref i);char c=s[i];
            if(c=='{'){i++;var d=new List<KeyValuePair<string,object>>();Ws(s,ref i);if(s[i]=='}'){i++;return d;}
                while(true){Ws(s,ref i);var k=(string)Val(s,ref i);Ws(s,ref i);i++;d.Add(new KeyValuePair<string,object>(k,Val(s,ref i)));Ws(s,ref i);if(s[i]==','){i++;continue;}i++;return d;}}
            if(c=='['){i++;var l=new List<object>();Ws(s,ref i);if(s[i]==']'){i++;return l;}
                while(true){l.Add(Val(s,ref i));Ws(s,ref i);if(s[i]==','){i++;continue;}i++;return l;}}
            if(c=='"'){i++;var sb=new StringBuilder();while(s[i]!='"'){if(s[i]=='\\'){i++;char e=s[i];if(e=='u'){sb.Append((char)Convert.ToInt32(s.Substring(i+1,4),16));i+=4;}else sb.Append(e=='n'?'\n':e=='t'?'\t':e);}else sb.Append(s[i]);i++;}i++;return sb.ToString();}
            if(string.CompareOrdinal(s,i,"true",0,4)==0){i+=4;return true;}
            if(string.CompareOrdinal(s,i,"false",0,5)==0){i+=5;return false;}
            if(string.CompareOrdinal(s,i,"null",0,4)==0){i+=4;return null;}
            int st=i;while(i<s.Length&&"+-0123456789.eE".IndexOf(s[i])>=0)i++;
            return double.Parse(s.Substring(st,i-st),CultureInfo.InvariantCulture);
        }
        internal static List<KeyValuePair<string,object>> D(object o)=>(List<KeyValuePair<string,object>>)o;
        internal static object G(object o,string k){foreach(var kv in D(o))if(kv.Key==k)return kv.Value;return null;}
        static bool Has(object o,string k)=>D(o).Any(kv=>kv.Key==k);
        internal static List<object> L(object o)=>(List<object>)o;
        internal static int I(object o)=>o==null?0:Convert.ToInt32((double)o);

        // Canonical shape (levels/*.json): goal object, zone/solution as arrays.
        public static Level[] LoadCanonical(string path)
        {
            var root=Parse(File.ReadAllText(path));
            var list=Has(root,"levels")?L(G(root,"levels")):new List<object>{root};
            return list.Select(x=>
            {
                var l=new Level{id=I(G(x,"id")),name=(string)G(x,"name"),designIntent=(string)G(x,"designIntent"),rows=I(G(x,"rows")),columns=I(G(x,"columns")),
                    board=L(G(x,"board")).Cast<string>().ToArray(),goals=D(G(x,"goal")).Select(kv=>new Goal{item=kv.Key,count=I(kv.Value)}).ToArray(),
                    rivalEvents=L(G(x,"rivalEvents")).Select(e=>new RivalEvent{triggerTurn=I(G(e,"triggerTurn")),countdown=I(G(e,"countdown")),capacity=I(G(e,"capacity")),
                        target=(string)G(e,"target"),zone=L(G(e,"zone")).Select(p=>new Cell{row=I(L(p)[0]),column=I(L(p)[1])}).ToArray(),
                        mode=(string)G(e,"mode"),timerSeconds=G(e,"timerSeconds")==null?0:(float)(double)G(e,"timerSeconds"),
                        previousTimerSeconds=G(e,"previousTimerSeconds")==null?0:(float)(double)G(e,"previousTimerSeconds"),expiry=(string)G(e,"expiry"),
                        activateItem=(string)G(e,"activateItem"),activateCount=I(G(e,"activateCount")),after=I(G(e,"after")),rest=I(G(e,"rest")),
                        zoneMode=(string)G(e,"zoneMode"),altZone=ReadZone(e,"altZone"),legacyZone=ReadZone(e,"legacyZone"),previousZone=ReadZone(e,"previousZone")}).ToArray(),
                    saleWaves=G(x,"saleWaves")==null?null:L(G(x,"saleWaves")).Select(w=>new SaleWave{turn=I(G(w,"turn")),
                        drops=L(G(w,"drops")).Select(d=>new SaleDrop{column=I(G(d,"column")),items=(string)G(d,"items")}).ToArray()}).ToArray(),
                    saleOverflow=(string)G(x,"saleOverflow"),saleVisibility=(string)G(x,"saleVisibility"),saleRescue=(string)G(x,"saleRescue"),
                    expectedSolution=L(G(x,"expectedSolution")).Select(m=>{var z=L(m);return new Move(I(z[0]),I(z[1]),I(z[2]),I(z[3]));}).ToArray()};
                var v=G(x,"verification");
                if(v!=null)l.verification=new Verification{states=I(G(v,"states")),winningTerminalStates=I(G(v,"winningTerminalStates")),minMoves=I(G(v,"minMoves")),
                    validFirstMoves=I(G(v,"validFirstMoves")),winningStealCounts=L(G(v,"winningStealCounts")).Select(I).ToArray()};
                return l;
            }).ToArray();
        }
        static Cell[] ReadZone(object e,string key)=>G(e,key)==null?null:
            L(G(e,key)).Select(p=>new Cell{row=I(L(p)[0]),column=I(L(p)[1])}).ToArray();

        public sealed class Obj:List<KeyValuePair<string,object>>{public void Add(string k,object v){Add(new KeyValuePair<string,object>(k,v));}}
        // Canonical level object; key order matches levels/prototype_levels.json, timer keys only on timed events.
        public static Obj Canonical(Level l,string notes=null,Obj timeDesign=null)
        {
            var o=new Obj{{"id",l.id},{"name",l.name},{"designIntent",l.designIntent},{"rows",l.rows},{"columns",l.columns},
                {"board",l.board.Cast<object>().ToList()},{"goal",Goal(l)},{"rivalEvents",l.rivalEvents.Select(e=>(object)Event(e,true)).ToList()},
                {"expectedSolution",l.expectedSolution.Select(m=>(object)new List<object>{m.r1,m.c1,m.r2,m.c2}).ToList()},
                {"verification",Verify(l.verification)}};
            // Sale keys only on sale levels, so existing files keep their exact bytes.
            if(RuleEngine.HasSale(l))
            {
                o.Add("saleWaves",l.saleWaves.Select(w=>(object)new Obj{{"turn",w.turn},{"drops",w.drops.Select(d=>(object)new Obj{{"column",d.column},{"items",d.items}}).ToList()}}).ToList());
                if(!string.IsNullOrEmpty(l.saleOverflow))o.Add("saleOverflow",l.saleOverflow);
                if(!string.IsNullOrEmpty(l.saleVisibility))o.Add("saleVisibility",l.saleVisibility);
                if(!string.IsNullOrEmpty(l.saleRescue))o.Add("saleRescue",l.saleRescue);
            }
            if(timeDesign!=null)o.Add("timeDesign",timeDesign);
            if(notes!=null)o.Add("notes",notes);
            return o;
        }
        static Obj Goal(Level l){var g=new Obj();foreach(var x in l.goals)g.Add(x.item,x.count);return g;}
        static Obj Verify(Verification v)=>new Obj{{"states",v.states},{"winningTerminalStates",v.winningTerminalStates},{"minMoves",v.minMoves},
            {"validFirstMoves",v.validFirstMoves},{"winningStealCounts",v.winningStealCounts.Cast<object>().ToList()}};
        static Obj Event(RivalEvent e,bool canonical)
        {
            var o=new Obj{{"triggerTurn",e.triggerTurn},{"countdown",e.countdown},{"capacity",e.capacity},{"target",e.target}};
            if(RuleEngine.IsTimed(e))
            {
                o.Add("mode",e.mode);o.Add("timerSeconds",(double)e.timerSeconds);
                if(e.previousTimerSeconds!=0)o.Add("previousTimerSeconds",(double)e.previousTimerSeconds);
                if(!string.IsNullOrEmpty(e.expiry))o.Add("expiry",e.expiry);
                if(e.mode==RivalMode.Triggered){o.Add("activateItem",e.activateItem);o.Add("activateCount",e.activateCount);}
            }
            // Chain keys only on chained events, so single-event files keep their exact bytes.
            if(e.after>0){o.Add("after",e.after);o.Add("rest",e.rest);}
            o.Add("zone",e.zone.Select(p=>canonical?(object)new List<object>{p.row,p.column}:new Obj{{"row",p.row},{"column",p.column}}).ToList());
            if(!string.IsNullOrEmpty(e.zoneMode)&&e.zoneMode!=ZoneMode.Fixed)o.Add("zoneMode",e.zoneMode);
            if(e.altZone!=null&&e.altZone.Length>0)o.Add("altZone",e.altZone.Select(p=>canonical?(object)new List<object>{p.row,p.column}:new Obj{{"row",p.row},{"column",p.column}}).ToList());
            if(e.legacyZone!=null)o.Add("legacyZone",e.legacyZone.Select(p=>canonical?(object)new List<object>{p.row,p.column}:new Obj{{"row",p.row},{"column",p.column}}).ToList());
            if(e.previousZone!=null)o.Add("previousZone",e.previousZone.Select(p=>canonical?(object)new List<object>{p.row,p.column}:new Obj{{"row",p.row},{"column",p.column}}).ToList());
            return o;
        }

        // Same transform as tools/sync-unity-fixtures.mjs: drop goal/expectedSolution/rivalEvents, append goals, rivalEvents, expectedSolution.
        public static Obj UnityMirror(Obj canonical)
        {
            var o=new Obj();
            foreach(var kv in canonical)if(kv.Key!="goal"&&kv.Key!="expectedSolution"&&kv.Key!="rivalEvents")o.Add(kv.Key,kv.Value);
            o.Add("goals",D(G(canonical,"goal")).Select(kv=>(object)new Obj{{"item",kv.Key},{"count",kv.Value}}).ToList());
            o.Add("rivalEvents",L(G(canonical,"rivalEvents")).Select(e=>
            {
                var keys=new[]{"zone","altZone","legacyZone","previousZone"};
                var x=new Obj();foreach(var kv in D(e))if(!keys.Contains(kv.Key))x.Add(kv.Key,kv.Value);
                foreach(var key in keys)if(G(e,key)!=null)
                    x.Add(key,L(G(e,key)).Select(p=>(object)new Obj{{"row",L(p)[0]},{"column",L(p)[1]}}).ToList());
                return (object)x;
            }).ToList());
            o.Add("expectedSolution",L(G(canonical,"expectedSolution")).Select(m=>{var z=L(m);return (object)new Obj{{"r1",z[0]},{"c1",z[1]},{"r2",z[2]},{"c2",z[3]}};}).ToList());
            return o;
        }

        public static string Stringify(object v){var sb=new StringBuilder();Write(sb,v,"");return sb.ToString();}
        static void Write(StringBuilder sb,object v,string ind)
        {
            switch(v)
            {
                case null:sb.Append("null");return;
                case string s:sb.Append('"');foreach(char c in s){if(c=='"'||c=='\\')sb.Append('\\').Append(c);else if(c=='\n')sb.Append("\\n");else if(c<' ')sb.Append("\\u").Append(((int)c).ToString("x4"));else sb.Append(c);}sb.Append('"');return;
                case bool b:sb.Append(b?"true":"false");return;
                case int n:sb.Append(n.ToString(CultureInfo.InvariantCulture));return;
                case double d:sb.Append(d.ToString("R",CultureInfo.InvariantCulture));return;
                case List<KeyValuePair<string,object>> o:
                    if(o.Count==0){sb.Append("{}");return;}
                    sb.Append("{\n");
                    for(int i=0;i<o.Count;i++){sb.Append(ind+"  ");Write(sb,o[i].Key,"");sb.Append(": ");Write(sb,o[i].Value,ind+"  ");sb.Append(i+1<o.Count?",\n":"\n");}
                    sb.Append(ind+"}");return;
                case List<object> a:
                    if(a.Count==0){sb.Append("[]");return;}
                    sb.Append("[\n");
                    for(int i=0;i<a.Count;i++){sb.Append(ind+"  ");Write(sb,a[i],ind+"  ");sb.Append(i+1<a.Count?",\n":"\n");}
                    sb.Append(ind+"]");return;
                default:throw new ArgumentException("Unsupported JSON value "+v.GetType());
            }
        }
    }
}
