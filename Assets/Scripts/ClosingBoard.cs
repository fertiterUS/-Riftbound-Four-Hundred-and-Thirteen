using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper
{
    // A stiff front board carrying the left half of the text block. Its inside and
    // outside share one hinge and one projection, even in a screen-space canvas.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ClosingBoard : MaskableGraphic
    {
        public enum Surface { UnderBook, Cast, Edges, Face }
        const float Width=960, HalfHeight=540, Thickness=63;
        Surface surface;
        Texture inside, outside;
        float phase;
        public override Texture mainTexture => surface==Surface.Face
            ? (phase<.5f ? inside : outside) : Texture2D.whiteTexture;

        public void Bind(Surface part,Texture paper,Texture hide)
        {
            surface=part;
            inside=paper;
            outside=hide;
            raycastTarget=false;
            SetAllDirty();
        }

        public void Turn(float t)
        {
            if(phase==t)return;
            if(surface==Surface.Face && (t<.5f)!=(phase<.5f))SetMaterialDirty();
            phase=t;
            SetVerticesDirty();
        }

        static void Quad(VertexHelper m,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color near,Color far)
        {
            int i=m.currentVertCount;
            m.AddVert(a,near,Vector2.zero);m.AddVert(b,near,Vector2.zero);
            m.AddVert(c,far,Vector2.zero);m.AddVert(d,far,Vector2.zero);
            m.AddTriangle(i,i+1,i+2);m.AddTriangle(i,i+2,i+3);
        }

        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            float angle=phase*Mathf.PI, sine=Mathf.Max(0,Mathf.Sin(angle)), cosine=Mathf.Cos(angle);
            var dark=new Color(.04f,.013f,.007f,.93f);
            if(surface==Surface.UnderBook)
            {
                // The shadow on the table softens as the free end leaves it.
                float left=Mathf.Min(0,-cosine*Width);
                float blur=68+230*sine;
                var deep=new Color(.025f,.009f,.004f,.86f);
                Vector2 Corner(int i,float r)=>new Vector2(i==0||i==3?left+10-r:Width+10+r,
                    (i<2?-1:1)*(HalfHeight+r)-25);
                Quad(m,Corner(0,0),Corner(1,0),Corner(2,0),Corner(3,0),deep,deep);
                for(int i=0;i<4;i++)
                {
                    int j=(i+1)%4;
                    Quad(m,Corner(i,0),Corner(j,0),Corner(j,blur),Corner(i,blur),deep,Color.clear);
                }
                // Lower board and signatures remain on the table.
                for(int n=0;n<6;n++)
                {
                    float y=-HalfHeight-3*n;
                    float inset=n<4?6:1;
                    Color edge=n<4?new Color(.56f-n*.06f,.35f-n*.044f,.15f):new Color(.29f,.09f,.035f);
                    Quad(m,new Vector2(inset,y),new Vector2(Width-inset,y),new Vector2(Width-inset,y-3),new Vector2(inset,y-3),
                        edge,Color.Lerp(edge,dark,.48f));
                }
                return;
            }
            if(surface==Surface.Cast)
            {
                // Candlelight falls from the left. The book darkens the right page before contact.
                float reach=Width*(-cosine+.54f*sine);
                float softness=32+330*sine;
                for(int i=0;i<40;i++)
                {
                    float x=i*24;
                    Color At(float p)
                    {
                        var c=dark;
                        c.a*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-softness,softness,reach-p));
                        return c;
                    }
                    Quad(m,new Vector2(x,-540),new Vector2(x,540),new Vector2(x+24,540),new Vector2(x+24,-540),At(x),At(x+24));
                }
                return;
            }

            // u runs outward from the sewing, v from tail to head, d through the page block.
            Vector2 Project(float u,float v,float d)
            {
                float lift=Width*u*sine;
                float size=1/(1-.000155f*lift);
                return new Vector2(-Width*u*cosine*size-d*sine,
                    ((2*v-1)*HalfHeight+.14f*(lift-d*cosine))*size);
            }
            if(surface==Surface.Edges)
            {
                // Narrow layers stay visible when the board is edge-on.
                var gold=new Color(.79f,.53f,.25f);
                var paper=new Color(.95f,.79f,.52f);
                var leather=new Color(.32f,.09f,.04f);
                // At grazing angles the head and tail are only a few pixels deep.
                // Render continuous gilding instead of subpixel stripes on those edges.
                var umber=new Color(.43f,.245f,.09f);
                for(int end=0;end<=1;end++)
                {
                    Quad(m,Project(0,end,0),Project(1,end,0),Project(1,end,48),Project(0,end,48),umber,gold);
                    Quad(m,Project(0,end,48),Project(1,end,48),Project(1,end,Thickness),Project(0,end,Thickness),leather,dark);
                }
                float stripes=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.86f,sine));
                for(int i=0;i<8;i++)
                {
                    float a=6*i,b=a+6;
                    var baseColor=Color.Lerp(gold,umber,i/9f);
                    var top=Color.Lerp(baseColor,paper,.52f*stripes);
                    var bottom=Color.Lerp(baseColor,i%3==0?leather:umber,.70f*stripes);
                    Quad(m,Project(1,0,a),Project(1,1,a),Project(1,1,b),Project(1,0,b),top,bottom);
                }
                Quad(m,Project(1,0,48),Project(1,1,48),Project(1,1,Thickness),Project(1,0,Thickness),leather,dark);
                return;
            }

            bool front=phase>=.5f;
            // Subdivide in the direction of travel to preserve the tooling in perspective.
            const int strips=48;
            for(int i=0;i<=strips;i++)
            {
                float u=(float)i/strips;
                float brightness=1-sine*(front?.28f:.48f)*(1-.58f*u);
                Color light=new Color(brightness,brightness*(1-.055f*sine),brightness*(1-.14f*sine),1);
                for(int v=0;v<2;v++)
                    m.AddVert(Project(u,v,front?Thickness:0),light,new Vector2(front?u:.5f*(1-u),v));
                if(i==0)continue;
                int n=i*2;
                m.AddTriangle(n-2,n-1,n+1);m.AddTriangle(n-2,n+1,n);
            }
        }
    }
}
