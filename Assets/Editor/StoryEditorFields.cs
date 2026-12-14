using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Gatekeeper.Editor.StoryEditorDocument;

namespace Gatekeeper.Editor
{
    public sealed partial class StoryEditorWindow
    {
        void RenderForm()
        {
            form.Clear();
            if(current==null)
            {
                Heading(form,"暂无记录");
                form.Add(new Label("使用左侧的新建按钮添加第一条记录。"));
                return;
            }
            var header=Row(form);
            Heading(header,Sections[Array.IndexOf(Kinds,kind)]+"   "+(selection+1)+" / "+doc[kind].Count).style.flexGrow=1;
            if(kind==Nodes)
            {
                ActionButton(header,doc.Start==Id(current)?"当前起点":"设为起点",()=>
                {
                    Change(()=>doc.Start=Id(current));FocusSelection();
                }).SetEnabled(doc.Start!=Id(current));
                ActionButton(header,"从此节点测试",Preview).style.color=Gold;
            }
            ActionButton(header,"复制",()=>AddRow(true,false));
            ActionButton(header,"删除",DeleteSelection);
            var rename=Row(form);
            var id=new TextField("ID"){value=Id(current),tooltip="修改后点击“应用 ID”。所有引用会同步更新。"};
            id.style.flexGrow=1;
            rename.Add(id);
            ActionButton(rename,"应用 ID",()=>
            {
                if(id.value==Id(current))return;
                try
                {
                    Change(()=>doc.Rename(kind,current,id.value));
                    Switch(kind,selection);
                    Message("已同步更新引用。ID 改动可能使旧存档失效。");
                }
                catch(ArgumentException ex) { Message(ex.Message); }
            });
            if(kind==Nodes)NodeFields(current);
            else ObjectFields(current);
            IncomingLinks();
            form.scrollOffset=Vector2.zero;
        }

        void IncomingLinks()
        {
            var sources=doc.References(kind,Id(current)).Select(t=>t.Ancestors().OfType<JObject>()
                .FirstOrDefault(o=>o.Parent==doc[Nodes]||o.Parent==doc[Items])).Distinct().ToList();
            Heading(form,"引用来源  ·  "+sources.Count);
            if(sources.Count==0)form.Add(new Label("没有记录指向此处。"));
            foreach(var row in sources)
            {
                if(row==null) { form.Add(new Label("剧情起点"));continue; }
                bool node=row.Parent==doc[Nodes];
                ActionButton(form,(node?"节点":"调查物品")+"   "+Id(row),()=>Go(node?Nodes:Items,Id(row)));
            }
        }

        void TextInput(JObject row,string key,string label,bool multiline=false)
        {
            var field=new TextField(label){multiline=multiline,value=Read(row,key)};
            if(multiline)
            {
                field.style.minHeight=74;field.style.whiteSpace=WhiteSpace.Normal;
            }
            field.RegisterValueChangedCallback(e=>Change(()=>row[key]=e.newValue,field));
            // Preserve the list's pointer-down target while focus moves out of the inspector.
            field.RegisterCallback<FocusOutEvent>(_=>
            {
                if(selectedRow!=null && current!=null)Describe(selectedRow,current,EventLabels);
            });
            form.Add(field);
        }

        void Number(JObject row,string key,string label,VisualElement owner=null)
        {
            float value=0;
            if(row[key]?.Type==JTokenType.Integer || row[key]?.Type==JTokenType.Float)value=row.Value<float>(key);
            var field=new FloatField(label){value=value};
            field.style.flexGrow=1;
            if(owner!=null)
            {
                field.style.flexBasis=0;
                field.labelElement.style.minWidth=41;field.labelElement.style.width=41;
            }
            field.RegisterValueChangedCallback(e=>Change(()=>row[key]=e.newValue,field));
            (owner??form).Add(field);
        }

        void Flag(JObject row,string key,string label)
        {
            var check=new Toggle(label){value=row[key]?.Type==JTokenType.Boolean && row.Value<bool>(key)};
            check.RegisterValueChangedCallback(e=>Change(()=>row[key]=e.newValue));
            form.Add(check);
        }

        void Region(JObject row)
        {
            Heading(form,"场景矩形  ·  左上角为原点，范围 1920 × 720");
            var fields=Row(form);
            Number(row,"x","左 X",fields);Number(row,"y","上 Y",fields);
            Number(row,"width","宽",fields);Number(row,"height","高",fields);
        }

