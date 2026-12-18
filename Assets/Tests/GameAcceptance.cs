#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gatekeeper.Tests
{
    // Compiled out of the shipping build. Operates through the actual Canvas raycaster.
    public sealed partial class GameAcceptance : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if(Flag("-gatekeeper-test")||Flag("-v04-test"))
                new GameObject("Acceptance").AddComponent<GameAcceptance>();
        }

        GatekeeperGame game;
        Transform stage;
        string folder;
        int checks;
        readonly List<string> log=new List<string>();
        float deadline;
        bool ended;
        static bool Flag(string name)=>Array.IndexOf(Environment.GetCommandLineArgs(),name)>=0;
        NarrativeManager Story=>game.Narrative;
        string Node=>Story.Current.id;
        const string menu="TitleScreen/", ui="Narrative/Page/", win="Overlay/Window/";
        const string world="Narrative/Viewport/Scenery/";
        void Start()
        {
            Application.runInBackground=true;
            deadline=Time.realtimeSinceStartup+(Flag("-v04-test")?900:240);
            game=FindAnyObjectByType<GatekeeperGame>();
            stage=game.transform.Find("Stage");
            string root=Application.isEditor?Directory.GetCurrentDirectory():
                Directory.GetParent(Application.dataPath).Parent.Parent.FullName;
            folder=Path.Combine(root,"Builds","Verification","V03A",Application.isEditor?"EditorRun":"PlayerRun");
            if(Flag("-v04-test"))folder=Path.Combine(root,"Builds","Verification","V041",Application.isEditor?"Play":"Windows-"+PathName);
            if(!Application.isEditor && Flag("-v04-test") && Flag("-doc-matrix"))
                folder=Path.Combine(root,"Builds","Verification","V05C","Matrix",Screen.width+"x"+Screen.height,PathName);
            if(Flag("-ui-review"))
            {
                string pass=Flag("-ui-final")?"Final":Flag("-ui-second")?"Round2":"Round1";
                folder=Path.Combine(root,"Builds","Verification","Manuscript",pass,Screen.width+"x"+Screen.height,PathName);
            }
            if(Flag("-motion") || Flag("-motion-route"))
                folder=Path.Combine(root,"Builds","Verification",Flag("-cover-return")?"Return":"Motion",Flag("-motion")?"Preview":"Journey");
            if(Flag("-lift-film")||Flag("-lift-timing")||Flag("-lift-journey"))
                folder=Path.Combine(root,"Builds","Verification","Lift",Flag("-lift-film")?"Film":Flag("-lift-timing")?"Timing":"Journey");
            if(Flag("-close-book"))
                folder=Path.Combine(root,"Builds","Verification","Close",CloseMode);
            if(Flag("-desk-review"))
                folder=Path.Combine(root,"Builds","Verification","V070",Flag("-desk-final")?"Final":Flag("-desk-second")?"Review":"First",
                    Screen.width+"x"+Screen.height,PathName);
            Directory.CreateDirectory(folder);
            Application.logMessageReceived+=OnLog;
            StartCoroutine(Run());
        }
        void Update()
        {
            if(Time.realtimeSinceStartup>deadline)End("Timeout");
            if(observeLeaves)ObserveLeaves();
        }
        void OnLog(string msg,string trace,LogType type)
        {
            if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert||msg.Contains("was not found in the"))
                End(msg+"\n"+trace);
        }
        void End(string error,bool alreadyClosing=false)
        {
            if(ended)return;
            ended=true;
            Application.logMessageReceived-=OnLog;
            string summary=(error==null?"PASS ":"FAIL ")+checks+" checks "+error;
            log.Add(summary);
            string report=Flag("-test-save")?"BeforeExit":Flag("-test-load")?"AfterRestart":Flag("-test-display")?"Display":"Acceptance";
            if(Flag("-v04-test"))report=PathName;
            if(Flag("-test-preview"))report="NodePreview";
            if(Flag("-from-v01"))report="LegacyImport";
            if(Flag("-from-v02"))report="V02Import";
            if(Flag("-test-formal"))report="Formal";
            if(Flag("-test-act"))report="Preview-"+PreviewAct;
            File.WriteAllLines(Path.Combine(folder,report+".txt"),log);
            Debug.Log("[QA] "+summary);
            if(alreadyClosing)return;
            int code=error==null?0:1;
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
            #else
            Application.Quit(code);
            #endif
        }
        void Check(bool ok,string msg)
        {
            if(!ok)throw new Exception("Failed: "+msg);
            checks++;
            log.Add("OK "+msg);
        }
        Transform Find(string path)
        {
            var t=stage.Find(path);
            Check(t && t.gameObject.activeInHierarchy,"Visible "+path);
            return t;
        }
        IEnumerator Tap(string name,bool duringCue=false)
        {
            if(!duringCue)while(game.InTransition)yield return null;
            yield return null; Canvas.ForceUpdateCanvases();
            var r=(RectTransform)Find(name);
            var pos=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));
            var e=new PointerEventData(EventSystem.current){position=pos,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(e,hits);
            Check(hits.Count>0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==r.gameObject,
                "Hit "+name+" @ "+pos+" first="+(hits.Count>0?hits[0].gameObject.name:"none"));
            ExecuteEvents.Execute(r.gameObject,e,ExecuteEvents.pointerClickHandler);
        }
        IEnumerator Shot(string name)
        {
            while(game.InTransition)yield return null;
            yield return null;
            yield return null; Canvas.ForceUpdateCanvases();
            foreach(var text in game.GetComponentsInChildren<TextMeshProUGUI>())
                if(text.isTextTruncated)throw new Exception("Overflow "+text.name+" "+text.text);
            if(Application.isEditor)yield break;
            yield return new WaitForEndOfFrame();
            var capture=CaptureFrame();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),capture.EncodeToPNG());
            Destroy(capture);
        }

        // A hidden Windows swap chain can return black. Only the capture pass uses the camera.
        // Keep every interaction and raycast on the original overlay canvas.
        Texture2D CaptureFrame()
        {
            if(!Flag("-offscreen-shots"))return ScreenCapture.CaptureScreenshotAsTexture();
            var canvas=game.GetComponent<Canvas>();
            var camera=Camera.main;
            var oldMode=canvas.renderMode;
            var oldCamera=canvas.worldCamera;
            var oldTarget=RenderTexture.active;
            var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;
                Canvas.ForceUpdateCanvases();
                var request=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest {destination=target};
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,request);
                RenderTexture.active=target;
                var frame=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                frame.Apply();
                return frame;
            }
            finally
            {
                RenderTexture.active=oldTarget;
                canvas.worldCamera=oldCamera;
                canvas.renderMode=oldMode;
                Canvas.ForceUpdateCanvases();
                RenderTexture.ReleaseTemporary(target);
            }
        }
        IEnumerator Ready()
        {
            while(game.InTransition)
            {
                yield return null;
                if(!Application.isEditor && !Flag("-test-save") && !Flag("-test-load"))
                    yield return CaptureCue();
            }
            yield return null;
        }
        IEnumerator Until(string id)
        {
            for(int i=0;i<25&&Node!=id;i++)
            {
                Check(Story.Current.type=="dialogue","Conversation "+Node);
                var prev=Node;
                yield return Tap(ui+"Advance");
                if(Node==prev) yield return Tap(ui+"Advance");
                yield return Ready();
            }
            Check(Node==id,"At "+id);
        }

        IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(.8f);
            Check(EventSystem.current.currentInputModule is UnityEngine.InputSystem.UI.InputSystemUIInputModule,"Input module");
            #if UNITY_EDITOR
            if(Flag("-test-preview")){yield return PreviewChecks();End(null);yield break;}
            if(Flag("-test-act")){yield return ActPreviewChecks();End(null);yield break;}
            #else
            if(Flag("-ui-workshop")){yield return WorkshopReview();End(null);yield break;}
            Check(!stage.Find("Development"),"No debug UI in non-development player");
            #endif
            if(Flag("-close-book")){yield return CheckClosing();yield break;}
            if(Flag("-lift-film")||Flag("-lift-timing")){yield return LiftCheck(Flag("-lift-film"));End(null);yield break;}
            observeLeaves=Flag("-motion-route")||Flag("-motion");
            if(Flag("-motion")){yield return Film();End(null);yield break;}
            if(Flag("-v04-test")){yield return CampaignWalk();End(null);yield break;}
            if(Flag("-test-formal")){yield return FormalPlay();End(null);yield break;}
            yield return Tap(menu+"SwitchStory");
            Check(Find(menu+"Version").GetComponent<TMP_Text>().text.Contains("V0.2"),"V0.2 menu selected");
            if(Flag("-test-load"))
            {
                Check(Find(menu+"Continue").GetComponent<Button>().interactable,"Cold launch found autosave");
                yield return Tap(menu+"Continue");yield return Ready();
                Check(Node=="TEST_SAVE_A" && Story.State.clues.Count==1 && Story.GetVar("route")=="A","Cold resume");
                if(Flag("-from-v01"))
                    Check(Story.State.darkness==0 && Story.State.glow==0,"V0.1 defaults preserved");
                else CheckLight();
                Check(Story.Effects.Count==0 && Story.State.portrait=="figure" && Story.State.background=="mist","No repeated events");
                yield return Tap(ui+"Pause"); yield return Tap(win+"Home");
                yield return Tap(menu+"Archive"); yield return Tap(win+"Slot3");yield return Ready();
                Check(Node=="TEST_SAVE_A" && Story.State.clues.Count==1 && Story.GetVar("route")=="A","Cold manual save");
                yield return Until("TEST_INVESTIGATE_02");
                yield return Tap(world+"Hotspots/TEST_BOOK");
                yield return Tap(win+"Collect");yield return Ready();
                Check(Story.State.clues.Count==1 && Story.State.consumed.Count==2,"Cold no duplicate");
                yield return Until("TEST_END_A");
                yield return Tap(win+"Home");
                Check(Find(menu+"Continue").GetComponent<Button>().interactable,"Returned to title after reboot");
                End(null);yield break;
            }
            Check(!Find(menu+"Continue").GetComponent<Button>().interactable,"No invented save");
            if(Flag("-test-save"))
            {
                yield return Tap(menu+"New");yield return Ready();
                yield return Until("TEST_INVESTIGATE_01");
                yield return Tap(world+"Hotspots/TEST_LETTER"); yield return Tap(win+"Collect");yield return Ready();
                yield return Until("TEST_CHOICE");yield return Tap(ui+"ChoicesAndItems/Choice0"); yield return Ready();
                yield return Until("TEST_SAVE_A");yield return Tap(ui+"Pause");
                yield return Tap(win+"Save"); yield return Tap(win+"Slot3");
                Check(File.Exists(Path.Combine(game.StoragePath,"slot3.json")),"Saved slot 3");
                yield return Tap(win+"Quit"); yield return Tap(win+"Confirm");
                End(null);yield break;
            }
            if(Flag("-test-display"))
            {
                yield return Tap(menu+"Settings"); yield return Tap(win+"ModeToggle"); yield return Tap(win+"Apply");
                yield return new WaitForSecondsRealtime(1);
                Check(Screen.fullScreen,"Fullscreen mode "+Screen.width+"x"+Screen.height);
                yield return Tap(menu+"Settings"); yield return Tap(win+"ModeToggle");
                yield return Tap(win+"Smaller");yield return Tap(win+"Smaller");yield return Tap(win+"Apply");
                yield return new WaitForSecondsRealtime(1);
                Check(!Screen.fullScreen && Screen.width==1280 && Screen.height==720,"Window mode 1280x720");
                End(null);yield break;
            }
            yield return Shot("01-menu");
            yield return Feedback();
            yield return Tap(menu+"Settings");
            yield return Shot("02-settings");
            var master=Find(win+"Master").GetComponent<Slider>();
            master.value=66;
            Find(win+"Speed").GetComponent<Slider>().value=40;
            yield return Tap(win+"ModeToggle");yield return Tap(win+"ModeToggle");yield return Tap(win+"Smaller");yield return Tap(win+"Larger");yield return Tap(win+"Apply");
            Check(File.Exists(Path.Combine(game.StoragePath,"settings.json")),"Settings persisted");
            yield return Tap(menu+"Settings");
            Check(Find(win+"Master").GetComponent<Slider>().value==66,"Master volume");
            yield return Tap(win+"Cancel");yield return Tap(menu+"Credits"); yield return Tap(win+"Return");
            yield return Tap(menu+"Quit"); yield return Tap(win+"Cancel");
            for(int route=0;route<2;route++)
            {
                string branch=route==0?"A":"B";
                yield return Tap(menu+"New");
                if(route==1)yield return Tap(win+"Confirm");
                yield return Ready();
                Check(Node=="TEST_EVENT_01","New game");
                var body=Find(ui+"Body").GetComponent<TextMeshProUGUI>();
                Check(body.maxVisibleCharacters<body.textInfo.characterCount,"Typing");
                yield return Tap(ui+"Advance");
                Check(body.maxVisibleCharacters==body.textInfo.characterCount && Node=="TEST_EVENT_01","Reveal");
                if(route==0)
                {
                    yield return Shot("03-dialogue");
                    Check(game.GetComponents<AudioSource>().Count(a=>a.loop&&a.clip)>=2,"Music & wind loops");
                    yield return Tap(ui+"Auto");
                    yield return new WaitForSecondsRealtime(2.1f);
                    Check(Node=="TEST_EVENT_02","Auto advance");
                    yield return Tap(ui+"Auto");
                }
                yield return Until("TEST_INVESTIGATE_01");
                CheckLight();
                Check(Find(world+"Foreground/TEST_LETTER/Object").GetComponent<RawImage>().texture.name=="letter","Art & hotspot are distinct");
                if(route==0)
                {
                    yield return Tap(world+"Hotspots/TEST_LETTER");
                    yield return Tap(win+"Close");yield return Ready();
                    Check(!stage.Find("Overlay").gameObject.activeSelf && Story.State.clues.Count==0,"Inspection close grants nothing");
                }
                if(route==0) yield return Shot("04-investigate");
                yield return Tap(world+"Hotspots/TEST_LETTER");
                if(route==0)yield return Shot("05-letter");
                yield return Tap(win+"Collect");yield return Ready();
                Check(stage.Find("Narrative/Viewport/Scenery").localScale==Vector3.one,"Shake settled");
                Check(Story.State.clues.Count==1,"First clue");
                if(route==0)yield return Shot("06-reward");
                yield return Tap(ui+"Notes");
                Check(Find(win+"Name").GetComponent<TMP_Text>().text=="TEST_CLUE","Clue window");
                yield return Tap(win+"Close");
                yield return Tap(ui+"History");
                yield return Tap(win+"Prev");yield return Tap(win+"Next"); yield return Tap(win+"Close");
                yield return Until("TEST_CHOICE");
                Check(Story.Options.Count==2,"Two options");
                CheckLight();
                if(route==0)yield return Shot("07-choices");
                yield return Tap(ui+"ChoicesAndItems/Choice"+route); yield return Ready();
                Check(Story.GetVar("route")==branch,"Route "+branch);
                yield return Until("TEST_SAVE_"+branch);
                yield return Tap(ui+"Advance");
                yield return Shot("08-branch-"+branch);
                string before=JsonUtility.ToJson(Story.State);
                CheckLight();
                yield return Tap(ui+"Pause"); yield return Tap(win+"Save"); yield return Tap(win+"Slot"+(route+1));
                Check(File.Exists(Path.Combine(game.StoragePath,"slot"+(route+1)+".json")),"Manual save");
                yield return Tap(win+"Home");
                string backup=File.ReadAllText(Path.Combine(game.StoragePath,"auto.json.bak"));
                yield return Tap(menu+"Continue");yield return Ready();
                Check(backup==File.ReadAllText(Path.Combine(game.StoragePath,"auto.json.bak")),"Resume kept previous autosave backup");
                Check(JsonUtility.ToJson(Story.State)==before&&Story.Effects.Count==0,"Resume exact state");
                yield return Tap(ui+"Pause");yield return Tap(win+"Load");
                if(route==0)yield return Shot("09-saves");
                yield return Tap(win+"Slot"+(route+1));yield return Ready();
                Check(JsonUtility.ToJson(Story.State)==before&&Story.Effects.Count==0,"Manual load exact state");
                CheckLight();
                Check(Find(world+"Portraits/Portrait").GetComponent<RawImage>().texture.name==Story.State.portrait,"Portrait restored");
                Check(Find(world+"Backdrops/Background").GetComponent<RawImage>().texture.name==Story.State.background,"Backdrop restored");
                yield return Until("TEST_INVESTIGATE_02");
                yield return Tap(world+"Hotspots/TEST_BOOK/Inspect");yield return Tap(win+"Collect");yield return Ready();
                Check(Story.State.clues.Count==1&&Story.Effects.All(e=>e.type!="clue"),"De-duplicated");
                yield return Until("TEST_END_"+branch);
                Check(Story.State.endings.Count==route+1,"Ending union");
                yield return Shot("10-ending-"+branch);
                yield return Tap(win+"Home");yield return Ready();
                Check(Find(menu+"Continue").GetComponent<Button>().interactable,"Back at menu");
            }
            Check(crossed && captioned && tremor && dimmed && sawPanel && faded && portraitFade && expanded && contracted,
                $"Intermediate frames cross={crossed} caption={captioned} shake={tremor} exposure={dimmed} dialogue={sawPanel} fade={faded} portrait={portraitFade} open={expanded} close={contracted}");
            End(null);
        }
    }
}
#endif

