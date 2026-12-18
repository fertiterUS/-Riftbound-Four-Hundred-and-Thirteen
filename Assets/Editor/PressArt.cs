using System;
using UnityEditor;
using UnityEngine;

namespace Gatekeeper.Editor
{
    // Raster print layers are not sprites. Preserve native alpha and non-power-of-two aspect ratios.
    public sealed class PressArt : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Press/",StringComparison.Ordinal)) return;
            var t=(TextureImporter)assetImporter;
            t.textureType=TextureImporterType.Default;
            t.npotScale=TextureImporterNPOTScale.None;
            t.wrapMode=TextureWrapMode.Clamp;
            t.alphaIsTransparency=true;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            bool engraving=assetPath.EndsWith("Bridge.png")||assetPath.EndsWith("Key.png");
            t.mipmapEnabled=engraving || assetPath.EndsWith("Binding.png") || assetPath.EndsWith("Marginalia.png") || assetPath.EndsWith("Seal.png");
            t.filterMode=t.mipmapEnabled?FilterMode.Trilinear:FilterMode.Bilinear;
            t.maxTextureSize=engraving?1024:2048;
        }

        // Shared UI materials keep the original print textures unmodified. The moving
        // leaves and the still title must have identical ink when they meet.
        internal static void MakePrintMaterials()
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Press/Manuscript.shader");
            if(!shader)throw new InvalidOperationException("Missing manuscript shader");
            void Make(string name,Vector4 pigment)
            {
                var path="Assets/Resources/Press/"+name+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat)
                {
                    mat=new Material(shader){name=name};
                    AssetDatabase.CreateAsset(mat,path);
                }
                mat.shader=shader;
                mat.SetVector("_Pigment",pigment);
                EditorUtility.SetDirty(mat);
            }
            Make("VellumTone",new Vector4(.747f,.708f,.646f,.54f));
            Make("LetterTone",new Vector4(.858f,.832f,.773f,.61f));
            Make("PaintingTone",new Vector4(.86f,.85f,.818f,.56f));
            Make("TrimTone",new Vector4(.705f,.643f,.56f,.41f));
        }

        // Match the active font atlas. Never modify the shared Chinese text material.
        internal static void MakeTitleMaterial(TMPro.TMP_FontAsset font)
        {
            const string asset="Assets/Resources/Press/GoldLeaf.mat";
            var gold=AssetDatabase.LoadAssetAtPath<Material>(asset);
            if(!gold)
            {
                gold=new Material(font.material) {name="GoldLeaf"};
                AssetDatabase.CreateAsset(gold,asset);
            }
            gold.shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/TextMesh Pro/Shaders/TMP_SDF.shader");
            gold.SetTexture("_MainTex",font.atlasTexture);
            gold.SetTexture("_FaceTex",Resources.Load<Texture2D>("Press/Gilding"));
            gold.SetFloat("_FaceDilate",.045f);
            gold.SetFloat("_OutlineWidth",.032f);
            gold.SetColor("_OutlineColor",new Color(.43f,.26f,.10f,1));
            gold.EnableKeyword("UNDERLAY_ON");
            gold.SetColor("_UnderlayColor",new Color(.085f,.042f,.012f,.93f));
            gold.SetFloat("_UnderlayOffsetY",-.23f);
            gold.SetFloat("_UnderlaySoftness",.09f);
            EditorUtility.SetDirty(gold);
        }

        [MenuItem("Gatekeeper/UI/Build checks")]
        public static void Checks()
        {
            ProjectBuild.Setup();
            ProjectBuild.BuildChecks();
        }

        [MenuItem("Gatekeeper/UI/Build players")]
        public static void PublishLocal()
        {
            ProjectBuild.Windows();
            ProjectBuild.Development();
        }
    }
}