        DropdownField Pick(VisualElement parent,string label,IEnumerable<string> source,string selected,Action<string> update)
        {
            var choices=source.Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            if(selected!="" && !choices.Contains(selected))choices.Insert(0,selected);
            choices.Insert(0,"");
            string Present(string x)=>string.IsNullOrEmpty(x)?"（空）":x;
            var picker=new DropdownField(label,choices,selected,Present,Present);
            picker.style.flexGrow=1;picker.style.minWidth=100;
            picker.RegisterValueChangedCallback(e=>
            {
                Change(()=>update(e.newValue));
                RenderList(false);RenderForm();
            });
            parent.Add(picker);return picker;
        }

        void Link(JObject row,string key,string label,string section=Nodes)
        {
            var line=Row(form);
            string currentId=Read(row,key);
            var target=doc.Find(section,currentId);
            var field=Pick(line,label,doc.Rows(section).Select(Id),currentId,s=>row[key]=s);
            if(target==null)field.tooltip="尚未连接或目标已删除";
            ActionButton(line,"定位",()=>Go(section,currentId)).SetEnabled(target!=null);
        }

        void Resource(JObject row,string key,bool sound=false)
        {
            if(!sample)TextInput(row,"resourceId","素材登记 ID");
            string folder=sound?"Assets/Resources/Audio":"Assets/Resources/Art";
            string id=Read(row,key);
            var resources=AssetDatabase.FindAssets(sound?"t:AudioClip":"t:Texture2D",new[]{folder})
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p=>p.StartsWith(folder+"/",StringComparison.Ordinal) && p.LastIndexOf('.')>folder.Length)
                .Select(p=>p.Substring(folder.Length+1,p.LastIndexOf('.')-folder.Length-1)).OrderBy(p=>p);
            var line=Row(form);
            Pick(line,sound?"音频资源":"图片资源",resources,id,v=>row[key]=v);
            if(id=="")return;
            string path=(sound?"Audio/":"Art/")+id;
            UnityEngine.Object asset=sound?(UnityEngine.Object)Resources.Load<AudioClip>(path):Resources.Load<Texture2D>(path);
            ActionButton(line,"在项目中定位",()=>EditorGUIUtility.PingObject(asset)).SetEnabled(asset);
            if(!asset){form.Add(new HelpBox("缺少资源 "+path,HelpBoxMessageType.Warning));return;}
            if(asset is Texture2D texture)
            {
                var preview=new Image{image=texture,scaleMode=ScaleMode.ScaleToFit,tooltip=texture.width+" × "+texture.height};
                preview.style.height=147;preview.style.flexShrink=0;
                preview.style.backgroundColor=new Color(.04f,.045f,.05f,.42f);
                form.Add(preview);
            }
            if(asset is AudioClip clip)form.Add(new Label($"长度 {clip.length:F2} 秒   ·   {clip.frequency} Hz"));
        }

        void ObjectFields(JObject o)
        {
            TextInput(o,"name","名称");TextInput(o,"description","描述",true);
            Resource(o,"image");
            if(kind==Items)
            {
                Region(o);Flag(o,"repeatable","允许重复调查");
                Heading(form,"调查窗口  ·  时长为 0 时采用默认值");
                Number(o,"openSeconds","展开秒数");Number(o,"closeSeconds","关闭秒数");
                Link(o,"next","确认调查后");
            }
        }

