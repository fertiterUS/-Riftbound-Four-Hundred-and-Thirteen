using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        Vector2? pressedAt;
        Vector2 bindingOffset;

        // A strip of rolled vellum follows the mask. Buttons, text and sliders keep their
        // original size and hierarchy, and the entire sheet is inert until the edge settles.
        IEnumerator FoldWindow(RectTransform sheet,float seconds,Action after,RectTransform previous)
        {
            bool opening=after==null, swapping=previous!=null;
            var position=sheet.anchoredPosition;
            float w=sheet.sizeDelta.x,h=sheet.sizeDelta.y;
            if(opening)bindingOffset=Vector2.ClampMagnitude((pressedAt??Vector2.up*164)*.091f,59);
            var mask=Part<RectMask2D>(sheet);
            mask.enabled=true;
            var contents=Part<CanvasGroup>(sheet);
            contents.interactable=false;
            contents.blocksRaycasts=false;
            var old=previous?Part<CanvasGroup>(previous):null;
            if(old){old.interactable=false;old.blocksRaycasts=false;}
            var edge=Box(sheet,"Curl",0,0,w,32);
            Fill(edge,"Shade",-5,-10,w+10,39,A(ink,.38f));
            PlainPaper(edge,"Turn",0,-6,w,27);
            Fill(edge,"Glint",0,-4,w,4,A(bone,.9f));
            Fill(edge,"Ochre",0,8,w,12,A(Hex("A46632"),.44f));
            Print(edge,"Braid","Headband",0,17,w,10,Color.white);
            var ribbon=(RectTransform)sheet.Find("Bookmark");
            var anchor=ribbon.anchoredPosition;
            var roll=Part<CanvasGroup>(edge);
            void Settle(float t)
            {
                float direction=opening?t:1-t;
                float q=Mathf.SmoothStep(0,1,direction);
                float reveal=swapping?1:Mathf.Lerp(.10f,1,q);
                float presence=Mathf.SmoothStep(0,1,Mathf.Clamp01(direction*2.35f));
                veil.alpha=swapping?1:Mathf.SmoothStep(0,1,Mathf.Clamp01(direction*1.54f));
                if(underWindow)underWindow.alpha=previousOpacity*(1-veil.alpha);
                if(old)
                {
                    old.alpha=1-q;
                    previous.localScale=Vector3.one*(1-.045f*q);
                    previous.anchoredPosition=position+Vector2.left*(36*q);
                }
                contents.alpha=swapping?q:presence;
                sheet.anchoredPosition=position+(swapping?Vector2.right*52:bindingOffset)*(1-q);
                sheet.localScale=Vector3.one*Mathf.Lerp(swapping?.99f:.963f,1,q);
                mask.padding=new Vector4(-26,h*(1-reveal)-30,-26,-24);
                edge.SetAsLastSibling();
                edge.anchoredPosition=new Vector2(w/2,-h*reveal);
                roll.alpha=swapping?0:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.81f,1,direction));
                ribbon.anchoredPosition=anchor+Vector2.up*(24*(1-q)-Mathf.Sin(Mathf.PI*q)*9);
                ribbon.localRotation=Quaternion.Euler(0,0,(1-q)*-6);
            }
            Settle(0);
            yield return Animate(seconds,Settle);
            windowMotion=null;
            if(after!=null){after();yield break;}
            edge.gameObject.SetActive(false);Destroy(edge.gameObject);
            mask.enabled=false;
            if(previous){previous.gameObject.SetActive(false);Destroy(previous.gameObject);}
            contents.interactable=true;
            contents.blocksRaycasts=true;
            #if UNITY_EDITOR || DEBUG
            if(!busy)skipRequested=false;
            #endif
        }
    }
}
