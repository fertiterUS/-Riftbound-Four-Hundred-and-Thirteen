using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Gatekeeper.Editor
{
    public sealed class RoomArtImporter : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/" + RoomArt.Root;
        public override uint GetVersion() => 2;

        [MenuItem("Gatekeeper/Room art/Reimport")]
        public static void Reimport()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid),ImportAssetOptions.ForceUpdate);
            Validate();
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder, StringComparison.Ordinal)) return;
            var t = (TextureImporter)assetImporter;
            bool alpha = !assetPath.StartsWith(Folder + "Backgrounds/", StringComparison.Ordinal);
            t.textureType = TextureImporterType.Default;
            t.textureShape = TextureImporterShape.Texture2D;
            t.sRGBTexture = true;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = false;
            t.isReadable = false;
            t.maxTextureSize = alpha ? 2048 : 4096;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            t.alphaIsTransparency = alpha;
        }

        [MenuItem("Gatekeeper/Room art/Validate imports")]
        public static void Validate()
        {
            var data = new NarrativeManager(File.ReadAllText("Assets/StreamingAssets/campaign.json"));
            var paths = RoomArt.People.Skip(1).Concat(new[] { "hall", "book", "letter" })
                .Select(RoomArt.Replacement).Concat(data.Campaign.objects.Select(o => "Props/" + o.id)).ToHashSet();
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }))
            {
                string file = AssetDatabase.GUIDToAssetPath(guid);
                string key = file.Substring(Folder.Length);
                if (!key.EndsWith(".png", StringComparison.Ordinal) || !paths.Remove(key.Substring(0,key.Length-4)))
                    throw new BuildFailedException("Room art ID or extension: " + file);
                var t = (TextureImporter)AssetImporter.GetAtPath(file);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
                t.GetSourceTextureWidthAndHeight(out int w, out int h);
                bool room = key.StartsWith("Backgrounds/");
                bool portrait = key.StartsWith("Portraits/");
                if (room && (w * 3 != h * 8 || w < 1920) || portrait && w * 4 != h * 3 ||
                    !room && !t.DoesSourceTextureHaveAlpha() || tex.width != w || tex.height != h ||
                    t.mipmapEnabled || !t.sRGBTexture || t.isReadable || t.wrapMode != TextureWrapMode.Clamp ||
                    t.filterMode != FilterMode.Bilinear || t.npotScale != TextureImporterNPOTScale.None ||
                    t.textureType != TextureImporterType.Default || t.textureCompression != TextureImporterCompression.Uncompressed ||
                    t.alphaIsTransparency == room || t.GetPlatformTextureSettings("Standalone").overridden)
                    throw new BuildFailedException($"Room art import / proportions: {file} {w}x{h}");
                count++;
            }
            foreach (var key in RoomArt.People.Skip(1).Concat(new[] { "hall", "book", "letter" }))
                if (!RoomArt.Lookup(key)) throw new BuildFailedException("Missing fallback " + key);
            if (!Resources.Load<Shader>(RoomArt.Root + "Lighting/RoomLight"))
                throw new BuildFailedException("Missing RoomLight shader");
            Debug.Log($"[RoomArt] Imports OK: {count} supplied. Room={RoomArt.Lookup("hall").name}, fallback slots={paths.Count}");
        }
    }
}
