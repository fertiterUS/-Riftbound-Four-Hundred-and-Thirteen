using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gatekeeper
{
    public sealed class SlotInfo
    {
        public bool occupied, valid;
        public string node = "", stamp = "", summary = "", error = "";
    }

    public sealed class SaveShelf
    {
        [Serializable] sealed class Record { public List<string> endings; }
        [Serializable] sealed class Index { public StoryNode[] nodes = null; }

        readonly string folder, profile;
        readonly NarrativeManager verifier;
        readonly HashSet<string> endingIds;
        public List<string> Endings { get; } = new List<string>();

        public SaveShelf(string folder, string storyJson)
        {
            this.folder = folder;
            profile = Path.Combine(folder, "endings.json");
            // Restore only in this isolated manager. Never replay events or load art for previews.
            verifier = new NarrativeManager(storyJson, _ => true);
            endingIds = new HashSet<string>(JsonUtility.FromJson<Index>(storyJson).nodes
                .Where(n => n.type == "ending").Select(n => n.id));
            // Recover progress even if a write was interrupted between the slot and the profile.
            foreach (var path in new[] { profile, profile + ".bak" })
                if (ReadRecord(path, out var ids)) Merge(ids);
            for (int slot = 0; slot <= 3; slot++)
                if (ReadSlot(PathFor(slot), out var state) || ReadSlot(PathFor(slot) + ".bak", out state))
                    Merge(state.endings);
        }

        string PathFor(int slot)
        {
            if (slot < 0 || slot > 3) throw new InvalidDataException("存档槽位无效。");
            return Path.Combine(folder, slot == 0 ? "auto.json" : "slot" + slot + ".json");
        }

        void Merge(IEnumerable<string> ids)
        {
            foreach (string id in ids)
                if (endingIds.Contains(id) && !Endings.Contains(id)) Endings.Add(id);
        }

        bool ReadRecord(string path, out List<string> ids)
        {
            ids = null;
            if (!File.Exists(path)) return false;
            try
            {
                ids = JsonUtility.FromJson<Record>(File.ReadAllText(path))?.endings;
                return ids != null && ids.All(endingIds.Contains);
            }
            catch (Exception) { return false; }
        }

        static string Digest(StoryState snapshot)
        {
            snapshot.checksum="";
            using var sha=System.Security.Cryptography.SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(snapshot))));
        }

        bool ReadSlot(string path, out StoryState state)
        {
            state = null;
            if (!File.Exists(path)) return false;
            try
            {
                var data = JsonUtility.FromJson<StoryState>(File.ReadAllText(path));
                if(verifier.Campaign!=null)
                {
                    string saved=data.checksum;
                    if(string.IsNullOrEmpty(saved)||saved!=Digest(data))return false;
                }
                verifier.Restore(data);
                state = data;
                return true;
            }
            catch (Exception) { return false; }
        }

        void Write(string path, string text, bool validOriginal)
        {
            string tmp = path + ".tmp", backup = path + ".bak";
            File.WriteAllText(tmp, text);
            // A broken original must never replace the last good backup.
            bool seedBackup = !validOriginal && !(path == profile ? ReadRecord(backup, out _) : ReadSlot(backup, out _));
            if (File.Exists(path)) File.Replace(tmp, path, validOriginal ? backup : null);
            else File.Move(tmp, path);
            // Only a committed primary may seed a recovery copy.
            if (seedBackup) try { File.Copy(path, backup, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        public void Save(int slot, StoryState state)
        {
            string path = PathFor(slot);
            try
            {
                verifier.Restore(state);
                var snapshot = JsonUtility.FromJson<StoryState>(JsonUtility.ToJson(state));
                snapshot.endings = Endings.Union(state.endings).ToList();
                if(verifier.Campaign!=null)snapshot.checksum=Digest(snapshot);
                Directory.CreateDirectory(folder);
                Write(path, JsonUtility.ToJson(snapshot, true), ReadSlot(path, out _));
                Merge(snapshot.endings);
                if (Endings.Count == 0) return;
                bool valid = ReadRecord(profile, out var old);
                if (!valid || !old.SequenceEqual(Endings))
                    try { Write(profile, JsonUtility.ToJson(new Record { endings = Endings }, true), valid); }
                    catch (IOException) { /* Reconstructed from the committed slot on launch. */ }
                    catch (UnauthorizedAccessException) { }
            }
            catch (FormatException) { throw new InvalidDataException("当前剧情状态无效，未保存。"); }
            catch (Exception ex) { throw new IOException("存档写入失败，请检查磁盘空间和权限。", ex); }
        }

        StoryState Read(int slot, SlotInfo info)
        {
            string path = PathFor(slot);
            info.occupied = File.Exists(path) || File.Exists(path + ".bak");
            if (!info.occupied) throw new InvalidDataException("该槽位没有存档。");
            if (!ReadSlot(path, out var state))
            {
                path += ".bak";
                if (!ReadSlot(path, out state))
                    throw new InvalidDataException("存档已损坏或与当前剧情不兼容。");
                info.error = "使用备份存档";
            }
            state.endings = Endings.Union(state.endings).ToList();
            info.node = verifier.Campaign == null ? state.node : verifier.Current.stamp;
            info.stamp = File.GetLastWriteTime(path).ToString("yyyy.MM.dd  HH:mm", CultureInfo.InvariantCulture);
            var text = new StringInfo(verifier.Current.text.Replace('\n', ' ').Replace('\r', ' '));
            info.summary = verifier.Campaign == null ? text.SubstringByTextElements(0, Math.Min(22, text.LengthInTextElements))
                : verifier.Reading ? verifier.DocumentName(verifier.OpenEntry)+"    "+(state.leaf+1)+" / "+verifier.Leaves(verifier.OpenEntry).Length
                : verifier.Current.type=="ending" ? verifier.Campaign.ui.end_title
                : !string.IsNullOrEmpty(verifier.Current.feedback) ? "选择后的对话" : verifier.Current.type=="choice" ? "值守桌" : "值守记录";
            info.valid = true;
            return state;
        }

        public StoryState Load(int slot)
        {
            try { return Read(slot, new SlotInfo()); }
            catch (InvalidDataException) { throw; }
            catch (Exception ex) { throw new IOException("无法读取存档。", ex); }
        }

        public SlotInfo Info(int slot)
        {
            var info = new SlotInfo();
            try { Read(slot, info); }
            catch (InvalidDataException ex) { info.error = ex.Message; }
            catch (Exception) { info.error = "无法读取存档。"; }
            return info;
        }
    }
}
