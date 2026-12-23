using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Product allocation for journey lines (ĐỀ XUẤT 23/12/2026). ItemPlanner replaces items one for one on four-kind levels;
    // here every level asks for as many kinds as its puzzle uses, for any line length. Rules are blind to identity, so
    // the allocation never changes solver results. Laws (Violations) and preferences (Score) keep the Fresh Market rules:
    // one new product at a time, on a calm level without a new mechanic, on the Shopping List with an opening match, seen
    // again twice within four levels, never unfamiliar on Hard, no look-alike pair, low-contrast items first without a Rival.
    // Lettuce and steak are original assets no approved level has shown yet, so they are introduced like the others.
    public sealed class ItemAllocation
    {
        public List<KeyValuePair<char,int>> Intro=new List<KeyValuePair<char,int>>();
        public Dictionary<int,Dictionary<char,char>> Map=new Dictionary<int,Dictionary<char,char>>();   // display -> palette letter -> product
        public List<string> Violations=new List<string>(); public double Score;
        public Dictionary<char,int> Exposures=new Dictionary<char,int>();
        public string Pool(int display)=>new string(Map[display].Values.OrderBy(c=>RuleEngine.Items.IndexOf(c)).ToArray());
    }

    public static class JourneyItems
    {
        public const string Learnable="LSGRFDBO"; public const int Familiar=2, Spacing=2;
        sealed class Beat
        {
            public int Display; public DifficultyClass Class; public bool Rival, Lesson, Pinned; public string Palette;
            public bool[] Goal, Opening; public double[] Zone;
        }

        static List<Beat> Beats(IList<(Level level,int display,DifficultyClass cls)> line,Func<int,bool> pinned)
        {
            var met=new HashSet<string>();
            return line.OrderBy(x=>x.display).Select(x=>
            {
                var l=x.level;string pal=ItemPlanner.Items(l);
                var fresh=ProgressionV5.Mechanics(l).Where(m=>m!="discard"&&m!="multi-wave").Where(met.Add).ToList();
                return new Beat{Display=x.display,Class=x.cls,Rival=(l.rivalEvents?.Length??0)>0,Lesson=fresh.Count>0,Pinned=pinned(l.id),Palette=pal,
                    Goal=pal.Select(c=>l.goals.Any(g=>g.item[0]==c)).ToArray(),Opening=pal.Select(c=>ItemPlanner.Opening(l,c)).ToArray(),Zone=pal.Select(c=>ItemPlanner.ZoneShare(l,c)).ToArray()};
            }).ToList();
        }

        public static ItemAllocation Best(IList<(Level level,int display,DifficultyClass cls)> line,Func<int,bool> pinned,ulong seed=1,int samples=1500)
        {
            var beats=Beats(line,pinned);var rng=new GenRng(GenRng.Mix(seed,"items/"+beats.Count));ItemAllocation best=null;
            var spots=beats.Where(b=>!b.Pinned&&!b.Lesson&&b.Class<DifficultyClass.Hard).Select(b=>b.Display).ToList();
            for(int t=0;t<samples;t++)
            {
                List<KeyValuePair<char,int>> intro;
                if(best==null||t<samples/4)
                {
                    int want=4+rng.Int(5);var days=new List<int>();
                    foreach(var d in spots.OrderBy(_=>rng.Next()))if(days.Count<want&&days.All(x=>Math.Abs(x-d)>=Spacing))days.Add(d);
                    days.Sort();var order=Learnable.OrderBy(_=>rng.Next()).ToList();
                    intro=days.Select((d,k)=>new KeyValuePair<char,int>(order[k],d)).ToList();
                }
                else
                {
                    intro=best.Intro.ToList();int k=rng.Int(intro.Count);
                    switch(rng.Int(4))
                    {
                        case 0:intro[k]=new KeyValuePair<char,int>(intro[k].Key,spots[rng.Int(spots.Count)]);break;
                        case 1:{var free=Learnable.Where(c=>intro.All(x=>x.Key!=c)).ToList();if(free.Count>0)intro[k]=new KeyValuePair<char,int>(free[rng.Int(free.Count)],intro[k].Value);break;}
                        case 2:{int j=rng.Int(intro.Count);var a=intro[k];intro[k]=new KeyValuePair<char,int>(a.Key,intro[j].Value);intro[j]=new KeyValuePair<char,int>(intro[j].Key,a.Value);break;}
                        default:
                            if(rng.Int(2)==0&&intro.Count>3)intro.RemoveAt(k);
                            else{var free=Learnable.Where(c=>intro.All(x=>x.Key!=c)).ToList();if(free.Count>0)intro.Add(new KeyValuePair<char,int>(free[rng.Int(free.Count)],spots[rng.Int(spots.Count)]));}
                            break;
                    }
                    intro=intro.OrderBy(x=>x.Value).ToList();
                    if(intro.Zip(intro.Skip(1),(a,b)=>b.Value-a.Value).Any(g=>g<Spacing))continue;
                }
                var r=Allocate(beats,intro);
                if(best==null||r.Score<best.Score-1e-9)best=r;
            }
            return best;
        }

        static ItemAllocation Allocate(List<Beat> beats,List<KeyValuePair<char,int>> intro)
        {
            var r=new ItemAllocation{Intro=intro};var exp=RuleEngine.Items.ToDictionary(c=>c,c=>0);var last=RuleEngine.Items.ToDictionary(c=>c,c=>-9);
            string prev="",prevGoals="";
            for(int i=0;i<beats.Count;i++)
            {
                var b=beats[i];string pool;Dictionary<char,char> map;
                if(b.Pinned){pool=b.Palette;map=pool.ToDictionary(c=>c,c=>c);}
                else
                {
                    char neu=intro.Where(x=>x.Value==b.Display).Select(x=>x.Key).DefaultIfEmpty('\0').First();
                    if(neu!='\0'&&b.Rival&&ItemCatalog.Get(neu).WarningContrast<ItemCatalog.WarningContrastMin)r.Violations.Add("#"+b.Display+" "+neu+" is hard to see on the red zone and meets a Rival on its first day");
                    bool Fam(char c)=>ItemCatalog.Base.IndexOf(c)>=0||exp[c]>=Familiar;
                    var known=ItemCatalog.Base.Concat(intro.Where(x=>x.Value<b.Display).Select(x=>x.Key)).Where(c=>
                        (Fam(c)||(b.Class<DifficultyClass.Hard&&neu=='\0'))&&(!b.Rival||Fam(c)||ItemCatalog.Get(c).WarningContrast>=ItemCatalog.WarningContrastMin)).ToList();
                    pool=null;double bestS=double.MinValue;int k=b.Palette.Length;
                    void Grow(string cur,int from)
                    {
                        if(cur.Length==k)
                        {
                            int unf=cur.Count(c=>c!=neu&&!Fam(c));if(unf>1)return;
                            double s=0;
                            foreach(var c in cur)
                            {
                                if(c==neu)continue;int gap=b.Display-last[c];
                                if(Learnable.IndexOf(c)>=0)s+=exp[c]<3?4:gap>=4?2.5:gap>=2?1:0;   // still learning, then upkeep, then rest
                                else s+=gap>=3?1.5:.6;
                            }
                            s-=2.5*Math.Max(0,1-cur.Count(c=>ItemCatalog.Base.IndexOf(c)>=0));          // a familiar anchor
                            s-=1.5*Math.Max(0,cur.Count(prev.Contains)-(k+1)/2)-(-ItemCatalog.WorstPair(cur));
                            if(s>bestS+1e-9){bestS=s;pool=cur;}
                            return;
                        }
                        for(int j=from;j<known.Count;j++)if(cur.All(c=>ItemCatalog.Compatible(c,known[j])))Grow(cur+known[j],j+1);
                    }
                    if(neu=='\0')Grow("",0);
                    else Grow(neu.ToString(),0);
                    if(pool==null){r.Violations.Add("#"+b.Display+" no compatible pool of "+k);r.Score=1e6+r.Violations.Count-i;return r;}
                    map=Assign(b,pool,neu,prevGoals,exp,r);
                }
                r.Map[b.Display]=map;
                foreach(var c in pool){exp[c]++;last[c]=b.Display;}
                double overlap=prev==""?0:pool.Intersect(prev).Count()/(double)pool.Union(prev).Count();if(overlap>.99)r.Score+=2;else if(overlap>.7)r.Score+=.5;
                prev=pool;prevGoals=new string(b.Palette.Where((c,k)=>b.Goal[k]).Select(c=>map[c]).ToArray());
            }
            foreach(var x in intro)
            {
                var b=beats.First(q=>q.Display==x.Value);int at=beats.IndexOf(b);
                int again=beats.Skip(at+1).Take(4).Count(q=>r.Map[q.Display].ContainsValue(x.Key)),avail=beats.Skip(at+1).Take(4).Count();
                if(avail==4&&again<2)r.Violations.Add("#"+x.Value+" "+x.Key+" reappears "+again+"x in four levels");
                if(exp[x.Key]<3)r.Score+=4;
                if(b.Class!=DifficultyClass.Easy)r.Score+=.8;
                if((at>0&&beats[at-1].Lesson)||(at+1<beats.Count&&beats[at+1].Lesson))r.Score+=1.5;
                if(at>0&&beats[at-1].Class>=DifficultyClass.Hard)r.Score-=.5;          // a new product refreshes the rest after a peak
            }
            // Novelty: a run of more than three levels with no new product, mechanic or product comeback feels stale.
            int run=0;foreach(var b in beats){if(b.Lesson||b.Pinned||intro.Any(x=>x.Value==b.Display))run=0;else if(++run>3)r.Score+=run-3;}
            // New products keep arriving through the whole line: more than six levels between two of them starts to cost.
            var days=intro.Select(x=>x.Value).OrderBy(x=>x).ToList();if(days.Count>0)days.Add(beats[beats.Count-1].Display+3);
            for(int i=1;i<days.Count;i++)r.Score+=.6*Math.Max(0,days[i]-days[i-1]-6);
            r.Exposures=exp;r.Score+=100*r.Violations.Count-.8*intro.Count;
            return r;
        }

        static Dictionary<char,char> Assign(Beat b,string pool,char neu,string prevGoals,Dictionary<char,int> exp,ItemAllocation r)
        {
            int n=pool.Length;var best=new int[n];double bestS=double.MinValue;var perm=Enumerable.Range(0,n).ToArray();
            void Try()
            {
                double s=0;
                for(int k=0;k<n;k++)
                {
                    char c=pool[perm[k]];
                    if(c==neu)s+=(b.Goal[k]?10:-50)+(b.Opening[k]?4:-50)-6*b.Zone[k];
                    else if(b.Goal[k])s+=(prevGoals.IndexOf(c)<0?2:0)+(Learnable.IndexOf(c)>=0&&exp[c]<4?1:0);
                    if(ItemCatalog.Get(c).WarningContrast<ItemCatalog.WarningContrastMin)s-=20*b.Zone[k];
                }
                if(s>bestS+1e-9){bestS=s;Array.Copy(perm,best,n);}
            }
            void Permute(int k){if(k==n){Try();return;}for(int j=k;j<n;j++){(perm[k],perm[j])=(perm[j],perm[k]);Permute(k+1);(perm[k],perm[j])=(perm[j],perm[k]);}}
            Permute(0);
            var map=new Dictionary<char,char>();for(int k=0;k<n;k++)map[b.Palette[k]]=pool[best[k]];
            if(neu!='\0'){int at=Array.FindIndex(best,q=>pool[q]==neu);if(!b.Goal[at]||!b.Opening[at])r.Violations.Add("#"+b.Display+" new "+neu+" needs a list line with an opening match");}
            return map;
        }

        // Laws re-checked on finished levels, independent of how they were allocated. Returns the violations (empty = lawful).
        public static List<string> Audit(IList<(Level level,int display,DifficultyClass cls)> line,out List<KeyValuePair<char,int>> intro)
        {
            var v=new List<string>();var exp=RuleEngine.Items.ToDictionary(c=>c,c=>0);intro=new List<KeyValuePair<char,int>>();
            var beats=Beats(line,_=>false);
            foreach(var b in beats)
            {
                string at="#"+b.Display+" ";
                if(ItemCatalog.WorstPair(b.Palette)>ItemCatalog.ConfusionMax)v.Add(at+"look-alike pair in "+b.Palette);
                var fresh=b.Palette.Where(c=>Learnable.IndexOf(c)>=0&&exp[c]==0).ToList();if(fresh.Count>1)v.Add(at+"introduces "+fresh.Count+" products");
                foreach(var c in fresh)
                {
                    int k=b.Palette.IndexOf(c);intro.Add(new KeyValuePair<char,int>(c,b.Display));
                    if(b.Lesson)v.Add(at+c+" together with a new mechanic");
                    if(b.Class>=DifficultyClass.Hard)v.Add(at+c+" introduced on "+b.Class);
                    if(!b.Goal[k]||!b.Opening[k])v.Add(at+c+" is not a list line with an opening match");
                }
                var unf=b.Palette.Where(c=>Learnable.IndexOf(c)>=0&&exp[c]<Familiar).ToList();
                if(b.Class>=DifficultyClass.Hard&&unf.Count>0)v.Add(at+"unfamiliar "+new string(unf.ToArray())+" on "+b.Class);
                if(unf.Count>1)v.Add(at+"two unfamiliar products");
                if(b.Rival&&unf.Any(c=>ItemCatalog.Get(c).WarningContrast<ItemCatalog.WarningContrastMin))v.Add(at+"low-contrast product near a Rival too early");
                foreach(var c in b.Palette)exp[c]++;
            }
            foreach(var x in intro){int i=beats.FindIndex(b=>b.Display==x.Value);var next=beats.Skip(i+1).Take(4).ToList();if(next.Count==4&&next.Count(b=>b.Palette.IndexOf(x.Key)>=0)<2)v.Add("#"+x.Value+" "+x.Key+" does not come back twice in four levels");}
            return v;
        }
    }
}
