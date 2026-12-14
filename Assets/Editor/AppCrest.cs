using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Gatekeeper.Editor
{
    // The title's arch and diamond, simplified for the Windows taskbar.
    internal static class AppCrest
    {
        const string Path = "Assets/GatekeeperIcon.png";
        internal static void Install()
        {
            if (!File.Exists(Path))
            {
                const int side = 512;
                var texture = new Texture2D(side,side,TextureFormat.RGBA32,false);
                Color paper = new Color(1,.91f,.64f);
                Color brass = new Color(.69f,.42f,.16f);
                Color ink = new Color(.057f,.055f,.062f);
                for(int j=0;j<side;j++) for(int i=0;i<side;i++)
                {
                    float x=Mathf.Abs(i+.5f-side/2)/5f;
                    float y=(j+.5f-side/2)/5f;
                    float h=Mathf.Abs(y), r=Mathf.Sqrt(x*x+y*y);
                    float edge=Mathf.Max(Mathf.Max(x,h),.707107f*(x+h));
                    float diamond=x+.65f*h;
                    bool gem=diamond<6 || Mathf.Abs(diamond-21)<1.65f;
                    bool ring=Mathf.Abs(r-35)<1.45f ||
                        (Mathf.Abs(r-40)<.5f && h>8 && x>8);
                    bool axis=(x<1.25f && h<47)||(h<1.25f && x>21 && x<47);
                    bool jewel=(x+Mathf.Abs(h-40)*.66f<4.2f)||(h+Mathf.Abs(x-40)*.7f<3.7f);
                    bool arch=y>-17 && y<22 && Mathf.Abs(x-Mathf.Min(10,(22-y)*.67f))<1.65f;
                    bool gold=gem || ring || axis || jewel || arch || Mathf.Abs(edge-47)<.62f;
                    var c=gold?Color.Lerp(brass,paper,(y+51)/94f):
                        Color.Lerp(ink,new Color(.27f,.19f,.11f),.8f*Mathf.Exp(-r*r/900));
                    c.a=Mathf.Clamp01((49.7f-edge)*5);
                    texture.SetPixel(i,j,c);
                }
                File.WriteAllBytes(Path,texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
                importer.textureType=TextureImporterType.Default;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency=true;
                importer.SaveAndReimport();
            }
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
            foreach(var target in new[]{NamedBuildTarget.Unknown,NamedBuildTarget.Standalone})
            {
                var sizes=PlayerSettings.GetIconSizes(target,IconKind.Application);
                if(sizes.Length>0)PlayerSettings.SetIcons(target,Enumerable.Repeat(icon,sizes.Length).ToArray(),IconKind.Application);
            }
        }
    }
}
