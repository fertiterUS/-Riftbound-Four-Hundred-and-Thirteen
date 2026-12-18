using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace Gatekeeper
{
    // One source of visual feedback for both saved buttons and generated modal rows.
    // Only the inscription and trim move. The original hit area and click events stay intact.
    [DisallowMultipleComponent]
    public sealed class CourtButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        Button button;
        Filigree trim;
        RectTransform inscription;
        TMP_Text title;
        Filigree braid;
        Color paperType, ribbonType;
        public void TitleInk(Color onPaper, Color onRibbon)
        {
            title=inscription.GetComponent<TMP_Text>();
            braid=transform.Find("Thread").GetComponent<Filigree>();
            rest=inscription.anchoredPosition;
            paperType=onPaper; ribbonType=onRibbon;
            Paint();
        }
        Vector2 rest;
        Vector3 restScale;
        CanvasRenderer[] dimmable;
        bool hovered,held,muted,selected;
        RawImage pigment;
        Filigree pool,decision;
        public void SetPool(Filigree glow)=>pool=glow;
        float idle;
        static CourtButton current;
        float focus,pressure;
        CourtButton linked;

        public static void Bind(Button b, Filigree externalTrim=null)
        {
            if(!b)return;
            b.transition=Selectable.Transition.None;
            if(!b.TryGetComponent<CourtButton>(out var fx))fx=b.gameObject.AddComponent<CourtButton>();
            fx.button=b;
            fx.trim=externalTrim ? externalTrim : b.GetComponent<Filigree>();
            if(!fx.trim)
            {
                var edge=b.transform.Find("Edge")??b.transform.Find("Cross");
                if(edge)fx.trim=edge.GetComponent<Filigree>();
            }
            var wash=b.transform.Find("Pigment")??(externalTrim?externalTrim.transform.parent.Find("Pigment"):null);
            if(wash)fx.pigment=wash.GetComponent<RawImage>();
            var arrow=b.transform.Find("Decision");
            if(arrow)fx.decision=arrow.GetComponent<Filigree>();
            fx.idle=fx.trim && fx.trim.kind==Filigree.Mark.Action?.105f:0;
            fx.inscription=(b.transform.Find("Text")??b.transform.Find("Caption")??b.transform.Find("Cross")) as RectTransform;
            if(fx.inscription)
            {
                fx.rest=fx.inscription.anchoredPosition;
                fx.restScale=fx.inscription.localScale;
            }
            fx.Paint();
        }

        // A transparent item area can reference the inspection button's plate after Bind().
        CourtButton Surface()
        {
            if(trim)return this;
            if(!linked && button && button.targetGraphic && button.targetGraphic.transform!=transform)
                linked=button.targetGraphic.GetComponentInParent<CourtButton>();
            return linked && linked!=this?linked:null;
        }

        void LateUpdate()
        {
            if(!trim || !button)return;
            bool disabled=!button.enabled || !button.interactable;
            if(disabled!=muted)
            {
                muted=disabled;
                if(disabled)ResetMotion();
                // A title row has its own disabled caption color. Slot labels are added after Bind().
                if(dimmable==null)dimmable=trim.kind==Filigree.Mark.Tab?
                    new[]{trim.canvasRenderer}:GetComponentsInChildren<CanvasRenderer>(true);
                foreach(var renderer in dimmable)
                    if(renderer && (!pigment || renderer!=pigment.canvasRenderer))renderer.SetAlpha(disabled?.73f:1);
            }
            if(muted)return;
            bool tab=trim.kind==Filigree.Mark.Tab;
            bool pinned=tab && (!current || !current.trim || current.trim.kind!=Filigree.Mark.Tab) && TryGetComponent<MenuFocus>(out var item) && item.pinned;
            if(tab && trim.highlight!=pinned){trim.highlight=pinned;Paint();trim.Refresh();}
            float hoverGoal=hovered||selected?1:0, pressGoal=held?1:0;
            if(focus==hoverGoal && pressure==pressGoal)return;
            float delta=Time.unscaledDeltaTime;
            focus=Mathf.MoveTowards(focus,hoverGoal,delta/(hoverGoal>0?.095f:.14f));
            pressure=Mathf.MoveTowards(pressure,pressGoal,delta/.085f);
            Paint();
        }

        void Paint()
        {
            float light=Mathf.SmoothStep(0,1,focus);
            if(trim)trim.Emphasize(light,pressure);
            if(braid)
            {
                if(braid.highlight!=trim.highlight){braid.highlight=trim.highlight;braid.Refresh();}
                braid.Emphasize(light,pressure);
            }
            if(pigment && trim)
            {
                float normal=trim.highlight?1:idle;
                float high=trim.highlight||trim.kind==Filigree.Mark.Tab?1:.34f;
                float coverage=Mathf.Lerp(normal,high,light);
                pigment.canvasRenderer.SetAlpha(coverage*(1-pressure*(trim.highlight?.12f:.23f)));
                if(title)title.color=coverage>.53f?ribbonType:paperType;
            }
            if(pool)pool.color=new Color(1,.78f,.4f,light*(.38f-pressure*.13f));
            if(decision && decision.kind==Filigree.Mark.Entry)decision.canvasRenderer.SetAlpha(light);
            if(!inscription)return;
            inscription.anchoredPosition=rest+new Vector2(trim && trim.kind==Filigree.Mark.Row?light*6:0,light*1.5f-pressure*3);
            inscription.localScale=restScale;
        }

        void ResetMotion()
        {
            if(current==this)current=null;
            selected=hovered=held=false;
            focus=pressure=0;
            Paint();
        }

        void OnDisable()
        {
            ResetMotion();
            if(linked && linked!=this)linked.ResetMotion();
        }

        void OnApplicationFocus(bool focused)
        {
            if(!focused)ResetMotion();
        }

        void Aim(bool on,bool keyboard)
        {
            if(keyboard)selected=on;else hovered=on;
            if(!on)held=false;
            // A stationary pointer and a new keyboard selection must never leave two rows lit.
            if(on)
            {
                if(current && current!=this)current.hovered=current.selected=current.held=false;
                current=this;
            }
            else if(current==this && !selected && !hovered)current=null;
        }
        public void OnSelect(BaseEventData e){if(button && button.IsInteractable())Surface()?.Aim(true,true);}
        public void OnDeselect(BaseEventData e)=>Surface()?.Aim(false,true);

        public void OnPointerEnter(PointerEventData e)
        {
            var fx=Surface();
            if(fx && button.IsInteractable())fx.Aim(true,false);
        }

        public void OnPointerExit(PointerEventData e)
        {
            var fx=Surface();
            if(fx)fx.Aim(false,false);
        }

        public void OnPointerDown(PointerEventData e)
        {
            var fx=Surface();
            if(!fx || !button.IsInteractable() || e.button!=PointerEventData.InputButton.Left)return;
            fx.held=true;
            fx.pressure=1;
            fx.Paint();
        }

        public void OnPointerUp(PointerEventData e)
        {
            var fx=Surface();
            if(fx && e.button==PointerEventData.InputButton.Left)fx.held=false;
        }
    }
}
