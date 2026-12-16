using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame : MonoBehaviour
    {
        NarrativeManager story;
        SaveShelf saves;
        bool busy, autoplay;
        float letters, dwell, noticeTime;
        int count;
        Action back;
        string storage;
        bool sample, legacy, legacyTest;
        bool Official => story?.Campaign != null;
        CampaignUI UI => story.Campaign.ui;
        string StoryFolder => legacy ? SaveFolder(sample) : Path.Combine(storage,"FourHundred","StoryV1_1");
        public const string FormalFile="formal.json", SampleFile="story.json";
        #if UNITY_EDITOR
        public const string PreviewNodeKey="Gatekeeper.PreviewNode", PreviewSampleKey="Gatekeeper.PreviewSample";
        #endif
        public NarrativeManager Narrative => story;
        public bool InTransition => busy || windowMotion!=null;
        string SaveFolder(bool useSample)=>useSample?storage:Path.Combine(storage,"FourHundred");
        public string StoragePath => StoryFolder;

        #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Only rename this player's window. Unity's product name also determines the old save path.
        [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string className,string caption);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
        [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        static extern bool SetWindowText(IntPtr window,string text);

        void SetPlayerTitle()
        {
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            IntPtr window=IntPtr.Zero;
            while((window=FindWindowEx(IntPtr.Zero,window,"UnityWndClass",null))!=IntPtr.Zero)
            {
                GetWindowThreadProcessId(window,out uint pid);
                if(pid==process.Id) { SetWindowText(window,labels.title+"："+labels.subtitle); return; }
            }
        }
        #endif

        void Start()
        {
            Application.targetFrameRate=60;
            storage=Path.Combine(Application.persistentDataPath,"V01");
            #if UNITY_EDITOR || DEBUG
            storage=Path.Combine(Application.persistentDataPath,"Workshop");
            #endif
            #if UNITY_EDITOR
            string preview=UnityEditor.SessionState.GetString(PreviewNodeKey,"");
            sample=!string.IsNullOrEmpty(preview) && UnityEditor.SessionState.GetBool(PreviewSampleKey,false);
            UnityEditor.SessionState.EraseString(PreviewNodeKey);
            UnityEditor.SessionState.EraseBool(PreviewSampleKey);
            legacy = !string.IsNullOrEmpty(preview);
            if(!string.IsNullOrEmpty(preview))
                storage=Path.Combine(Application.temporaryCachePath,"GatekeeperPreview",Guid.NewGuid().ToString("N"));
            #endif
            #if GK_ACCEPTANCE || UNITY_EDITOR
            string[] args=Environment.GetCommandLineArgs();
            int test=Array.IndexOf(args,"-gatekeeper-test");
            legacyTest = test>=0;
            legacy |= legacyTest;
            if (test<0) test=Array.IndexOf(args,"-v04-test");
            if(test>=0)
            {
                Guid id=test+1<args.Length&&Guid.TryParse(args[test+1],out Guid supplied)?supplied:Guid.NewGuid();
                storage=Path.Combine(Application.temporaryCachePath,"GatekeeperTests",id.ToString("N"));
            }
            #endif
            try
            {
                Configure(stage,typeface,audioDesk);
                #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                SetPlayerTitle();
                #endif
                SelectStory(sample);
                ReadPreferences();
                Home();
                #if UNITY_EDITOR || DEBUG
                if(Debug.isDebugBuild || Application.isEditor)BuildWorkshop();
                #endif
                #if UNITY_EDITOR
                if(!string.IsNullOrEmpty(preview))JumpForPreview(preview);
                #endif
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-art-preview")>=0)OpenArtPreview();
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                if(!overlay) { labels=new InterfaceText{cover="menu",quit="退出游戏"};Layout(); }
                Fatal(e.Message);
            }
        }

        void SelectStory(bool useSample)
        {
            var json=File.ReadAllText(Path.Combine(Application.streamingAssetsPath,legacy?(useSample?SampleFile:FormalFile):"campaign.json"));
            var nextStory=new NarrativeManager(json);
            var nextSaves=new SaveShelf(legacy ? SaveFolder(useSample) : Path.Combine(storage,"FourHundred","StoryV1_1"),json);
            story=nextStory;
            BindRoom(Official);
            menu.Find("ArtPreview").gameObject.SetActive(Official);
            saves=nextSaves;
            sample=useSample;
            versionLabel.text=sample?labels.sampleVersion:labels.version;
            storySwitchLabel.text=sample?labels.toFormal:labels.toSample;
            #if UNITY_EDITOR || DEBUG || GK_ACCEPTANCE
            storySwitchLabel.transform.parent.gameObject.SetActive(legacyTest || Application.isEditor || Debug.isDebugBuild);
            if(legacy)
            {
                labels.credits=labels.title+"："+labels.subtitle+"\n"+labels.english+"\n\n《断界》项目组";
                labels.notes="线索记录";labels.theme="music";labels.ending="测试结局";labels.returnMenu="返回主菜单";
            }
            if(legacyTest)versionLabel.text=sample?"V0.2    ·    演出测试":"V0.3-A    ·    五幕预览";
            if(!legacyTest)
            {
                storySwitchLabel.text=Official?"切换至五幕预览":sample?"切换至正式剧情":"切换至 V0.2 演出测试";
                versionLabel.text=Official?labels.version:sample?"V0.2    ·    演出测试":"V0.3-A    ·    五幕预览";
            }
            #else
            storySwitchLabel.transform.parent.gameObject.SetActive(false);
            #endif
            menu.Find("New/Text").GetComponent<TextMeshProUGUI>().text=Official?UI.main_menu[0]:labels.start;
            menu.Find("Continue/Text").GetComponent<TextMeshProUGUI>().text=Official?UI.main_menu[1]:labels.resume;
            menu.Find("Archive/Caption").GetComponent<TextMeshProUGUI>().text=Official?UI.pause[2]:"读取存档";
        }

        void SwitchStory()
        {
            bool wasLegacy=legacy;
            try {
                if(legacyTest) SelectStory(!sample);
                else { legacy=!sample; SelectStory(wasLegacy && !sample); ReadPreferences(); }
            }
            catch(Exception error) { legacy=wasLegacy; Notice("未切换剧情  "+error.Message);return; }
            #if UNITY_EDITOR || DEBUG
            if(tools) { nodeSearch.text=variable.text=newValue.text="";nodeOffset=stateOffset=0; }
            #endif
            Home();
        }

        void Fatal(string msg)
        {
            busy=false;
            curtain.color=Color.clear;
            var r=Modal("数据载入失败",1200,670,null);
            Label(r,"Reason",msg,75,148,1050,332,27,ivory);
            Btn(r,"Exit","退出游戏",440,530,320,78,Quit,true);
        }

        static void ClearRows(Transform parent)
        {
            for(int i=parent.childCount-1;i>=0;i--)
            {
                var row=parent.GetChild(i);
                row.gameObject.SetActive(false);
                row.SetParent(null);
                Destroy(row.gameObject);
            }
        }

        void Home()
        {
            CancelExecution();
            Close();
            busy=false;
            autoplay=false;
            showingPanel=false;
            PanelPose(0);
            page.gameObject.SetActive(false);
            play.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            toast.gameObject.SetActive(false);
            curtain.color=Color.clear;
            var auto=saves.Info(0);
            bool manual=auto.occupied&&!auto.valid;
            bool canLoad=auto.valid;
            for(int i=1;i<=3;i++)
            {
                var slot=saves.Info(i);
                manual|=slot.occupied;
                canLoad|=slot.valid;
            }
            archiveButton.gameObject.SetActive(manual);
            continueButton.interactable=canLoad;
            var empty=Label(menu,"Empty",Official?UI.no_continue:"",650,584,414,56,23,dim,TextAlignmentOptions.Left);
            empty.gameObject.SetActive(Official && !manual && !canLoad);
            continueButton.GetComponentInChildren<TextMeshProUGUI>().color=canLoad?ivory:A(dim,.45f);
            audioDesk.Music(Official?"mus_routine":labels.theme,1);
            audioDesk.Ambience(Official?"amb_room":"");
        }

        void Notice(string text)
        {
            toastLabel.text=text;
            toast.gameObject.SetActive(true);
            noticeTime=2.5f;
        }

        void NewRun()
        {
            if(Official && saves.Info(0).occupied)
            {
                CampaignConfirm(UI.main_menu[0],UI.new_game_confirmation,UI.new_game_buttons,Begin,Close);return;
            }
            if(saves.Info(0).occupied)
                Confirm(labels.start,sample?"新进度将替换测试自动存档。三个手动存档和已解锁的测试结局会保留。":
                    "将替换五幕预览的自动存档。手动存档和 V0.2 测试进度会保留。",Begin,Close);
            else Begin();
        }

        void Begin()
        {
            autoplay=false;
            if(!Official)ApplyState(null,.5f);
            Run(()=>
            {
                story.Start();
                foreach(string id in saves.Endings)
                    if(!story.State.endings.Contains(id))story.State.endings.Add(id);
            });
        }

        void Resume()
        {
            if(saves.Info(0).valid) Load(0);
            else Slots(false);
        }

        void Load(int slot)
        {
            var info=saves.Info(slot);
            if(Official)
            {
                StoryState saved;
                try { saved=saves.Load(slot); }
                catch(Exception){Notice(UI.load_failure);return;}
                autoplay=false;
                Run(()=>story.Restore(saved),true,slot!=0 || info.error.Length>0);
                if(info.error.Length>0)Notice(info.error);
                return;
            }
            try { story.Restore(saves.Load(slot)); }
            catch(Exception e) { Notice(e.Message);return; }
            autoplay=false;
            ApplyState(story.State,.7f);
            // Reopening an intact autosave must not overwrite its distinct previous-page backup.
            Run(null,true,slot!=0 || info.error.Length>0);
            if(info.error.Length>0)Notice(info.error);
        }

        void Run(Action change,bool restored=false,bool autosave=true)
        {
            if(busy)return;
            if(Official)
            {
                var prior=story;
                story=story.Fork();
                try
                {
                    if(change==null && !restored) story=prior;
                    change?.Invoke();
                    if(autosave)saves.Save(0,story.State);
                }
                catch(Exception e)
                {
                    story=prior; autoplay=false;
                    if(e is IOException || e is UnauthorizedAccessException)
                    { Notice(UI.save_failure); return; }
                    if(e is InvalidOperationException){Notice(e.Message);return;}
                    Debug.LogException(e);Fatal(e.Message);return;
                }
                if(restored) ApplyState(story.State,string.IsNullOrEmpty(story.State.music)?0:.4f);
                else if(menu.gameObject.activeSelf)ApplyState(null,.4f);
                autosave=false; change=null;
            }
            if(LockInProgress || restored)CancelExecution();
            Close();
            toast.gameObject.SetActive(false);
            try { change?.Invoke(); }
            catch(Exception e) { Debug.LogException(e); Fatal(e.Message);return; }
            busy=true;
            menu.gameObject.SetActive(false);
            play.gameObject.SetActive(true);
            pageGroup.blocksRaycasts=false;
            ClearRows(actions);
            if(!Official) ClearRows(foreground);
            ClearRows(regions);
            try { if(autosave)saves.Save(0,story.State); }
            catch(Exception e) { Notice(e.Message); }
            StartCoroutine(ShowPage(restored));
        }

        void SetArt(RawImage target,string name)
        {
            target.texture=InRoom?RoomArt.Lookup(name):Art(name);
            target.enabled=target.texture;
            target.color=Color.white;
        }

        void SetActor(string name,float x,float y,float w,float h)
        {
            if(InRoom){Pose(actor,name,960);return;}
            SetArt(actor,name);
            if(actor.enabled) Place(actor.rectTransform,x,y,w,h);
        }

        void PaintPage(bool restored)
        {
            var n=story.Current;
            if(n.pauseAuto || n.type=="ending")autoplay=false;
            page.gameObject.SetActive(true);
            advanceTarget.raycastTarget=n.type=="dialogue";
            speaker.text=string.IsNullOrEmpty(n.speaker)?labels.narrator:n.speaker;
            noteCount.text=labels.notes+"  "+story.State.clues.Count;
            line.text=n.text;
            line.gameObject.SetActive(n.type!="choice");
            line.maxVisibleCharacters=int.MaxValue;
            if(n.type!="choice")line.ForceMeshUpdate();
            count=n.type=="choice"?0:line.textInfo.characterCount;
            letters=restored||n.type!="dialogue"?count:0;
            line.maxVisibleCharacters=(int)letters;
            dwell=0;
            if(Official) {line.fontSizeMax=preferences.large?43:36;CampaignPage();}
            else if(n.type=="choice") Options(0);
            if(n.type=="investigate")
                foreach(var item in story.Hotspots)Hotspot(item);
            UpdateHint();
        }

        void UpdateHint()
        {
            bool speech=story.Current.type=="dialogue";
            if(Official && !story.GateMet) autoplay=false;
            mode.text=autoplay?"自动播放中":labels.auto;
            mode.color=autoplay?gold:ivory;
            indicator.enabled=speech&&letters>=count;
            hint.text=speech?(letters>=count?(autoplay?"自动继续":labels.next):"点击显示全文"):
                story.Current.type=="choice"?"请选择一项":"点击场景中的标记调查";
            if(Official && !story.GateMet)hint.text="请先核对必读文书";
            else if(Official && story.Current.type=="choice") hint.text=story.Options.Count==1?"确认后继续":"请选择一项";
        }

        void Advance()
        {
            if(story.Current.type!="dialogue")return;
            if(letters<count)
            {
                letters=count; line.maxVisibleCharacters=count;dwell=0; UpdateHint();
            }
            else if(Official && !story.GateMet){autoplay=false;Notice(UI.read_gate_prompt);}
            else Run(()=>story.Advance());
        }

        void ToggleAuto() { autoplay=!autoplay;dwell=0;UpdateHint(); }

        void Update()
        {
            if(!overlay)return;
            if(TickArtPreview())return;
            if(Official && UnityEngine.InputSystem.Keyboard.current?.f8Key.wasPressedThisFrame==true)RequestSkip();
            TickAtmosphere();
            #if UNITY_EDITOR || DEBUG
            if(TickWorkshop())return;
            #endif
            if(toast && toast.gameObject.activeSelf && (noticeTime-=Time.unscaledDeltaTime)<=0)
                toast.gameObject.SetActive(false);
            if(InTransition)return;
            if(UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true)
            {
                if(overlay.gameObject.activeSelf)back?.Invoke();
                else if(play.gameObject.activeSelf)Pause(); else AskQuit();
                return;
            }
            if(menu.gameObject.activeSelf){ if((Time.frameCount&1)==0)embers.Refresh();return; }
            if(LockInProgress || overlay.gameObject.activeSelf || story.Current.type!="dialogue")return;
            if(letters<count)
            {
                letters=Mathf.Min(count,letters+Time.unscaledDeltaTime*preferences.speed);
                line.maxVisibleCharacters=(int)letters;
                if(letters>=count)UpdateHint();
            }
            else
            {
                dwell+=Time.unscaledDeltaTime;
                indicator.rectTransform.anchoredPosition=new Vector2(1767,-1002+Mathf.Sin(Time.unscaledTime*3.5f)*4);
                if(autoplay&&dwell>=1.8f)Advance();
            }
        }

        void Options(int offset)
        {
            ClearRows(actions);
            Label(actions,"Question",story.Current.text,149,813,1622,59,31,ivory,TextAlignmentOptions.Left);
            for(int i=offset;i<Mathf.Min(story.Options.Count,offset+2);i++)
            {
                int selected=i;
                Btn(actions,"Choice"+i,story.Options[i].text,148+(i-offset)*827,880,797,72,
                    ()=>Run(()=>story.Choose(selected)),true,28);
            }
            if(offset>0)Btn(actions,"Prev","上一页",625,971,162,62,()=>Options(offset-2),false,24);
            if(offset+2<story.Options.Count)Btn(actions,"Next","下一页",813,971,162,62,()=>Options(offset+2),false,24);
        }

        void Hotspot(StoryItem item)
        {
            var prop=Box(foreground,item.id,item.x,item.y,item.width,item.height);
            Sign(prop,"Shadow",Mark.Glow,-8,item.height*.45f,item.width+16,item.height*.64f,A(Color.black,.86f));
            ArtBox(prop,"Object",0,0,item.width,item.height,item.image);
            var r=Box(regions,item.id,item.x,item.y,item.width,item.height);
            float width=Mathf.Max(200,item.width);
            width=Mathf.Min(1860,width);
            float left=Mathf.Clamp(item.x+(item.width-width)/2,20,1900-width)-item.x;
            float top=item.y+item.height>645?Mathf.Max(0,item.y-65)-item.y:item.height+8;
            var tab=Btn(r,"Inspect",item.name,left,top,width,57,()=>Inspect(item),true,25,Mark.Compass);
            var hit=Part<Image>(r);hit.color=Color.clear;
            Click(hit,()=>Inspect(item)).targetGraphic=tab.targetGraphic;
        }
    }
}
