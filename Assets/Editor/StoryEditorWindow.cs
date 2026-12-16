using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using static Gatekeeper.Editor.StoryEditorDocument;

namespace Gatekeeper.Editor
{
    public sealed partial class StoryEditorWindow : EditorWindow
    {
        [SerializeField] bool sample;
        string FileName=>sample?GatekeeperGame.SampleFile:GatekeeperGame.FormalFile;
        string AssetPath=>"Assets/StreamingAssets/"+FileName;
        const string RestoreKey="Gatekeeper.Editor.ReturnScene";
        string Source=>Path.Combine(Application.streamingAssetsPath,FileName);
        static string BackupFolder=>Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Library","StoryBackups");
        static Color Gold=>EditorGUIUtility.isProSkin?new Color(.93f,.8f,.57f):new Color(.40f,.26f,.075f);
        static readonly Color Selected=new Color(.62f,.46f,.23f,.49f);
        static readonly string[] Sections={"剧情节点","调查物品","线索"};
        [SerializeField] string baseline, draft, kind=Nodes, query="", newType="dialogue";
        [SerializeField] int selection;
        readonly List<(string json,string kind,int index)> undo=new List<(string,string,int)>(),redo=new List<(string,string,int)>();
        StoryEditorDocument doc;
        JObject current;
        ScrollView list,form;
        VisualElement errors;
        Label status;
        Button save,previous,forward,selectedRow;
        TextField search;
        object lastInput;

        [MenuItem("Gatekeeper/剧情编辑器",false,1)]
        public static void Open()
        {
            var view=GetWindow<StoryEditorWindow>();
            view.titleContent=new GUIContent(PlayerSettings.productName+" · 剧情编辑器");
            view.Show();
        }

        public void CreateGUI()
        {
            minSize=new Vector2(870,550);
            saveChangesMessage="剧情编辑器有未保存的内容。保存前将检查所有连接，校验失败时会在 Library/StoryBackups 中保留草稿。";
            if(!string.IsNullOrEmpty(draft) && baseline!=null)
            {
                doc=new StoryEditorDocument(draft);
                hasUnsavedChanges=true;
                LayoutWindow();
                Message("已恢复未保存的草稿。");
            }
            else Reload();
        }

        void OnDisable()
        {
            draft=hasUnsavedChanges && doc!=null?doc.Json:null;
        }

        void SwitchStory()
        {
            if(hasUnsavedChanges) { Message("请先保存当前文件，或导出草稿后重新载入，再切换剧情。");return; }
            Reload(!sample);
        }

        void Reload()=>Reload(sample);

        void Reload(bool useSample)
        {
            try
            {
                string file=useSample?GatekeeperGame.SampleFile:GatekeeperGame.FormalFile;
                var text=File.ReadAllText(Path.Combine(Application.streamingAssetsPath,file));
                var fresh=new StoryEditorDocument(text);
                if(sample!=useSample) { kind=Nodes;query="";selection=0; }
                sample=useSample;
                doc=fresh; baseline=text;draft=null;hasUnsavedChanges=false;
                undo.Clear();redo.Clear();lastInput=null;
                LayoutWindow();
                Message($"已载入 {doc[Nodes].Count} 个节点、{doc[Items].Count} 件调查物品、{doc[Clues].Count} 条线索。");
            }
            catch(Exception ex)
            {
                if(doc!=null && status!=null)Message(ex.Message);
                else
                {
                    var root=rootVisualElement;root.Clear();
                    root.Add(new HelpBox("无法打开 "+AssetPath+"\n"+ex.Message,HelpBoxMessageType.Error));
                    ActionButton(root,"重新载入",Reload);
                }
            }
        }

        static VisualElement Row(VisualElement p)
        {
            var r=new VisualElement();
            r.style.flexDirection=FlexDirection.Row;r.style.alignItems=Align.Center;r.style.flexShrink=0;
            r.style.marginTop=3;r.style.marginBottom=3;
            p.Add(r);return r;
        }

        static Button ActionButton(VisualElement p,string text,Action onClick,bool wide=false)
        {
            var b=new Button(onClick){text=text};
            b.style.minHeight=25;b.style.paddingLeft=8;b.style.paddingRight=8;
            if(wide)b.style.flexGrow=1;
            p.Add(b);return b;
        }

