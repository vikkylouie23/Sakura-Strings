// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine;
using UnityEngine.Video;
using System;
using System.Collections;
using System.IO;
namespace Sakura {
public partial class Stage:MonoBehaviour {
    public Texture2D night,glow,atlas,bough;
    public TextAsset atlasMap;
    [Header("Unity Audio")]
    [Range(0,1)] public float judgementGain=.35f,comboGain=.5f,clickGain=.75f,resultGain=.7f;
    public bool showTake=false;
    [Header("Visuals")]
    [Range(0,2)] public float acceleration=1f,burst=1f;
    [Range(35,105),Tooltip("Visual pin time only. The chart and DSP clock keep running.")]
    public int hitStopMs=61;
    readonly StageAudio sound=new StageAudio();
    VideoPlayer video;
    public bool AudioReady=>sound.Ready;
    public void Preview(string cue)=>sound.Play(cue,cue=="Clear"?resultGain:cue=="Combo10"?comboGain:cue=="Perfect"||cue=="Good"||cue=="Miss"?judgementGain:clickGain,cue=="Bloom"?1:chart.Streak/50f);
    [Header("Data")]
    public AudioClip track,replay,lead,clear,click;
    public TextAsset riff;
    [SerializeField,Range(30,90)] private int cents=65;
    [SerializeField,Range(20,80)] private int perfectMs=56;
    [SerializeField,Range(80,160)] private int goodMs=115;
    [SerializeField,Range(-75,-30)] private int gate=-58;
    [SerializeField] private int offset;
    private enum Mode{Idle,Step,Live,Demo,Tap,End}
    private Mode mode,lastMode;
    private Chart chart;
    private Tracker tracker;
    private AudioSource music,fx;
    private readonly float[] input=new float[8192];
    private float[] stem;
    private int cursor,sr,grade;
    private float flash=-10,finish=-10,connectAt,lastBuf,approach,clock,hitTime=-10;
    private double start,dt;
    private float stepFinish;
    private int countIn;
    private bool waiting,reduced,options,available;
    private string status="",recent="",debugDir;
    private bool Timed=>mode==Mode.Demo||mode==Mode.Live||mode==Mode.Tap;
    private bool Online=>sr>0;
    private float Now=>Time.unscaledTime;
    private int Total=>chart.Notes.Length;
    private double TimeBase=>AudioSettings.dspTime;
    private void Awake(){
        Application.runInBackground=true;Application.targetFrameRate=90;QualitySettings.vSyncCount=1;
        chart=new Chart(riff.text);chart.Feedback=Feedback;
        music=gameObject.AddComponent<AudioSource>();fx=gameObject.AddComponent<AudioSource>();
        music.playOnAwake=fx.playOnAwake=false;music.volume=.56f;
        stem=new float[lead.samples];lead.LoadAudioData();if(!lead.GetData(stem,0))Debug.LogError("Lead unavailable");
        try{available=Apollo.SGAvailable()!=0;}catch(Exception ex){status="input.driver";Debug.LogException(ex);}
        if(!Application.isEditor&&Array.IndexOf(Environment.GetCommandLineArgs(),"-sakuraQA")<0){offset=PlayerPrefs.GetInt("InputMs",0);cents=PlayerPrefs.GetInt("Tolerance",cents);gate=PlayerPrefs.GetInt("Gate",gate);
        reduced=PlayerPrefs.GetInt("Reduced",0)!=0;}
        PrepareGuide();CreateParts();InitSongs();InitAudition();InitLanguages();InitFonts();sound.Open(gameObject);
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        string movie=Path.Combine(Application.streamingAssetsPath,"Live.mp4");
        if(showTake&&File.Exists(movie)){
            video=gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake=false;video.renderMode=VideoRenderMode.APIOnly;
            video.audioOutputMode=VideoAudioOutputMode.None;video.source=VideoSource.Url;
            video.url=new Uri(movie).AbsoluteUri;video.timeReference=VideoTimeReference.ExternalTime;
            video.errorReceived+=(v,msg)=>{showTake=false;Debug.LogWarning(msg);};
            video.Prepare();
        }
#endif
        Debug.Log("Sakura ready | targets "+Total+" | Input "+available+" | lead "+lead.frequency+" | "+lead.samples);
        var args=Environment.GetCommandLineArgs();
        int i=Array.IndexOf(args,"-sakuraQA");
        if(i>=0&&i+1<args.Length){debugDir=args[i+1];sound.Muted=music.mute=fx.mute=true;StartCoroutine(QA());}
    }
    bool mixChecked;
    IEnumerator LabTimeout(){
        yield return new WaitForSecondsRealtime(21);
        if(!mixChecked){Debug.LogError("QA timeout");Application.Quit(1);}
    }
    private IEnumerator QA(){
        yield return new WaitForSeconds(.6f);
        foreach(string cue in StageAudio.Cues){
            Preview(cue);
            float until=Now+.15f;
            while(!sound.Playing&&Now<until)yield return null;
            Debug.Log("Unity check "+cue+" playing="+sound.Playing);
            sound.Stop();
        }
        yield return CheckLanguages();
        StartCoroutine(LabTimeout());
        yield return CheckMix();
        mixChecked=true;
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"home.png"));
        yield return new WaitForSeconds(.25f);
        options=true;yield return new WaitForSeconds(.2f);
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"settings.png"));
        yield return new WaitForSeconds(.25f);
        Routes();
        Debug.Log("Route QA "+routes.Count);
        yield return new WaitForSeconds(.25f);
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"devices.png"));
        yield return new WaitForSeconds(.14f);
        routing=false;
        StartGuide();
        for(int t=0;t<8;t++)calibration.Add(.6*(4+t)+.032);
        reference=TimeBase-7.3;AdvanceGuide();
        yield return new WaitForSeconds(.16f);
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"recommend.png"));
        yield return new WaitForSeconds(.16f);
        Debug.Log("Calibration QA "+calibration.Stable+" "+calibration.Suggestion);
        CancelGuide();
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sakuraFrames")>=0){
            // Automated visual tests use a synthetic input, never the physical interface.
            mode=Mode.Step;options=false;tracker=new Tracker(48000);
            chart.Next=2;Play(0,chart.Notes[2].Midi);
            yield return new WaitForSeconds(.025f);
            ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"step-pin.png"));
            yield return new WaitForSeconds(.14f);
            ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"step-burst.png"));
            yield return new WaitForSeconds(.25f);
            Begin(Mode.Idle);mode=Mode.Live;countIn=4;
            start=TimeBase-chart.Notes[0].Take+.08;
            yield return new WaitUntil(()=>clock>chart.Notes[0].Take+.13);
            ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"pass.png"));
            yield return new WaitForSeconds(.12f);
            Debug.Log("No input | misses "+chart.Miss+" | new pins "+(rings[0].hold>0));
        }
        Begin(Mode.Demo);ReviewBegin("bloom");StartCoroutine(Timeout());
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sakuraFrames")>=0){
            string dir=Path.Combine(debugDir,"frames");Directory.CreateDirectory(dir);
            using(var log=new StreamWriter(Path.Combine(dir,"events.txt"))){
                while(clock<5.1f){
                    if(clock>1.12f){
                        var h=rings[(flowerIndex+rings.Length-1)%rings.Length];
                        string file=Time.frameCount.ToString("D6")+".png";
                        ScreenCapture.CaptureScreenshot(Path.Combine(dir,file));
                        log.WriteLine($"{file} {clock:F5} {chart.Next} {grade} {h.index} {Now-h.begin:F5} {h.hold:F5}");
                    }
                    yield return null;
                }
            }
        }
        yield return new WaitUntil(()=>clock>3.32f);
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"playing.png"));
        yield return new WaitUntil(()=>clock>6.65f);
        Debug.Log($"Mankai QA | visible {Blooming} | {mankai} | age {BloomAge:F2}");
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"fullbloom.png"));
        yield return new WaitUntil(()=>clock>8.09f);
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"encore.png"));
        yield return new WaitUntil(()=>clock>8.55f);
        Debug.Log("Video check "+video?.time+" vs "+clock);
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"combo.png"));
        yield return new WaitUntil(()=>clock>9f);
        if(RecordReview)yield return new WaitUntil(()=>clock>15.15f);
        labOpen=true;
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"lab-live.png"));
        yield return new WaitForSeconds(.25f);
        labOpen=false;
        yield return new WaitUntil(()=>clock>17.46f);
        bool filmBefore=showTake;
        showTake=false;
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"moon-bloom.png"));
        yield return new WaitForSeconds(.30f);
        reduced=true;
        yield return null;
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"soft-bloom.png"));
        Debug.Log("Mankai soft | visible "+Blooming);
        yield return new WaitForSeconds(.16f);
        reduced=false;showTake=filmBefore;
        yield return new WaitUntil(()=>mode==Mode.End);
        Debug.Log("DEMO END "+chart.Perfect+" "+chart.Good+" "+chart.Miss+" best="+chart.Best);
        yield return new WaitForSeconds(.65f);
        ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"end.png"));
        yield return new WaitForSeconds(.18f);
        for(int i=0;i<languages.Length;i++){
            language=i;
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,"end-"+i+".png"));
            yield return new WaitForSeconds(.16f);
        }
        language=0;
        yield return ExtraQA();
        Application.Quit();
    }
    private IEnumerator Timeout(){yield return new WaitForSecondsRealtime(68);Debug.LogError("QA timeout");Application.Quit(1);}
    public void StartReplay(){if(!waiting)Begin(Mode.Demo);}
    private void Connect(){
        EndTest();
        if(waiting)return;
        if(Online){StopInput();Begin(Mode.Idle);return;}
        if(mode==Mode.Demo||mode==Mode.Tap)Begin(Mode.Idle);
        available=Apollo.SGAvailable()!=0;
        if(!available){status=selectedKey==""?"input.absent":"cal.absent";return;}
        connectAt=Now;waiting=true;status="input.wait";Apollo.SGPermission(1);
    }
    private void CheckAccess(){
        int auth=Apollo.SGPermission(0);
        if(auth==0&&Now-connectAt<60)return;
        waiting=false;
        if(auth!=1){status="input.denied";return;}
        sr=Apollo.SGOpen();
        if(!Online){status="input.failed";statusCode=Apollo.SGError();return;}
        lastBuf=Now;Begin(Mode.Step);
    }
    private void StopInput(){
        if(Online)Apollo.SGClose();sr=0;waiting=false;
    }
    private void OnDestroy(){StopInput();sound.Dispose();if(routeName!=null)Destroy(routeName);if(ticks!=null)Destroy(ticks);}
    private void OnApplicationPause(bool paused){
        if(paused&&Application.isMobilePlatform&&chart!=null){StopInput();Begin(Mode.Idle);}
    }
    private void Begin(Mode m){
        if((m==Mode.Live||m==Mode.Step)&&!Online){status="input.required";return;}
        if(m==Mode.Demo)StopInput();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(monitor!=null)monitor.ClearHistory();
#endif
        CancelGuide();pen=0;style.Reset();awardTime=tapped=-5;ResetParts();EndTest();mix.Reset();frame=default;
        sound.Stop();Array.Clear(pool,0,pool.Length);Array.Clear(rings,0,rings.Length);
        if(video!=null&&video.isPrepared){video.Pause();video.externalReferenceTime=0;if(video.canSetTime)video.time=0;}
        music.Stop();fx.Stop();status=recent="";chart.Reset();clock=0;cursor=0;mode=m;grade=0;
        flash=hitTime=comboBlossom=-10;approach=0;options=false;
        if(m==Mode.Idle)return;
        lastMode=m;if(m!=Mode.Live)Preview("Confirm");
        tracker=new Tracker(m==Mode.Demo?lead.frequency:sr);
        tracker.Note=Play;
        if(ai&&Timed&&m!=Mode.Tap)tracker.Trace=(at,pitch)=>style.Trace(chart,at,pitch);
        countIn=0;
        if(Timed){
            music.clip=m==Mode.Live?track:replay;start=TimeBase+.22;music.PlayScheduled(start);if(!ai)BeginParts();
        }else start=TimeBase;
    }
    private void Play(double time,double pitch){
        if(mode==Mode.Idle||mode==Mode.End||chart.Next>=Total)return;
        if(options&&mode==Mode.Step){
            if(calibrating)calibration.Add(time+start+offset*.001-reference);
            return;
        }
        if(ai&&Timed&&Expression.Free(time)){style.FreeNotes++;TraceFree(time,pitch);return;}
        if(!chart.Play(time,pitch,mode==Mode.Step)&&mode==Mode.Step){
            recent=pitch<chart.Notes[chart.Next].Midi?"note.higher":"note.lower";hitTime=Now;
        }
    }
    private void Feedback(int j,int g,double delta){
        grade=g;dt=delta;flash=Now;recent="";if(mode==Mode.Step)approach=1;
        if(Timed)Charge(g);
        if(ai&&Timed&&mode!=Mode.Tap)style.Anchor(chart.Notes[j],g);
        if(g>0)Spawn(j,chart.Streak);
        double at=Timed?chart.Notes[j].Take+delta:TimeBase-start;
        PlayFrame(j,mix.Evaluate(chart.Notes,j,g,chart.Streak,delta,goodMs*.001,at,Timed),dynamicMix);
        if(mode==Mode.Step&&chart.Next==Total){
            if(g<0)EndSong();else stepFinish=Now+.28f;
        }
    }
    private void EndSong(){
        if(debugDir!=null&&playingParts)CheckParts();
        ResetParts();mode=Mode.End;finish=Now;
        if(chart.Perfect+chart.Good>=Total*.70f&&!sound.Play("Clear",resultGain))fx.PlayOneShot(clear,resultGain);
    }
    private void Update(){
        UpdateLab();AdvanceGuide();
        if(waiting)CheckAccess();
        if(mode==Mode.Step&&chart.Next==Total&&Now>=stepFinish)EndSong();
        approach=Mathf.Max(0,approach-Time.unscaledDeltaTime*7);
        chart.Cents=cents;chart.Window=goodMs*.001;chart.Exact=perfectMs*.001;
        if(Timed){clock=(float)(TimeBase-start);MixParts();}
        if(mode==Mode.Tap&&!menuOpen&&!options){
            if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.F)||Input.GetKeyDown(KeyCode.J))RhythmHit();
            if(Input.GetMouseButtonDown(0)){
                var a=Screen.safeArea;float k=Mathf.Min(a.width/1080f,a.height/1920f);
                float y=(a.center.y-Input.mousePosition.y)/k+960;
                if(y>1030&&y<1440)RhythmHit();
            }
        }
        if(Online){
            tracker.Gate=gate;
            for(int b=0;b<(Application.isMobilePlatform?64:12);b++){
                int n=Apollo.SGRead(input,input.Length,out double age);if(n<=0)break;
                lastBuf=Now;
                if(age<.35&&mode!=Mode.End)tracker.Feed(input,0,n,TimeBase-start-age-offset*.001,sr);
            }
            if(Now-lastBuf>1.5f){StopInput();Begin(Mode.Idle);status="input.lost";}
        }
        if(mode==Mode.Demo){
            if(!ai&&video!=null&&showTake&&video.isPrepared&&clock>=0){
                video.externalReferenceTime=clock;
                if(!video.isPlaying&&clock<track.length-.1f)video.Play();
            }
            int end=Mathf.Clamp((int)(clock*lead.frequency),0,stem.Length);
            if(end>cursor){tracker.Feed(stem,cursor,end-cursor,(double)cursor/lead.frequency,lead.frequency);cursor=end;}
        }
        if(Timed){
            if((mode==Mode.Live||mode==Mode.Tap)&&countIn<4&&clock>=countIn*Beat){
                if(!sound.Play(countIn==0?"Accent":"Count",clickGain))fx.PlayOneShot(click,countIn==0?.65f:.45f);countIn++;
            }
            chart.Expire(clock-(mode==Mode.Live?Math.Max(0,offset)*.001:0));
            if(clock>track.length+.14f){chart.Expire(99);EndSong();}
        }
    }
}
}
