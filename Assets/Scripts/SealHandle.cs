using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper
{
    // Turned walnut and brass, modelled as a lathed profile seen from across the desk.
    // The same object is lifted for a drag and for the keyboard-assisted impression.
    public sealed class SealHandle : MaskableGraphic
    {
        static readonly Vector2[] profile={
            new(0,0),new(24,2),new(43,9),new(49,22),new(48,29),new(43,36),
            new(29,49),new(22,60),new(20,76),new(22,84),new(27,87),new(27,93),
            new(24,95),new(33,100),new(34,105),new(30,109),new(31,113),new(52,121),
            new(53,125),new(49,128),new(54,132),new(54,146),new(49,150),new(0,151)};
        static readonly Color[] walnut={new(.105f,.072f,.052f),new(.34f,.201f,.138f),new(.57f,.363f,.24f),new(.308f,.166f,.115f),new(.137f,.082f,.063f),new(.282f,.154f,.102f)};
        static readonly Color[] brass={new(.188f,.133f,.09f),new(.63f,.46f,.278f),new(.954f,.834f,.625f),new(.58f,.404f,.211f),new(.31f,.207f,.124f),new(.797f,.622f,.371f)};
        static readonly float[] stops={-1,-.69f,-.49f,-.36f,.61f,1};
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            Rect box=rectTransform.rect;
            for(int k=1;k<profile.Length;k++)
            {
                var palette=k==10||k>=13?brass:walnut;
                float light=k==4||k==11||k==15||k==19||k>21?.52f:k==3||k==14||k==18?1.2f:1;
                for(int j=0;j<stops.Length;j++)
                {
                    Color c=palette[j]*light;c.a=1;
                    for(int row=k-1;row<=k;row++)
                    {
                        var p=profile[row];
                        v.AddVert(new Vector2(box.center.x+p.x*stops[j]*box.width/108,
                            box.yMax-(p.y+Mathf.Sqrt(1-stops[j]*stops[j])*p.x*.145f)*box.height/158),c,Vector2.zero);
                    }
                    if(j==0)continue;
                    int a=v.currentVertCount-4;
                    v.AddTriangle(a,a+2,a+1);v.AddTriangle(a+1,a+2,a+3);
                }
            }
        }
    }
}
