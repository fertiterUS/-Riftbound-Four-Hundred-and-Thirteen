using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Gatekeeper.Editor
{
    public static class EvanAudioBuild
    {
        [MenuItem("Gatekeeper/Audio/Verify and apply Evan import settings")]
        public static void Configure()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var clips = Directory.GetFiles("Assets/Resources/Audio", "*.wav")
                .Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToArray();
            int loops = 0, shots = 0;
            foreach (string path in clips)
            {
                string key = Path.GetFileNameWithoutExtension(path);
                if (key == "music" || key == "echo" || key == "wind" || key == "clue") continue;
                bool music = key.StartsWith("mus_", StringComparison.Ordinal);
                bool bed = key.StartsWith("amb_", StringComparison.Ordinal);
                bool loop = music || bed;
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (!importer) throw new BuildFailedException("Missing importer " + key);
                var settings = importer.defaultSampleSettings;
                settings.loadType = loop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                settings.quality = music ? 0.36f : bed ? 0.22f : 1f;
                settings.preloadAudioData = !loop;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!clip || clip.loadType != settings.loadType || clip.channels != (loop ? 2 : 1) ||
                    clip.frequency != (loop ? 32000 : 48000) || (loop && clip.length < 60) ||
                    (key == "sfx_lock_iron" && Math.Abs(clip.length - 1.50f) > .001f))
                    throw new BuildFailedException("Unexpected audio format " + key);
                if (loop) loops++; else shots++;
                var actual = ((AudioImporter)AssetImporter.GetAtPath(path)).defaultSampleSettings;
                if (actual.compressionFormat != settings.compressionFormat || actual.preloadAudioData != !loop)
                    throw new BuildFailedException("Unexpected importer settings " + key);
                if (key == "sfx_lock_iron")
                {
                    var samples = new float[clip.samples];
                    if (!clip.GetData(samples, 0)) throw new BuildFailedException("Cannot read knock samples");
                    float Peak(float start, float length) => samples.Skip((int)(start * clip.frequency))
                        .Take((int)(length * clip.frequency)).Max(x => Mathf.Abs(x));
                    if (Peak(0, .09f) <= .04f || Peak(.31f, .09f) <= .04f ||
                        Peak(.8f, .09f) <= .04f || Peak(.63f, .14f) >= .001f)
                        throw new BuildFailedException("Check the three lock strikes and their silent beat");
                }
                Debug.Log($"[Audio061] {key} {clip.samples} @ {clip.frequency} Hz, {clip.channels} ch, {clip.loadType}, {actual.compressionFormat}");
            }
            if (clips.Length != 40 || loops != 11 || shots != 25)
                throw new BuildFailedException("Evan audio inventory mismatch");
            AssetDatabase.SaveAssets();
            Debug.Log("[Audio061] Verified 25 one-shots, 11 long loops, 4 compatibility assets excluded.");
        }

        public static void All()
        {
            Configure();
            ProjectBuild.Acceptance();
            ProjectBuild.Windows();
            ProjectBuild.Development();
        }
    }
}
