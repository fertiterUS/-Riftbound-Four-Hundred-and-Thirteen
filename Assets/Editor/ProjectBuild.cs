using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Gatekeeper.Editor
{
    public static class ProjectBuild
    {
        public const string Scene="Assets/Scenes/Gatekeeper.unity";
        const string FontPath="Assets/Fonts/GateSerif SDF.asset";
        const string Sample="Assets/Scenes/SampleScene.unity";

        [MenuItem("Gatekeeper/Validate story")]
        public static void Validate()
        {
            string Read(string file)=>File.ReadAllText(Path.Combine(Application.streamingAssetsPath,file+".json"));
            var errors=NarrativeManager.Validate(Read("story")).Select(e=>"story.json  "+e).ToList();
            var formal=Read("formal");
            var campaign=Read("campaign");
            errors.AddRange(NarrativeManager.Validate(campaign).Select(e=>"campaign.json  "+e));
            errors.AddRange(NarrativeManager.Validate(formal).Select(e=>"formal.json  "+e));
            if(errors.Count==0)FormalChecks.CheckBindings(formal);
            var labels=JsonUtility.FromJson<InterfaceText>(Read("ui"));
            if(labels==null) throw new BuildFailedException("ui.json 解析失败");
            foreach(var field in typeof(InterfaceText).GetFields())
                if(string.IsNullOrWhiteSpace(field.GetValue(labels) as string))errors.Add("ui.json 缺少 "+field.Name);
            if(!Resources.Load<Texture2D>("Art/"+labels.cover))errors.Add("Missing cover "+labels.cover);
            foreach(var key in new[]{labels.theme,"click","clue"})
                if(!Resources.Load<AudioClip>("Audio/"+key))errors.Add("Missing audio "+key);
            Font f=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/GateSerif.ttf");
            var strings=Read("story")+formal+campaign+Read("ui")+"简体中文测试确认调查设置线索记录您读档选择退出继续覆盖存档×−";
            var missing=string.Concat(strings.Where(c=>!char.IsControl(c)&&!f.HasCharacter(c)).Distinct());
            if(missing.Length!=0)errors.Add("字体缺字 "+missing);
            if(errors.Count>0)throw new BuildFailedException(string.Join("\n",errors));
            Debug.Log("[Gatekeeper] Validation OK. Story, links, interface, art, audio, glyphs checked.");
        }

        static TMP_FontAsset CreateTypeface()
        {
            var face=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if(face)return face;
            var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/GateSerif.ttf");
            face=TMP_FontAsset.CreateFontAsset(source,90,9,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
            if(!face || !face.material)throw new BuildFailedException("无法创建 TMP 中文字库。");
            face.name="GateSerif SDF";
            face.material.name="GateSerif Material";
            face.atlasTexture.name="GateSerif Atlas";
            AssetDatabase.CreateAsset(face,FontPath);
            AssetDatabase.AddObjectToAsset(face.atlasTexture,face);
            AssetDatabase.AddObjectToAsset(face.material,face);
            EditorUtility.SetDirty(face);AssetDatabase.SaveAssets();
            return face;
        }

        public static void Setup()
        {
            Validate();
            AppCrest.Install();
            var face=CreateTypeface();
            PressArt.MakeTitleMaterial(face);
            PressArt.MakePrintMaterials();
            PlayerSettings.companyName="FracturedRealm";
            PlayerSettings.productName=JsonUtility.FromJson<InterfaceText>(
                File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"ui.json"))).title;
            PlayerSettings.bundleVersion="0.7.1";
            PlayerSettings.defaultScreenWidth=1920; PlayerSettings.defaultScreenHeight=1080;
            PlayerSettings.defaultIsNativeResolution=false;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.runInBackground=true;
            PlayerSettings.SplashScreen.show=false;
            EditorSettings.defaultBehaviorMode=EditorBehaviorMode.Mode2D;
            var scene=EditorSceneManager.OpenScene(File.Exists(Scene)?Scene:Sample);
            var camera=Camera.main;
            camera.orthographic=true;
            camera.backgroundColor=new Color(.012f,.02f,.03f);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            if(!UnityEngine.Object.FindAnyObjectByType<Volume>())
            {
                var volume=new GameObject("Global Volume").AddComponent<Volume>();
                volume.isGlobal=true;
                volume.sharedProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
            }
            QualitySettings.SetQualityLevel(QualitySettings.names.Length-1);
            var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if(!canvas)
            {
                canvas=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                var scaler=canvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution=new Vector2(1920,1080);
                scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
                var root=new GameObject("Stage",typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(canvas.transform,false);
                root.sizeDelta=new Vector2(1920,1080);
                var input=new GameObject("EventSystem",typeof(EventSystem)).AddComponent<InputSystemUIInputModule>();
                input.AssignDefaultActions();
                canvas.gameObject.AddComponent<SoundDesk>();
                canvas.gameObject.AddComponent<GatekeeperGame>();
            }
            var game=canvas.GetComponent<GatekeeperGame>();
            // Older scenes had a third line with a second name.
            var oldTitle=canvas.transform.Find("Stage/TitleScreen/English");
            if(oldTitle)UnityEngine.Object.DestroyImmediate(oldTitle.gameObject);
            var oldArchive=canvas.transform.Find("Stage/TitleScreen/Archive");
            if(oldArchive && oldArchive.GetComponent<Image>())UnityEngine.Object.DestroyImmediate(oldArchive.gameObject);
            game.Configure((RectTransform)canvas.transform.Find("Stage"),face,canvas.GetComponent<SoundDesk>());
            if(!EditorSceneManager.SaveScene(scene,Scene))throw new BuildFailedException("Scene save failed");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            AssetDatabase.SaveAssets();
            var volumeProfile=UnityEngine.Object.FindAnyObjectByType<Volume>().sharedProfile;
            Debug.Log("[Gatekeeper] Scene saved. Canvas "+canvas.renderMode+" buttons="+canvas.GetComponentsInChildren<Button>(true).Length+
                " quality="+QualitySettings.names[QualitySettings.GetQualityLevel()]+" URP="+GraphicsSettings.currentRenderPipeline+
                " post="+camera.GetUniversalAdditionalCameraData().renderPostProcessing+" profile="+volumeProfile);
        }

        [MenuItem("Gatekeeper/Build Windows")]
        public static void Windows()=>Build(false);
        public static void BuildChecks()=>Build(true);
        public static void WorkshopChecks()=>Build(true,true);
        [MenuItem("Gatekeeper/Build Development Windows")]
        public static void Development()=>Build(false,true);
        [MenuItem("Gatekeeper/Run sample checks")]
        public static void TestSample()=>Debug.Log("[Checks] Sample checks passed: "+StoryChecks.Run());
        public static void Acceptance()
        {
            CampaignChecks.Run();
            Setup();
            TestSample();
            FormalChecks.Run();
            Debug.Log("[Checks] Editor tool checks passed: "+StoryEditorChecks.Run());
            Build(true);
        }
        static void Build(bool acceptance,bool development=false)
        {
            Validate();
            RoomArtImporter.Validate();
            // Keep the colon in the public title. Windows file and directory names use a dash.
            var product=PlayerSettings.productName.Replace(": "," - ");
            var ui=JsonUtility.FromJson<InterfaceText>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"ui.json")));
            if(PlayerSettings.productName!=ui.title || product.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                throw new BuildFailedException("Run ProjectBuild.Setup to sync the Windows product name with ui.json.");
            string folder=acceptance?(development?"Builds/WorkshopChecks":"Builds/Checks"):
                development?"Builds/Development":"Builds/Windows";
            Directory.CreateDirectory(folder);
            var options=new BuildPlayerOptions {
                scenes=new[]{Scene}, target=BuildTarget.StandaloneWindows64,
                locationPathName=Path.Combine(folder,product+".exe"),
                options=BuildOptions.StrictMode|(development?BuildOptions.Development:BuildOptions.None),
                extraScriptingDefines=acceptance?new[]{"GK_ACCEPTANCE"}:Array.Empty<string>()
            };
            var data=new NarrativeManager(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"campaign.json")));
            if(data.Campaign?.stage!=4 || !data.Campaign.version.StartsWith("Evan.1R-4-",StringComparison.Ordinal))throw new BuildFailedException("阶段数据不允许打包。");
            var report=BuildPipeline.BuildPlayer(options);
            var s=report.summary;
            Debug.Log($"[Gatekeeper] {s.result} size={s.totalSize} errors={s.totalErrors} warnings={s.totalWarnings} time={s.totalTime}");
            if(s.result!=BuildResult.Succeeded||s.totalErrors!=0)throw new BuildFailedException(s.result.ToString());
            File.Copy("Design/AudioV061/THIRD-PARTY-AUDIO.txt", Path.Combine(folder, "THIRD-PARTY-AUDIO.txt"), true);
            if(!acceptance && !development)
            {
                string stream=Path.Combine(folder,product+"_Data","StreamingAssets");
                string excluded=Path.Combine("Builds","Verification","V041","Legacy",Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(excluded);
                // Move only this build's compiler side directory, never an earlier release.
                var debugPath=Path.GetFullPath(Path.Combine(folder,product+"_BackUpThisFolder_ButDontShipItWithYourGame"));
                var verifyPath=Path.GetFullPath(Path.Combine(excluded,"Compilation"));
                string basePath=Path.GetFullPath("Builds")+Path.DirectorySeparatorChar;
                if(!debugPath.StartsWith(basePath) || !verifyPath.StartsWith(basePath))throw new BuildFailedException("Build path");
                if(Directory.Exists(debugPath))Directory.Move(debugPath,verifyPath);
                foreach(string file in new[]{"story.json","formal.json"})
                {
                    string copy=Path.Combine(stream,file);
                    if(File.Exists(copy))File.Move(copy,Path.Combine(excluded,file));
                }
                foreach(string file in Directory.GetFiles(stream,"*",SearchOption.AllDirectories))
                    if(!new[]{"campaign.json","ui.json","FONT-LICENSE.txt"}.Contains(Path.GetFileName(file)))
                        throw new BuildFailedException("Unapproved streaming file "+file);
            }
        }
    }
}
