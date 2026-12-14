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
        public NarrativeManager Narrative => story;
        public bool InTransition => busy;
        public string StoragePath => storage;

        void Start()
        {
            Application.targetFrameRate=60;
            storage=Path.Combine(Application.persistentDataPath,"V01");
            #if GK_ACCEPTANCE || UNITY_EDITOR
            string[] args=Environment.GetCommandLineArgs();
            int test=Array.IndexOf(args,"-gatekeeper-test");
            if(test>=0)
            {
                Guid id=test+1<args.Length&&Guid.TryParse(args[test+1],out Guid supplied)?supplied:Guid.NewGuid();
                storage=Path.Combine(Application.temporaryCachePath,"GatekeeperTests",id.ToString("N"));
            }
            #endif
            try
            {
                Configure(stage,typeface,audioDesk);
                var json=File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"story.json"));
                story=new NarrativeManager(json);
                saves=new SaveShelf(storage,json);
                ReadPreferences();
                Home();
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                if(!overlay) { labels=new InterfaceText{cover="menu",quit="退出游戏"};Layout(); }
                Fatal(e.Message);
            }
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
            Close();
            busy=false;
            autoplay=false;
            play.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            toast.gameObject.SetActive(false);
            curtain.color=Color.clear;
            bool manual=false;
            for(int i=1;i<=3;i++)manual|=saves.Info(i).occupied;
            archiveButton.gameObject.SetActive(manual);
            bool canLoad=manual||saves.Info(0).occupied;
            continueButton.interactable=canLoad;
            continueButton.GetComponentInChildren<TextMeshProUGUI>().color=canLoad?ivory:A(dim,.45f);
            audioDesk.Music(labels.theme,1);
            audioDesk.Ambience("");
        }

        void Notice(string text)
        {
            toastLabel.text=text;
            toast.gameObject.SetActive(true);
            noticeTime=2.5f;
        }

        void NewRun()
        {
            if(saves.Info(0).occupied)
                Confirm("开始新游戏","新进度将替换自动存档。三个手动存档和已解锁的结局会保留。",Begin,Close);
            else Begin();
        }

        void Begin()
        {
            autoplay=false;
            actor.enabled=false;
            backdrop.enabled=false;
            audioDesk.Music("",.5f);audioDesk.Ambience("");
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
            try { story.Restore(saves.Load(slot)); }
            catch(Exception e) { Notice(e.Message);return; }
            autoplay=false;
            var s=story.State;
            SetArt(backdrop,s.background);
            SetActor(s.portrait,s.x,s.y,s.width,s.height);
            audioDesk.Music(s.music,.7f);
            audioDesk.Ambience(s.ambience);
            Run(null,true);
        }

        void Run(Action change,bool restored=false)
        {
            if(busy)return;
            Close();
            toast.gameObject.SetActive(false);
            try { change?.Invoke(); }
            catch(Exception e) { Debug.LogException(e); Fatal(e.Message);return; }
            busy=true;
            menu.gameObject.SetActive(false);
            play.gameObject.SetActive(true);
            page.gameObject.SetActive(false);
            ClearRows(actions);
            try { saves.Save(0,story.State); }
            catch(Exception e) { Notice(e.Message); }
            StartCoroutine(ShowPage(restored));
        }

        static void SetArt(RawImage target,string name)
        {
            target.texture=Art(name);
            target.enabled=target.texture;
            target.color=Color.white;
        }

        void SetActor(string name,float x,float y,float w,float h)
        {
            SetArt(actor,name);
            if(actor.enabled) Place(actor.rectTransform,x,y,w,h);
        }

        static IEnumerator Fade(Graphic g,float from,float to,float seconds)
        {
            for(float t=0;t<seconds;t+=Time.unscaledDeltaTime)
            {
                g.color=A(g.color,Mathf.SmoothStep(from,to,t/seconds));
                yield return null;
            }
            g.color=A(g.color,to);
        }

        IEnumerator ShowPage(bool restored)
        {
            foreach(var e in story.Effects)
            {
                switch(e.type)
                {
                    case "background": SetArt(backdrop,e.asset); break;
                    case "portrait":
                        bool show=!string.IsNullOrEmpty(e.asset);
                        float length=actor.enabled&&show?e.seconds*.5f:e.seconds;
                        if(actor.enabled)yield return Fade(actor,actor.color.a,0,length);
                        SetActor(e.asset,e.x,e.y,e.width,e.height);
                        if(show) yield return Fade(actor,0,1,length);
                        break;
                    case "sound":audioDesk.Play(e.asset);break;
                    case "music":audioDesk.Music(e.asset,e.seconds);break;
                    case "ambience":audioDesk.Ambience(e.asset);break;
                    case "clue":audioDesk.Play("clue");Notice("已获得线索    "+story.GetClue(e.asset).name);break;
                    case "fade":
                        curtain.color=A(Color.black,e.value=="in"?1:0);
                        yield return Fade(curtain,curtain.color.a,e.value=="in"?0:1,e.seconds);
                        break;
                }
            }
            // A standalone fade-out should never leave the next interactive page inaccessible.
            if(curtain.color.a>.01f) yield return Fade(curtain,curtain.color.a,0,.25f);
            var n=story.Current;
            if(n.pauseAuto || n.type=="ending")autoplay=false;
            page.gameObject.SetActive(true);
            speaker.text=string.IsNullOrEmpty(n.speaker)?labels.narrator:n.speaker;
            noteCount.text=labels.notes+"  "+story.State.clues.Count;
            line.text=n.text;
            line.maxVisibleCharacters=int.MaxValue;
            line.ForceMeshUpdate();
            count=line.textInfo.characterCount;
            letters=restored||n.type!="dialogue"?count:0;
            line.maxVisibleCharacters=(int)letters;
            dwell=0;
            line.gameObject.SetActive(n.type!="choice");
            if(n.type=="choice") Options(0);
            if(n.type=="investigate")
                foreach(var item in story.Hotspots)Hotspot(item);
            busy=false;
            UpdateHint();
            if(n.type=="ending") Ending();
        }

        void UpdateHint()
        {
            bool speech=story.Current.type=="dialogue";
            mode.text=autoplay?"自动播放中":labels.auto;
            mode.color=autoplay?gold:ivory;
            indicator.enabled=speech&&letters>=count;
            hint.text=speech?(letters>=count?(autoplay?"自动继续":labels.next):"点击显示全文"):
                story.Current.type=="choice"?"请选择一项":"点击场景中的标记调查";
        }

        void Advance()
        {
            if(story.Current.type!="dialogue")return;
            if(letters<count)
            {
                letters=count; line.maxVisibleCharacters=count;dwell=0; UpdateHint();
            }
            else Run(story.Advance);
        }

        void ToggleAuto() { autoplay=!autoplay;dwell=0;UpdateHint(); }

        void Update()
        {
            if(toast && toast.gameObject.activeSelf && (noticeTime-=Time.unscaledDeltaTime)<=0)
                toast.gameObject.SetActive(false);
            if(busy || !overlay)return;
            if(UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true)
            {
                if(overlay.gameObject.activeSelf)back?.Invoke();
                else if(play.gameObject.activeSelf)Pause(); else AskQuit();
                return;
            }
            if(menu.gameObject.activeSelf){ if((Time.frameCount&1)==0)embers.Refresh();return; }
            if(overlay.gameObject.activeSelf || story.Current.type!="dialogue")return;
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
            var r=Box(actions,item.id,item.x,item.y,item.width,item.height);
            Sign(r,"Shadow",Mark.Glow,-8,item.height*.45f,item.width+16,item.height*.64f,A(Color.black,.86f));
            ArtBox(r,"Object",0,0,item.width,item.height,item.image);
            float width=Mathf.Max(200,item.width);
            float left=Mathf.Clamp(item.x+(item.width-width)/2,20,1900-width)-item.x;
            float top=item.y+item.height>645?-65:item.height+8;
            var tab=Btn(r,"Inspect",item.name,left,top,width,57,()=>Inspect(item),true,25,Mark.Compass);
            var hit=Part<Image>(r);hit.color=Color.clear;
            Click(hit,()=>Inspect(item)).targetGraphic=tab.targetGraphic;
        }
    }
}
