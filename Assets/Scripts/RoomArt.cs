using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gatekeeper
{
    // Only the presentation knows the new resource paths. Desk props follow the visible page and never change the story state.
    public static partial class RoomArt
    {
        public const string Root = "RoomArt/";
        public const float DeskEdge = 575;
        public static readonly string[] People = { "", "por_celine", "por_mare", "por_noel", "por_risa", "por_dona", "por_olen" };
        public enum Light { Morning, Overcast, Night, Epilogue }

        public static Light Mood(string origin, float darkness)
        {
            if (origin == "E_M02" || origin == "E_T02" || origin == "E_C02" ||
                origin == "END_FRAME" || origin == "END_SCREEN") return Light.Epilogue;
            if (darkness >= .45f) return Light.Night;
            return darkness >= .24f ? Light.Overcast : Light.Morning;
        }

        public static Vector4 Grade(Light mood, float darkness)
        {
            Vector4 grade = Vector4.zero;
            grade[(int)mood] = 1;
            // The slightly darker A2_01 keeps its existing change in cloud cover.
            if (mood == Light.Morning)
            {
                grade.y = Mathf.InverseLerp(.04f, .27f, darkness);
                grade.x = 1 - grade.y;
            }
            return grade;
        }

        public static string Replacement(string key)
        {
            if (key == "hall") return "Backgrounds/BG_ROOM";
            if (key == "book" || key == "letter") return "Props/OBJ_" + key.ToUpperInvariant();
            if (key != null && key.StartsWith("por_", StringComparison.Ordinal))
                return "Portraits/" + key.ToUpperInvariant();
            return null;
        }

        // Review images are read on demand and can be refreshed from the title's preview.
        static readonly Dictionary<string,Texture2D> overrides = new Dictionary<string,Texture2D>();
        static readonly HashSet<string> rejected = new HashSet<string>();
        public static bool External(Texture texture) => texture && overrides.ContainsValue(texture as Texture2D);

        public static void Reload()
        {
            foreach (var tex in overrides.Values)
                if (tex) UnityEngine.Object.Destroy(tex);
            overrides.Clear();
            rejected.Clear();
        }

        static Texture2D LoosePng(string path)
        {
            string id=Path.GetFileName(path);
            foreach(char c in id)
                if(!(c>='A' && c<='Z' || c>='0' && c<='9' || c=='_'))return null;
            if(path!="Props/"+id && path!="Portraits/"+id && path!="Backgrounds/BG_ROOM" && path!="Documents/"+id)return null;
            string file=Path.Combine(Path.GetDirectoryName(Application.dataPath),Root,path+".png");
            if(!File.Exists(file))return null;
            Texture2D tex=null;
            try
            {
                if(new FileInfo(file).Length>32*1024*1024)throw new InvalidDataException("32 MiB");
                var bytes=File.ReadAllBytes(file);
                int Size(int i) => (bytes[i]<<24)|(bytes[i+1]<<16)|(bytes[i+2]<<8)|bytes[i+3];
                if(bytes.Length<33 || Size(0)!=unchecked((int)0x89504E47) || Size(4)!=0x0D0A1A0A ||
                    Size(12)!=0x49484452)throw new InvalidDataException("PNG");
                int w=Size(16), h=Size(20);
                bool bg=path=="Backgrounds/BG_ROOM";
                int max=bg?4096:2048;
                if(w<=0 || h<=0 || w>max || h>max || bg && (w<1920 || 3*w!=8*h) ||
                    !bg && (bytes[25]!=6 || bytes[24]!=8) || path.StartsWith("Portraits/") && w*4!=h*3 ||
                    path.StartsWith("Documents/") && !DocumentRatio(id,w,h))
                    throw new InvalidDataException("Dimensions / RGBA");
                tex=new Texture2D(2,2,TextureFormat.RGBA32,false,false);
                if(!ImageConversion.LoadImage(tex,bytes,true))throw new InvalidDataException("Decode");
                tex.name=id;
                tex.filterMode=FilterMode.Bilinear;
                tex.wrapMode=TextureWrapMode.Clamp;
                return tex;
            }
            catch(Exception e)
            {
                if(tex)UnityEngine.Object.Destroy(tex);
                rejected.Add(id);
                Debug.LogWarning("RoomArt fallback "+id+" ("+e.Message+")");
                return null;
            }
        }

        static Texture2D Resolve(string path)
        {
            if(!Application.isEditor)
            {
                if(!overrides.TryGetValue(path,out var image))overrides[path]=image=LoosePng(path);
                if(image)return image;
            }
            return Resources.Load<Texture2D>(Root+path);
        }

        public static Texture2D Lookup(string key, string item = null)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (!string.IsNullOrEmpty(item))
            {
                var specific = Resolve("Props/" + item);
                if (specific) return specific;
                var shared = Shared(item);
                if (shared != null)
                {
                    var generic=Resolve("Props/" + shared);
                    if (generic) return generic;
                }
            }
            var path = Replacement(key);
            var replacement = path == null ? null : Resolve(path);
            return replacement ? replacement : Resources.Load<Texture2D>("Art/" + key);
        }

        // Derive dressing from the current visible page, never a second playback cursor.
        // Decorative objects cannot publish documents or acquire click handlers.
        static readonly string[] ledger = { "IT_DUTY" }, sealedLetter = { "IT_LETTER_SEALED" },
            openLetter = { "IT_LETTER_OPEN" }, order = { "IT_PERM_ORDER" }, empty = Array.Empty<string>(),
            lunch = { "IT_HOME_LUNCH" }, sketch = { "IT_LETTER_SEALED","IT_CHAIR_SKETCH" },
            rollCall = { "IT_DUTY", "IT_TAGS" }, packet = { "IT_FINAL_REPORT","IT_PACKET_LIST" }, fixedChair = { "IT_CHAIR_FIXED" },
            reply = { "IT_DAY35_TESTIMONY" }, extract = { "IT_BASE_EXTRACT" };
        public static string[] Desk(StoryNode page)
        {
            if (page == null || page.type == "ending" || page.speaker == "黑屏字幕") return empty;
            if (page.items?.Length > 0) return page.items;
            switch (page.origin)
            {
                case "A1_01": return ledger;
                case "A1_03":
                    if(page.id=="A1_03_store_F001")return empty;
                    return string.CompareOrdinal(page.id,"A1_03_L013")>=0 ? sketch : sealedLetter;
                case "A3_03": return ledger;
                case "A3_05": return ledger;
                case "A4_01":
                    return string.CompareOrdinal(page.id,"A4_01_L005")>=0 && page.id.StartsWith("A4_01_L",StringComparison.Ordinal)
                        ? order : empty;
                case "A4_03":
                    if(page.id.StartsWith("A4_03_archive_execution_",StringComparison.Ordinal))return ledger;
                    if(page.id.StartsWith("A4_03_copy_execution_",StringComparison.Ordinal))return extract;
                    return page.id == "A4_03_L007" || page.id == "A4_03_L008" || page.id == "A4_03_L009"
                        ? empty : order;
                case "A4_05": return page.id.EndsWith("_F004",StringComparison.Ordinal) ? empty : lunch;
                case "A5_04": return page.id.StartsWith("A5_04_L",StringComparison.Ordinal) ? packet : empty;
                case "E_M02": return fixedChair;
                case "E_T02": return reply;
                case "E_C02":
                    return page.id.StartsWith("E_C02_L",StringComparison.Ordinal) && string.CompareOrdinal(page.id,"E_C02_L003")>=0
                        ? extract : empty;
                case "END_FRAME": return rollCall;
                case "A4_06":
                    if(page.id.StartsWith("A4_06_L",StringComparison.Ordinal))
                    {
                        if(string.CompareOrdinal(page.id,"A4_06_L020")>=0)return openLetter;
                        if(string.CompareOrdinal(page.id,"A4_06_L017")>=0)return sealedLetter;
                        return empty;
                    }
                    switch (page.id)
                    {
                        case "A4_06_store_letter_F001": case "A4_06_store_letter_F002": case "A4_06_store_letter_F003":
                            return openLetter;
                        default: return empty;
                    }
                default: return empty;
            }
        }

        public static float Center(int i, int count) => 960 + (i - (count - 1) * .5f) * 386;
    }
}
