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
        // Blank the underlying controls while an overlay is open, preserving the live set.
        CanvasGroup underWindow;
        float previousOpacity;
        void ShowSetOnly()
        {
            if(menu.gameObject.activeSelf)
            {
                Print(overlay,"Scenery","Chronicle",0,0,1920,1080,Color.white);
                Fill(overlay,"Darken",0,0,1920,1080,A(ink,.84f));
                return;
            }
            if(!play.gameObject.activeSelf)return;
            if(timeStrip && timeStrip.gameObject.activeSelf)underWindow=Part<CanvasGroup>(timeStrip);
            else if(page.gameObject.activeSelf)underWindow=pageGroup;
            if(underWindow)
            {
                previousOpacity=underWindow.alpha;
                underWindow.alpha=0;
                if(Official && story.Current!=null && IsCard(story.Current))
                    Fill(overlay,"Still",0,0,1920,1080,ink);
            }
        }
        void Close()
        {
            if(windowMotion!=null)return;
            var window=overlay.Find("Window") as RectTransform;
            if(!window){CloseNow();return;}
            DropFocus();
            windowMotion=StartCoroutine(FoldWindow(window,.23f,CloseNow,null));
        }

        void CloseNow()
        {
            if(windowMotion!=null){StopCoroutine(windowMotion);windowMotion=null;}
            if(underWindow)underWindow.alpha=previousOpacity;
            underWindow=null;
            veil.alpha=1;
            overlay.gameObject.SetActive(false);
            ClearRows(overlay); back=null;
        }

        RectTransform Modal(string caption,float w,float h,Action onClose,bool inspect=false)
        {
            DropFocus();
            // Keep the outgoing sheet under its successor, so the page beneath never flashes.
            var outgoing=overlay.Find("Window") as RectTransform;
            if(outgoing)outgoing.SetParent(stage,false);
            CloseNow();
            toast.gameObject.SetActive(false);
            back=onClose;
            overlay.gameObject.SetActive(true);
            ShowSetOnly();
            if(outgoing)
            {
                outgoing.name="Previous";
                outgoing.SetParent(overlay,false);
            }
            var window=Fill(overlay,"Window",(1920-w)/2,(1080-h)/2,w,h,Color.clear,true).rectTransform;
            Skin(window,w,h);
            Print(window,"Bookmark","Bookmark",78,-12,54,134,Color.white);
            var emblem=caption==labels.preferences?Mark.Scale:caption==labels.history?Mark.Quill:
                caption==labels.pause?Mark.Hourglass:caption==labels.team?Mark.Book:Mark.Leaf;
            Sign(window,"Register",emblem,90,40,30,37,bone);
            Label(window,"Title",caption,149,31,w-293,72,43,rubric,TextAlignmentOptions.Left,7);
            Fill(window,"Ornament",150,115,w-233,1.6f,A(lapis,.55f));
            if(onClose!=null)
            {
                var x=Fill(window,"Close",w-126,38,70,70,Color.clear);
                Sign(x.transform,"Cartouche",Mark.Compass,11,11,48,48,A(lapis,.21f));
                Sign(x.transform,"Cross",Mark.Back,22,22,26,26,rubric);
                Click(x,onClose);
            }
            if(!inspect)windowMotion=StartCoroutine(FoldWindow(window,outgoing?.21f:.36f,null,outgoing));
            return window;
        }

        void Confirm(string title,string question,Action yes,Action no)
        {
            var r=Modal(title,890,470,no);
            Label(r,"Question",question,80,151,730,122,30,soot);
            Btn(r,"Cancel","取消",125,315,290,77,no);
            Btn(r,"Confirm","确认",475,315,290,77,yes,true);
        }
        static void QuitNow()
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
                var w=Modal(labels.team,1270,988,Close);
                CreditsLeaf(w);
                Label(w,"Credits",DisplayCredits,378,141,815,579,30,soot);
                string completed=string.Join("　",saves.Endings.ConvertAll(id=>
                    "《"+Array.Find(story.Campaign.endings,e=>id.EndsWith("_"+e.id,StringComparison.Ordinal)).title+"》"));
                Fill(w,"Foot",80,732,1110,1.5f,A(lapis,.44f));
                Label(w,"Progress","已完成   "+saves.Endings.Count+" / 3     "+completed,82,751,1106,72,28,rubric);
                Btn(w,"Return","返回",465,858,320,74,Close);
                return;
            }
            var r=Modal(labels.team,1020,725,Close);
            Label(r,"Credits",DisplayCredits,70,160,880,371,29,soot);
            Label(r,"Progress",sample?"已解锁测试结局   "+saves.Endings.Count:labels.version,100,545,820,52,24,rubric);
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
            var r=Modal(writing?"手动存档":"读取存档",1296,846,BackToParent);
            Label(r,"Columns",writing?"三个手动位置":"自动与手动记录",639,34,510,64,24,sepia,TextAlignmentOptions.Right,3);
            Label(r,"IndexHeading","存档位置",137,144,303,50,23,lapis,TextAlignmentOptions.Left,6);
            Label(r,"StateHeading","进度与时间",461,144,551,50,23,lapis,TextAlignmentOptions.Left,6);
            for(int i=writing?1:0;i<=3;i++)
            {
                int slot=i;
                var info=saves.Info(i);
                string title=i==0?"自动存档":"手动存档  0"+i;
                float y=199+123*i-(writing?123:0);
                var b=Btn(r,"Slot"+i,"",83,y,1130,120,()=>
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
                },false,29,null,Finish.Index);
                Sign(b.transform,"Glyph",i==0?Mark.Hourglass:Mark.Leaf,49,44,27,32,info.valid?rubric:sepia);
                Label(b.transform,"Slot",title,103,0,245,120,29,info.valid||writing?rubric:sepia,TextAlignmentOptions.Left);
                Fill(b.transform,"Rule",20,118,1082,1.5f,A(lapis,.27f));
                Fill(b.transform,"Division",334,27,1.5f,66,A(lapis,.44f));
                if(writing || info.valid)Sign(b.transform,"Open",Mark.Entry,1065,50,26,20,lapis);
                if(info.valid)
                {
                    Label(b.transform,"Summary",info.summary,378,10,674,55,29,soot,TextAlignmentOptions.Left);
                    Label(b.transform,"Stamp",info.stamp+"     "+ShowTime(info.node)+"     "+info.error,378,63,686,47,23,sepia,TextAlignmentOptions.Left);
                }
                else Label(b.transform,"Empty",info.occupied?info.error:"空槽位",378,0,665,120,26,sepia,TextAlignmentOptions.Left);
                b.interactable=writing||info.valid;
            }
            if(writing)Label(r,"Protection","自动存档由值守进度更新",87,595,1119,60,25,sepia);
            Sign(r,"Foot",Mark.Rule,473,705,350,20,lapis);
            Label(r,"Hint",writing?"选择一个槽位保存当前进度":"选择一个存档继续游戏",83,735,1130,62,26,soot);
        }

        void Inspect(StoryItem item)
        {
            float duration=item.closeSeconds>0?item.closeSeconds:.18f;
            var r=Modal(item.name,1010,792,()=>CloseItem(duration,CloseNow),true);
            ArtBox(r,"Item",266,152,478,318,item.image);
            Label(r,"Detail",item.description,93,478,824,139,29,soot);
            Btn(r,"Collect",labels.inspect,310,652,390,76,
                ()=>CloseItem(duration,()=>Run(()=>story.Inspect(item.id))),true);
            OpenWindow(r,item.openSeconds>0?item.openSeconds:.26f,true);
        }

        void Pager(RectTransform r,int i,int pages,float y,Action<int> set)
        {
            float mid=r.sizeDelta.x/2;
            if(i>0)Btn(r,"Prev","上一页",mid-360,y,200,64,()=>set(i-1),false,26);
            if(i+1<pages)Btn(r,"Next","下一页",mid+160,y,200,64,()=>set(i+1),false,26);
            Label(r,"Index",(i+1)+"   /   "+pages,mid-125,y,250,64,26,rubric);
        }

        void Clues(){if(Official)Catalogue(0);else CluePage(0);}
        void CluePage(int i)
        {
            var r=Modal(labels.notes,1050,812,Close);
            var ids=story.State.clues;
            if(ids.Count==0){ Label(r,"Empty","还没有发现线索",80,300,890,120,30,sepia);return; }
            var clue=story.GetClue(ids[ids.Count-1-i]);
            ArtBox(r,"Item",300,162,450,300,clue.image);
            Label(r,"Name",clue.name,75,460,900,64,33,rubric);
            Label(r,"Detail",clue.description,100,530,850,128,28,soot);
            Pager(r,i,ids.Count,685,CluePage);
        }

        void History()=>HistoryPage((story.State.history.Count-1)/4);
        void HistoryPage(int pageIndex)
        {
            var r=Modal(labels.history,1560,928,Close);
            var log=story.State.history;
            // Page backwards from the latest four lines, without repeating any on the preceding page.
            int pages=Mathf.Max(1,(log.Count+3)/4);
            int end=log.Count-(pages-1-pageIndex)*4;
            int start=Mathf.Max(0,end-4);
            Fill(r,"Thread",367,166,1.6f,Mathf.Max(0,(end-start)*154-34),A(lapis,.38f));
            for(int i=0;i<end-start;i++)
            {
                var row=log[start+i];
                float y=151+i*154;
                Label(r,"Speaker"+i,string.IsNullOrEmpty(row.speaker)?labels.narrator:row.speaker,78,y+15,243,64,28,rubric,TextAlignmentOptions.Right);
                Sign(r,"Pin"+i,Mark.Compass,358,y+37,19,20,rubric);
                Label(r,"Line"+i,row.text,415,y+23,1056,114,28,soot,TextAlignmentOptions.TopLeft).lineSpacing=7;
                Fill(r,"LineRule"+i,413,y+146,1058,1.4f,A(lapis,.25f));
            }
            Pager(r,pageIndex,pages,804,HistoryPage);
        }

        void Ending()
        {
            var n=story.Current;
            if(Official){CampaignEnding();return;}
            if(!sample)page.gameObject.SetActive(false);
            var r=Modal(sample?labels.ending:"五幕预览结束",990,660,null);
            Sign(r,"Seal",Mark.Crest,395,165,200,110,rubric);
            Label(r,"Name",string.IsNullOrEmpty(n.speaker)?n.id:n.speaker,60,276,870,69,37,rubric);
            Label(r,"Summary",n.text,85,350,820,100,30,soot);
            Label(r,"Status",sample?"已解锁结局   "+saves.Endings.Count:labels.version,80,441,830,54,24,sepia);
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
            Label(p,id+"Title",caption,499,y,224,66,29,soot,TextAlignmentOptions.Left);
            var readout=Label(p,id+"Number","",1186,y,176,66,27,rubric,TextAlignmentOptions.Right);
            var area=Fill(p,id,751,y,417,66,Color.clear,true);
            Fill(area.transform,"Track",0,30,417,6,Hex("AD9068"));
            for(int j=0;j<=10;j++)Fill(area.transform,"Notch"+j,j*41.7f,25,1.5f,16,A(lapis,.57f));
            var fillTrack=Box(area.transform,"FillTrack",0,30,417,6);
            var handleTrack=Box(area.transform,"HandleTrack",0,16,417,34);
            var fill=Fill(fillTrack,"Active",0,0,417,6,lapis);
            var handle=Sign(handleTrack,"Handle",Mark.Compass,0,0,24,34,rubric);
            var slider=Part<Slider>(area);
            slider.navigation=new Navigation{mode=Navigation.Mode.None};
            slider.targetGraphic=handle;
            slider.transition=Selectable.Transition.ColorTint;
            var tints=ColorBlock.defaultColorBlock;
            tints.normalColor=Color.white;tints.highlightedColor=tints.selectedColor=Hex("DFAC48");
            tints.pressedColor=Hex("A58E6C");tints.fadeDuration=.09f;
            slider.colors=tints;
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
            var r=Modal(labels.preferences,1536,916,Cancel);

            // All inputs remain direct children of the window, matching saved UI bindings.
            const float left=436;
            void Group(string name,string title,Mark icon,float y)
            {
                Sign(r,name+"Icon",icon,83,y+10,31,32,rubric);
                Label(r,name+"Label",title,137,y,250,54,30,rubric,TextAlignmentOptions.Left,6);
                Fill(r,name+"Line",80,y+64,297,1.5f,A(lapis,.44f));
            }
            Group("Audio","声音",Mark.Sound,156);
            Group("Read","阅读",Mark.Quill,466);
            Group("Video","画面",Mark.Sun,628);
            Fill(r,"Spine",413,152,1.5f,607,A(lapis,.32f));
            float y0=Official?151:173;
            SliderRow(r,"Master","主音量",y0,draft.master*100,0,100,v=>{draft.master=v/100;Mix(draft);});
            SliderRow(r,"Music",Official?UI.settings[1]:"背景音乐音量",y0+72,draft.music*100,0,100,v=>{draft.music=v/100;Mix(draft);});
            if(Official)SliderRow(r,"Room",UI.settings[2],y0+144,draft.ambience*100,0,100,v=>{draft.ambience=v/100;Mix(draft);});
            SliderRow(r,"Sfx",Official?UI.settings[3]:"音效音量",y0+(Official?216:144),draft.effects*100,0,100,v=>{draft.effects=v/100;Mix(draft);});
            SliderRow(r,"Speed",Official?UI.settings[0]:"文字播放速度",460,draft.speed,4,45,v=>draft.speed=(int)v);
            Fill(r,"AudioEnd",left+63,447,863,1.4f,A(lapis,.33f));
            Fill(r,"ReadEnd",left+63,610,863,1.4f,A(lapis,.33f));
            if(Official)
            {
                Label(r,"ScaleTitle",UI.settings[4],left+63,531,280,66,29,soot,TextAlignmentOptions.Left);
                Button scaleBtn=null;
                var sample=Label(r,"Sample","字号预览",137,527,240,66,draft.large?43:36,sepia,TextAlignmentOptions.Left);
                scaleBtn=Btn(r,"Scale",draft.large?"大":"标准",left+315,531,433,65,()=>{
                    draft.large=!draft.large;
                    scaleBtn.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text=draft.large?"大":"标准";
                    sample.fontSizeMax=draft.large?43:36;
                },false,27);
                Sign(scaleBtn.transform,"Arrows",Mark.Play,382,23,17,19,lapis);
            }
            Label(r,"Mode","显示模式",left+63,623,245,65,29,soot,TextAlignmentOptions.Left);
            string Mode()=>draft.fullscreen?"全屏":"窗口";
            Button toggle=null;
            toggle=Btn(r,"ModeToggle",Mode(),left+315,623,433,65,()=>
            {
                draft.fullscreen=!draft.fullscreen;
                toggle.transform.Find("Caption").GetComponent<TextMeshProUGUI>().text=Mode();
            },false,27);
            Sign(toggle.transform,"Arrows",Mark.Play,382,23,17,19,lapis);
            Label(r,"Resolution","分辨率",left+63,699,245,65,29,soot,TextAlignmentOptions.Left);
            string Dimensions()=>widths[draft.resolution]+"  ×  "+widths[draft.resolution]*9/16;
            var size=Label(r,"Dimensions",Dimensions(),left+388,699,287,65,28,rubric);
            void Step(int direction) {
                draft.resolution=(draft.resolution+direction+widths.Length)%widths.Length;
                size.text=Dimensions();
            }
            Btn(r,"Smaller","−",left+315,699,73,65,()=>Step(-1));
            Btn(r,"Larger","+",left+675,699,73,65,()=>Step(1));
            Fill(r,"FooterRule",80,784,1376,1.6f,A(lapis,.48f));
            Label(r,"Esc","Esc    返回",82,800,307,76,24,sepia,TextAlignmentOptions.Left,3);
            Btn(r,"Cancel",Official?UI.settings[5]:"取消",791,800,307,76,Cancel);
            Btn(r,"Apply","应用设置",1135,800,315,76,()=>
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
