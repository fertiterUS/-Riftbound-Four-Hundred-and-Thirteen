using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper
{
    // Fore-edge, head, tail and leather board in the local 3D space of the book.
    // This mesh is static. Rotating the entire bound volume exposes its thickness.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BookBinding : MaskableGraphic
    {
        static void Quad(VertexHelper mesh,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color inside,Color outside)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(a,inside,Vector2.zero);mesh.AddVert(b,inside,Vector2.zero);
            mesh.AddVert(c,outside,Vector2.zero);mesh.AddVert(d,outside,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // The stationary writing surface receives a soft contact shadow. Its offset
            // increases as the board leaves the table and the top leaf banks toward us.
            void Rim(float near,float far,float a,float b,float width,float height)
            {
                Vector3 Corner(int i,float z,float inset)=>
                    new Vector3((i==0||i==3?-1:1)*(width+inset),(i<2?-1:1)*(height+inset),z);
                for(int edge=0;edge<4;edge++)
                {
                    int next=(edge+1)%4;
                    var shadow=new Color(.04f,.02f,.012f,.76f);
                    Quad(mesh,Corner(edge,near,a),Corner(next,near,a),Corner(next,far,b),Corner(edge,far,b),shadow,Color.clear);
                }
            }
            Rim(47,132,-2,86,960,540);
            var leather=new Color(.20f,.073f,.036f,1);
            var bronze=new Color(.61f,.36f,.14f,1);
            var page=new Color(.84f,.66f,.40f,1);
            for(int edge=0;edge<4;edge++)
            {
                Vector3 P(int i,float z,float inset)=>
                    new Vector3((i==0||i==3?-1:1)*(960-inset),(i<2?-1:1)*(540-inset),z);
                void Course(float z,float back,float inset,Color a,Color b)
                {
                    int j=(edge+1)%4;
                    float light=edge==2?1:edge==1?.78f:.53f;
                    var shade=new Color(light,light,light,1);
                    Quad(mesh,P(edge,z,inset),P(j,z,inset),P(j,back,inset),P(edge,back,inset),shade*a,shade*b);
                }
                Course(39,52,0,bronze,leather);
                Course(36,39,0,leather,bronze);
                for(int n=0;n<8;n++)
                    Course(4+n*4,8+n*4,2,Color.Lerp(page,bronze,n*.08f),n%3==1?leather:bronze);
                Course(0,5,0,bronze,leather);
            }
        }
    }
}
