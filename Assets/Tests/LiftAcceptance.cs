#if UNITY_EDITOR || GK_ACCEPTANCE
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Gatekeeper.Tests
{
    public sealed partial class GameAcceptance
    {
        // The timing pass never calls CaptureFrame, encodes images or changes the frame clock.
        IEnumerator LiftCheck(bool film)
        {
            yield return Stable();
            var room=(RectTransform)stage.Find("Narrative");
            var cam=Camera.main;
            Vector3 eye=cam.transform.position;
            var lens=cam.orthographicSize;
            var samples=new List<(double ms,float scale,float angle)>(1200);
            string frames=Path.Combine(folder,"Frames");
            int index=0;
            void Frame()
            {
                var shot=CaptureFrame();
                File.WriteAllBytes(Path.Combine(frames,(index++).ToString("0000")+".jpg"),shot.EncodeToJPG(95));
                Destroy(shot);
            }
            if(film)
            {
                Directory.CreateDirectory(frames);
                Time.captureFramerate=60;
                for(int i=0;i<22;i++){yield return new WaitForEndOfFrame();Frame();yield return null;}
            }
            yield return Tap(menu+"New");
            var eof=new WaitForEndOfFrame();
            double start=Time.realtimeSinceStartupAsDouble;
            RectTransform spread=null;
            while(game.InTransition)
            {
                yield return eof;
                if(!spread)spread=stage.Find("BookTransition/Spread") as RectTransform;
                if(spread)
                {
                    samples.Add(((Time.realtimeSinceStartupAsDouble-start)*1000,spread.localScale.x,
                        Quaternion.Angle(Quaternion.identity,spread.localRotation)));
                }
                if(film)Frame();
                yield return null;
            }
            if(film)
            {
                for(int i=0;i<115;i++){yield return eof;Frame();yield return null;}
                Time.captureFramerate=0;
                log.Add("Frames "+index);
            }
            var deltas=new List<double>();
            float last=1,bank=0,jump=0;
            int reversals=0;
            using(var writer=new StreamWriter(Path.Combine(folder,"lift.csv")))
            {
                writer.WriteLine("time_ms,book_scale,tilt_deg");
                for(int i=0;i<samples.Count;i++)
                {
                    var frame=samples[i];
                    writer.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0:F3},{1:F6},{2:F3}",frame.ms,frame.scale,frame.angle));
                    if(i>0 && frame.scale>1.001f && frame.scale<3.018f)
                        deltas.Add(frame.ms-samples[i-1].ms);
                    if(frame.scale<last-.0001f)reversals++;
                    jump=Mathf.Max(jump,frame.scale-last);
                    last=frame.scale;
                    bank=Mathf.Max(bank,frame.angle);
                }
            }
            Check(samples.Count>3 && deltas.Count>0,"Sampled book in flight");
            Check(reversals==0 && bank>12 && last>2.97f,"Continuous approach, banking and full scale");
            Check(cam.transform.position==eye && Mathf.Approximately(lens,cam.orthographicSize),"Stationary camera");
            Check(room.parent==stage && room.localScale==Vector3.one && room.Find("Page") &&
                room.Find("Viewport").GetComponent<RectMask2D>().enabled && !stage.Find("BookTransition"),"Restored view");
            Check(Node=="A1_01_L001" && !stage.Find("TitleScreen").gameObject.activeSelf,"Ready on the first line");
            if(!film)
            {
                deltas.Sort();
                log.Add(string.Format(CultureInfo.InvariantCulture,
                    "Timing {0} {1}x{2} samples={3} p50={4:F2}ms p95={5:F2}ms max={6:F2}ms maxScaleStep={7:F4}",
                    SystemInfo.graphicsDeviceType,Screen.width,Screen.height,deltas.Count,deltas[deltas.Count/2],
                    deltas[(deltas.Count-1)*95/100],deltas[deltas.Count-1],jump));
            }
            yield return Use(ui+"Pause");yield return Use(win+"Home");
            yield return Tap(win+"Leave");game.RequestSkip();yield return Stable();
            yield return Tap(menu+"Continue");game.RequestSkip();yield return Stable();
            Check(Node=="A1_01_L001" && room.parent==stage && !stage.Find("BookTransition"),"Fast-forward and restore");
        }
    }
}
#endif
