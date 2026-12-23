using UnityEditor;
using SupermarketRush.Core;
using SupermarketRush.Mobile;

namespace SupermarketRush.EditorTools
{
    // Owner playtest switch (Generator V5.2, ĐỀ XUẤT): which generator catalog the default run plays in the editor.
    // Stored in EditorPrefs only: no scene, level file or player save is changed, and each catalog keeps its own save slot
    // (production ".production", the candidate ".candidate.<catalogVersion>"). Production stays the default.
    public static class PlaytestCatalogMenu
    {
        const string Root="Supermarket Rush/Playtest Catalog/";
        const string ProductionItem=Root+"Production (default)", CandidateItem=Root+"Balanced candidate (V5.2)", PreviousItem=Root+"Previous default (V5.0, 20 levels)", InspectorItem=Root+"Use scene Inspector value";

        [MenuItem(ProductionItem,false,40)] static void Production()=>EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.Production);
        [MenuItem(CandidateItem,false,41)] static void Candidate()=>EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.CandidateBalanced);
        [MenuItem(PreviousItem,false,42)] static void Previous()=>EditorPrefs.SetInt(MobilePrototype.PlaytestCatalogPref,(int)CatalogChoice.PreviousV50);
        [MenuItem(InspectorItem,false,60)] static void Inspector()=>EditorPrefs.DeleteKey(MobilePrototype.PlaytestCatalogPref);

        [MenuItem(ProductionItem,true)] static bool ProductionCheck(){Menu.SetChecked(ProductionItem,Current==(int)CatalogChoice.Production);return !EditorApplication.isPlaying;}
        [MenuItem(CandidateItem,true)] static bool CandidateCheck(){Menu.SetChecked(CandidateItem,Current==(int)CatalogChoice.CandidateBalanced);return !EditorApplication.isPlaying;}
        [MenuItem(PreviousItem,true)] static bool PreviousCheck(){Menu.SetChecked(PreviousItem,Current==(int)CatalogChoice.PreviousV50);return !EditorApplication.isPlaying;}
        [MenuItem(InspectorItem,true)] static bool InspectorCheck(){Menu.SetChecked(InspectorItem,Current<0);return !EditorApplication.isPlaying;}
        static int Current=>EditorPrefs.GetInt(MobilePrototype.PlaytestCatalogPref,-1);
    }
}
