// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Globalization;
using System.Collections;
using UnityEngine;

namespace Sakura {
public partial class Stage {
    [Header("Audio lab / Flowers")]
    public bool dynamicMix=true;
    [Range(0,2)] public float edgeGain=.75f,bloomGain=.9f,airGain=.82f;
    readonly HitMix mix=new HitMix();
    HitMix.Frame frame;
    bool labOpen,solo,edgeOn=true,bloomOn=true,airOn=true;
    int active;
    float pollAt,edgeAt=-1,bloomAt=-1,airAt=-1;
    const double PassLength=5.22;
    double testStart;
    int pass=-1,eventIndex;
    bool Testing=>pass>=0;
    struct Tap {public int j,grade,streak; public double at,delta;}
    Tap[] take;
    public string MixInfo=>$"Combo {frame.Combo:F2}    Precision {frame.Precision:F2}    Density {frame.Density:F2}";
    void InitAudition(){
        var lines=Resources.Load<TextAsset>("Audition").text.Trim().Split('\n');
        take=new Tap[lines.Length];
        for(int i=0;i<lines.Length;i++){
            var v=lines[i].Split('\t');
            take[i]=new Tap{j=int.Parse(v[0]),at=double.Parse(v[1],CultureInfo.InvariantCulture),
                grade=int.Parse(v[2]),delta=double.Parse(v[3],CultureInfo.InvariantCulture),streak=int.Parse(v[4])};
        }
    }
    public void ToggleLab(){
        if(calibrating||routing||finished)CancelGuide();
        labOpen=!labOpen;
        if(labOpen)options=false;
        else{EndTest();Solo(false);}
    }
    void Solo(bool on){
        solo=on;
        music.mute=debugDir!=null||on;
    }
    void PlayFrame(int note,HitMix.Frame f,bool dynamic){
        frame=f;ReviewHit(f);
        bool hits=true,tens=true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        hits=!muteHits;tens=!muteTens;
#endif
        int sent=0;
        if(f.Grade<0){
            if(hits&&sound.Play("Miss",judgementGain,0,0))sent|=1;
        }else{
            if(hits){
                if(f.Timed){
                    if(sound.Play(f.Grade==2?"Perfect":"Good",judgementGain,f.Combo,f.Precision))sent|=1;
                }else if(sound.Play("Step",clickGain,f.Combo))sent|=1;
                else fx.PlayOneShot(click,.34f);
            }
            if(tens&&f.Count%10==0&&sound.Play("Combo10",comboGain,f.Combo))sent|=2;
            if(dynamic){
                if(f.Edge&&edgeOn&&sound.Play("Edge",judgementGain*edgeGain,f.Combo,f.Precision,f.Density)){sent|=4;edgeAt=Now;}
                if(f.Bloom&&bloomOn&&sound.Play("Bloom",judgementGain*bloomGain,f.Combo,f.Precision,f.Density)){sent|=8;bloomAt=Now;}
                if(f.Air&&airOn&&sound.Play("Air",judgementGain*airGain,f.Combo,f.Precision,f.Density)){sent|=16;airAt=Now;}
            }
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        RecordMix(note,f,dynamic,sent);
#endif
    }
    void StartTest(){
        if(mode!=Mode.Idle||waiting||Online||!sound.Ready)return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(monitor!=null)monitor.ClearHistory();
#endif
        sound.Stop();pass=0;eventIndex=0;testStart=TimeBase+.10;mix.Reset();frame=default;
    }
    void EndTest(){
        if(!Testing)return;
        sound.Stop();pass=-1;mix.Reset();frame=default;
    }
    void UpdateLab(){
        if(!labOpen)return;
        if(Now>=pollAt){active=sound.Active;pollAt=Now+.066f;}
        if(!Testing)return;
        double t=TimeBase-testStart;
        if(t>=PassLength){
            if(pass==1){EndTest();return;}
            testStart+=PassLength;pass=1;eventIndex=0;mix.Reset();frame=default;t-=PassLength;
        }
        while(eventIndex<take.Length&&take[eventIndex].at-take[0].at<=t){
            var item=take[eventIndex++];
            PlayFrame(item.j,mix.Evaluate(mainChart.Notes,item.j,item.grade,item.streak,item.delta,.115,item.at,true),pass==1);
        }
    }
    void Meter(string s,float y,float value,Color color,string readout){
        Label(s,91,y,27,Soft,2,-1);
        Block(335,y-6,390,12,Hex("57334a"));
        Block(335,y-6,390*value,12,color);
        Image(Texture2D.whiteTexture,335+390*value,y,13,13,color,45);
        Label(readout,981,y,31,Milk,0,1);
    }
    void Lamp(float x,float stamp,Color tint,float duration){
        float strength=Mathf.Clamp01(1-(Now-stamp)/duration);
        Block(x-73,804,146,5,Alpha(tint,.13f+strength*.87f));
        if(strength>0&&!reduced)Image(glow,x,807,200,48,Alpha(tint,strength*.6f));
    }
    void DrawLab(){
        // Leave the full six-string highway and all transport controls accessible.
        Block(38,221,1004,704,Gold);
        Block(41,224,998,698,Hex("23142c"));
        Block(52,235,976,676,Hex("86455d"));
        Block(54,237,972,672,Hex("25142a"));
        Art("bud",113,296,.55f);
        Label(T("lab.title"),164,295,Fit(T("lab.title"),40,278),Milk,0,-1);
        Label(sound.Ready?"Unity   /   "+active.ToString("D2")+"   OF   12":T("lab.none"),807,294,25,sound.Ready?Mint:Rose,2,1);
        if(Btn(T("lab.close"),833,255,163,false,true,30,78)){ToggleLab();return;}
        Block(88,349,904,2,Alpha(Gold,.5f));
        Meter("COMBO",399,frame.Combo,Gold,frame.Count.ToString());
        string timing=frame.Grade<0?"MISS":!frame.Timed?"—":(1000*frame.Offset).ToString("+0;-0;0")+" ms";
        Meter("PRECISION",466,frame.Precision,Mint,timing);
        Meter("DENSITY",533,frame.Density,Rose,frame.Rate+" notes/s");
        bool b=Testing?pass==1:dynamicMix;
        if(Btn("A   "+T("lab.base"),82,589,288,!b,!Testing,33,92))dynamicMix=false;
        if(Btn("B   "+T("lab.dynamic"),393,589,295,b,!Testing,33,92))dynamicMix=true;
        if(Btn(T(solo||Testing?"lab.solo":"lab.full"),710,589,287,solo||Testing,!Testing,32,92))Solo(!solo);
        bool can=b&&!Testing;
        if(Btn(T("lab.edge"),82,704,186,b&&edgeOn,can,32,95))edgeOn=!edgeOn;
        if(Btn(T("lab.bloom"),285,704,186,b&&bloomOn,can,32,95))bloomOn=!bloomOn;
        if(Btn(T("lab.air"),488,704,186,b&&airOn,can,32,95))airOn=!airOn;
        if(Btn(T(Testing?"lab.stop":"lab.test"),692,704,305,Testing,mode==Mode.Idle&&!waiting&&sound.Ready,32,95)){
            if(Testing)EndTest();else StartTest();
        }
        if(b){
            Lamp(175,edgeAt,Mint,.082f);Lamp(378,bloomAt,Gold,.16f);Lamp(581,airAt,Rose,.33f);
        }
        if(Testing){
            Label(pass==0?"A   /   01":"B   /   02",89,852,30,Milk,2,-1);
            Block(290,848,702,8,Hex("673249"));
            Block(290,848,702*Mathf.Clamp01((float)((TimeBase-testStart)/PassLength)),8,Gold);
        }else if(mode==Mode.Idle){
            Label(T("lab.hint"),540,853,Fit(T("lab.hint"),29,890),Soft);
        }else{
            string input=mode==Mode.Demo?"REPLAY":Online?DeviceName:"—";
            string pitch=tracker!=null&&(Timed||mode==Mode.Step)&&tracker.Pitch>0?PitchName((int)Math.Round(tracker.Pitch))+"   "+tracker.Hz.ToString("0.0")+" Hz":"—";
            Label(input,89,853,27,Gold,2,-1);
            Label(pitch,540,853,29,Milk);
            Label(tracker!=null&&(Timed||mode==Mode.Step)?tracker.Level.ToString("0.0")+" dB":"—",989,853,28,Mint,0,1);
        }
    }
    void MusicLab(){
        if(!labOpen||options||Testing)return;
        if(ai){Label("STYLE    +"+style.Honors,540,1829,34,Mint,2);return;}
        if(Btn(T("bloom.mix"),189,1784,286,orchestra,true,31,90))orchestra=!orchestra;
        if(Btn(T("bloom.silk"),490,1784,189,orchestra&&silkOn,orchestra,31,90))silkOn=!silkOn;
        if(Btn(T("bloom.petal"),694,1784,189,orchestra&&petalOn,orchestra,31,90))petalOn=!petalOn;
    }
    IEnumerator CheckMix(){
        labOpen=true;StartTest();
        if(!Testing)throw new InvalidOperationException("Lab unavailable");
        yield return new WaitForSecondsRealtime(4.99f);
        if(pass!=0||eventIndex!=take.Length)throw new InvalidOperationException("A pass incomplete");
        yield return new WaitForSecondsRealtime(2.62f);
        if(pass!=1||eventIndex==0)throw new InvalidOperationException("A/B did not advance");
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"lab-test.png"));
        yield return new WaitForSecondsRealtime(2.56f);
        if(pass!=1||eventIndex!=take.Length||airAt<0||edgeAt<0||bloomAt<0)
            throw new InvalidOperationException("B pass incomplete or missing layer");
        EndTest();Solo(true);if(!solo)throw new InvalidOperationException("Solo");
        Solo(false);
        for(language=0;language<languages.Length;language++){
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"lab-"+language+".png"));
            yield return new WaitForSeconds(.13f);
        }
        language=0;labOpen=false;
        if(chart.Next!=0||mode!=Mode.Idle||Testing)throw new InvalidOperationException("Audition changed gameplay");
        Debug.Log("Audio lab PASS");
    }
}
}
