#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        const string proofs="ArtProofs/", bar=proofs+"Bar/", gallery=proofs+"Gallery/";
        IEnumerator ReviewArt()
        {
            string before=JsonUtility.ToJson(Story.State);
            long epoch=Story.Epoch;
            var ids=new HashSet<string>();
            yield return Use("RoomPreview/Props");
            for(int page=0;page<11;page++)
            {
                int count=page<10?4:3;
                for(int i=0;i<count;i++)
                {
                    var tile=Find(gallery+"Slot"+i);
                    var id=tile.Find("Key").GetComponent<TMP_Text>().text;
                    var pic=tile.Find("Art").GetComponent<RawImage>();
                    var source=tile.Find("Status").GetComponent<TMP_Text>().text;
                    Check(ids.Add(id) && pic.texture==RoomArt.Lookup(Story.ObjectFor(id).image,id) &&
                        (pic.texture.name==id || pic.texture.name==RoomArt.Shared(id)) && !pic.raycastTarget,"Art ID "+id+" "+pic.texture.name);
                    if(Flag("-test-room-files")&&id=="IT_LETTER_OPEN")Check(source.Contains("回退"),"Invalid image message");
                }
                Check(stage.Find(world+"Foreground").childCount==count && stage.Find(world+"Hotspots").childCount==0,
                    "Proof desk "+page);
                if(page<3)yield return Shot("Props-"+(page+1));
                if(page==0)
                {
                    yield return Use(gallery+"Slot0/Compare");
                    for(int j=0;j<3;j++)
                    {
                        var image=Find(gallery+"Slot"+j+"/Art").GetComponent<RawImage>();
                        Check(image.texture.name=="IT_CUP" && image.material.GetVector("_Grade")[j]>.99f,"Comparison "+j);
                    }
                    yield return Shot("Props-Light");
                    yield return Use(bar+"Compare");
                    yield return Use(bar+"Reload");
                }
                yield return Use(bar+"Next");
            }
            Check(ids.SetEquals(Story.Campaign.objects.Select(o=>o.id)),"Art catalogue 43");
            yield return Use(bar+"Other");
            for(int i=0;i<3;i++)
            {
                yield return Use(bar+"Paper"+i);
                yield return Use(bar+"Seal"+(i==0?1:i==1?0:2));
                var sheet=Find(proofs+"Folio/Sheet").GetComponent<RawImage>();
                var stamp=stage.Find(proofs+"Folio/Stamp");
                Check(sheet.texture==RoomArt.Document(RoomArt.Stock[i]) && !sheet.raycastTarget &&
                    (i==1 ? !stamp : stamp && stamp.GetComponent<RawImage>().texture==RoomArt.Document(RoomArt.Seals[i==0?1:2])),
                    "Stock and stamp "+i);
                if(i==0 && Flag("-test-doc-files"))
                {
                    Check(RoomArt.External(sheet.texture) && RoomArt.External(stamp.GetComponent<RawImage>().texture),"External document images");
                    // This branch runs only in CheckOverrides' isolated copy. The file is a disposable test fixture.
                    var path=Path.Combine(Path.GetDirectoryName(Application.dataPath),"RoomArt","Documents","P1.png");
                    var replacement=path+".sample";
                    if(!File.Exists(replacement))throw new Exception("No temporary fixture");
                    var oldTexture=sheet.texture;
                    int oldWidth=oldTexture.width;
                    File.Copy(replacement,path,true);
                    yield return Use(bar+"Reload");
                    var reloaded=Find(proofs+"Folio/Sheet").GetComponent<RawImage>().texture;
                    Check(RoomArt.External(reloaded) && !ReferenceEquals(oldTexture,reloaded) && reloaded.width!=oldWidth,"Live paper refresh");
                }
                yield return Shot("Stock-"+(i+1));
                yield return Use(bar+"Large");
                var body=Find(proofs+"Folio/Body").GetComponent<TMP_Text>();
                Check(body.textInfo.lineCount==10 && body.fontSize==34 && !body.isTextOverflowing,"Proof large ten lines "+i);
                yield return Use(bar+"Page");
                Check(Find(proofs+"Folio/Body").GetComponent<TMP_Text>().text.Contains("续页"),"Proof next "+i);
                if(i==1)yield return Shot("Stock-Next");
                yield return Use(bar+"Page");
                yield return Use(bar+"Large");
            }
            yield return Use(bar+"Desk");
            Check(Story.Epoch==epoch && JsonUtility.ToJson(Story.State)==before,"Preview leaves variables, records and endings untouched");
        }

        void CheckDocumentPage()
        {
            var e=Story.OpenEntry;
            int leaf=Story.State.leaf;
            string desired=Story.Leaves(e)[leaf];
            var face=Find(win+"Folio");
            var body=face.Find("Body").GetComponent<TextMeshProUGUI>();
            body.ForceMeshUpdate();
            string stock=RoomArt.PaperFor(e.paper),id=RoomArt.SealFor(e.paper);
            var stamp=face.Find("Stamp");
            var sheet=face.Find("Sheet");
            Check(body.text==desired && !body.isTextTruncated && !body.isTextOverflowing && !body.raycastTarget &&
                  body.fontSize>=29 && body.textInfo.lineCount<=10 && body.maxVisibleCharacters>=body.textInfo.characterCount,
                  "Text leaf "+e.item+" "+(stock==""?"OBJECT":e.paper)+" "+leaf+" "+body.textInfo.lineCount);
            Check((stock=="" ? !sheet && face.Find("Object").GetComponent<RawImage>().texture==
                    RoomArt.Lookup(Story.ObjectFor(e.item).image,e.item) :
                    sheet.GetComponent<RawImage>().texture==RoomArt.Document(stock)) &&
                  (id=="" ? !stamp : stamp && stamp.GetComponent<RawImage>().texture==RoomArt.Document(id) &&
                   face.Find("StampName").GetComponent<TMP_Text>().text==RoomArt.SealName(id)),
                   "Surface "+e.item+" "+stock+" "+id);
            if(stock!="")Check(body.rectTransform.anchoredPosition.x+body.rectTransform.rect.width/2<1374 &&
                body.preferredHeight <= body.rectTransform.rect.height+1 && body.preferredWidth<=body.rectTransform.rect.width+1,
                "Clear margins "+e.paper+" "+leaf);
        }
    }
}
#endif
