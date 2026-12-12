using System;
using SupermarketRush.Core;

namespace SupermarketRush.Mobile
{
    internal enum MapNodeState { Locked, Current, Completed }

    internal static class LevelMapLayout
    {
        private const int LockedPreviewCount=5;
        private static readonly double[] Columns={.53,.33,.54,.65,.61,.43,.34,.47,.63,.55};

        internal readonly struct Route
        {
            internal readonly double Height,ShopTopInset,Unit;
            private readonly double firstNodeY,step;

            internal Route(double height,double shopTopInset,double unit,double firstNodeY,double step)
            {
                Height=height;
                ShopTopInset=shopTopInset;
                Unit=unit;
                this.firstNodeY=firstNodeY;
                this.step=step;
            }

            internal double NodeY(int index)=>firstNodeY+index*step;
        }

        internal static int VisibleCount(ProgressFlow progress)
            =>progress.ContinueLevel+Math.Min(LockedPreviewCount,progress.Total-progress.ContinueLevel);

        internal static double X(int index)=>Columns[index%Columns.Length];

        internal static Route Fit(int count,double width,double viewportHeight)
        {
            const double start=.24,step=.222,shopSpace=.688;
            int openingCount=Math.Min(count,LockedPreviewCount+1);
            double openingHeight=start+step*(openingCount-1)+shopSpace;
            double unit=Math.Min(width,viewportHeight/openingHeight);
            double naturalHeight=(start+step*(count-1)+shopSpace)*unit;
            double spareHeight=Math.Max(0,viewportHeight-naturalHeight);
            return new Route(Math.Max(viewportHeight,naturalHeight),.065*unit+.075*spareHeight,unit,
                start*unit+.24*spareHeight,step*unit+.53*spareHeight/Math.Max(1,count-1));
        }

        internal static double ScrollTarget(double nodeY,double contentHeight,double viewportHeight)
            =>Math.Max(0,Math.Min(contentHeight-viewportHeight,nodeY-.42*viewportHeight));

        internal static MapNodeState State(ProgressFlow progress,int index)
        {
            if(!progress.CanPlay(index+1))return MapNodeState.Locked;
            return index<progress.Cleared?MapNodeState.Completed:MapNodeState.Current;
        }
    }
}
