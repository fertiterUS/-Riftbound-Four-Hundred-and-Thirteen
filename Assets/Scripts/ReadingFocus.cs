using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gatekeeper
{
    public sealed partial class GatekeeperGame
    {
        // Submit uses the existing InputSystemUIInputModule and the same onClick guards as a pointer.
        // No bindings in gameplay data, no polling/ranking of all controls on an idle frame.
        readonly List<Selectable> available=new List<Selectable>(32);
        RectTransform Scope()
        {
            #if UNITY_EDITOR || DEBUG
            if(workshop && workshop.gameObject.activeInHierarchy)return workshop;
            #endif
            if(previewingArt)return proofMode!=0?proofs:previewPanel;
            if(overlay.gameObject.activeSelf)return overlay;
            return menu.gameObject.activeSelf?menu:play;
        }

        float lastNavigation=-1;
        void NavigateInterface()
        {
            var events=EventSystem.current;
            var k=Keyboard.current;
            if(!events || k==null || InTransition)return;
            var selected=events.currentSelectedGameObject;
            if(selected && selected==advanceTarget.gameObject && !advanceTarget.raycastTarget)
            {
                DropFocus();
                selected=null;
            }
            bool reading=selected && selected==advanceTarget.gameObject;
            bool onDark=Official && play.gameObject.activeSelf && story.Current!=null && IsCard(story.Current);
            var cue=onDark?(reading?gilt:bone):(reading?rubric:sepia);
            if(hint.color!=cue)hint.color=cue;
            if(selected && selected.TryGetComponent<TMP_InputField>(out var input) && input.isFocused)return;
            bool tab=k.tabKey.wasPressedThisFrame;
            bool up=k.upArrowKey.wasPressedThisFrame,down=k.downArrowKey.wasPressedThisFrame;
            bool left=k.leftArrowKey.wasPressedThisFrame,right=k.rightArrowKey.wasPressedThisFrame;
            if(!(tab||up||down||left||right))
            {
                // Only pointer intent inside this window may supersede a new keyboard focus.
                var mouse=Mouse.current;
                if(selected && mouse!=null && Application.isFocused && Time.unscaledTime-lastNavigation>.12f &&
                   mouse.delta.ReadValue().sqrMagnitude>9) DropFocus();
                return;
            }
            lastNavigation=Time.unscaledTime;
            var root=Scope();
            if(!root)return;
            if(selected && !selected.transform.IsChildOf(root))selected=null;
            // InputSystemUIInputModule already sends Move to the selected horizontal slider.
            if((left||right) && selected && selected.TryGetComponent<Slider>(out _))return;
            Vector2 Center(Selectable b)=>stage.InverseTransformPoint(b.transform.position);
            root.GetComponentsInChildren(false,available);
            available.RemoveAll(b=>!b.IsInteractable() || !b.isActiveAndEnabled ||
                (b.targetGraphic==advanceTarget && !advanceTarget.raycastTarget) || b is TMP_InputField);
            if(available.Count==0)return;
            available.Sort((a,b)=>{
                Vector2 d=Center(a)-Center(b);
                int row=Mathf.RoundToInt(-Center(a).y/24).CompareTo(Mathf.RoundToInt(-Center(b).y/24));
                return row!=0?row:d.x.CompareTo(0);
            });
            int i=selected?available.FindIndex(b=>b.gameObject==selected):-1;
            if(i<0)
            {
                int first=root==menu?available.FindIndex(b=>b.name==(continueButton.interactable?"Continue":"New")):
                    available.FindIndex(b=>b.name=="Cancel"||b.name=="Resume"||b.name=="Master" ||
                    b.transform.parent==actions || b.transform.parent==regions);
                if(first<0)first=available.FindIndex(b=>b.targetGraphic==advanceTarget);
                if(first<0)first=available.FindIndex(b=>b.name!="Close" && b.name!="Exit");
                i=Mathf.Max(0,first);
            }
            else
            {
                int d=tab?(k.shiftKey.isPressed?-1:1):(up||left?-1:1);
                i=(i+d+available.Count)%available.Count;
            }
            events.SetSelectedGameObject(available[i].gameObject);
            available.Clear();
        }
        void DropFocus()
        {
            if(EventSystem.current && EventSystem.current.currentSelectedGameObject)
                EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
