using UnityEngine;

namespace SupermarketRush.Core.EndlessRush
{
    // Registers the engine before the first scene loads. The only Unity-dependent file of the Endless Rush logic.
    public static class EndlessRushBinding
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Register()=>EndlessRushProvider.Create=(seed,bestAtStart)=>new EndlessRushSession(seed,bestAtStart);
    }
}
