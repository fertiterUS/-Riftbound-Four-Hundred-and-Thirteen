using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Gatekeeper.Editor
{
    // The legacy editor is a writer for its two existing schemas. Never round-trip a compiled campaign through it.
    public sealed class CampaignBrowser : EditorWindow
    {
        [Serializable] sealed class Graph { public StoryNode[] nodes=null; public CampaignData campaign=null; }
        Graph graph;
        string[] ids;
        int index;
        Vector2 scroll;
        string search="";
        [MenuItem("Gatekeeper/正式剧情 · 只读索引",false,2)]
        static void Open()=>GetWindow<CampaignBrowser>("正式剧情 · 只读").Show();
        void OnEnable()
        {
            graph=JsonUtility.FromJson<Graph>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"campaign.json")));
            ids=graph.nodes.Select(n=>n.origin).Distinct().ToArray();
            index=Mathf.Clamp(index,0,ids.Length-1);
        }
        void OnGUI()
        {
            EditorGUILayout.LabelField("转换结果   "+graph.campaign.version+"    ·    "+graph.nodes.Length+" 个执行节点",EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("重载",GUILayout.Width(68)))OnEnable();
            index=EditorGUILayout.Popup(index,ids);
            if(GUILayout.Button("检查剧情",GUILayout.Width(94)))ProjectBuild.Validate();
            EditorGUILayout.EndHorizontal();
            search=EditorGUILayout.TextField("跨节点查找",search);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            foreach(var n in graph.nodes)
            {
                string options=string.Join("\n",(n.options??Array.Empty<StoryOption>()).Select(o=>o.id+"    "+o.text+"   "+o.guard+"   → "+o.next));
                string details=string.Join("  ",new[]{n.asset,n.guard,n.key,n.value,n.speaker,n.text,string.Join(" ",n.items??Array.Empty<string>()),options});
                if(search.Length==0?n.origin!=ids[index]:!(n.id+details).Contains(search))continue;
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.SelectableLabel(n.id+"   "+n.type+"    → "+n.next+"    "+n.otherwise,GUILayout.Height(19));
                EditorGUILayout.LabelField(details,EditorStyles.wordWrappedLabel);
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
