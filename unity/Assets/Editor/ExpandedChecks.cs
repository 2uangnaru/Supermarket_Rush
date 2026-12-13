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
            UnitChecks.Run(LevelLoader.Load(),pack,salePack,message=>Debug.Log(message));
        }
    }
}