        static Label Heading(VisualElement p,string text)
        {
            var l=new Label(text);
            l.style.color=Gold;l.style.unityFontStyleAndWeight=FontStyle.Bold;
            l.style.marginTop=10;l.style.marginBottom=6;l.style.fontSize=14;
            p.Add(l);return l;
        }

        void LayoutWindow()
        {
            var root=rootVisualElement;
            root.Clear();
            root.style.paddingTop=5;root.style.paddingBottom=5;root.style.paddingLeft=8;root.style.paddingRight=8;
            var bar=Row(root);
            var title=Heading(bar,PlayerSettings.productName+"  ·  "+FileName);title.style.flexGrow=1;
            title.style.minWidth=0;
            title.style.overflow=Overflow.Hidden;
            title.style.textOverflow=TextOverflow.Ellipsis;
            title.tooltip=title.text;
            ActionButton(bar,sample?"切换至五幕":"切换至 V0.2",SwitchStory);
            previous=ActionButton(bar,"撤销",()=>Restore(undo,redo));
            forward=ActionButton(bar,"重做",()=>Restore(redo,undo));
            ActionButton(bar,"重新载入",()=>
            {
                if(!hasUnsavedChanges || EditorUtility.DisplayDialog("重新载入","是否放弃未保存的修改，重新载入磁盘中的剧情？","重新载入","取消"))Reload();
            });
            ActionButton(bar,"导出草稿",ExportDraft);
            ActionButton(bar,"检查连接",()=>Check());
            save=ActionButton(bar,"保存剧情",()=>Persist());
            save.style.color=Gold;
            if(!sample)
            {
                var acts=Row(root);
                acts.Add(new Label("分幕预览"));
                for(int i=1;i<=5;i++)
                {
                    string id=$"ACT_{i:00}";
                    ActionButton(acts,id,()=>{Go(Nodes,id);if(kind==Nodes && Id(current)==id)Preview();},true);
                }
            }
            var split=Row(root);
            split.style.flexGrow=1;split.style.flexShrink=1;split.style.minHeight=150;split.style.alignItems=Align.Stretch;
            var left=new VisualElement();
            left.style.width=310;left.style.flexShrink=0;left.style.marginRight=12;split.Add(left);
            var tabs=Row(left);
            for(int i=0;i<Kinds.Length;i++)
            {
                int k=i;var tab=ActionButton(tabs,Sections[i],()=>Switch(Kinds[k],0),true);
                if(kind==Kinds[i])tab.style.color=Gold;
            }
            search=new TextField("搜索"){value=query,tooltip="搜索 ID、人物、正文、选项、资源或跳转目标"};
            search.labelElement.style.minWidth=40;search.labelElement.style.width=40;
            search.RegisterValueChangedCallback(e=>{query=e.newValue;RenderList(false);});
            left.Add(search);
            var add=Row(left);
            if(kind==Nodes)
            {
                var types=EventLabels.Values.ToList();
                var picker=new DropdownField(types,EventLabels[newType]);
                picker.style.flexGrow=1;
                picker.RegisterValueChangedCallback(e=>newType=EventLabels.First(x=>x.Value==e.newValue).Key);
                add.Add(picker);
            }
            ActionButton(add,"新建"+Sections[Array.IndexOf(Kinds,kind)],()=>AddRow(false,false),kind!=Nodes);
            list=new ScrollView(ScrollViewMode.Vertical);list.style.flexGrow=1;
            left.Add(list);
            form=new ScrollView(ScrollViewMode.Vertical);
            form.style.flexGrow=1;form.style.flexBasis=0;form.style.paddingLeft=7;form.style.paddingRight=6;
            split.Add(form);
            errors=new ScrollView(ScrollViewMode.Vertical);errors.style.maxHeight=138;errors.style.display=DisplayStyle.None;
            root.Add(errors);
            status=new Label();status.style.whiteSpace=WhiteSpace.Normal;status.style.marginTop=5;
            root.Add(status);
            FocusSelection();
            UpdateToolbar();
        }

        void FocusSelection()
        {
            selection=Mathf.Clamp(selection,0,Math.Max(0,doc[kind].Count-1));
            current=doc.Rows(kind).ElementAtOrDefault(selection);
            RenderList(true);
            RenderForm();
        }

