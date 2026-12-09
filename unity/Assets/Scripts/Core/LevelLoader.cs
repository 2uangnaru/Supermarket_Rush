using System;
using UnityEngine;
using SupermarketRush.Core;

namespace SupermarketRush.Mobile
{
    public static class LevelLoader
    {
        public static LevelCatalog Load()
        {
            TextAsset file=Resources.Load<TextAsset>("PrototypeLevels");
            if(file==null)throw new InvalidOperationException("Missing Resources/PrototypeLevels.json");
            var catalog=JsonUtility.FromJson<LevelCatalog>(file.text);
            if(catalog==null||catalog.schemaVersion!=1||catalog.levels==null||catalog.levels.Length==0)
                throw new InvalidOperationException("Invalid prototype level catalog");
            foreach(var l in catalog.levels)RuleEngine.Validate(l);
            return catalog;
        }
    }
}
