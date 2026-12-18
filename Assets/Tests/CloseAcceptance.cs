#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        string CloseMode=>Flag("-close-skip")?"Skip":Flag("-close-room")?"Room":"Menu";

        // Quit must come from the actual confirmation path, including in the filmed player.
        IEnumerator CheckClosing()
        {
            bool room=Flag("-close-room"),skip=Flag("-close-skip"),film=Flag("-close-film");
            yield return Stable();
            if(room)
            {
                yield return Tap(menu+"New");
                game.RequestSkip();
                yield return Stable();
                yield return Use(ui+"Pause");
            }
            var quit=(room?win:menu)+"Quit";
            yield return Use(quit);
            yield return Use(win+"Cancel");
            Check(!stage.Find("BookTransition") && Find(quit),"Cancelled quit restores the previous screen");
            string auto=Path.Combine(game.StoragePath,"auto.json");
            Check(File.Exists(auto)==room,"Expected initial autosave state");
            var stamp=File.GetLastWriteTimeUtc(auto);
            var contents=room?File.ReadAllText(auto):"";
            yield return Use(quit);
            int frames=0;
            var eof=new WaitForEndOfFrame();
            var path=Path.Combine(folder,"Frames");
            void Capture()
            {
                if(!film)return;
                var image=CaptureFrame();
                File.WriteAllBytes(Path.Combine(path,(frames++).ToString("0000")+".jpg"),image.EncodeToJPG(95));
                Destroy(image);
            }
            if(film)
            {
                Directory.CreateDirectory(path);
                Time.captureFramerate=60;
                for(int i=0;i<18;i++){yield return eof;Capture();yield return null;}
            }
            bool inside=false,edge=false,outside=false,visible=false,black=false,retreat=false,stamped=false;
            var sound=game.GetComponent<SoundDesk>();
            double started=Time.realtimeSinceStartupAsDouble;
            void ObserveExit()
            {
                if(ended)return;
                Application.quitting-=ObserveExit;
                try
                {
                    Check(File.Exists(auto)==room && File.GetLastWriteTimeUtc(auto)==stamp &&
                        (!room || File.ReadAllText(auto)==contents),"No save or timestamp changes on quit");
                    Check(inside && (!room || retreat),"Opened on the correct book page");
                    if(!skip)
                    {
                        Check(edge && outside,"Board turned edge on and exposed the outer binding");
                        Check(visible,"Only the two title characters on the seated board");
                        Check(stamped,"Ledger sound at contact");
                    }
                    Check(black,"Blackout before process exit");
                    Check(!room || !stage.Find("TitleScreen").gameObject.activeSelf,"No flash of the main menu");
                    log.Add(film?"Frames "+frames:"Elapsed "+(Time.realtimeSinceStartupAsDouble-started).ToString("F3")+"s");
                    End(null,true);
                }
                catch(Exception ex){End(ex.Message,true);}
            }
            Application.quitting+=ObserveExit;
            yield return Tap(win+"Confirm");
            Check(game.InTransition,"Input guarded on confirm");
            while(!ended)
            {
                yield return eof;
                var book=stage.Find("BookTransition/Spread");
                if(book)
                {
                    if(room && book.Find("Miniature/Narrative") && book.localScale.x>1.015f)retreat=true;
                    var face=book.Find("Face")?.GetComponent<ClosingBoard>();
                    if(face)
                    {
                        var title=book.Find("BookTitle").GetComponent<TMP_Text>();
                        var alpha=title.GetComponent<CanvasGroup>().alpha;
                        if(face.mainTexture.name=="Chronicle" && alpha==0)inside=true;
                        if(inside && book.localScale.x<.70f)edge=true;
                        if(face.mainTexture.name=="Binding")
                        {
                            outside=true;
                            if(sound.Played.Contains("sfx_ledger"))stamped=true;
                            if(alpha>.99f && stamped && title.text=="断界" && title.textInfo.characterCount==2 &&
                                !title.isTextTruncated && !title.isTextOverflowing)visible=true;
                        }
                        else if(alpha>0)throw new Exception("Title appeared before cover");
                        if(skip && inside)game.RequestSkip();
                    }
                }
                var fade=stage.Find("BookTransition/FadeOut");
                if((fade && fade.GetComponent<Image>().color.a>.999f) ||
                    stage.Find("Fade").GetComponent<Image>().color.a>.999f)black=true;
                Capture();
                yield return null;
            }
        }
    }
}
#endif