        void Switch(string section,int index)
        {
            lastInput=null;
            bool other=kind!=section;
            kind=section;selection=index;query="";
            if(other)LayoutWindow();
            else { search.SetValueWithoutNotify("");FocusSelection(); }
        }

        void Go(string section,string id)
        {
            var row=doc.Find(section,id);
            if(row!=null)Switch(section,doc[section].IndexOf(row));
            else Message("找不到目标 "+id+"。请通过下拉列表重新连接。");
        }

        void Describe(Button button,JObject row,Dictionary<string,string> labels)
        {
            string title=(kind==Nodes && Id(row)==doc.Start?"[起点]  ":"")+Id(row);
            string detail=kind==Nodes?(labels.TryGetValue(TypeOf(row),out var type)?type:TypeOf(row))+"   "+
                new[]{"speaker","text","asset","key","next"}.Select(k=>Read(row,k)).FirstOrDefault(s=>s!=""):Read(row,"name");
            button.text=title+"\n"+detail.Replace('\n',' ');
            button.tooltip=title+"\n"+detail;
        }

        void RenderList(bool scroll)
        {
            list.Clear();
            selectedRow=null;
            var labels=EventLabels;
            foreach(var row in doc.Search(kind,query))
            {
                var b=ActionButton(list,"",()=>
                {
                    lastInput=null;selection=doc[kind].IndexOf(row);current=row;
                    RenderList(false);RenderForm();
                });
                Describe(b,row,labels);
                b.style.unityTextAlign=TextAnchor.MiddleLeft;b.style.height=48;
                b.style.flexShrink=0;b.style.overflow=Overflow.Hidden;b.style.textOverflow=TextOverflow.Ellipsis;
                if(row==current){b.style.backgroundColor=Selected;selectedRow=b;}
            }
            if(list.childCount==0)list.Add(new Label("没有匹配的记录"));
            if(scroll && selectedRow!=null)
            {
                var activeList=list;
                var selected=selectedRow;
                activeList.schedule.Execute(()=>{if(activeList.Contains(selected))activeList.ScrollTo(selected);});
            }
        }

        void Message(string text)
        {
            if(status!=null){status.text=text;status.tooltip=text;}
        }

        void UpdateToolbar()
        {
            save.text=hasUnsavedChanges?"保存剧情 *":"保存剧情";
            previous.SetEnabled(undo.Count!=0);forward.SetEnabled(redo.Count!=0);
        }

        void Remember(List<(string,string,int)> history)
        {
            history.Add((doc.Json,kind,selection));
            if(history.Count>40)history.RemoveAt(0);
        }

        void Restore(List<(string json,string kind,int index)> source,List<(string,string,int)> destination)
        {
            if(source.Count==0)return;
            Remember(destination);var record=source[source.Count-1];source.RemoveAt(source.Count-1);
            doc=new StoryEditorDocument(record.json);
            kind=record.kind;selection=record.index;hasUnsavedChanges=true;lastInput=null;query="";
            LayoutWindow();Message("已切换编辑记录。请检查后保存。");
        }

        void Change(Action mutate,object input=null)
        {
            bool remember=input==null || input!=lastInput;
            if(remember)Remember(undo);
            try { mutate(); }
            catch { if(remember)undo.RemoveAt(undo.Count-1);throw; }
            lastInput=input;redo.Clear();hasUnsavedChanges=true;UpdateToolbar();
            errors.style.display=DisplayStyle.None;Message("有未保存的修改。");
        }

        void AddRow(bool clone,bool insert)
        {
            Change(()=>
            {
                var added=doc.Add(kind,insert?"dialogue":newType,current,insert,clone);
                selection=doc[kind].IndexOf(added);
            });
            Switch(kind,selection);
            if(kind==Nodes && !clone && !insert)Message("新建节点未自动连接。请从上游节点选择它，或将它设为起点。");
        }

        void DeleteSelection()
        {
            int incoming=doc.References(kind,Id(current)).Count();
            bool splice=kind==Nodes && Id(current)!=Read(current,"next") && doc.Find(Nodes,Read(current,"next"))!=null;
            string message="是否删除 "+Id(current)+"？";
            if(incoming>0)message+="\n共有 "+incoming+" 处引用。"+(splice?"这些连接将改接到 "+Read(current,"next")+"。":"需要手动修复这些连接才能保存。");
            if(!EditorUtility.DisplayDialog("删除记录",message,"删除","取消"))return;
            Change(()=>doc.Remove(kind,current,splice));Switch(kind,selection);Check();
        }

