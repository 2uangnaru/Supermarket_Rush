using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Presentation;

namespace SupermarketRush.Checks
{
    // Difficulty contract (Gameplay Level Badge + Checkout basket): every level of a generator catalog carries its own
    // official class (= meta.measured), the badge class comes from that field, and the Checkout basket type is the badge
    // class with Easy shown as Normal. Run on Production V5.0 and on the Balanced V5.2 candidate, which reuse ids
    // (Level 1-3) with different measured classes, so a lookup by id would show the wrong badge.
    public static class DifficultyBadgeChecks
    {
        public static int Run(LevelCatalog production,CatalogMeta productionMeta,LevelCatalog candidate,CatalogMeta candidateMeta,Action<string> log)
        {
            int n=0;void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Difficulty badge: "+message);}
            var badge=new Dictionary<string,Dictionary<int,LevelDifficultyClass>>();
            foreach(var (c,meta,label) in new[]{(production,productionMeta,"production"),(candidate,candidateMeta,"candidate")})
            {
                if(c==null||meta==null)continue;
                var byId=new Dictionary<int,LevelDifficultyClass>();
                foreach(var l in c.levels)
                {
                    var m=meta.For(l.id);
                    Check(m!=null&&DifficultyContract.TryParse(m.measured,out var measured),label+" L"+l.id+" has a measured class");
                    DifficultyContract.TryParse(m.measured,out var expected);
                    Check(DifficultyContract.TryOfficial(l,out var own)&&own==expected,label+" L"+l.id+" badge class "+l.difficultyClass+" = measured "+m.measured);
                    Check(DifficultyContract.CheckoutType(own)==l.GetDifficulty(),label+" L"+l.id+" Checkout basket "+l.GetDifficulty()+" matches badge "+own);
                    byId[l.id]=own;
                }
                badge[label]=byId;
            }
            // Contract cases that do not depend on catalog data.
            Check(!DifficultyContract.TryOfficial(new Level{id=3},out _),"a level without its own class falls back (lookup/heuristic)");
            Check(DifficultyContract.TryOfficial(new Level{id=3,difficultyClass="Super Hard"},out var sh)&&sh==LevelDifficultyClass.SuperHard&&
                new Level{difficultyClass="Super Hard"}.GetDifficulty()==LevelDifficulty.SuperHard,"badge and basket parse the same spelling");
            Check(DifficultyContract.CheckoutType(LevelDifficultyClass.Easy)==LevelDifficulty.Normal&&new Level{difficultyClass="Easy"}.GetDifficulty()==LevelDifficulty.Normal,
                "Easy shows the Normal basket (Checkout Difficulty Add-on V1)");
            if(badge.TryGetValue("production",out var p)&&badge.TryGetValue("candidate",out var q))
            {
                // Same id, different measured class: each catalog shows its own badge (V5.0 Level 3 Normal, V5.2 Level 3 Easy).
                var shared=p.Keys.Intersect(q.Keys).ToList();
                var differing=shared.Where(id=>p[id]!=q[id]).ToList();
                Check(shared.Contains(3)&&differing.Contains(3),"Level 3 shares id 3 but has different measured classes ("+(p.TryGetValue(3,out var a)?a.ToString():"-")+" / "+(q.TryGetValue(3,out var b)?b.ToString():"-")+")");
                log?.Invoke("Difficulty badge: shared ids "+string.Join(",",shared)+"; differing "+string.Join(",",differing.Select(id=>"L"+id+" "+p[id]+"/"+q[id])));
            }
            log?.Invoke("Difficulty badge PASS: "+n+" assertions");
            return n;
        }
    }
}
