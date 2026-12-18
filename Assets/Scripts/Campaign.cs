using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Gatekeeper
{
    [Serializable] public class CampaignData
    {
        public string version, credits, frame;
        public int stage;
        public CampaignUI ui;
        public Definition[] definitions;
        public Exhibit[] objects;
        public Paper[] papers;
        public Part[] endings;
    }
    [Serializable] public class CampaignUI
    {
        public string title, subtitle, new_game_confirmation, load_confirmation, exit_confirmation, inspect_prompt,
            read_gate_prompt, document_close, document_previous, document_next, clue_title, save_success, save_failure,
            load_failure, no_continue, end_title, review_close, testimony_no_file, not_interactive_gate;
        public string[] main_menu, pause, settings, new_game_buttons, load_buttons, exit_buttons, end_buttons;
    }
    [Serializable] public class Definition { public string key, kind, initial; public string[] domain; }
    [Serializable] public class Exhibit { public string id, name, description, image; public Part[] routes; }
    [Serializable] public class Part { public string id, paper, guard, text, title; }
    [Serializable] public class Paper { public string id, title; public Part[] blocks; }
    [Serializable] public class Entry
    {
        public string item, origin, stamp, paper;
        public string[] selected;
        public bool read, result;
    }
    public sealed partial class StoryState
    {
        public string edition = "", checksum = "";
        public List<Entry> records = new List<Entry>();
        public List<string> commits = new List<string>(), seen = new List<string>(), read = new List<string>();
        // One-based reader index. Zero means no reader. Page is zero-based.
        public int reader, leaf;
        public bool fromArchive;
    }

    public sealed partial class NarrativeManager
    {
        public CampaignData Campaign { get; private set; }
        public long Epoch { get; private set; }
        readonly Dictionary<string, Definition> defs = new Dictionary<string, Definition>();
        readonly Dictionary<string, Exhibit> exhibits = new Dictionary<string, Exhibit>();
        readonly Dictionary<string, Paper> papers = new Dictionary<string, Paper>();
        readonly Dictionary<string, string> owners = new Dictionary<string, string>();
        public bool Reading => State != null && State.reader > 0;
        public Entry OpenEntry => Reading ? State.records[State.reader - 1] : null;
        public Exhibit ObjectFor(string key) => exhibits[key];
        public string DocumentName(Entry e) => Blank(e.paper) ? exhibits[e.item].name : papers[e.paper].title;
        public bool GateMet => (Current.required ?? Array.Empty<string>()).All(d => State.read.Contains(d));
        public string SignedReport => GetVar("report_mode") == "official" ? "D26" : "D27";

        static void Require(bool valid, string name)
        {
            if (!valid) throw new FormatException("剧情格式或记录不匹配 " + name);
        }

        // Only locally declared, typed equalities and boolean operators, no general expression evaluation.
        bool Matches(string code, StoryState state)
        {
            if (Blank(code)) return true;
            var stack = new Stack<bool>();
            foreach (var token in code.Split(' '))
            {
                if (token == "!") stack.Push(!stack.Pop());
                else if (token == "&" || token == "|")
                {
                    var a = stack.Pop();
                    var b = stack.Pop();
                    stack.Push(token == "&" ? a && b : a || b);
                }
                else
                {
                    var pair = token.Split('=');
                    Require(pair.Length == 2 && defs.TryGetValue(pair[0], out var d) && d.domain.Contains(pair[1]), token);
                    stack.Push(state != null && state.variables.Find(v => v.key == pair[0])?.value == pair[1]);
                }
            }
            Require(stack.Count == 1, code);
            return stack.Pop();
        }

        void CheckCampaign(Func<string, bool> exists)
        {
            Require(!Blank(Campaign.version) && Campaign.definitions.Length == 14, "edition");
            foreach (var d in Campaign.definitions)
            {
                Require(d.domain.Contains(d.initial) && d.domain.Distinct().Count() == d.domain.Length &&
                    (d.kind == "bool" ? d.domain.SequenceEqual(new[]{"0","1"}) : d.kind == "enum"), d.key);
                defs.Add(d.key, d);
            }
            foreach (var d in Campaign.papers)
            {
                papers.Add(d.id, d);
                Require(d.blocks.Length > 0 && !Blank(d.title), d.id);
                foreach (var b in d.blocks) { Require(!Blank(b.text), d.id); Matches(b.guard, null); }
            }
            foreach (var e in Campaign.endings) Matches(e.guard, null);
            foreach (var t in Campaign.objects)
            {
                exhibits.Add(t.id, t);
                Require(exists("Art/" + t.image) && !Blank(t.name) && !Blank(t.description), t.id);
                foreach (var r in t.routes) { Require(papers.ContainsKey(r.paper), t.id); Matches(r.guard, null); }
            }
            foreach (var n in nodes.Values)
            {
                Matches(n.guard, null);
                if (n.type == "set") Require(defs[n.key].domain.Contains(n.value), n.id);
                foreach (var o in n.options ?? Array.Empty<StoryOption>())
                {
                    Require(!Blank(o.id), n.id);
                    owners.Add(o.id, n.origin);
                    Matches(o.guard, null);
                }
                if (!Blank(n.publish)) Require(exhibits.ContainsKey(n.publish), n.publish);
                foreach (var k in n.items ?? Array.Empty<string>()) Require(exhibits.ContainsKey(k), k);
                foreach (var d in n.required ?? Array.Empty<string>())
                    Require(n.items.Any(t => exhibits[t].routes.Any(x => x.paper == d)), n.id);
            }
        }

        // Mutate only an isolated copy. Effects, paper revisions and the live cursor travel together.
        public NarrativeManager Fork()
        {
            var t = (NarrativeManager)MemberwiseClone();
            if (State != null) t.State = JsonUtility.FromJson<StoryState>(JsonUtility.ToJson(State));
            t.Effects = new List<StoryNode>();
            return t;
        }

        public void ChooseId(string id, long epoch)
        {
            if (epoch != Epoch || Campaign == null || Current.type != "choice" || Reading || !GateMet)
                throw new InvalidOperationException("页面已变更或尚未核对。");
            var o = Current.options.SingleOrDefault(x => x.id == id);
            if (o == null || !Matches(o.guard, State) || State.commits.Any(key => owners[key] == Current.origin))
                throw new InvalidOperationException("选项已失效。");
            var t = Fork();
            if (id != "count_399") t.State.commits.Add(id);
            t.State.history.Add(new StoryLine { speaker = "选择", text = o.text });
            t.Run(o.next);
            State = t.State; Epoch = t.Epoch; Effects = t.Effects; Options = t.Options; Hotspots = t.Hotspots;
        }

        void RegisterPage(string key, StoryNode n, bool result)
        {
            var obj = exhibits[key];
            var doc = obj.routes.Length == 0 ? "" : obj.routes.Single(x => Matches(x.guard, State)).paper;
            var parts = Blank(doc) ? Array.Empty<string>() : papers[doc].blocks.Where(b => Matches(b.guard, State)).Select(b => b.id).ToArray();
            Require(Blank(doc) || parts.Length != 0, key);
            var last = State.records.LastOrDefault(e => e.item == key);
            if (last != null && last.paper == doc && last.selected.SequenceEqual(parts) && last.result == result) return;
            State.records.Add(new Entry { item = key, origin = n.origin, stamp = n.stamp, paper = doc,
                selected = parts, result = result });
        }

        public int Latest(string key) => State.records.FindLastIndex(e => e.item == key);
        public bool IsPast(Entry e) => State.records[Latest(e.item)] != e;
        public string[] Leaves(Entry e)
        {
            var obj = exhibits[e.item];
            string body = obj.description;
            if (!Blank(e.paper))
            {
                var blocks = papers[e.paper].blocks.Where(b => e.selected.Contains(b.id));
                body += "\n\n" + string.Join("\n", blocks.Select(b => b.text));
            }
            // The layout is fixed in reference pixels. Keep breaks identical after a window resize or reload.
            var rows = new List<string>();
            foreach (var line in body.Replace("\r", "").Split('\n'))
            {
                if (line.Length == 0) rows.Add("");
                for (int i = 0; i < line.Length;)
                {
                    int len = Math.Min(34, line.Length - i);
                    if (i + len < line.Length && "，。！？：；、）》”".Contains(line[i+len].ToString())) len++;
                    rows.Add(line.Substring(i, len)); i += len;
                }
            }
            var pages = new List<string>();
            for (int i = 0; i < rows.Count; i += 10) pages.Add(string.Join("\n", rows.Skip(i).Take(10)));
            return pages.ToArray();
        }
        public void OpenPaper(int index, bool archive, long epoch)
        {
            if (epoch != Epoch || Reading || index < 0 || index >= State.records.Count) throw new InvalidOperationException();
            var e = State.records[index];
            if(Current.type=="ending" && index!=Latest("IT_FINAL_REPORT") && index!=Latest("IT_PACKET_LIST"))throw new InvalidOperationException();
            if (!archive && (IsPast(e) || Current.items == null || !Current.items.Contains(e.item))) throw new InvalidOperationException();
            State.reader = index + 1; State.leaf = 0; State.fromArchive = archive;
            if (!State.seen.Contains(e.item)) State.seen.Add(e.item);
            Epoch++;
        }
        public void Turn(int page, long epoch)
        {
            if (epoch != Epoch || !Reading || page < 0 || page >= Leaves(OpenEntry).Length) throw new InvalidOperationException();
            State.leaf = page;
            if(Current.type!="ending" && page==Leaves(OpenEntry).Length-1)MarkRead(OpenEntry);
            Epoch++;
        }
        public void CancelReader(long epoch)
        {
            if(epoch!=Epoch || !Reading)throw new InvalidOperationException();
            State.reader=State.leaf=0;State.fromArchive=false;Epoch++;
        }
        public void ClosePaper(long epoch)
        {
            if (epoch != Epoch || !Reading) throw new InvalidOperationException();
            var e = OpenEntry;
            if(Current.type=="ending"){CancelReader(epoch);return;}
            // An early close must leave the item available and a required document locked.
            if(State.leaf==Leaves(e).Length-1)MarkRead(e);
            State.leaf = State.reader = 0; State.fromArchive = false; Epoch++;
        }

        void MarkRead(Entry entry)
        {
            entry.read=true;
            if(!Blank(entry.paper) && !State.read.Contains(entry.paper))State.read.Add(entry.paper);
        }

        void CheckResume(StoryState s, StoryNode n)
        {
            Require(s.edition == Campaign.version && s.variables.Count == defs.Count &&
                s.variables.All(v => defs.TryGetValue(v.key, out var d) && d.domain.Contains(v.value)), "version");
            Require(s.commits != null && s.commits.All(owners.ContainsKey) &&
                s.commits.Select(c => owners[c]).Distinct().Count() == s.commits.Count, "choices");
            Require(Blank(n.feedback) || n.feedback == "count_399" || s.commits.LastOrDefault() == n.feedback, "feedback");
            Require(s.read != null && s.seen != null && s.records != null && s.reader >= 0 && s.reader <= s.records.Count, "reader");
            Require(s.read.All(k => s.records.Any(r => r.paper == k && r.read)) && s.seen.All(k => s.records.Any(r => r.item == k)), "catalogue");
            foreach (var e in s.records)
            {
                var obj = exhibits[e.item];
                Require(nodes.Values.Any(p => p.origin == e.origin && (e.result ? p.publish == e.item :
                    p.items != null && p.items.Contains(e.item))), e.item);
                Require(obj.routes.Length == 0 ? Blank(e.paper) && e.selected.Length == 0 :
                    obj.routes.Any(r => r.paper == e.paper) && e.selected.Length > 0 &&
                    papers[e.paper].blocks.Where(b => e.selected.Contains(b.id)).Select(b => b.id).SequenceEqual(e.selected), "revision");
                if (e.read) Require(s.seen.Contains(e.item) && (Blank(e.paper) || s.read.Contains(e.paper)), "read");
            }
            Require(s.reader == 0 ? s.leaf == 0 && !s.fromArchive :
                s.leaf >= 0 && s.leaf < Leaves(s.records[s.reader-1]).Length &&
                (s.fromArchive || (n.items != null && n.items.Contains(s.records[s.reader-1].item))), "page");
            if (n.type == "ending" && Campaign.stage == 4)
                Require((s.reader==0 || new[]{"IT_PACKET_LIST","IT_FINAL_REPORT"}.Contains(s.records[s.reader-1].item))
                    && s.commits.LastOrDefault() == "finish_credits" && s.variables.Single(v => v.key == "ending_id").value == n.value
                    && Campaign.endings.Single(e => Matches(e.guard,s)).id == n.value, "ending");
        }
    }
}
