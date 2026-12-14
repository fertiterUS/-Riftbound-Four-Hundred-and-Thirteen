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
