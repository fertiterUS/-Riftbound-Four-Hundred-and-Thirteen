using System;
using UnityEngine;

namespace Gatekeeper
{
    // These are presentation IDs only. A selected record (including its original paper ID)
    // always comes from the existing reader. The preview only needs the inventory of object IDs.
    public static partial class RoomArt
    {
        public static readonly string[] Stock = { "P1","P2","P3" };
        public static readonly string[] Seals = { "","SEAL_BRIDGE","SEAL_RIVER" };
        public static readonly string[] SharedImages = { "OBJ_BOOK","OBJ_LETTER","OBJ_RECEIPT","OBJ_NOTE" };

        public static string Shared(string id)
        {
            switch (id)
            {
                case "IT_CUP": case "IT_TAGS": case "IT_LETTER_SEALED": case "IT_LETTER_OPEN":
                case "IT_CHAIR_SKETCH": case "IT_CHAIR_FIXED": case "IT_HOME_LUNCH":
                case "IT_TEMP_ORDER": case "IT_PERM_ORDER": case "IT_SAFETY_CARD":
                case "IT_DAMAGE": case "IT_PACKET_LIST": case "IT_BASE_EXTRACT":
                case "IT_REPORT_OFFICIAL": case "IT_REPORT_TESTIMONY": case "IT_FINAL_REPORT": return null;
                case "IT_DUTY": case "IT_ROSTER": case "IT_CONTACT_LOG":
                case "IT_HANDOVER": case "IT_NIGHT_LOG": return "OBJ_BOOK";
                case "IT_HOME_NOTE": case "IT_DAY35_COPY": return "OBJ_NOTE";
                case "IT_BATCHES": case "IT_SETTLEMENT":
                case "IT_RESCUE_ACK": case "IT_FAMILY_INQUIRY":
                case "IT_PAY_RECEIPT": case "IT_DIVISION_SLIPS": case "IT_EXEC_ACK":
                case "IT_PRIVATE_RECEIPT": case "IT_SETTLEMENT_ACK": case "IT_CUSTODY_NOTE":
                case "IT_RECEIPT_TESTIMONY": case "IT_DAY35_MERIT": return "OBJ_RECEIPT";
                default: return "OBJ_LETTER";
            }
        }

        public static string PaperFor(string id)
        {
            switch(id)
            {
                case "D02": case "D23": case "D24": case "D37": return "P2";
                case "D05": case "D07": case "D08": case "D09": case "D10":
                case "D11": case "D13": case "D15": case "D21": case "D25":
                case "D30": case "D31": case "D33": case "D35": return "P3";
                default: return string.IsNullOrEmpty(id) ? "" : "P1";
            }
        }

        public static string SealFor(string id) => id=="D06" ? Seals[1] : id=="D20" ? Seals[2] : "";
        public static string SealName(string id) => id==Seals[1] ? "桥务印" : id==Seals[2] ? "河防值印" : "无印记";
        public static Texture2D Document(string id) =>
            string.IsNullOrEmpty(id) ? null : Resolve("Documents/"+id);

        public static bool DocumentRatio(string id, int w, int h) =>
            id.StartsWith("P",StringComparison.Ordinal) ? w>=h*1.35f && w<=h*3.5f : w>=h*.9f && w<=h*1.1f;

        public static string Source(string id, Texture image)
        {
            if (rejected.Contains(id) || (image && rejected.Contains(image.name))) return "外置图无效 · 已回退";
            if (!image) return "缺少素材";
            if (image.name=="book" || image.name=="letter" ||
                (id.StartsWith("IT_") && Shared(id)==null && image.name!=id)) return "缺少专图 · 已回退";
            string origin = External(image) ? "外置" : "随包";
            return image.name==id ? origin+"专图" : origin+"通用图";
        }
    }
}