        void NodeFields(JObject n)
        {
            string type=TypeOf(n);
            bool known=EventLabels.TryGetValue(type,out var name);
            var picker=new DropdownField("事件类型",EventLabels.Values.ToList(),known?name:"未知类型 "+type);
            picker.RegisterValueChangedCallback(e=>
            {
                var nextType=EventLabels.First(kv=>kv.Value==e.newValue).Key;
                Change(()=>ChangeType(n,nextType));
                FocusSelection();
            });
            form.Add(picker);
            if(type=="dialogue" || type=="ending" || type=="investigate" || type=="choice")
            {
                TextInput(n,"speaker","人物名称（空为旁白）");
                TextInput(n,"text",type=="choice"?"选择提示":"正文",true);
                if(type=="dialogue")Flag(n,"pauseAuto","暂停自动播放");
            }
            switch(type)
            {
                case "choice": Choices(n);break;
                case "investigate": Investigation(n);break;
                case "condition": case "set":
                    TextInput(n,"key","变量名");
                    TextInput(n,"value",type=="set"?"赋值（字符串）":"等于（字符串）");
                    break;
                case "unlock": Link(n,"asset","解锁调查物品",Items);break;
                case "clue": Link(n,"asset","加入线索",Clues);break;
                case "portrait":
                    Heading(form,"图片留空时立绘离场");
                    Resource(n,"asset");Region(n);break;
                case "background": case "crossfade": Resource(n,"asset");break;
                case "fade": Pick(form,"方向",new[]{"out","in"},Read(n,"value"),v=>n["value"]=v);
                    form.Add(new Label("out 进入黑屏，in 从黑屏恢复。"));break;
                case "panel": Pick(form,"对话框",new[]{"hide","show"},Read(n,"value"),v=>n["value"]=v);
                    form.Add(new Label("hide 隐藏，show 显示。"));break;
                case "light": Number(n,"amount","强度 0–1（0 关闭）");Region(n);break;
                case "brightness": Number(n,"amount","亮度 0.2–1");break;
                case "shake": Number(n,"amount","振幅 0–18 像素");break;
                case "caption": TextInput(n,"text","独立文字",true);break;
                case "music": case "ambience": case "sound":
                    if(type!="sound")Heading(form,"留空时停止当前音轨");
                    Resource(n,"asset",true);break;
            }
            if(new[]{"portrait","crossfade","brightness","light","shake","caption","panel","fade","music"}.Contains(type))
                Number(n,"seconds","时长（秒）");
            if(new[]{"set","unlock","sound","clue"}.Contains(type))Flag(n,"once","本轮只触发一次");
            if(HasNext(type))
            {
                Heading(form,"跳转");
                Link(n,"next",type=="condition"?"条件满足":"下一节点");
                if(type=="condition")Link(n,"otherwise","条件不满足");
                ActionButton(form,"在下一节点前插入对话",()=>AddRow(false,true));
            }
        }

        void Choices(JObject row)
        {
            Heading(form,"选项  ·  变量名留空时始终显示");
            var choices=Options(row);
            for(int i=0;i<(choices?.Count??0);i++)
            {
                int k=i;
                var option=(JObject)choices[k];
                var buttons=Row(form);
                Heading(buttons,"选项 "+(k+1)).style.flexGrow=1;
                ActionButton(buttons,"上移",()=>Move(choices,k,k-1)).SetEnabled(k>0);
                ActionButton(buttons,"下移",()=>Move(choices,k,k+1)).SetEnabled(k+1<choices.Count);
                ActionButton(buttons,"移除",()=>{Change(()=>choices.RemoveAt(k));RenderForm();});
                TextInput(option,"text","选项文字");
                TextInput(option,"key","可见条件变量");
                TextInput(option,"value","等于（字符串）");
                Link(option,"next","选中后");
            }
            ActionButton(form,"添加选项",()=>{Change(()=>AddOption(row,""));RenderForm();});
        }

        void Move(JArray rows,int from,int to)
        {
            Change(()=>{var row=rows[from];rows.RemoveAt(from);rows.Insert(to,row);});RenderForm();
        }

        void Investigation(JObject n)
        {
            Heading(form,"可调查物品  ·  到达本页前需要执行相应的解锁事件");
            var array=Objects(n);
            for(int i=0;i<(array?.Count??0);i++)
            {
                int index=i;
                string id=array[i].ToString();
                var line=Row(form);
                Pick(line,"物品 "+(i+1),doc.Rows(Items).Select(Id),id,x=>array[index]=x);
                ActionButton(line,"定位",()=>Go(Items,id)).SetEnabled(doc.Find(Items,id)!=null);
                ActionButton(line,"移除",()=>{Change(()=>array.RemoveAt(index));RenderForm();});
            }
            ActionButton(form,"添加调查物品",()=>
            {
                Change(()=>
                {
                    if(Objects(n)==null)n["items"]=new JArray();
                    Objects(n).Add(doc.Rows(Items).Select(Id).FirstOrDefault(x=>!Objects(n).Values<string>().Contains(x))??"");
                });
                RenderForm();
            });
        }
    }
}
