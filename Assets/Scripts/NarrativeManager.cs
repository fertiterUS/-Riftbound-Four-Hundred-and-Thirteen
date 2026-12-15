using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gatekeeper
{
    [Serializable]
    public sealed class StoryNode
    {
        public string id, type, speaker, text, asset, key, value, next, otherwise;
        public float x, y, width, height, seconds, amount;
        public bool once, pauseAuto;
        public StoryOption[] options;
        public string[] items, required;
        public string origin, stamp, feedback, guard, publish;
    }

    [Serializable]
    public sealed class StoryOption
    {
        public string id, text, next, key, value, guard;
    }

    [Serializable]
    public sealed class StoryItem
    {
        public string id, name, image, description, next;
        public float x, y, width, height, openSeconds, closeSeconds;
        public bool repeatable;
    }

    [Serializable]
    public sealed class StoryClue
    {
        public string id, name, image, description;
    }

    [Serializable]
    public sealed class StoryVar
    {
        public string key, value;
    }

    [Serializable]
    public sealed class StoryLine
    {
        public string speaker, text;
    }

    [Serializable]
    public sealed partial class StoryState
    {
        public int schema;
        public string node, background = "", portrait = "", music = "", ambience = "";
        public float x, y, width, height;
        // Zeroes also represent V0.1 saves before light controls existed.
        public float darkness, glow, lightX, lightY, lightW, lightH;
        public List<string> clues = new List<string>();
        public List<string> endings = new List<string>();
        public List<string> unlocked = new List<string>();
        public List<string> consumed = new List<string>();
        public List<string> once = new List<string>();
        public List<StoryVar> variables = new List<StoryVar>();
        public List<StoryLine> history = new List<StoryLine>();
    }

    /// <summary>
    /// Each user action runs to the next stable page. The UI consumes Effects in order.
    /// Only stable pages are saved. Restore rebuilds the page without executing its events.
    /// </summary>
    public sealed partial class NarrativeManager
    {
        [Serializable]
        private sealed class StoryData
        {
            public string start = "";
            public CampaignData campaign = null;
            public StoryNode[] nodes = null;
            public StoryItem[] items = null;
            public StoryClue[] clues = null;
        }

        private readonly Dictionary<string, StoryNode> nodes = new Dictionary<string, StoryNode>();
        private readonly Dictionary<string, StoryItem> items = new Dictionary<string, StoryItem>();
        private readonly Dictionary<string, StoryClue> clues = new Dictionary<string, StoryClue>();
        private readonly HashSet<string> ids = new HashSet<string>();
        private string start;

        public StoryState State { get; private set; }
        public StoryNode Current => State == null ? null : nodes[State.node];
        public List<StoryOption> Options { get; private set; } = new List<StoryOption>();
        public List<StoryItem> Hotspots { get; private set; } = new List<StoryItem>();
        public List<StoryNode> Effects { get; private set; } = new List<StoryNode>();

        public NarrativeManager(string json, Func<string, bool> exists = null)
        {
            var errors = Read(json, exists ?? ResourceExists);
            if (errors.Count != 0) throw new FormatException(string.Join("\n", errors));
        }

        private NarrativeManager() { }

        public static List<string> Validate(string json, Func<string, bool> exists = null)
            => new NarrativeManager().Read(json, exists ?? ResourceExists);

        private static bool ResourceExists(string path) => path.StartsWith("Audio/", StringComparison.Ordinal)
            ? Resources.Load<AudioClip>(path) != null
            : Resources.Load<Texture2D>(path) != null;

        private static bool Blank(string s) => string.IsNullOrWhiteSpace(s);
        private static bool Duration(float seconds) => seconds >= 0 && !float.IsInfinity(seconds);
        private static bool Within(float value, float min, float max) => value >= min && value <= max;
        private static bool RectValid(float x, float y, float w, float h)
            => x >= 0 && y >= 0 && w > 0 && h > 0 && x + w <= 1920 && y + h <= 720;

        private static bool Page(string type)
            => type == "dialogue" || type == "choice" || type == "investigate" || type == "ending";

        private List<string> Read(string json, Func<string, bool> exists)
        {
            var errors = new List<string>();
            StoryData data;
            try { data = JsonUtility.FromJson<StoryData>(json); }
            catch (Exception ex) { errors.Add("JSON 无法解析：" + ex.Message); return errors; }
            if (data?.nodes == null || data.nodes.Length == 0)
            {
                errors.Add("缺少非空节点数组 nodes。");
                return errors;
            }

            void Check(bool ok, string error) { if (!ok) errors.Add(error); }
            void Register<T>(Dictionary<string, T> table, T row, string id, string category)
            {
                if (Blank(id) || id.Trim() != id) errors.Add(category + " ID 缺失或包含首尾空格。");
                else if (!ids.Add(id)) errors.Add("重复 ID：" + id);
                else table.Add(id, row);
            }
            void Target(string from, string id)
                => Check(!Blank(id) && nodes.ContainsKey(id), from + " 跳转目标无效：" + id);
            var checkedPaths = new Dictionary<string, bool>();
            void Asset(string owner, string folder, string asset)
            {
                string path = folder + "/" + asset;
                if (!checkedPaths.ContainsKey(path))
                    checkedPaths[path] = !Blank(asset) && !asset.Contains("..") && !asset.Contains("\\") && exists(path);
                Check(checkedPaths[path], owner + " 缺失资源：" + path);
            }

            foreach (var n in data.nodes) Register(nodes, n, n?.id, "节点");
            foreach (var item in data.items ?? Array.Empty<StoryItem>())
            {
                Register(items, item, item?.id, "调查对象");
                if (item == null) continue;
                Target(item.id, item.next);
                Asset(item.id, "Art", item.image);
                Check(!Blank(item.name) && !Blank(item.description), item.id + " 调查名称或描述为空。");
                Check(RectValid(item.x, item.y, item.width, item.height), item.id + " 调查区域超出范围或尺寸无效。");
                Check(Duration(item.openSeconds) && Duration(item.closeSeconds), item.id + " 调查窗口动画时长无效。");
            }
            foreach (var clue in data.clues ?? Array.Empty<StoryClue>())
            {
                Register(clues, clue, clue?.id, "线索");
                if (clue == null) continue;
                Asset(clue.id, "Art", clue.image);
                Check(!Blank(clue.name) && !Blank(clue.description), clue.id + " 线索名称或描述为空。");
            }

            Campaign = data.campaign != null && !Blank(data.campaign.version) ? data.campaign : null;
            if (Campaign == null && data.nodes.Any(n => !Blank(n?.origin))) errors.Add("缺少正式剧情版本。");
            if (Campaign != null && errors.Count == 0)
            {
                try { CheckCampaign(exists); }
                catch (Exception ex) { errors.Add("正式剧情校验异常 " + ex.Message); }
            }
            start = data.start;
            Target("start", start);
            var unlocks = new HashSet<string>(nodes.Values.Where(n => n.type == "unlock").Select(n => n.asset));
            foreach (var n in nodes.Values)
            {
                if (Page(n.type) || n.type == "caption") Check(!Blank(n.text), n.id + " 缺少正文 text。");
                if (!Page(n.type) || n.type == "dialogue") Target(n.id, n.next);
                else Check(Blank(n.next), n.id + " 不应设置 next。");
                Check(Duration(n.seconds), n.id + " seconds 无效。");
                Check(!n.once || n.type == "set" || n.type == "sound" || n.type == "clue" || n.type == "unlock",
                      n.id + " 不支持 once。");
                switch (n.type)
                {
                    case "dialogue": case "jump": case "ending": break;
                    case "set": case "condition":
                        Check(!Blank(n.key) || (Campaign != null && n.type == "condition" && !Blank(n.guard)), n.id + " 缺少变量名 key。");
                        if (n.type == "condition") Target(n.id + ".otherwise", n.otherwise);
                        break;
                    case "choice":
                        Check(n.options != null && n.options.Length > 0, n.id + " 至少需要一个选项。");
                        foreach (var o in n.options ?? Array.Empty<StoryOption>())
                        {
                            Check(!Blank(o?.text), n.id + " 选项文本为空。");
                            Target(n.id, o?.next);
                            Check(!Blank(o?.key) || Blank(o?.value), n.id + " 条件选项缺少 key。");
                        }
                        break;
                    case "investigate":
                        Check(n.items != null && n.items.Length > 0, n.id + " 未指定调查对象。");
                        var seen = new HashSet<string>();
                        foreach (var id in n.items ?? Array.Empty<string>())
                        {
                            Check(!Blank(id) && items.ContainsKey(id), n.id + " 无效调查对象：" + id);
                            Check(seen.Add(id), n.id + " 重复调查对象：" + id);
                            Check(unlocks.Contains(id), n.id + " 缺少解锁事件：" + id);
                        }
                        break;
                    case "unlock": Check(items.ContainsKey(n.asset ?? ""), n.id + " 无效调查对象：" + n.asset); break;
                    case "clue": Check(clues.ContainsKey(n.asset ?? ""), n.id + " 无效线索：" + n.asset); break;
                    case "fade": Check(n.value == "in" || n.value == "out", n.id + " 淡变方向须为 in 或 out。"); break;
                    case "background": case "crossfade": Asset(n.id, "Art", n.asset); break;
                    case "panel": Check(n.value == "show" || n.value == "hide", n.id + " 对话框须为 show 或 hide。"); break;
                    case "brightness": Check(Within(n.amount, .2f, 1), n.id + " 环境亮度须在 0.2 至 1 之间。"); break;
                    case "light":
                        Check(Within(n.amount, 0, 1), n.id + " 局部光照强度须在 0 至 1 之间。");
                        Check(n.amount == 0 || RectValid(n.x, n.y, n.width, n.height), n.id + " 光照区域超出范围或尺寸无效。");
                        break;
                    case "shake": Check(Within(n.amount, 0, 18), n.id + " 震动幅度须在 0 至 18 之间。"); break;
                    case "caption": break;
                    case "portrait":
                        if (!string.IsNullOrEmpty(n.asset))
                        {
                            Asset(n.id, "Art", n.asset);
                            Check(RectValid(n.x, n.y, n.width, n.height), n.id + " 立绘超出范围或尺寸无效。");
                        }
                        break;
                    case "sound": case "music": case "ambience":
                        if (n.type == "sound" || !string.IsNullOrEmpty(n.asset)) Asset(n.id, "Audio", n.asset);
                        break;
                    default: errors.Add(n.id + " 未知事件类型：" + n.type); break;
                }
            }
            // A closed loop of automatic nodes cannot ever yield control back to the player.
            if (errors.Count == 0)
            {
                var reachable = new HashSet<string>(nodes.Values.Where(n => Page(n.type)).Select(n => n.id));
                int count;
                do
                {
                    count = reachable.Count;
                    foreach (var n in nodes.Values)
                        if (reachable.Contains(n.next) || n.type == "condition" && reachable.Contains(n.otherwise))
                            reachable.Add(n.id);
                } while (count != reachable.Count);
                foreach (var id in nodes.Keys)
                    Check(reachable.Contains(id), id + " 自动事件无法到达可显示页面。");
            }
            return errors;
        }

        public StoryClue GetClue(string id) => clues[id];
        public string GetVar(string key) => State?.variables.Find(v => v.key == key)?.value ?? "";

        private void SetVar(string key, string value)
        {
            var v = State.variables.Find(entry => entry.key == key);
            if (v == null) State.variables.Add(v = new StoryVar { key = key });
            v.value = value ?? "";
        }

        public void Start()
        {
            State = new StoryState { schema = Campaign == null ? 1 : 4 };
            if (Campaign != null)
            {
                State.edition = Campaign.version;
                foreach (var d in Campaign.definitions) SetVar(d.key, d.initial);
            }
            Run(start);
            if (Campaign != null) ChooseId("start", Epoch);
        }

        public void Advance()
        {
            if (Current?.type != "dialogue") throw new InvalidOperationException("当前页面不能直接推进。");
            if (Campaign != null && (!GateMet || Reading)) throw new InvalidOperationException("请先完成阅读。");
            Run(Current.next);
        }

        public void Choose(int zeroBasedVisibleIndex)
        {
            if (Campaign != null) throw new InvalidOperationException("正式剧情须按选项标识提交。");
            var option = Options[zeroBasedVisibleIndex];
            State.history.Add(new StoryLine { speaker = "选择", text = option.text });
            Run(option.next);
        }

        public void Inspect(string itemId)
        {
            var item = Hotspots.Find(i => i.id == itemId);
            if (item == null) throw new InvalidOperationException("当前无法调查：" + itemId);
            if (!item.repeatable) State.consumed.Add(item.id);
            Run(item.next);
        }

#if UNITY_EDITOR || DEBUG
        public string[] DebugIds => nodes.Keys.ToArray();
        public StoryState DebugBefore { get; private set; }
        private string stopBefore;
        private bool previewJump;

        private static StoryState Copy(StoryState state)
            => JsonUtility.FromJson<StoryState>(JsonUtility.ToJson(state));

        // Only the read-only node, item and clue dictionaries are shared. Failures
        // never replace the live state, choice list, hotspots or queued transitions.
        public void DebugSet(string key, string value)
        {
            if (State == null) throw new InvalidOperationException("请先开始测试。");
            if (Blank(key) || key.Trim() != key) throw new ArgumentException("变量名不能为空或含有首尾空白。");
            var trial = (NarrativeManager)MemberwiseClone();
            trial.State = Copy(State);
            trial.SetVar(key, value);
            Restore(trial.State);
        }

        public void DebugJump(string id)
        {
            if (Blank(id) || !nodes.ContainsKey(id)) throw new ArgumentException("找不到剧情节点：" + id);
            var trial = (NarrativeManager)MemberwiseClone();
            trial.State = State == null ? PreviewStart(id) : Copy(State);
            var before = Copy(trial.State);
            trial.previewJump = true;
            trial.Run(id);
            DebugBefore = before;
            State = trial.State;
            Options = trial.Options;
            Hotspots = trial.Hotspots;
            Effects = trial.Effects;
        }

        // Editor preview from a cold start. Traverse stable pages in breadth-first
        // order, running automatic events only in memory. Unconnected draft nodes
        // can still be tested with a clean state. Never load or write player files.
        private StoryState PreviewStart(string target)
        {
            var probe = (NarrativeManager)MemberwiseClone();
            probe.stopBefore = target;
            var queue = new Queue<(string next, StoryState state)>();
            queue.Enqueue((start, new StoryState { schema = 1 }));
            var visited = new HashSet<string>();
            const int maxPages = 1024;
            for (int step = 0; step < maxPages && queue.Count > 0; step++)
            {
                var entry = queue.Dequeue();
                probe.State = entry.state;
                probe.DebugBefore = null;
                try { probe.Run(entry.next); }
                catch (FormatException) { continue; }
                catch (InvalidOperationException) { continue; }
                if (probe.DebugBefore != null) return probe.DebugBefore;

                var page = probe.Current;
                var state = probe.State;
                // Loops can add to the history without changing any branch conditions.
                var lines = state.history;
                state.history = null;
                bool firstVisit = visited.Add(JsonUtility.ToJson(state));
                state.history = lines;
                if (!firstVisit) continue;
                if (page.type == "dialogue") queue.Enqueue((page.next, state));
                foreach (var option in probe.Options)
                {
                    if (queue.Count + step >= maxPages) break;
                    var child = Copy(state);
                    child.history.Add(new StoryLine { speaker = "选择", text = option.text });
                    queue.Enqueue((option.next, child));
                }
                foreach (var item in probe.Hotspots)
                {
                    if (queue.Count + step >= maxPages) break;
                    var child = Copy(state);
                    if (!item.repeatable) child.consumed.Add(item.id);
                    queue.Enqueue((item.next, child));
                }
            }
            return new StoryState { schema = 1 };
        }
#endif

        private void Run(string id)
        {
            Effects = new List<StoryNode>();
            for (int steps = 0; steps < 4096; steps++)
            {
#if UNITY_EDITOR || DEBUG
                if (id == stopBefore) { DebugBefore = State; return; }
#endif
                var n = nodes[id];
                id = n.next;
                if (Campaign != null && n.type=="portrait" && (n.asset ?? "")==State.portrait)continue;
                if (n.once && State.once.Contains(n.id)) continue;
                if (n.once) State.once.Add(n.id);
                switch (n.type)
                {
                    case "jump":
                        if (!Blank(n.publish)) RegisterPage(n.publish, n, true);
                        continue;
                    case "condition":
                        if (!Blank(n.guard) ? !Matches(n.guard, State) : GetVar(n.key) != (n.value ?? "")) id = n.otherwise;
                        continue;
                    case "set": SetVar(n.key, n.value); continue;
                    case "unlock":
                        if (!State.unlocked.Contains(n.asset)) State.unlocked.Add(n.asset);
                        continue;
                    case "clue":
                        if (State.clues.Contains(n.asset)) continue;
                        State.clues.Add(n.asset);
                        break;
                    case "background": case "crossfade": State.background = n.asset; break;
                    case "brightness": State.darkness = 1f - n.amount; break;
                    case "light":
                        State.glow = n.amount;
                        State.lightX = n.amount > 0 ? n.x : 0;
                        State.lightY = n.amount > 0 ? n.y : 0;
                        State.lightW = n.amount > 0 ? n.width : 0;
                        State.lightH = n.amount > 0 ? n.height : 0;
                        break;
                    case "portrait":
                        State.portrait = n.asset ?? "";
                        State.x = n.x; State.y = n.y; State.width = n.width; State.height = n.height;
                        break;
                    case "music": State.music = n.asset ?? ""; break;
                    case "ambience": State.ambience = n.asset ?? ""; break;
                    case "sound": case "fade": case "shake": case "caption": case "panel": break;
                    default:
                        State.node = n.id;
                        if (n.type == "ending" && !State.endings.Contains(n.id)) State.endings.Add(n.id);
                        if (Campaign != null && n.items != null)
                            foreach (var obj in n.items) RegisterPage(obj, n, false);
                        if (Campaign == null || n.type != "choice" || n.origin == "P00")
                            State.history.Add(new StoryLine { speaker = n.speaker ?? "", text = n.text });
                        Show(State, n);
                        return;
                }
                Effects.Add(n);
            }
            throw new InvalidOperationException("自动事件超过 4096 步，请检查条件循环：" + id);
        }

        private void Show(StoryState state, StoryNode n)
        {
            var options = new List<StoryOption>();
            var hotspots = new List<StoryItem>();
            if (n.type == "choice")
            {
                foreach (var o in n.options)
                    if (Matches(o.guard, state) && (Blank(o.key) || (state.variables.Find(v => v.key == o.key)?.value ?? "") == (o.value ?? "")))
                        options.Add(o);
                if (options.Count == 0) throw new FormatException(n.id + " 没有满足条件的选项。");
            }
            if (n.type == "investigate")
            {
#if UNITY_EDITOR || DEBUG
                if (previewJump && !n.items.Any(id => state.unlocked.Contains(id) && !state.consumed.Contains(id)))
                {
                    foreach (var id in n.items)
                    {
                        if (!state.unlocked.Contains(id)) state.unlocked.Add(id);
                        state.consumed.Remove(id);
                    }
                }
#endif
                foreach (var id in n.items)
                    if (state.unlocked.Contains(id) && !state.consumed.Contains(id)) hotspots.Add(items[id]);
                if (hotspots.Count == 0) throw new FormatException(n.id + " 没有已解锁且可用的调查对象。");
            }
            Epoch++;
            Options = options;
            Hotspots = hotspots;
            State = state;
        }

        public void Restore(StoryState state)
        {
            // Validate into temporary collections before touching the live page or its effect queue.
            bool HasAsset(string type, string id)
                => string.IsNullOrEmpty(id) || nodes.Values.Any(n => n.asset == id &&
                    (n.type == type || type == "background" && n.type == "crossfade"));
            bool ValidIds(List<string> list, Func<string, bool> test)
                => list != null && list.All(id => !Blank(id) && test(id)) && list.Distinct().Count() == list.Count;

            if (state == null || state.schema != (Campaign == null ? 1 : 4) || Blank(state.node) ||
                !nodes.TryGetValue(state.node, out var n) || !Page(n.type) ||
                !ValidIds(state.clues, clues.ContainsKey) || !ValidIds(state.unlocked, items.ContainsKey) ||
                !ValidIds(state.consumed, id => state.unlocked.Contains(id) && !items[id].repeatable) ||
                !ValidIds(state.once, id => nodes.TryGetValue(id, out var e) && e.once) ||
                !ValidIds(state.endings, id => nodes.TryGetValue(id, out var e) && e.type == "ending") ||
                n.type == "ending" && !state.endings.Contains(n.id) ||
                state.variables == null || !ValidIds(state.variables.Select(v => v?.key).ToList(), _ => true) ||
                state.history == null || state.history.Count == 0 || state.history.Any(line => Blank(line?.text)) ||
                !HasAsset("background", state.background) || !HasAsset("portrait", state.portrait) ||
                !HasAsset("music", state.music) || !HasAsset("ambience", state.ambience) ||
                !Within(state.darkness, 0, .8f) || !Within(state.glow, 0, 1) ||
                state.glow > 0 && !RectValid(state.lightX, state.lightY, state.lightW, state.lightH) ||
                !Blank(state.portrait) && !RectValid(state.x, state.y, state.width, state.height))
                throw new FormatException("存档内容损坏，或与当前剧情版本不兼容。");

            if (Campaign != null) CheckResume(state, n);
            Show(state, n);
            Effects = new List<StoryNode>();
        }
    }
}
