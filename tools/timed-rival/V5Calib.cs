using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SupermarketRush.Tools
{
    // v5calib <bench.tsv> <out.md>: research for the V5.1 classifier on the benchmark corpus (fair rows only).
    // 1) feasible ceiling of each component; 2) redundancy (practical vs depth) and an alternative depth term;
    // 3) class bands chosen by agreement with behavioural anchors (Casual / Skilled / Beginner win bands), reported as
    //    a confusion matrix. Nothing here is a human measurement.
    public static class V5Calib
    {
        sealed class R { public double[] P=new double[7]; public double B,C,S,G,Min,D; public string Src; }
        static double Pct(IList<double> xs,double q){var s=xs.OrderBy(x=>x).ToList();return s.Count==0?0:s[Math.Min(s.Count-1,(int)Math.Floor(q*(s.Count-1)+.5))];}
        static double Corr(IList<double> x,IList<double> y){double mx=x.Average(),my=y.Average(),a=0,b=0,c=0;for(int i=0;i<x.Count;i++){a+=(x[i]-mx)*(y[i]-my);b+=(x[i]-mx)*(x[i]-mx);c+=(y[i]-my)*(y[i]-my);}return b==0||c==0?0:a/Math.Sqrt(b*c);}
        static string F(double x,string f="0.00")=>x.ToString(f,CultureInfo.InvariantCulture);
        static double Cl(double x)=>Math.Max(0,Math.Min(1,x));
        // Behavioural anchor (proxy ground truth) for a class.
        public static int Anchor(double beginner,double casual,double skilled)
            =>casual>=.80?0:casual>=.55?1:casual>=.30?2:3;

        public static int Run(string[] a)
        {
            var lines=File.ReadAllLines(a[1]);var head=lines[0].Split('\t');int Ix(string n)=>Array.IndexOf(head,n);
            string[] parts={"practical","forgiveness","criticality","depth","rival","stock","mechanic"};
            var rows=new List<R>();
            foreach(var line in lines.Skip(1))
            {
                var c=line.Split('\t');if(c[Ix("fair")]!="1")continue;
                double D(string n)=>double.Parse(c[Ix(n)],CultureInfo.InvariantCulture);
                var r=new R{B=D("beginner"),C=D("casual"),S=D("skilled"),G=D("greedy"),Min=D("minMoves"),D=D("D"),Src=c[0]};
                for(int k=0;k<7;k++)r.P[k]=D(parts[k]);
                rows.Add(r);
            }
            var md=new StringBuilder("# V5.1 classifier calibration\n\n");
            md.AppendLine($"{rows.Count} level công bằng (gate Super Hard) trong corpus benchmark.\n");
            var ceil=Enumerable.Range(0,7).Select(k=>Pct(rows.Select(r=>r.P[k]).ToList(),.99)).ToArray();
            md.AppendLine("Trần khả thi (p99 nhóm công bằng): "+string.Join(", ",parts.Select((p,k)=>p+" "+F(ceil[k])))+"\n");
            // Alternative depth: solution length + skill gap (planning beats greedy play), instead of 1 - greedy win.
            double Depth2(R r)=>.5*Cl((r.Min-2)/6.0)+.5*Cl((r.S-r.G)/.8);
            md.AppendLine($"Trần depth mới (p99): {F(Pct(rows.Select(Depth2).ToList(),.99))}.\n");
            md.AppendLine($"Tương quan practical–depth hiện tại {F(Corr(rows.Select(r=>r.P[0]).ToList(),rows.Select(r=>r.P[3]).ToList()))}; với depth = 0.5·độ dài lời giải + 0.5·skill gap (skilled − greedy) là {F(Corr(rows.Select(r=>r.P[0]).ToList(),rows.Select(Depth2).ToList()))}.\n");
            double W(int k)=>new[]{.25,.20,.15,.15,.10,.10,.05}[k];
            Func<R,double> raw=r=>100*Enumerable.Range(0,7).Sum(k=>W(k)*r.P[k]);
            Func<R,double> cal=r=>100*Enumerable.Range(0,7).Sum(k=>W(k)*Cl((k==3?Depth2(r):r.P[k])/(k==3?Pct(rows.Select(Depth2).ToList(),.99):ceil[k])));
            foreach(var (name,score) in new[]{("V5.0 (raw)",raw),("V5.1 (fair-range normalised, depth = length + skill gap)",cal)})
            {
                var s=rows.Select(score).ToList();var anc=rows.Select(r=>Anchor(r.B,r.C,r.S)).ToList();
                // Grid search of the three floors for the best quadratic-weighted kappa against the anchors.
                double best=-1;int[] bt=null;
                for(int t1=10;t1<70;t1++)for(int t2=t1+5;t2<85;t2++)for(int t3=t2+5;t3<=95;t3++)
                {
                    var pred=s.Select(x=>x>=t3?3:x>=t2?2:x>=t1?1:0).ToList();double k=Kappa(anc,pred);
                    if(k>best){best=k;bt=new[]{t1,t2,t3};}
                }
                var p0=s.Select(x=>x>=80?3:x>=55?2:x>=30?1:0).ToList();
                var p1=s.Select(x=>x>=bt[2]?3:x>=bt[1]?2:x>=bt[0]?1:0).ToList();
                md.AppendLine($"## {name}\n");
                md.AppendLine($"Phân bố điểm: p50 {F(Pct(s,.5),"0.0")}, p90 {F(Pct(s,.9),"0.0")}, max {F(s.Max(),"0.0")}. Anchor: Easy {anc.Count(x=>x==0)}, Normal {anc.Count(x=>x==1)}, Hard {anc.Count(x=>x==2)}, Super Hard {anc.Count(x=>x==3)}.\n");
                md.AppendLine($"- Band 0/30/55/80: kappa {F(Kappa(anc,p0))}, khớp {F(100.0*anc.Zip(p0,(x,y)=>x==y?1:0).Sum()/anc.Count,"0")}%, Super Hard {p0.Count(x=>x==3)}.");
                md.AppendLine($"- Band tốt nhất {bt[0]}/{bt[1]}/{bt[2]}: kappa {F(best)}, khớp {F(100.0*anc.Zip(p1,(x,y)=>x==y?1:0).Sum()/anc.Count,"0")}%, Super Hard {p1.Count(x=>x==3)}.\n");
                md.AppendLine("Ma trận nhầm lẫn (hàng = anchor, cột = band 0/30/55/80 trên điểm này):\n\n| | Easy | Normal | Hard | Super Hard |\n|---|---:|---:|---:|---:|");
                string[] cls={"Easy","Normal","Hard","Super Hard"};
                for(int i=0;i<4;i++)md.AppendLine($"| {cls[i]} | "+string.Join(" | ",Enumerable.Range(0,4).Select(j=>anc.Zip(p0,(x,y)=>x==i&&y==j?1:0).Sum()))+" |");
                md.AppendLine();
            }
            File.WriteAllText(a[2],md.ToString());Console.Write(md.ToString());
            return 0;
        }
        static double Kappa(List<int> a,List<int> b)
        {
            int n=a.Count;var o=new double[4,4];for(int i=0;i<n;i++)o[a[i],b[i]]++;
            var ra=new double[4];var rb=new double[4];for(int i=0;i<4;i++)for(int j=0;j<4;j++){ra[i]+=o[i,j];rb[j]+=o[i,j];}
            double num=0,den=0;
            for(int i=0;i<4;i++)for(int j=0;j<4;j++){double w=(i-j)*(i-j)/9.0;num+=w*o[i,j];den+=w*ra[i]*rb[j]/n;}
            return den==0?0:1-num/den;
        }
    }
}
