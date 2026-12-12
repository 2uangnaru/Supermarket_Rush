using System;
using SupermarketRush.Core;

namespace SupermarketRush.Mobile
{
    internal enum MapNodeState { Locked, Current, Completed }

    internal static class LevelMapLayout
    {
        private static readonly double[] Columns={.50,.30,.44,.56,.67,.44,.29,.42,.62,.56};
        internal static int VisibleCount(ProgressFlow progress)
            =>progress.ContinueLevel<progress.Total?progress.ContinueLevel+1:progress.Total;

        internal static double X(int index)=>Columns[index%Columns.Length];
        internal static double Y(int index,double width)=>(.245+.222*index)*width;
        private static double PathHeight(int count,double width)=>Y(count-1,width)+.23*width;
        internal static double ContentHeight(int count,double width,double viewportHeight)
            =>Math.Max(viewportHeight,PathHeight(count,width));
        internal static double PathBottomInset(int count,double width,double viewportHeight)
            =>Math.Max(0,viewportHeight-PathHeight(count,width))*.35;
        internal static double ScrollTarget(double nodeY,double contentHeight,double viewportHeight)
            =>Math.Max(0,Math.Min(contentHeight-viewportHeight,nodeY-.42*viewportHeight));

        internal static MapNodeState State(ProgressFlow progress,int index)
        {
            if(!progress.CanPlay(index+1))return MapNodeState.Locked;
            return index<progress.Cleared?MapNodeState.Completed:MapNodeState.Current;
        }
    }
}
