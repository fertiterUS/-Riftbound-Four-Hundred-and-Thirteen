using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        void Close()
        {
            if(windowMotion!=null){StopCoroutine(windowMotion);windowMotion=null;}
            veil.alpha=1;
            overlay.gameObject.SetActive(false);
            ClearRows(overlay); back=null;
        }

        RectTransform Modal(string caption,float w,float h,Action onClose,bool inspect=false)
        {
            Close();
            toast.gameObject.SetActive(false);
            back=onClose;
            overlay.gameObject.SetActive(true);
            var window=Fill(overlay,"Window",(1920-w)/2,(1080-h)/2,w,h,ink,true).rectTransform;
            Sign(window,"Tint",Mark.Mist,0,0,w,h,A(Hex("28231D"),.72f));
            Sign(window,"Frame",Mark.Frame,0,0,w,h,brass);
            Sign(window,"Lining",Mark.Frame,10,10,w-20,h-20,A(brass,.38f));
            Label(window,"Title",caption,90,42,w-180,67,42,gold,TextAlignmentOptions.Center,12);
            Sign(window,"Ornament",Mark.Rule,w/2-270,118,540,22,brass);
            if(onClose!=null)
            {
                var x=Fill(window,"Close",w-103,30,70,70,A(brass,.07f));
                Sign(x.transform,"Cross",Mark.Back,24,24,22,22,gold);
                Click(x,onClose);
            }
            if(!inspect)OpenWindow(window,.16f,false);
            return window;
        }

        void Confirm(string title,string question,Action yes,Action no)
        {
            var r=Modal(title,890,470,no);
            Label(r,"Question",question,80,151,730,122,30,ivory);
            Btn(r,"Cancel","取消",125,315,290,77,no);
            Btn(r,"Confirm","确认",475,315,290,77,yes,true);
        }
        void Quit()
        {
            Application.Quit();
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
            #endif
        }
        void AskQuit()=>Confirm(labels.quit,"确定退出游戏吗？",Quit,Close);

        // Project only the heading. The author owns the rest of the credits and the source JSON.
        string DisplayCredits
        {
            get
            {
                if(!Official)return labels.title+"\n\n《断界》项目组";
                string source=story.Campaign.credits;
                string heading=UI.title+"\n"+UI.subtitle;
                return source.StartsWith(heading,StringComparison.Ordinal)
                    ? labels.title+source.Substring(heading.Length) : source;
            }
        }

        void Credits()
        {
            if(Official)
            {
                var w=Modal(labels.team,1250,995,Close);
                Label(w,"Credits",DisplayCredits,75,141,1100,600,31,ivory);
                string completed=string.Join("　",saves.Endings.ConvertAll(id=>
                    "《"+Array.Find(story.Campaign.endings,e=>id.EndsWith("_"+e.id,StringComparison.Ordinal)).title+"》"));
                Label(w,"Progress","已完成   "+saves.Endings.Count+" / 3     "+completed,72,748,1106,76,29,gold);
                Btn(w,"Return","返回",465,858,320,74,Close);
                return;
            }
            var r=Modal(labels.team,1020,725,Close);
            Label(r,"Credits",DisplayCredits,70,160,880,371,29,ivory);
            Label(r,"Progress",sample?"已解锁测试结局   "+saves.Endings.Count:labels.version,100,545,820,52,24,gold);
            Btn(r,"Return","返回",355,607,310,70,Close);
        }

        void Pause()
        {
            if(Official){CampaignPause();return;}
            var r=Modal(labels.pause,685,802,Close);
            Btn(r,"Resume","继续游戏",123,168,439,77,Close,true);
            Btn(r,"Save","手动存档",123,265,439,77,()=>Slots(true));
            Btn(r,"Load","读取存档",123,362,439,77,()=>Slots(false));
            Btn(r,"Settings",labels.preferences,123,459,439,77,Settings);
            Btn(r,"Home",labels.returnMenu,123,556,439,77,Home);
            Btn(r,"Quit",labels.quit,123,653,439,77,()=>Confirm(labels.quit,"确定退出游戏吗？下次启动可从存档继续。",Quit,Pause));
        }

        void BackToParent()
        {
            if(Official && play.gameObject.activeSelf && story.Reading)Reader();
            else if(play.gameObject.activeSelf)Pause();
            else Close();
        }

        void Slots(bool writing)
        {
            var r=Modal(writing?"手动存档":"读取存档",1190,825,BackToParent);
            for(int i=writing?1:0;i<=3;i++)
            {
                int slot=i;
                var info=saves.Info(i);
                string title=i==0?"自动存档":"手动存档  0"+i;
                float y=166+129*i-(writing?67:0);
                var b=Btn(r,"Slot"+i,"",84,y,1022,109,()=>
                {
                    if(!writing){
                        if(Official)CampaignConfirm(UI.pause[2],UI.load_confirmation,UI.load_buttons,()=>Load(slot),()=>Slots(false));
                        else Load(slot);
                        return;
                    }
                    void Store()
                    {
                        try { saves.Save(slot,story.State); if(Official && story.Reading)Reader();else Pause(); Notice(Official?UI.save_success:"已保存至    "+title); }
                        catch(Exception e) { Slots(true); Notice(Official?UI.save_failure:e.Message); }
                    }
                    if(info.occupied) Confirm("覆盖存档","确定将当前进度保存到「"+title+"」吗？",Store,()=>Slots(true));
                    else Store();
                },false);
                Label(b.transform,"Slot",title,34,0,223,109,28,gold,TextAlignmentOptions.Left);
                if(info.valid)
                {
                    Label(b.transform,"Summary",info.summary,267,8,710,51,27,ivory,TextAlignmentOptions.Left);
                    Label(b.transform,"Stamp",info.stamp+"     "+info.node+"     "+info.error,267,56,720,41,21,dim,TextAlignmentOptions.Left);
                }
                else Label(b.transform,"Empty",info.occupied?info.error:"空槽位",267,0,710,109,26,dim,TextAlignmentOptions.Left);
                b.interactable=writing||info.valid;
            }
            Label(r,"Hint",writing?"选择一个槽位保存当前进度":"选择一个存档继续游戏",70,688,1050,66,25,dim);
        }

        void Inspect(StoryItem item)
        {
            float duration=item.closeSeconds>0?item.closeSeconds:.18f;
            var r=Modal(item.name,1010,792,()=>CloseItem(duration,Close),true);
            ArtBox(r,"Item",266,152,478,318,item.image);
            Label(r,"Detail",item.description,93,478,824,139,29,ivory);
            Btn(r,"Collect",labels.inspect,310,652,390,76,
                ()=>CloseItem(duration,()=>Run(()=>story.Inspect(item.id))),true);
            OpenWindow(r,item.openSeconds>0?item.openSeconds:.26f,true);
        }

        void Pager(RectTransform r,int i,int pages,float y,Action<int> set)
        {
            float mid=r.sizeDelta.x/2;
            if(i>0)Btn(r,"Prev","上一页",mid-360,y,200,64,()=>set(i-1),false,26);
            if(i+1<pages)Btn(r,"Next","下一页",mid+160,y,200,64,()=>set(i+1),false,26);
            Label(r,"Index",(i+1)+"   /   "+pages,mid-125,y,250,64,26,gold);
        }

        void Clues(){if(Official)Catalogue(0);else CluePage(0);}
        void CluePage(int i)
        {
            var r=Modal(labels.notes,1050,812,Close);
            var ids=story.State.clues;
            if(ids.Count==0){ Label(r,"Empty","还没有发现线索",80,300,890,120,30,dim);return; }
            var clue=story.GetClue(ids[ids.Count-1-i]);
            ArtBox(r,"Item",300,162,450,300,clue.image);
            Label(r,"Name",clue.name,75,460,900,64,33,gold);
            Label(r,"Detail",clue.description,100,530,850,128,28,ivory);
            Pager(r,i,ids.Count,685,CluePage);
        }

        void History()=>HistoryPage((story.State.history.Count-1)/4);
        void HistoryPage(int pageIndex)
        {
            var r=Modal(labels.history,1390,878,Close);
            var log=story.State.history;
            for(int i=0;i<4 && pageIndex*4+i<log.Count;i++)
            {
                var row=log[pageIndex*4+i];
                float y=150+i*144;
                Label(r,"Speaker"+i,string.IsNullOrEmpty(row.speaker)?labels.narrator:row.speaker,90,y,1200,42,24,gold,TextAlignmentOptions.Left);
                Label(r,"Line"+i,row.text,90,y+44,1210,88,27,ivory,TextAlignmentOptions.TopLeft);
                Fill(r,"LineRule"+i,90,y+134,1210,1,A(brass,.23f));
            }
            Pager(r,pageIndex,(log.Count+3)/4,754,HistoryPage);
        }

        void Ending()
        {
            var n=story.Current;
            if(Official){CampaignEnding();return;}
            if(!sample)page.gameObject.SetActive(false);
            var r=Modal(sample?labels.ending:"【占位】预览结束",990,660,null);
            Sign(r,"Seal",Mark.Crest,395,165,200,110,gold);
            Label(r,"Name",string.IsNullOrEmpty(n.speaker)?n.id:n.speaker,60,276,870,69,37,gold);
            Label(r,"Summary",n.text,85,350,820,100,30,ivory);
            Label(r,"Status",sample?"已解锁结局   "+saves.Endings.Count:labels.version,80,441,830,54,24,dim);
            Btn(r,"Home",labels.returnMenu,300,515,390,81,Home,true);
        }

        [Serializable]
        sealed class Preferences
        {
            public float master=.8f,music=.56f,effects=.8f;
            public int speed=10,resolution=2;
            public bool fullscreen,large;
            public float ambience=.65f;
        }
        Preferences preferences=new Preferences();
        static readonly int[] widths={1280,1600,1920,2560,3840};
        // Read legacy preferences only as an initial fallback. Progress is never shared.
        string PrefPath => Official ? Path.Combine(storage,"FourHundred","settings.json") : Path.Combine(storage,"settings.json");
        string PreferenceInput => Official && !File.Exists(PrefPath) ?
            Path.Combine(storage,"FourHundred","StoryV1","settings.json") : PrefPath;

        void ReadPreferences()
        {
            preferences=new Preferences();
            if(File.Exists(PreferenceInput))
            {
                try
                {
                    var data=JsonUtility.FromJson<Preferences>(File.ReadAllText(PreferenceInput));
                    data.resolution=Mathf.Clamp(data.resolution,0,widths.Length-1);
                    data.speed=Mathf.Clamp(data.speed,4,45);
                    preferences=data; Display(preferences);
                }
                catch(Exception){ Debug.LogWarning("设置文件不可用，已回到默认设置。"); }
            }
            Mix(preferences);
        }

        void Mix(Preferences p)=>audioDesk.Mix(p.master,p.music,p.effects,Official?p.ambience:p.effects);

        static void Display(Preferences p)
        {
            #if !UNITY_EDITOR
            int width=widths[p.resolution];
            Screen.SetResolution(width,width*9/16,p.fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
            #endif
        }

        void SliderRow(Transform p,string id,string caption,float y,float value,float lo,float hi,Action<float> set)
        {
            Label(p,id+"Title",caption,105,y,280,61,28,ivory,TextAlignmentOptions.Left);
            var readout=Label(p,id+"Number","",814,y,177,61,26,gold,TextAlignmentOptions.Right);
            var area=Fill(p,id,378,y,441,61,Color.clear,true);
            Fill(area.transform,"Track",0,29,441,4,Hex("4B493F"));
            var fillTrack=Box(area.transform,"FillTrack",0,28.5f,441,4);
            var handleTrack=Box(area.transform,"HandleTrack",0,15,441,31);
            var fill=Fill(fillTrack,"Active",0,0,441,4,brass);
            var handle=Sign(handleTrack,"Handle",Mark.Compass,0,0,23,31,gold);
            var slider=Part<Slider>(area);
            slider.navigation=new Navigation{mode=Navigation.Mode.None};
            slider.transition=Selectable.Transition.None;
            slider.minValue=lo;slider.maxValue=hi;slider.wholeNumbers=true;
            slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;
            fill.rectTransform.anchoredPosition=Vector2.zero;fill.rectTransform.sizeDelta=Vector2.zero;
            handle.rectTransform.anchoredPosition=Vector2.zero;handle.rectTransform.sizeDelta=new Vector2(23,0);
            slider.SetValueWithoutNotify(value);
            void Reflect(float f) { readout.text=f.ToString("0")+(hi==100?" %":" 字 / 秒"); }
            Reflect(slider.value);
            slider.onValueChanged.AddListener(f=>{Reflect(f);set(f);});
        }

        void Settings()
        {
            var draft=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(preferences));
            void Cancel(){ Mix(preferences);BackToParent(); }
            var r=Modal(labels.preferences,1110,Official?1045:865,Cancel);
            SliderRow(r,"Master","主音量",161,draft.master*100,0,100,v=>{draft.master=v/100;Mix(draft);});
            SliderRow(r,"Music",Official?UI.settings[1]:"背景音乐音量",239,draft.music*100,0,100,v=>{draft.music=v/100;Mix(draft);});
            SliderRow(r,"Sfx",Official?UI.settings[3]:"音效音量",317,draft.effects*100,0,100,v=>{draft.effects=v/100;Mix(draft);});
            SliderRow(r,"Speed",Official?UI.settings[0]:"文字播放速度",395,draft.speed,4,45,v=>draft.speed=(int)v);
            Fill(r,"Divider",105,483,886,1,A(brass,.45f));
            Label(r,"Mode","显示模式",105,508,280,70,28,ivory,TextAlignmentOptions.Left);
            string Mode()=>draft.fullscreen?"全屏":"窗口";
            Button toggle=null;
            toggle=Btn(r,"ModeToggle",Mode(),378,508,613,70,()=>
            {
                draft.fullscreen=!draft.fullscreen;
                toggle.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text=Mode();
            },false,26);
            Label(r,"Resolution", "分辨率",105,602,280,70,28,ivory,TextAlignmentOptions.Left);
            string Dimensions()=>widths[draft.resolution]+"  ×  "+widths[draft.resolution]*9/16;
            var size=Label(r,"Dimensions",Dimensions(),478,602,413,70,28,gold);
            void Step(int direction) {
                draft.resolution=(draft.resolution+direction+widths.Length)%widths.Length;
                size.text=Dimensions();
            }
            Btn(r,"Smaller","−",378,602,95,70,()=>Step(-1));
            Btn(r,"Larger","+",896,602,95,70,()=>Step(1));
            if(Official)
            {
                SliderRow(r,"Room",UI.settings[2],691,draft.ambience*100,0,100,v=>{draft.ambience=v/100;Mix(draft);});
                Label(r,"ScaleTitle",UI.settings[4],105,775,280,70,28,ivory,TextAlignmentOptions.Left);
                Button scaleBtn=null;
                scaleBtn=Btn(r,"Scale",draft.large?"大":"标准",378,775,613,70,()=>{
                    draft.large=!draft.large; scaleBtn.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text=draft.large?"大":"标准";
                },false,26);
            }
            Btn(r,"Cancel",Official?UI.settings[5]:"取消",192,Official?897:725,330,78,Cancel);
            Btn(r,"Apply","应用设置",588,Official?897:725,330,78,()=>
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(PrefPath));
                    File.WriteAllText(PrefPath,JsonUtility.ToJson(draft,true));
                    bool change=draft.fullscreen!=preferences.fullscreen||draft.resolution!=preferences.resolution;
                    preferences=draft;Mix(draft);
                    if(Official)line.fontSizeMax=preferences.large?43:36;
                    if(change)Display(draft);
                    BackToParent();Notice("已应用设置");
                }
                catch(Exception e){Notice("设置保存失败   "+e.Message);}
            },true);
        }
    }
}
