using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // Combines the approved prototype catalog with an experimental pack (e.g. timed rivals) without editing it.
    // The pack's progression lists level ids in play order; ids missing from it are appended in file order.
    public static class LevelPacks
    {
        public const int TimeRivalSchema=2;
        public static LevelCatalog Compose(LevelCatalog baseCatalog,LevelCatalog pack)
        {
            if(baseCatalog?.levels==null)throw new ArgumentNullException(nameof(baseCatalog));
            if(pack?.levels==null||pack.levels.Length==0)return baseCatalog;
            var all=baseCatalog.levels.Concat(pack.levels).ToList();
            if(all.Select(l=>l.id).Distinct().Count()!=all.Count)throw new ArgumentException("Level ids must be unique across packs.");
            var byId=all.ToDictionary(l=>l.id);
            var order=new List<Level>();
            foreach(int id in pack.progression??Array.Empty<int>())
            {
                if(!byId.TryGetValue(id,out var l))throw new ArgumentException("Progression references missing level "+id);
                if(order.Contains(l))throw new ArgumentException("Progression repeats level "+id);
                order.Add(l);
            }
            order.AddRange(all.Where(l=>!order.Contains(l)));
            return new LevelCatalog{schemaVersion=Math.Max(baseCatalog.schemaVersion,pack.schemaVersion),levels=order.ToArray(),progression=order.Select(l=>l.id).ToArray()};
        }
    }
}
