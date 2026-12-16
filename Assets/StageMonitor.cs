// SPDX-License-Identifier: GPL-3.0-only
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using MonitorMixState=Sakura.SakuraAudioMonitor.Mix;
using Layer=Sakura.SakuraAudioMonitor.Layer;
namespace Sakura {
public partial class Stage {
    [System.NonSerialized] internal SakuraAudioMonitor monitor;
    private bool muteHits,muteTens;
    internal bool MonitorRunning=>chart!=null&&music!=null;
    internal bool MonitorTesting=>Testing;
    internal MonitorMixState MonitorMix {
        get=>new MonitorMixState{dynamic=dynamicMix,hit=!muteHits,ten=!muteTens,edge=edgeOn,bell=bloomOn,air=airOn,solo=solo,orchestra=orchestra,silk=silkOn,petal=petalOn};
        set {
            if(monitor!=null)monitor.MarkEdit();
            dynamicMix=value.dynamic;muteHits=!value.hit;muteTens=!value.ten;
            edgeOn=value.edge;bloomOn=value.bell;airOn=value.air;
            orchestra=value.orchestra;silkOn=value.silk;petalOn=value.petal;
            if(solo!=value.solo)Solo(value.solo);
        }
    }
    internal void RecordMix(int note,HitMix.Frame f,bool dyn,int sent){
        if(monitor==null)return;
        bool ten=f.Grade>0&&f.Count>0&&f.Count%10==0;
        Layer eligible=Layer.Hit|(ten?Layer.Ten:0)|(f.Edge?Layer.Edge:0)|(f.Bloom?Layer.Bell:0)|(f.Air?Layer.Air:0);
        Layer enabled=(muteHits?0:Layer.Hit)|(muteTens?0:Layer.Ten)|
             (dyn&&edgeOn?Layer.Edge:0)|(dyn&&bloomOn?Layer.Bell:0)|(dyn&&airOn?Layer.Air:0);
        var n=(Testing?mainChart:chart).Notes[note];
        monitor.Push(new SakuraAudioMonitor.Strike{note=note+1,midi=n.Midi,at=Testing?TimeBase-testStart:Timed?clock:TimeBase-start,
            mix=f,eligible=eligible,enabled=enabled,sent=(Layer)sent,dynamic=dyn,audition=Testing});
    }
    private double nextPlayerPoll;
    private int monitorPlayers;
    internal SakuraAudioMonitor.Signal MonitorSignal(){
        if(Time.realtimeSinceStartupAsDouble>=nextPlayerPoll){
            monitorPlayers=sound.Active;
            nextPlayerPoll=Time.realtimeSinceStartupAsDouble+.045;
        }
        bool test=Testing,demo=mode==Mode.Demo;
        bool inputLive=tracker!=null&&(demo||Online&&mode!=Mode.End)&&!test;
        bool voiced=inputLive&&tracker.Hz>0&&tracker.Level>(demo?tracker.Gate:gate)&&tracker.Quality>.62;
        bool full=playingParts&&flower.Active(clock);
        bool armed=playingParts&&flower.Armed&&!full;
        float length=track.length;
        string cue=test?(pass==0?"A  原版":"B  动态"):calibrating?"跟拍校准":mode==Mode.Tap?"节奏试玩":demo?"示范回放":
            mode==Mode.Step?"逐音练习":mode==Mode.Live?"节奏挑战":mode==Mode.End?"结算":"待机";
        string phase=test?"判定试听":ai?(InFree?"自由乐句":"旋律"):full?"満開":armed?"蓄满待入拍":playingParts?"蓄力":"待机";
        if(!orchestra&&playingParts)phase="编曲已关";
        return new SakuraAudioMonitor.Signal{
            song=test?"Petal Rush":ai?"Moonrise":"Petal Rush",ai=!test&&ai,mode=cue,source=test?"A/B":demo?"回放轨":mode==Mode.Tap?"敲击":Online?"DI 输入":"未连接",
            device=Online?DeviceName:demo?"Demo stem":"",sampleRate=demo?lead.frequency:sr,signal=inputLive,hasPitch=voiced,
            inputDb=inputLive?(float)tracker.Level:-96,hz=voiced?(float)tracker.Hz:0,pitch=voiced?(float)tracker.Pitch:0,
            cents=voiced?(float)tracker.Cents:0,quality=voiced?Mathf.Clamp01((float)tracker.Quality):0,
            offset=offset,tolerance=cents,gate=demo?(int)tracker.Gate:gate,targets=test?take.Length:Total,progress=test?eventIndex:chart.Next,
            nextMidi=!test&&!InFree&&chart.Next<Total?chart.Notes[chart.Next].Midi:0,
            audioReady=sound.Ready,players=monitorPlayers,latest=frame,combo=test?frame.Count:chart.Streak,rate=frame.Rate,
            timed=Timed,testing=test,clock=test?(float)(TimeBase-testStart):mode==Mode.End?length:clock,duration=test?(float)PassLength:length,
            phase=phase,full=full,armed=armed,playingParts=playingParts,solo=solo,
            charge=playingParts?Mathf.Clamp01(flower.Units/(float)FlowerScore.Required):0,
            remaining=full?(float)flower.Exit-clock:armed?(float)flower.Entry-clock:0,
            silk=PartSignal(0),pluck=PartSignal(1),style=Now-awardTime<.85f?award:"",awards=style.Honors,freeNotes=style.FreeNotes
        };
    }
    private float PartSignal(int i){
        if(!playingParts||solo||!orchestra||!flower.Active(clock)||parts[i].volume<=0)return 0;
        return gates[i].BlockPeak;
    }
}
}
#endif
