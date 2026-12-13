using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    internal sealed class LevelMapPath : MaskableGraphic
    {
        private int count;
        private LevelMapLayout.Route route;

        internal void SetLayout(int nodeCount,LevelMapLayout.Route layout)
        {
            count=nodeCount;
            route=layout;
            raycastTarget=false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if(count<2)return;
            DrawStrip(vertices,.093f,-.012f,new Color32(148,74,112,133));
            DrawStrip(vertices,.089f,0,new Color32(215,138,145,255));
            DrawStrip(vertices,.076f,.003f,new Color32(255,221,189,255));
            DrawStrip(vertices,.054f,.007f,new Color32(255,235,206,255));
        }

        private void DrawStrip(VertexHelper vertices,float thickness,float offset,Color32 tint)
        {
            const int samples=14;
            var rect=rectTransform.rect;
            float width=rect.width;
            float unit=(float)route.Unit;
            int start=vertices.currentVertCount;
            for(int i=0;i<count-1;i++)
            {
                float a=(float)LevelMapLayout.X(i),b=(float)LevelMapLayout.X(i+1);
                float y0=(float)route.NodeY(i),y1=(float)route.NodeY(i+1);
                for(int n=i==0?0:1;n<=samples;n++)
                {
                    float t=(float)n/samples;
                    float smooth=t*t*(3-2*t);
                    var p=new Vector2(rect.xMin+width*Mathf.Lerp(a,b,smooth),rect.yMin+Mathf.Lerp(y0,y1,t)+offset*unit);
                    var side=new Vector2(y1-y0,-width*(b-a)*6*t*(1-t)).normalized*(thickness*unit*.5f);
                    int j=vertices.currentVertCount;
                    vertices.AddVert(p-side,tint,Vector2.zero);
                    vertices.AddVert(p+side,tint,Vector2.zero);
                    if(j==start)continue;
                    vertices.AddTriangle(j-2,j-1,j);
                    vertices.AddTriangle(j,j-1,j+1);
                }
            }
        }
    }
}
