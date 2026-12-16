// SPDX-License-Identifier: GPL-3.0-only
#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
namespace Sakura {
public partial class Stage {
    public bool CanPreviewBranch => Application.isPlaying && chart!=null && !waiting && !Online && !calibrating;
    public void PreviewBloom(){
        if(!CanPreviewBranch)return;
        if(labOpen)ToggleLab();
        menuOpen=false;
        Begin(Mode.Idle);
        if(ai)SwitchSong();
        orchestra=true;
        Begin(Mode.Demo);
    }
    public void PreviewBranch(){
        if(!CanPreviewBranch)return;
        if(labOpen)ToggleLab();
        menuOpen=false;
        Begin(Mode.Idle);
        if(!ai)SwitchSong();
        Begin(Mode.Demo);
        music.Stop();
        // Prime the detector from the demo stem without playing earlier hit sounds.
        cursor=Mathf.RoundToInt(14.25f*lead.frequency);
        chart.Feedback=null;
        try{
            tracker.Feed(stem,0,cursor,0,lead.frequency);
            chart.Expire(cursor/(double)lead.frequency);
        }finally{chart.Feedback=Feedback;}
        awardTime=-5;
        music.timeSamples=Mathf.RoundToInt(14.25f*music.clip.frequency);
        double resume=TimeBase+.16;
        start=resume-14.25;
        clock=(float)(TimeBase-start);
        music.PlayScheduled(resume);
    }
    public IEnumerator CheckEditorBranch(string file){
        if(!CanPreviewBranch)yield break;
        bool mute=sound.Muted, mutedMusic=music.mute, mutedFx=fx.mute;
        sound.Muted=music.mute=fx.mute=true;
        try{
            PreviewBranch();
            float until=Now+10;
            while(mode==Mode.Demo&&clock<18.62f&&Now<until)yield return null;
            if(mode!=Mode.Demo)yield break;
            Debug.Log($"Editor branch | Unity {AudioReady} | texture {bough} | clusters {pen} | time {clock:F2} | gain {silkDb} / {petalDb} | Game {Screen.width}x{Screen.height}");
            ScreenCapture.CaptureScreenshot(file);
            while(mode==Mode.Demo&&clock<20.25f&&Now<until)yield return null;
            if(mode==Mode.Demo){
                Debug.Log($"Editor return | time {clock:F2} | free {style.FreeNotes} | bonus {award}");
                Begin(Mode.Idle);
            }
        }finally{
            sound.Muted=mute;music.mute=mutedMusic;fx.mute=mutedFx;
            Debug.Log("Editor branch check finished | audio restored");
        }
    }
}
}
#endif
