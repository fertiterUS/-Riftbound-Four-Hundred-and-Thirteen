#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gatekeeper.Editor
{
    // Explicitly invoked for the sample story only. No build or import hooks.
    public static class StoryChecks
    {
        public static int Run()
        {
            string source = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "story.json"));
            string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library",
                                       "StoryChecks", Guid.NewGuid().ToString("N"));
            int count = 0;
            void Check(bool ok, string message)
            {
                if (!ok) throw new InvalidOperationException("StoryChecks " + message + " at " + root);
                ++count;
            }

            void Reject<T>(Action action, string message) where T : Exception
            {
                try { action(); }
                catch (T) { ++count; return; }
                throw new InvalidOperationException("StoryChecks expected " + typeof(T).Name + " for " + message);
            }

            Check(NarrativeManager.Validate(source).Count == 0, "sample resources");
            void Invalid(string json, string reason)
                => Check(NarrativeManager.Validate(json).Any(error => error.Contains(reason)), reason);
            Invalid("{}", "nodes");
            Invalid(source.Replace("TEST_ROUTE_B", "TEST_ROUTE_A"), "重复 ID");
            Invalid(source.Replace("\"dialogue\"", "\"broken\""), "未知事件类型");
            Invalid(source.Replace("\"hall\"", "\"missing-test-background\""), "缺失资源");
            Invalid(source.Replace("\"wind\"", "\"missing-test-audio\""), "缺失资源");
            Invalid(source.Replace("\"otherwise\"", "\"badField\""), "跳转目标无效");
            Invalid("{\"start\":\"x\",\"nodes\":[{\"id\":\"x\",\"type\":\"jump\",\"next\":\"x\"}]}", "无法到达");
            string Scene(string action) => "{\"start\":\"test\",\"nodes\":[{\"id\":\"test\",\"next\":\"done\"," +
                action + "},{\"id\":\"done\",\"type\":\"ending\",\"text\":\"TEST_END\"}]}";
            Invalid(Scene("\"type\":\"crossfade\",\"asset\":\"missing-test-background\""), "缺失资源");
            Invalid(Scene("\"type\":\"brightness\",\"amount\":0.1"), "环境亮度");
            Invalid(Scene("\"type\":\"light\",\"amount\":1.1"), "局部光照");
            Invalid(Scene("\"type\":\"light\",\"amount\":0.3,\"x\":1800,\"width\":150,\"height\":200"), "光照区域");
            Invalid(Scene("\"type\":\"shake\",\"amount\":19"), "震动幅度");
            Invalid(Scene("\"type\":\"caption\",\"text\":\" \" "), "缺少正文");
            Invalid(Scene("\"type\":\"panel\",\"value\":\"hidden\""), "对话框");
            Invalid(Scene("\"type\":\"panel\",\"value\":\"hide\",\"seconds\":-1"), "seconds 无效");
            Invalid(source.Replace("\"openSeconds\"", "\"openSeconds\":-1,\"unused\""), "调查窗口动画时长");
            Invalid(source.Replace("\"closeSeconds\"", "\"closeSeconds\":-1,\"unused\""), "调查窗口动画时长");
            var crossOnly = new NarrativeManager(Scene("\"type\":\"crossfade\",\"asset\":\"hall\",\"seconds\":0.1"));
            crossOnly.Start();
            crossOnly.Restore(crossOnly.State);
            Check(crossOnly.State.background == "hall" && crossOnly.Effects.Count == 0, "crossfade-only scene load");

            // No new fields whatsoever, as written by the V0.1 serializer.
            string legacyRoot = Directory.CreateDirectory(Path.Combine(root, "Legacy")).FullName;
            File.WriteAllText(Path.Combine(legacyRoot, "slot1.json"),
                "{\"schema\":1,\"node\":\"TEST_SAVE_A\",\"background\":\"mist\",\"portrait\":\"figure\"," +
                "\"music\":\"echo\",\"ambience\":\"wind\",\"x\":230,\"y\":28,\"width\":550,\"height\":692," +
                "\"clues\":[\"TEST_CLUE\"],\"endings\":[],\"unlocked\":[\"TEST_LETTER\"],\"consumed\":[\"TEST_LETTER\"]," +
                "\"once\":[\"TEST_SOUND_LETTER\",\"TEST_MARK\"],\"variables\":[{\"key\":\"inspected\",\"value\":\"1\"}," +
                "{\"key\":\"route\",\"value\":\"A\"}],\"history\":[{\"speaker\":\"TEST_EVENT\",\"text\":\"V0.1\"}]}");
            var legacy = new SaveShelf(legacyRoot, source);
            var migrated = new NarrativeManager(source);
            migrated.Restore(legacy.Load(1));
            Check(migrated.Current.id == "TEST_SAVE_A" && migrated.GetVar("route") == "A", "V0.1 checkpoint");
            Check(migrated.State.darkness == 0 && migrated.State.glow == 0 && migrated.Effects.Count == 0, "V0.1 default light");
            Check(migrated.State.background == "mist" && migrated.State.portrait == "figure", "V0.1 artwork");
            Check(migrated.State.clues.Count == 1 && migrated.State.once.Count == 2, "V0.1 clue and once records");
            migrated.Advance(); migrated.Advance(); migrated.Advance();
            Check(migrated.Current.id == "TEST_INVESTIGATE_02", "V0.1 play forward");
            migrated.Inspect("TEST_BOOK");
            Check(migrated.State.clues.Count == 1 && migrated.Effects.All(n => n.type != "clue"), "V0.1 no duplicate reward");
            legacy.Save(2, migrated.State);
            Check(legacy.Load(2).node == "TEST_EVENT_12", "V0.1 upgraded slot");

            var debug = new NarrativeManager(source);
            foreach (string target in debug.DebugIds)
            {
                var preview = new NarrativeManager(source, _ => true);
                preview.DebugJump(target);
                Check(preview.Current != null && preview.DebugBefore != null, "preview " + target);
            }
            debug.DebugJump("TEST_CROSS_IN");
            Check(debug.DebugBefore.background == "hall" && debug.State.background == "mist", "preview visual prelude");
            Check(debug.Effects.Select(n => n.id).SequenceEqual(new[] { "TEST_CROSS_IN", "TEST_CAPTION", "TEST_PANEL_SHOW" }),
                  "preview starts at effect");
            debug.DebugJump("TEST_CHOICE");
            Check(debug.Options.Count == 1 && debug.Effects.Count == 0, "active preview keeps current variables");
            debug.DebugSet("inspected", "1");
            Check(debug.Options.Count == 2, "debug edit refreshes choices");
            debug.DebugSet("route", "B");
            debug.DebugJump("TEST_CHECK_SAVE");
            Check(debug.Current.id == "TEST_SAVE_B", "debug condition");
            debug.DebugJump("TEST_INVESTIGATE_01");
            Check(debug.Hotspots.Single().id == "TEST_LETTER", "debug unlock");
            debug.Inspect("TEST_LETTER");
            debug.DebugJump("TEST_INVESTIGATE_01");
            debug.Inspect("TEST_LETTER");
            Check(debug.State.clues.Count == 1 && debug.Effects.All(n => n.type != "clue" && n.type != "sound"), "debug replay protected");
            var previous = debug.State;
            var priorEffects = debug.Effects;
            Reject<ArgumentException>(() => debug.DebugJump("BAD_NODE"), "bad debug target");
            Reject<ArgumentException>(() => debug.DebugSet("", "x"), "bad debug key");
            Check(debug.State == previous && debug.Effects == priorEffects, "debug failure rollback");
            var direct = new NarrativeManager(source);
            direct.DebugJump("TEST_SAVE_B");
            Check(direct.GetVar("route") == "B" && direct.State.portrait == "shade" && direct.State.background == "hall" &&
                  direct.State.glow == .45f && direct.State.clues.Count == 1 && direct.Effects.Count == 0, "cold branch B");
            var gated = new NarrativeManager("{\"start\":\"a\",\"nodes\":[{\"id\":\"a\",\"type\":\"set\",\"key\":\"k\"," +
                "\"value\":\"1\",\"next\":\"b\"},{\"id\":\"b\",\"type\":\"choice\",\"text\":\"TEST\"," +
                "\"options\":[{\"key\":\"k\",\"value\":\"1\",\"text\":\"ok\",\"next\":\"c\"}]}," +
                "{\"id\":\"c\",\"type\":\"ending\",\"text\":\"TEST_END\"}]}");
            gated.Start();
            Reject<FormatException>(() => gated.DebugSet("k", "0"), "debug hides all options");
            Check(gated.Options.Count == 1 && gated.GetVar("k") == "1", "bad debug edit rolled back");
            var profile = new SaveShelf(Path.Combine(root, "Profile"), source);
            var first = new NarrativeManager(source);
            first.Start();
            profile.Save(3, first.State);

            for (int route = 0; route < 2; route++)
            {
                string branch = route == 0 ? "A" : "B";
                string folder = Path.Combine(root, branch);
                var shelf = new SaveShelf(folder, source);
                Check(!shelf.Info(0).occupied && !shelf.Info(0).valid, "empty autosave");
                Reject<InvalidDataException>(() => shelf.Load(1), "empty manual save");
                var game = new NarrativeManager(source);
                game.Start();
                Check(game.Current.id == "TEST_EVENT_01" && game.State.portrait == "figure", "first page");
                Check(game.Effects.Select(e => e.type).SequenceEqual(
                    new[] { "background", "music", "ambience", "portrait" }), "initial effects");
                int grants = 0, pages = 0, inspections = 0;
                while (++pages <= 30)
                {
                    string id = game.Current.id;
                    grants += game.Effects.Count(n => n.type == "clue");
                    if (id == "TEST_EVENT_03")
                        Check(game.Effects.Select(n => n.type).SequenceEqual(new[] { "panel", "crossfade", "caption", "panel" })
                            && game.State.background == "mist", id + " caption sequence");
                    if (id == "TEST_EVENT_04")
                        Check(game.Effects.Single().type == "crossfade" && game.State.background == "hall", id + " return to hall");
                    if (id == "TEST_EVENT_06")
                        Check(game.Effects.Select(n => n.type).SequenceEqual(new[] { "sound", "shake", "clue" }), id + " shake");
                    if (id == "TEST_CHOICE" || id == "TEST_EVENT_12")
                        Check(game.State.darkness == 0 && game.State.glow == 0, id + " lights cleared");
                    string snapshot = JsonUtility.ToJson(game.State);
                    shelf.Save(0, game.State);
                    var preview = shelf.Info(0);
                    Check(preview.valid && preview.occupied && preview.node == id && preview.summary.Length > 0, id + " preview");
                    Check(JsonUtility.ToJson(game.State) == snapshot, id + " saving mutated state");
                    var fresh = new NarrativeManager(source);
                    fresh.Restore(shelf.Load(0));
                    Check(fresh.Current.id == id && JsonUtility.ToJson(fresh.State) == snapshot, id + " disk round trip");
                    Check(fresh.Effects.Count == 0, id + " repeated effects");
                    Check(fresh.Options.Select(o => o.next).SequenceEqual(game.Options.Select(o => o.next)), id + " choices");
                    Check(fresh.Hotspots.Select(i => i.id).SequenceEqual(game.Hotspots.Select(i => i.id)), id + " hotspots");
                    var malformed = JsonUtility.FromJson<StoryState>(snapshot);
                    malformed.node = "TEST_MUSIC";
                    Reject<FormatException>(() => fresh.Restore(malformed), id + " invalid checkpoint");
                    Check(JsonUtility.ToJson(fresh.State) == snapshot && fresh.Current.id == id, id + " state after failed load");
                    game = fresh;

                    if (game.Current.type == "ending") break;
                    if (game.Current.type == "investigate")
                    {
                        string item = inspections++ == 0 ? "TEST_LETTER" : "TEST_BOOK";
                        Check(game.Hotspots.Count == 1 && game.Hotspots[0].id == item, id + " unlocked");
                        Check(game.Hotspots[0].openSeconds > 0 && game.Hotspots[0].closeSeconds > 0, id + " item animation");
                        Check(game.State.glow > 0 && game.State.darkness > 0 && game.State.lightW > game.Hotspots[0].width,
                              id + " light survives load");
                        var blocked = shelf.Load(0);
                        blocked.consumed.Add(item);
                        Reject<FormatException>(() => game.Restore(blocked), id + " no usable items");
                        Check(game.Hotspots.Count == 1 && game.Hotspots[0].id == item, id + " preserved after failed load");
                        game.Inspect(item);
                        Check(game.State.consumed.Contains(item), id + " consumption");
                        Reject<InvalidOperationException>(() => game.Inspect(item), id + " duplicate investigation");
                        Check(game.State.clues.SequenceEqual(new[] { "TEST_CLUE" }), id + " unique clue");
                        Check(game.Effects.Count(e => e.type == "clue") == (inspections == 1 ? 1 : 0), id + " unique reward");
                    }
                    else if (game.Current.type == "choice")
                    {
                        Check(game.GetVar("inspected") == "1" && game.Options.Count == 2, id + " conditional option");
                        var hidden = shelf.Load(0);
                        hidden.variables.Clear();
                        game.Restore(hidden);
                        Check(game.Options.Count == 1 && game.Options[0].next == "TEST_ROUTE_A", id + " hidden option");
                        game.Restore(shelf.Load(0));
                        game.Choose(route);
                        Check(game.Current.id == "TEST_BRANCH_" + branch && game.GetVar("route") == branch, "branch " + branch);
                        Check(game.Effects.Select(e => e.id).SequenceEqual(route == 0
                              ? new[] { "TEST_DARK", "TEST_MIST", "TEST_LIGHT" }
                              : new[] { "TEST_HIDE", "TEST_SHADE" }), "branch effects " + branch);
                    }
                    else
                    {
                        if (id == "TEST_SAVE_" + branch)
                        {
                            Check(game.Current.pauseAuto, id + " auto pause");
                            Check(game.State.music == "echo" && game.State.ambience == "wind", id + " loop state");
                            Check(game.State.background == (route == 0 ? "mist" : "hall") &&
                                  game.State.portrait == (route == 0 ? "figure" : "shade"), id + " visuals");
                            Check(Math.Abs(game.State.darkness - .2f) < .0001f && game.State.glow == .45f &&
                                game.State.lightX == 795 && game.State.lightY == 296 &&
                                game.State.lightW == 530 && game.State.lightH == 400, id + " inherited light");
                            var dim = shelf.Load(0);
                            dim.darkness = 1;
                            Reject<FormatException>(() => game.Restore(dim), id + " invalid brightness");
                            dim.darkness = 0;
                            dim.lightW = -5;
                            Reject<FormatException>(() => game.Restore(dim), id + " invalid light bounds");
                            Check(JsonUtility.ToJson(game.State) == snapshot, id + " rejected lighting preserves state");
                            for (int slot = 1; slot <= 3; slot++) shelf.Save(slot, game.State);
                            shelf = new SaveShelf(folder, source);
                            for (int slot = 0; slot <= 3; slot++)
                                Check(JsonUtility.ToJson(shelf.Load(slot)) == snapshot, id + " restart slot " + slot);
                            game.Restore(shelf.Load(route + 1));
                        }
                        game.Advance();
                    }
                }
                Check(pages == 19 && inspections == 2 && grants == 1, branch + " coverage");
                Check(game.State.once.Count == 3 && game.State.history.Count == 20, branch + " one-shot history");
                Check(game.Current.id == "TEST_END_" + branch && game.State.endings.SequenceEqual(new[] { game.Current.id }),
                      branch + " ending");
                Check(string.IsNullOrEmpty(game.State.portrait), branch + " portrait exit");
                profile.Save(route + 1, game.State);
                Check(profile.Endings.Count == route + 1, branch + " profile");

                // Only damage disposable files in this run's unique Library directory.
                string path = Path.Combine(folder, "slot3.json");
                shelf.Save(3, game.State);
                File.WriteAllText(path, "{}");
                shelf = new SaveShelf(folder, source);
                var repaired = shelf.Info(3);
                Check(repaired.valid && !string.IsNullOrEmpty(repaired.error), branch + " backup notice");
                Check(shelf.Load(3).node == "TEST_SAVE_" + branch, branch + " backup restored");
                shelf.Save(3, game.State);
                Check(shelf.Load(3).node == "TEST_END_" + branch, branch + " recovery write");
                File.WriteAllText(path, "{}");
                Check(shelf.Load(3).node == "TEST_SAVE_" + branch, branch + " backup retained");
                File.WriteAllText(path + ".bak", "{}");
                Check(shelf.Info(3).occupied && !shelf.Info(3).valid, branch + " double damage");
                Reject<InvalidDataException>(() => shelf.Load(3), branch + " double damage");
                Check(shelf.Load(0).node == "TEST_END_" + branch, branch + " intact autosave");
            }

            var both = new[] { "TEST_END_A", "TEST_END_B" };
            profile = new SaveShelf(Path.Combine(root, "Profile"), source);
            Check(profile.Endings.SequenceEqual(both), "global endings after restart");
            var old = profile.Load(3);
            Check(old.node == "TEST_EVENT_01" && old.endings.SequenceEqual(both), "old slot gets global endings");
            profile.Save(0, old);
            Check(profile.Endings.SequenceEqual(both), "global deduplication");
            string record = Path.Combine(root, "Profile", "endings.json");
            File.WriteAllText(record, "{}");
            File.WriteAllText(record + ".bak", "{}");
            profile = new SaveShelf(Path.Combine(root, "Profile"), source);
            Check(profile.Endings.SequenceEqual(both), "recovered global endings from slots");
            return count;
        }
    }
}
#endif
