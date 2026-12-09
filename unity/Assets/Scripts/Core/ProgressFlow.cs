using System;

namespace SupermarketRush.Core
{
    // Stores only sequential completions; debug play never unlocks levels.
    public sealed class ProgressFlow
    {
        public int Total { get; }
        public int Cleared { get; private set; }
        public bool Complete=>Cleared==Total;
        public int ContinueLevel=>Math.Min(Total,Cleared+1);
        public ProgressFlow(int total,int savedCleared)
        {
            if(total<1)throw new ArgumentOutOfRangeException(nameof(total));
            Total=total;Cleared=Math.Max(0,Math.Min(total,savedCleared));
        }
        public bool CanPlay(int id,bool debug=false)=>id>=1&&id<=Total&&(debug||id<=ContinueLevel);
        public bool RecordResult(int id,Outcome outcome,bool debug=false)
        {
            if(debug||outcome!=Outcome.Win||Complete||id!=Cleared+1)return false;
            Cleared=id;return true;
        }
    }
}
