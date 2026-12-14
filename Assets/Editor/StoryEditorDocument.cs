using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Gatekeeper.Editor
{
    // Only the editor needs a mutable tree. Preserve omitted and custom fields on round trips.
    internal sealed class StoryEditorDocument
    {
        internal const string Nodes = "nodes", Items = "items", Clues = "clues";
        internal static readonly string[] Kinds = { Nodes, Items, Clues };
        internal static Dictionary<string, string> EventLabels => new Dictionary<string, string>
        {
            {"dialogue","对话 / 旁白"}, {"choice","选项"}, {"investigate","调查"}, {"ending","结局"},
            {"set","设置变量"}, {"condition","条件分支"}, {"jump","跳转"}, {"unlock","解锁物品"}, {"clue","获得线索"},
            {"background","切换背景"}, {"crossfade","背景交叉淡化"}, {"portrait","人物立绘"},
            {"brightness","环境亮度"}, {"light","局部照明"}, {"shake","轻微震动"},
            {"caption","独立文字"}, {"panel","对话框动画"}, {"fade","黑屏转场"},
            {"sound","播放音效"}, {"music","背景音乐"}, {"ambience","环境声"}
        };

        internal JObject Root { get; }
        internal JArray this[string kind] => (JArray)Root[kind];
        internal string Start { get => Read(Root,"start"); set => Root["start"]=value; }
        internal string Json => Root.ToString(Formatting.Indented) + Environment.NewLine;
        internal static string Read(JObject row, string key) => row?[key]?.ToString() ?? "";
        internal static string Id(JObject row) => Read(row,"id");
        internal static string TypeOf(JObject row) => Read(row,"type");
        internal static bool HasNext(string type) => type!="ending" && type!="choice" && type!="investigate";

        internal StoryEditorDocument(string json)
        {
            using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling=DateParseHandling.None };
            Root=JObject.Load(reader, new JsonLoadSettings {DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
            while(reader.Read()) if(reader.TokenType!=JsonToken.Comment)throw new InvalidDataException("JSON 根对象后有多余内容。");
            foreach(string kind in Kinds)
            {
                if(Root[kind]==null && kind!=Nodes) Root[kind]=new JArray();
                if(!(Root[kind] is JArray rows) || rows.Any(v=>!(v is JObject)))
                    throw new InvalidDataException(kind+" 必须为对象数组。请检查源文件。");
            }
            foreach(var n in Rows(Nodes))
                foreach(string key in new[]{"items","options"})
                {
                    var array=n[key];
                    if(array==null || array.Type==JTokenType.Null)continue;
                    if(!(array is JArray a) || a.Any(t=>key=="items"? t.Type!=JTokenType.String:!(t is JObject)))
                        throw new InvalidDataException(Id(n)+" 的 "+key+" 数组格式有误。");
                }
        }

        internal IEnumerable<JObject> Rows(string kind) => this[kind].Children<JObject>();
        internal JObject Find(string kind, string id) => Rows(kind).FirstOrDefault(o=>Id(o)==id);
        internal IEnumerable<JObject> Search(string kind, string query)
        {
            string word=(query??"").Trim();
            return Rows(kind).Where(r=>word.Length==0 || r.Descendants().OfType<JValue>()
                .Any(t=>t.ToString().IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0));
        }

        internal static JArray Options(JObject n) => n["options"] as JArray;
        internal static JArray Objects(JObject n) => n["items"] as JArray;
        internal static void AddOption(JObject n, string target)
        {
            if(Options(n)==null)n["options"]=new JArray();
            Options(n).Add(new JObject{{"text","新选项"},{"next",target}});
        }

        string NextId(string kind)
        {
            var all=new HashSet<string>(Kinds.SelectMany(Rows).Select(Id));
            string prefix=kind==Nodes?"NODE_":kind==Items?"ITEM_":"CLUE_";
            for(int i=1;;i++)
            {
                string id=prefix+i.ToString("D3",CultureInfo.InvariantCulture);
                if(!all.Contains(id))return id;
            }
        }

        internal static void ChangeType(JObject row,string type)
        {
            if(!EventLabels.ContainsKey(type))throw new ArgumentException("未知事件类型。");
            row["type"]=type;
            if(!HasNext(type))row.Remove("next");
            if(type!="set" && type!="clue" && type!="sound" && type!="unlock")row.Remove("once");
            if(type!="condition")row.Remove("otherwise");
            if(type=="choice" && Options(row)==null) AddOption(row,"");
            if(type=="investigate" && Objects(row)==null) row["items"]=new JArray();
            if(type=="fade")row["value"]="out";
            if(type=="panel")row["value"]="show";
            if(type=="brightness")row["amount"]=1f;
            if(type=="shake")row["amount"]=5f;
            if(type=="light")row["amount"]=.55f;
            if(type=="portrait" || type=="light")Rect(row,230,28,550,692);
            if(type=="caption")row["seconds"]=2f;
            else if(new[]{"fade","panel","light","shake","brightness","portrait","crossfade","music"}.Contains(type))
                row["seconds"]=type=="shake"?.25f:.5f;
        }

        static void Rect(JObject o,int x,int y,int w,int h)
        { o["x"]=x; o["y"]=y; o["width"]=w; o["height"]=h; }

        internal JObject Add(string kind,string type="dialogue",JObject after=null,bool insert=false,bool clone=false)
        {
            string id=NextId(kind);
            var row=clone && after!=null?(JObject)after.DeepClone():new JObject();
            row["id"]=id;
            if(!clone)
            {
                if(kind==Nodes)
                {
                    ChangeType(row,type);
                    if(insert && after!=null && HasNext(TypeOf(after)) && HasNext(type))
                    {
                        row["next"]=Read(after,"next");
                        after["next"]=id;
                    }
                }
                else if(kind==Items)Rect(row,1100,460,200,135);
            }
            if(after!=null && after.Parent==this[kind])after.AddAfterSelf(row);
            else this[kind].Add(row);
            if(kind==Nodes && string.IsNullOrWhiteSpace(Start))Start=id;
            return row;
        }

        // Enumerate actual ID tokens. Variable values and visible text are never reference targets.
        internal IEnumerable<JToken> References(string kind, string id)
        {
            if(string.IsNullOrWhiteSpace(id))yield break;
            if(kind==Nodes)
            {
                if(Start==id)yield return Root["start"];
                foreach(var obj in Rows(Items)) if(Read(obj,"next")==id)yield return obj["next"];
            }
            foreach(var n in Rows(Nodes))
            {
                if(kind==Nodes)
                {
                    if(Read(n,"next")==id)yield return n["next"];
                    if(Read(n,"otherwise")==id)yield return n["otherwise"];
                    if(Options(n)!=null)
                        foreach(var o in Options(n).Children<JObject>())
                            if(Read(o,"next")==id)yield return o["next"];
                }
                if(kind==Items && Objects(n)!=null)
                    foreach(var item in Objects(n)) if(item.ToString()==id)yield return item;
                if((kind==Items && TypeOf(n)=="unlock" || kind==Clues && TypeOf(n)=="clue") && Read(n,"asset")==id)
                    yield return n["asset"];
            }
        }

        internal void Rename(string kind,JObject row,string name)
        {
            if(string.IsNullOrWhiteSpace(name) || name!=name.Trim())throw new ArgumentException("ID 不能为空或包含首尾空白。");
            string old=Id(row);
            if(name==old)return;
            if(Kinds.SelectMany(Rows).Any(r=>Id(r)==name))throw new ArgumentException("已存在 ID "+name);
            if(Rows(kind).Count(r=>Id(r)==old)==1)
                foreach(var token in References(kind,old).ToList())token.Replace(new JValue(name));
            row["id"]=name;
        }

        internal void Remove(string kind,JObject row,bool splice)
        {
            if(splice && kind==Nodes)
            {
                string target=Read(row,"next");
                if(target==Id(row)||Find(Nodes,target)==null)throw new InvalidOperationException("没有有效后继节点。");
                foreach(var token in References(kind,Id(row)).ToList())token.Replace(new JValue(target));
            }
            row.Remove();
        }

        internal List<string> Validate(Func<string,bool> exists=null) => NarrativeManager.Validate(Json,exists);

        // Write beside the original so the final replace stays on one volume. Never overwrite external edits.
        internal string Save(string path,string expectedText,string backupFolder,Func<string,bool> exists=null)
        {
            var errors=Validate(exists);
            if(errors.Count>0)throw new InvalidDataException(string.Join("\n",errors));
            if(!File.Exists(path) || File.ReadAllText(path)!=expectedText)
                throw new IOException("磁盘上的剧情已被外部修改。请先导出草稿，再重新载入。");
            Directory.CreateDirectory(backupFolder);
            string token=DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+"_"+Guid.NewGuid().ToString("N").Substring(0,6);
            string tmp=path+"."+token+".tmp", backup=Path.Combine(backupFolder,Path.GetFileNameWithoutExtension(path)+"_"+token+".json");
            try
            {
                File.WriteAllText(tmp,Json,new UTF8Encoding(false));
                File.Replace(tmp,path,backup);
            }
            finally { if(File.Exists(tmp))File.Delete(tmp); }
            return backup;
        }
    }
}
