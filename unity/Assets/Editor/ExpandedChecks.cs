using UnityEditor;
using UnityEngine;
using SupermarketRush.Core;
using SupermarketRush.Checks;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    public static class ExpandedChecks
    {
        [MenuItem("Supermarket Rush/Run Expanded Unit Checks")]
        public static void Run()
        {
            // The experimental timed-rival pack is checked when present; it never changes the 15 approved levels.
            var file=Resources.Load<TextAsset>("TimeRivalLevels");
            var pack=file==null?null:JsonUtility.FromJson<LevelCatalog>(file.text);
            var sale=Resources.Load<TextAsset>("FlashSaleLevels");
            var salePack=sale==null?null:JsonUtility.FromJson<LevelCatalog>(sale.text);
            // Generator V5 production progression (the default run) and its metadata.
            var production=Resources.Load<TextAsset>(ProductionCatalog.Resource);
            var productionCatalog=production==null?null:JsonUtility.FromJson<LevelCatalog>(production.text);
            var productionMeta=production==null?null:JsonUtility.FromJson<CatalogMeta>(production.text);
            UnitChecks.Run(LevelLoader.Load(),pack,salePack,productionCatalog,productionMeta,message=>Debug.Log(message));
            // Generator V5.1/V5.2 candidate catalogs (never the default run): fixtures outside Assets, read from the repository.
            var fixtures=System.IO.Path.Combine(Application.dataPath,"../../tests/fixtures");
            foreach(var fx in GeneratorV5Checks.GeneratorFixtures)
                if(!System.IO.File.Exists(System.IO.Path.Combine(fixtures,fx.file)))throw new System.IO.FileNotFoundException("Generator fixture missing: "+fx.file);
            GeneratorV5Checks.RunGeneratorFixtures(f=>{var p=System.IO.Path.Combine(fixtures,f);return System.IO.File.Exists(p)?System.IO.File.ReadAllText(p):null;},
                t=>JsonUtility.FromJson<LevelCatalog>(t),t=>JsonUtility.FromJson<CatalogMeta>(t),message=>Debug.Log(message));
        }
    }
}
