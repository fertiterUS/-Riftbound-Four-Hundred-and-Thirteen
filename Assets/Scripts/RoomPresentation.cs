using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark = Gatekeeper.Filigree.Mark;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        readonly Material[] roomMaterials = new Material[3];
        Vector4 grade = new Vector4(1,0,0,0);
        float dimFrame;
        RectTransform atmosphere;
        RawImage partner;
        bool InRoom => Official || previewingArt;

        void BindRoom(bool useRoom)
        {
            if (useRoom && !roomMaterials[0])
            {
                var shader = Resources.Load<Shader>(RoomArt.Root + "Lighting/RoomLight");
                for (int i = 0; i < roomMaterials.Length; i++)
                {
                    roomMaterials[i] = new Material(shader) { hideFlags = HideFlags.DontSave };
                    roomMaterials[i].SetFloat("_Layer", i);
                }
            }
            backdrop.material = incoming.material = useRoom ? roomMaterials[0] : null;
            actor.material = partner.material = useRoom ? roomMaterials[1] : null;
            partner.enabled = false;
            Place(advanceTarget.rectTransform,0,0,1920,1080);
            night.enabled = glow.enabled = !useRoom;
            atmosphere.Find("Vignette").gameObject.SetActive(!useRoom);
            motes.color = A(Hex("FFD290"), useRoom ? .16f : .58f);
            atmosphere.SetSiblingIndex(useRoom ? 3 : 1);
        }

        void OnDestroy()
        {
            foreach (var material in roomMaterials) if (material) Destroy(material);
            foreach (var material in comparisons) if (material) Destroy(material);
            RoomArt.Reload();
        }

        void SetRoomLight(Vector4 weights, float lamp, float shade)
        {
            grade = weights;
            intensity = lamp;
            dimFrame = shade;
            foreach (var material in roomMaterials)
            {
                material.SetVector("_Grade", weights);
                material.SetFloat("_Lamp", lamp);
                material.SetFloat("_Dim", shade);
            }
        }

        Vector4 PageLight => RoomArt.Grade(RoomArt.Mood(story.Current.origin, story.State.darkness), story.State.darkness);

        IEnumerator ChangeRoomLight(StoryNode cue)
        {
            Vector4 before = grade, after = PageLight;
            float shade = dimFrame, lamp = intensity;
            float nextLamp = cue.type == "light" ? cue.amount : intensity;
            float target = story.State.darkness > .6f ? 1 : 0;
            yield return Animate(cue.seconds, t =>
            {
                float f = Mathf.SmoothStep(0,1,t);
                SetRoomLight(Vector4.Lerp(before,after,f), Mathf.Lerp(lamp,nextLamp,f), Mathf.Lerp(shade,target,f));
            });
        }

        static void Pose(RawImage image, string key, float center)
        {
            image.texture = RoomArt.Lookup(key);
            image.enabled = image.texture;
            image.color = Color.white;
            if (!image.enabled) return;
            const float height = 536;
            float width = height * image.texture.width / image.texture.height;
            Place(image.rectTransform, center - width/2, RoomArt.DeskEdge - height, width, height);
        }

        void RoomClock(Transform parent, string id, string time)
        {
            var ground=Fill(parent,"TimeGround",63,46,715,65,A(ink,.97f));
            var stamp=Label(parent,id,time,90,46,672,65,27,gold,TextAlignmentOptions.Left,4);
            float width=Mathf.Clamp(stamp.GetPreferredValues(time).x+54,194,726);
            Place(ground.rectTransform,63,46,width,65);
            Fill(ground.transform,"Top",0,0,width,1,A(brass,.67f));
            Fill(ground.transform,"Bottom",0,64,width,1,A(brass,.67f));
            Fill(ground.transform,"End",0,0,3,65,brass);
        }

        void DressDesk(string[] keys)
        {
            ClearRows(foreground);
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var tex = RoomArt.Lookup(story.ObjectFor(key).image, key);
                bool upright = key=="IT_CUP" || key=="IT_CHAIR_FIXED" || key=="IT_HOME_LUNCH";
                float scale = Mathf.Min(240f / tex.width, (upright ? 116f : 109f) / tex.height);
                float w = tex.width * scale, h = tex.height * scale;
                var slot = Box(foreground, key, RoomArt.Center(i, keys.Length)-144, 564, 288, 156);
                float depth=upright ? h*.27f : h*.85f;
                Sign(slot,"Shadow",Mark.Glow,148-w*.64f,137-depth,w*1.36f,depth+4,A(Color.black,.91f));
                var img = ArtBox(slot,"Object",144-w*.5f,128-h,w,h,null);
                img.texture = tex;
                if(tex.name=="book" || tex.name=="letter")img.color=Hex("C1C4C6");
                img.material = roomMaterials[2];
                img.enabled = true;
            }
        }

        void RoomItem(string key, int i, int count, long token)
        {
            int index = story.Latest(key);
            var entry = story.State.records[index];
            bool required = !entry.read && Array.IndexOf(story.Current.required ?? Array.Empty<string>(),entry.paper) >= 0;
            string state = entry.read ? "已阅" : required ? "必读" : "查阅";
            if (key == "IT_FINAL_REPORT") state = story.GetVar("report_mode") == "official" ? "救援结报" : "亲历陈述";
            float x = RoomArt.Center(i,count)-184;
            var plaque = Box(actions, key+"Label", x, 506, 368, 64);
            Fill(plaque,"Surface",0,0,368,64,required ? Hex("3F2C19") : A(ink,.94f));
            var edge = Sign(plaque,"Edge",Mark.Frame,0,0,368,64,required ? gold : A(brass,.86f));
            Sign(plaque,"Point",Mark.Compass,14,22,18,20,required ? gold : brass);
            float tag = state.Length == 2 ? 76 : 115;
            Label(plaque,"Name",story.ObjectFor(key).name,44,0,313-tag,64,25,ivory,TextAlignmentOptions.Left);
            Fill(plaque,"Divider",355-tag,15,1,34,A(brass,.58f));
            Label(plaque,"State",state,358-tag,0,tag,64,22,required ? gold : dim);
            // Keep every label and prop non-interactive. One clear rectangle spans both.
            var hit = Fill(regions,key,x,506,368,207,Color.clear);
            var b = Click(hit,()=>ReadAt(index,false,token),false);
            b.targetGraphic = edge;
            CourtButton.Bind(b,edge);
        }
    }
}
