#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        // Check the packet builder against decisions, independent of which documents the
        // player merely opened. Called by the exhaustive editor walk at A5_02.
        public static string ValidateDocket(NarrativeManager story)
        {
            var packet=story.State.records[story.Latest("IT_PACKET_LIST")];
            var rows=Docket.From(packet,story.Campaign.papers.Single(p=>p.id=="D28"));
            var decisions=story.State.commits;
            var sources=new[]{"names","copy_order","copy_execution","signed_petition","invite_signature"};
            var pay=decisions.Contains("advance_pay");
            if(rows.Count!=(pay?7:6)||rows.Last().bin!=2||rows.Last().art!="IT_LETTER_SEALED"||
                (pay&&rows[5].bin!=0)||rows.Any(x=>x.art=="IT_LETTER_OPEN"))
                throw new Exception("Packet contains a private record or missing receipt");
            for(int j=0;j<sources.Length;j++)
                if(rows[j].bin!=(decisions.Contains(sources[j])?0:1))
                    throw new Exception("Packet disagrees with "+sources[j]);
            return string.Concat(rows.Select(x=>x.bin.ToString()));
        }

        IEnumerator DragDesk(string which,string over,bool draw=false)
        {
            var a=(RectTransform)Find(win+which);
            var b=(RectTransform)Find(win+over);
            Vector2 From(RectTransform r,float factor)=>RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center+Vector2.right*(r.rect.width*factor)));
            var origin=From(a,draw?-.46f:0);
            var target=From(b,draw?.46f:0);
            var ev=new PointerEventData(EventSystem.current){position=origin,pressPosition=origin,
                button=PointerEventData.InputButton.Left,eligibleForClick=true};
            var hits=new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(ev,hits);
            Check(hits.Count>0&&ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject)==a.gameObject,"Drag begins on "+which);
            ExecuteEvents.Execute(a.gameObject,ev,ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(a.gameObject,ev,ExecuteEvents.beginDragHandler);
            for(int i=1;i<=6;i++)
            {
                ev.position=Vector2.Lerp(origin,target,i/6f);
                ExecuteEvents.Execute(a.gameObject,ev,ExecuteEvents.dragHandler);
                if(i==3 && which=="Signature0" && Story.Current.origin=="A5_01")yield return Shot("Desk-Write");
                yield return null;
            }
            ExecuteEvents.Execute(a.gameObject,ev,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(a.gameObject,ev,ExecuteEvents.endDragHandler);
            Check(!ev.eligibleForClick,"No click following drag "+which);
            yield return Stable();
        }

        IEnumerator WaitDeskButton(string name)
        {
            var b=Find(win+name).GetComponent<Button>();
            float until=Time.realtimeSinceStartup+4;
            while(b&&!b.interactable&&Time.realtimeSinceStartup<until)yield return null;
            Check(b && b.interactable,"Enabled "+name);
            yield return Stable();
        }

        IEnumerator DeskKeys()
        {
            var previous=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var kb=InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(kb);
            try
            {
                yield return null;kb.MakeCurrent();
                EventSystem.current.SetSelectedGameObject(null);
                yield return TypeKey(kb,Key.Tab);
                Check(EventSystem.current.currentSelectedGameObject==Find(win+"Signature0").gameObject,"Tab reaches nib");
                yield return TypeKey(kb,Key.Enter);
                yield return WaitDeskButton("Submit");
                yield return TypeKey(kb,Key.Escape);
                Check(!stage.Find("Overlay").gameObject.activeSelf,"Escape cancels signed draft");
            }
            finally
            {
                InputSystem.RemoveDevice(kb);
                InputSystem.settings.backgroundBehavior=previous;
            }
        }

        IEnumerator WorkCheck(string choice,bool failedSave)
        {
            string origin=Story.Current.origin;
            string source=origin=="A2_03"?"CountSlips":origin=="A5_03"?"Distribute":choice;
            bool work=origin=="A1_01" || origin=="A2_03" || origin=="A4_01" ||
                origin=="A5_01" || origin=="A5_02" || origin=="A5_03" || origin=="A5_04";
            var button=Find(desk+source).GetComponent<Button>();
            if(!work)
            {
                yield return Tap(desk+source);button.onClick.Invoke();yield return Stable();yield break;
            }
            string auto=Path.Combine(game.StoragePath,"auto.json");
            byte[] before=File.ReadAllBytes(auto);
            long token=Story.Epoch;
            yield return Tap(desk+source);button.onClick.Invoke();yield return Stable();
            Button B(string id)=>Find(win+id).GetComponent<Button>();
            string T(string id)=>Find(win+id).GetComponent<TMP_Text>().text;
            if(origin!="A2_03")Check(!B("Submit").interactable,"Unfinished draft blocked "+origin);
            string send="Submit";
            switch(origin)
            {
                case "A1_01":
                    yield return Shot("Desk-Start");
                    if(Flag("-desk-review"))
                    {
                        yield return DeskKeys();
                        Check(token==Story.Epoch&&File.ReadAllBytes(auto).SequenceEqual(before),"Escape before commit writes nothing");
                        yield return Use(desk+source);
                    }
                    yield return DragDesk("Signature0","Signature0",true);
                    yield return WaitDeskButton("Submit");yield return Shot("Desk-Initial");
                    break;
                case "A2_03":
                    yield return Use(win+"Slip3");yield return Use(win+"Slip3");
                    Check(T("People").Contains("0 人")&&!stage.Find(win+"count_400").gameObject.activeSelf,"Reversible tally");
                    foreach(var i in new[]{1,0,3,2})yield return Use(win+"Slip"+i);
                    Check(T("People").Contains("400 人")&&T("Wood").Contains("399 牌"),"Tally D05 person and tag counts");
                    if(choice=="count_400")yield return Shot("Desk-Tally");
                    send=choice;
                    break;
                case "A4_01":
                    yield return Use(win+"Hour02");yield return Use(win+"Hour11");
                    Check(!B("Submit").interactable&&T("Tip").Contains("收到"),"Receipt and supply deadline rejected");
                    yield return Use(win+"Hour01");yield return Use(win+"Hour12");
                    Check(T("Picked0").Contains("15:40")&&T("Picked1").Contains("09:10"),"Compare D06 D20");
                    yield return Shot("Desk-Orders");
                    break;
                case "A5_01":
                    yield return Use(win+"Back");
                    Check(Story.GetVar("report_mode")=="unset","Leave report unsigned");
                    yield return Use(desk+source);
                    yield return DragDesk("Signature0","Signature0",true);
                    if(choice=="official_report"){
                        Check(!B("Submit").interactable,"Two signatures required");
                        yield return Use(win+"Signature1");
                    }
                    yield return WaitDeskButton("Submit");yield return Shot("Desk-Signed");
                    break;
                case "A5_02":
                    string[] earlierItems={"IT_ROSTER","IT_TEMP_ORDER","IT_PERM_ORDER","IT_PETITION_REPLY","IT_WITNESS","IT_PAY_RECEIPT"};
                    int[] bins={
                        Story.GetVar("roster_verified")=="1"?0:1, Story.GetVar("copy_temp")=="1"?0:1,
                        Story.GetVar("copy_chain")=="1"?0:1, Story.GetVar("petition")=="signed"?0:1,
                        Story.GetVar("noel_consent")=="1"?0:1, 0, 2 };
                    if(Story.GetVar("aid_receipt")!="1")bins=new[]{bins[0],bins[1],bins[2],bins[3],bins[4],2};
                    int last=bins.Length-1;
                    yield return DragDesk("File"+last,"Bin0");
                    Check(!B("Undo").interactable && T("Tip").Contains("公文"),"Private letter cannot enter dossier");
                    Check(!stage.Find(win+"Source").gameObject.activeSelf,"No access to private letter from packet");
                    yield return DragDesk("File"+last,"Bin2");yield return Use(win+"Undo");
                    Check(B("File"+last).interactable,"Undo returns letter");
                    string snapshot=JsonUtility.ToJson(Story.State);
                    yield return Use(win+"File0");
                    yield return Use(win+"Source");
                    Check(T("Title")==Story.DocumentName(Story.State.records[Story.Latest("IT_ROSTER")]) &&
                        T("Filing").Contains(bins[0]==0?"已留存":"缺件") && !stage.Find(win+"Save"),"Bound to earlier roster");
                    yield return Use(win+"Next");
                    Check(T("Folio/Body")==Story.Leaves(Story.State.records[Story.Latest("IT_ROSTER")])[1],"Second roster leaf");
                    yield return Shot("Desk-Source");
                    yield return Use(win+"ReturnPacket");
                    yield return DragDesk("File0","Bin"+bins[0]);
                    yield return Use(win+"File2");
                    yield return Use(win+"Source");yield return Use(win+"Pair");
                    Check(T("Title")==Story.DocumentName(Story.State.records[Story.Latest("IT_EXEC_ACK")]),"Paired execution receipt");
                    yield return Use(win+"Pair");
                    Check(T("Title")==Story.DocumentName(Story.State.records[Story.Latest("IT_PERM_ORDER")]),"Back to order");
                    yield return Use(win+"Close");
                    Check(!B("File0").interactable && B("Undo").interactable && T("File2/Status")=="手中" &&
                        snapshot==JsonUtility.ToJson(Story.State),"Return to provisional packet without changing story");
                    yield return Use(win+"Undo");yield return DragDesk("File0","Bin"+bins[0]);
                    yield return Shot("Desk-Sorting");
                    for(int i=1;i<bins.Length;i++)
                    {
                        yield return Use(win+"File"+i);
                        if(i!=last && i!=2)
                        {
                            var earlier=Story.State.records[Story.Latest(earlierItems[i])];
                            yield return Use(win+"Source");
                            Check(T("Folio/Body")==Story.Leaves(earlier)[0],"Use earlier snapshot "+earlier.item);
                            yield return Use(win+"ReturnPacket");
                        }
                        yield return Use(win+"Bin"+bins[i]);
                    }
                    Check(T("Bin2/Count")=="1 件" && T("Bin0/Count")==bins.Count(n=>n==0)+" 件","Correct attachments and exclusions");
                    yield return new WaitForSecondsRealtime(.3f);
                    yield return Shot("Desk-Packet");
                    break;
                case "A5_03":
                    Check(Story.Options.All(o=>Find(win+o.id+"/Action").GetComponent<TMP_Text>().text==o.text),"Original recipient options");
                    foreach(string id in new[]{"archive_official","archive_testimony","home_official","home_testimony","family_official","family_testimony"})
                        Check((stage.Find(win+id)!=null)==Story.Options.Any(o=>o.id==id),"Recipient guard "+id);
                    yield return Use(win+Story.Options.Last().id);
                    yield return DragDesk("Extract",choice);
                    Check(Story.GetVar("custody")=="unset" && !Story.State.commits.Contains(choice),"File still provisional");
                    yield return new WaitForSecondsRealtime(.3f);
                    yield return Shot("Desk-Custody");
                    break;
                case "A5_04":
                    yield return Use(win+"Spot");
                    Check(!B("Submit").interactable,"No seal without handle");
                    yield return DragDesk("Handle","Back");
                    Check(!B("Submit").interactable,"Missed seal does not commit");
                    if(!failedSave)yield return Shot("Desk-Handle");
                    if(failedSave||PathName=="copy"){yield return Use(win+"Handle");yield return Use(win+"Spot");}
                    else yield return DragDesk("Handle","Spot");
                    yield return WaitDeskButton("Submit");
                    if(!failedSave)yield return Shot("Desk-Sealed");
                    break;
            }
            Check(Story.Epoch==token&&File.ReadAllBytes(auto).SequenceEqual(before),"Uncommitted desk does not change save "+origin);
            var accept=B(send);
            Check(accept.interactable,"Ready to send "+origin);
            if(send=="Submit")
                Check(Find(win+"Submit/Pigment").GetComponent<RawImage>().canvasRenderer.GetAlpha()>.88f &&
                    Find(win+"Submit/Caption").GetComponent<TMP_Text>().color.a>.95f,"Submit visible before hover "+origin);
            yield return Tap(win+send);
            if(!failedSave && accept)accept.onClick.Invoke();
            yield return Stable();
        }
    }
}
#endif
