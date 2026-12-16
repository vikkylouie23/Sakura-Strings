// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Globalization;
namespace Sakura {
public partial class Stage {
    bool RecordReview=>debugDir!=null&&Array.IndexOf(Environment.GetCommandLineArgs(),"-bloomShowcase")>=0;
    string reviewDir;
    StreamWriter logHits;
    void ReviewBegin(string name){
        if(!RecordReview)return;
        reviewDir=Path.Combine(debugDir,name);
        Directory.CreateDirectory(reviewDir);
        logHits=new StreamWriter(Path.Combine(reviewDir,"events.tsv"));
        StartCoroutine(ReviewFrames());
    }
    void ReviewHit(HitMix.Frame f){
        if(logHits==null)return;
        logHits.WriteLine(FormattableString.Invariant($"{TimeBase-start:F6} {f.Grade} {f.Count} {f.Combo:F6} {f.Precision:F6} {f.Density:F6} {(f.Edge?1:0)} {(f.Bloom?1:0)} {(f.Air?1:0)}"));
    }
    IEnumerator ReviewFrames(){
        bool other=ai;
        double last=-10;
        using(var frames=new StreamWriter(Path.Combine(reviewDir,"frames.tsv"))){
            while(mode==Mode.Demo||mode==Mode.End&&Now-finish<.63f){
                yield return new WaitForEndOfFrame();
                double at=TimeBase-start;
                if(at-last<.027||at<(other?11.5:2.5)||(!other&&at>14.8))continue;
                string file=Time.frameCount+".jpg";
                var tex=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(reviewDir,file),tex.EncodeToJPG(93));
                Destroy(tex);
                frames.WriteLine(file+" "+at.ToString("F6",CultureInfo.InvariantCulture));
                last=at;
            }
        }
        logHits.Dispose();logHits=null;
    }
}
}
