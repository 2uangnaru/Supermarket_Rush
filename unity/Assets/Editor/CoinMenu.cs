using UnityEditor;
using UnityEngine;
using SupermarketRush.Core;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    // Owner playtest: set the coins of this computer's save, also while playing. Not part of any build.
    public static class CoinMenu
    {
        const string Root="Supermarket Rush/Coins/";
        [MenuItem(Root+"Add 500",false,80)] static void Add()=>Set(PlayerPrefs.GetInt(CoinRules.SaveKey,CoinRules.Start)+500);
        [MenuItem(Root+"New player (150)",false,81)] static void Fresh()=>Set(CoinRules.Start);
        [MenuItem(Root+"Empty (0)",false,82)] static void Empty()=>Set(0);
        static void Set(int coins)
        {
            PlayerPrefs.SetInt(CoinRules.SaveKey,coins);PlayerPrefs.Save();
            if(EditorApplication.isPlaying)Object.FindFirstObjectByType<MobilePrototype>()?.EditorReloadCoins();
            Debug.Log("Coins: "+coins);
        }
    }
}
