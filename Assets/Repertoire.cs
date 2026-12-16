// SPDX-License-Identifier: GPL-3.0-only
using System;
using UnityEngine;
namespace Sakura {
public partial class Stage {
    readonly Expression style=new Expression();
    AudioClip mainTrack,mainReplay,mainLead,aiTrack,aiReplay,aiLead;
    Chart mainChart,aiChart;
    bool ai;
    string award="";
    float awardTime=-5,tapped=-5;
    double Beat=>60.0/(ai?137:154);
    bool InFree=>ai&&Timed&&Expression.Free(clock);
    void InitSongs(){
        mainTrack=track;mainReplay=replay;mainLead=lead;mainChart=chart;
        aiChart=new Chart(Resources.Load<TextAsset>("AiRiff").text);
        aiTrack=Resources.Load<AudioClip>("AiTrack");aiReplay=Resources.Load<AudioClip>("AiReplay");aiLead=Resources.Load<AudioClip>("AiLead");
        style.Award=name=>{award=name;awardTime=Now;};
    }
    void SwitchSong(){
        if(waiting||Timed||Testing)return;
        ai=!ai;chart=ai?aiChart:mainChart;chart.Feedback=Feedback;
        track=ai?aiTrack:mainTrack;lead=ai?aiLead:mainLead;replay=ai?aiReplay:mainReplay;
        stem=new float[lead.samples];lead.LoadAudioData();
        if(!lead.GetData(stem,0))Debug.LogError("Lead unavailable");
        Begin(Online?Mode.Step:Mode.Idle);
    }
    void RhythmHit(){
        if(mode!=Mode.Tap||menuOpen||options||chart.Next>=Total||Now-tapped<.028)return;
        tapped=Now;
        if(InFree){TraceFree(clock,67+4*Math.Sin(clock*7));Preview("Step");return;}
        int best=-1;
        double gap=chart.Window+.000001;
        for(int i=chart.Next;i<Total;i++){
            double dt=chart.Notes[i].Take-clock;
            if(dt>chart.Window)break;
            if(Math.Abs(dt)<gap){gap=Math.Abs(dt);best=i;}
        }
        if(best>=0)Play(clock,chart.Notes[best].Midi);
    }
    void SongRow(){
        if(labOpen||options)return;
        if(!Timed&&!Testing){
            if(Btn("Petal Rush",188,1786,322,!ai,!waiting,37,87)&&ai)SwitchSong();
            if(Btn("Moonrise",570,1786,322,ai,!waiting,37,87)&&!ai)SwitchSong();
            Art("bud",540,1829,.46f);
        }else if(mode==Mode.Tap){
            string line=T("tap.keys");
            if(Btn(line,135,1779,810,Now-tapped<.09,true,Fit(line,35,752),99))RhythmHit();
        }else Art("fan",540,1824,.80f);
    }
    void ShowPhrase(){
        if(!ai||!Timed||labOpen||options)return;
        if(InFree){
            float p=Mathf.Clamp01((float)((clock-Expression.FreeStart)/(FreeEnd-Expression.FreeStart)));

            Label("FREE PHRASE",540,642,43,Ink,2);
            Label("G5   /   "+string.Format(T("note.fret"),1,15),540,720,32,Ink);
            FlowerClock(p);
        }
        if(Now-awardTime<.85f)Label(award+"   +1",540,878,38,Gold,2);
    }
}
}
namespace Sakura {
public partial class Stage {
    System.Collections.IEnumerator ExtraQA(){
        SwitchSong();
        yield return new WaitForSeconds(.1f);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(debugDir,"ai.png"));
        yield return new WaitForSeconds(.15f);
        Begin(Mode.Tap);
        yield return new WaitUntil(()=>clock>=chart.Notes[0].Take);
        RhythmHit();yield return null;
        Debug.Log("Tap QA "+chart.Next);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(debugDir,"tap.png"));
        yield return new WaitForSeconds(.15f);
        Begin(Mode.Demo);ReviewBegin("moonrise");
        yield return new WaitUntil(()=>clock>17.2f);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(debugDir,"free.png"));
        yield return new WaitUntil(()=>clock>18.37f);
        Debug.Log($"Bough check clusters={pen} strikes={style.FreeNotes} texture={bough!=null}");
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(debugDir,"branch.png"));
        yield return new WaitUntil(()=>mode==Mode.End);
        Debug.Log($"AI QA {chart.Perfect} {chart.Good} {chart.Miss} / {Total} style {style.Honors} free {style.FreeNotes}");
        yield return new WaitForSeconds(.72f);
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(debugDir,"ai-end.png"));
        yield return new WaitForSeconds(.18f);
    }
}
}
