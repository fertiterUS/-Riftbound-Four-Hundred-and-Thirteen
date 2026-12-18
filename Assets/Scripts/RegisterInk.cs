using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper
{
    // A fixed in-world hand. Only distance along the ruling is used; no player handwriting,
    // coordinates or textures are captured in the save. Each array is one pen-down movement.
    public sealed class RegisterInk : MaskableGraphic
    {
        public bool initial;
        float amount;
        public void Trace(float fraction){amount=Mathf.Clamp01(fraction);SetVerticesDirty();}
        static readonly int[][] strokes={
            // 埃
            new[]{5,39,35,34},new[]{23,12,18,66},new[]{3,73,31,57},
            new[]{62,6,49,22,36,32,80,25},new[]{70,14,89,33},
            new[]{52,34,44,47,34,55},new[]{46,44,82,40},
            new[]{32,65,61,59,92,57},new[]{63,44,57,65,47,79,31,90},new[]{61,62,73,78,92,88},
            // 文
            new[]{136,6,147,21},new[]{97,37,132,31,186,26},
            new[]{162,34,149,55,127,75,98,89},new[]{116,42,133,60,158,76,184,86},
            new[]{205,44,210,49,207,52},
            // 里
            new[]{237,17,239,55},new[]{237,18,299,12,293,51},
            new[]{239,35,293,30},new[]{239,53,293,49},
            new[]{265,17,262,84},new[]{232,70,293,65},new[]{220,89,264,83,307,81},
            // 德
            new[]{338,6,329,20,312,33},new[]{338,31,326,46,307,61},new[]{325,48,321,91},
            new[]{343,22,406,16},new[]{377,4,369,33},
            new[]{347,35,348,55},new[]{347,35,403,29,400,51},
            new[]{364,34,364,52},new[]{385,33,383,51},new[]{348,55,400,51},new[]{337,65,409,60},
            new[]{346,73,335,88},new[]{358,68,357,80,363,88,387,87,394,79},
            new[]{372,68,381,76},new[]{398,67,412,80}
        };
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect=rectTransform.rect;
            var scale=rect.height/100;
            int total=initial?10:strokes.Length;
            float length=amount*total;
            Vector2 Point(int x,int y)=>new Vector2(rect.xMin+(x+(50-y)*.055f)*scale,rect.yMax-y*scale);
            for(int i=0;i<total&&length>i;i++)
            {
                var path=strokes[i];
                int segments=path.Length/2-1;
                float remaining=(length-i)*segments;
                for(int j=0;j<segments&&remaining>j;j++)
                {
                    Vector2 a=Point(path[j*2],path[j*2+1]);
                    Vector2 b=Point(path[j*2+2],path[j*2+3]);
                    Vector2 v=(b-a).normalized,side=new Vector2(-v.y,v.x);
                    float w=(1.78f+Mathf.Abs(v.y)*.91f)*scale;
                    Vector2 start=a-v*(w*.55f),end=b+v*(w*.5f);
                    // Bow long strokes slightly, taper at lift-off and feather both edges.
                    var clear=color;clear.a=0;
                    float bow=Mathf.Min(2.5f*scale,(end-start).magnitude*.04f)*(i%3==1?-1:1);
                    int strips=Mathf.Clamp(Mathf.CeilToInt((end-start).magnitude/8),2,14);
                    for(int s=0;s<=strips;s++)
                    {
                        float f=Mathf.Min(s/(float)strips,remaining-j);
                        float radius=w*(1+.16f*Mathf.Sin(f*5+i));
                        if(j==segments-1)radius*=1-.62f*f*f*f;
                        var center=Vector2.Lerp(start,end,f)+side*(bow*4*f*(1-f));
                        float fringe=Mathf.Min(.83f,radius*.78f);
                        vh.AddVert(center-side*(radius+fringe),clear,Vector2.zero);
                        vh.AddVert(center-side*(radius-fringe),color,Vector2.zero);
                        vh.AddVert(center+side*(radius-fringe),color,Vector2.zero);
                        vh.AddVert(center+side*(radius+fringe),clear,Vector2.zero);
                        if(s>0)for(int h=vh.currentVertCount-8;h<vh.currentVertCount-5;h++)
                        {
                            vh.AddTriangle(h,h+1,h+4);vh.AddTriangle(h+4,h+1,h+5);
                        }
                        if(f>=remaining-j)break;
                    }
                }
            }
        }
    }
}