        bool Check()
        {
            errors.Clear();
            List<string> messages;
            try
            {
                messages=doc.Validate();
                if(!sample && messages.Count==0)FormalChecks.CheckBindings(doc.Json);
            }
            catch(Exception ex) { messages=new List<string>{ex.Message}; }
            foreach(string message in messages)
            {
                var label=new Label(message);label.style.whiteSpace=WhiteSpace.Normal;label.style.marginBottom=4;
                label.style.color=Gold;errors.Add(label);
            }
            errors.style.display=messages.Count==0?DisplayStyle.None:DisplayStyle.Flex;
            Message(messages.Count==0?"连接、事件和资源校验通过。":"有 "+messages.Count+" 处错误。按提示搜索对应的记录，修复后再保存。");
            return messages.Count==0;
        }

        bool Persist()
        {
            if(doc==null || !Check())return false;
            try
            {
                if(File.ReadAllText(Source)!=baseline)throw new IOException("磁盘内容已更新。请导出草稿后重新载入。");
                if(!hasUnsavedChanges)return true;
                string backup=doc.Save(Source,baseline,BackupFolder);
                baseline=File.ReadAllText(Source);
                hasUnsavedChanges=false;draft=null;lastInput=null;UpdateToolbar();
                AssetDatabase.ImportAsset(AssetPath);
                Message("已保存。上一个版本位于 Library/StoryBackups/"+Path.GetFileName(backup));
                return true;
            }
            catch(Exception e) { Message(e.Message);return false; }
        }

        void ExportDraft()
        {
            try
            {
                Directory.CreateDirectory(BackupFolder);
                string file=Path.Combine(BackupFolder,"draft_"+Path.GetFileNameWithoutExtension(FileName)+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fffffff")+".json");
                File.WriteAllText(file,doc.Json);
                Message("已导出草稿，运行数据未改变。"+file);
                EditorUtility.RevealInFinder(file);
            }
            catch(Exception e) { Message(e.Message); }
        }

        public override void SaveChanges()
        {
            if(!Persist())
            {
                ExportDraft();
                EditorUtility.DisplayDialog("未改写运行数据","请检查剧情错误或外部文件冲突。草稿目录为 Library/StoryBackups。","知道了");
                return;
            }
            base.SaveChanges();
        }

        public override void DiscardChanges(){draft=null;base.DiscardChanges();}

        void Preview()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            { Message("请等编译结束或停止当前 Play 模式后再测试。");return; }
            if(hasUnsavedChanges && !EditorUtility.DisplayDialog("保存并测试","将先校验并保存当前修改，再从 "+Id(current)+" 进入 Play 模式。","保存并测试","取消"))return;
            if(!Persist())return;
            var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectBuild.Scene);
            if(!scene) { Message("找不到场景 "+ProjectBuild.Scene);return; }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            SessionState.SetString(RestoreKey,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)??"");
            EditorSceneManager.playModeStartScene=scene;
            SessionState.SetString(GatekeeperGame.PreviewNodeKey,Id(current));
            SessionState.SetBool(GatekeeperGame.PreviewSampleKey,sample);
            try {EditorApplication.EnterPlaymode();}
            catch {RestorePreview(PlayModeStateChange.EnteredEditMode);throw;}
        }

        [InitializeOnLoadMethod]
        static void ListenForPlay()
        {
            EditorApplication.playModeStateChanged-=RestorePreview;
            EditorApplication.playModeStateChanged+=RestorePreview;
        }

        static void RestorePreview(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredEditMode && state!=PlayModeStateChange.EnteredPlayMode)return;
            string previous=SessionState.GetString(RestoreKey,"#");
            if(previous=="#")return;
            EditorSceneManager.playModeStartScene=previous==""?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseString(RestoreKey);
            if(state==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseString(GatekeeperGame.PreviewNodeKey);
                SessionState.EraseBool(GatekeeperGame.PreviewSampleKey);
            }
        }
    }
}
