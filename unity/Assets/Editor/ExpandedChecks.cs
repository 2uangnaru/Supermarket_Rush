using UnityEditor;
using UnityEngine;
using SupermarketRush.Checks;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    public static class ExpandedChecks
    {
        [MenuItem("Supermarket Rush/Run Expanded Unit Checks")]
        public static void Run()
        {
            UnitChecks.Run(LevelLoader.Load(),message=>Debug.Log(message));
        }
    }
}
