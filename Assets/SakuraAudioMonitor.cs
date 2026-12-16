// SPDX-License-Identifier: GPL-3.0-only
using System;
using UnityEngine;

namespace Sakura {
    // No audio capture or separate input path. This component observes the game's own detector.
    [DisallowMultipleComponent,RequireComponent(typeof(Stage))]
    [AddComponentMenu("Sakura/Audio Monitor")]
    public sealed class SakuraAudioMonitor : MonoBehaviour {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public const int HistorySize=64;
        [Flags] public enum Layer { Hit=1, Ten=2, Edge=4, Bell=8, Air=16 }
        public struct Strike {
            public int serial, note, midi;
            public double at;
            public HitMix.Frame mix;
            public Layer eligible, enabled, sent;
            public bool dynamic, audition;
        }
        public struct Mix {
            public bool dynamic,hit,ten,edge,bell,air,solo,orchestra,silk,petal;
        }
        public struct Signal {
            public string song,source,mode,device,phase,style;
            public bool audioReady,signal,hasPitch,ai,timed,testing,full,armed,playingParts,solo;
            public int players,rate,tolerance,offset,nextMidi,targets,progress,gate,sampleRate,awards,freeNotes,combo;
            public float inputDb,pitch,hz,quality,cents,clock,duration,charge,remaining,silk,pluck;
            public HitMix.Frame latest;
        }
        [NonSerialized] private Stage stage;
        private readonly Strike[] history=new Strike[HistorySize];
        private int count;
        public int Count=>Math.Min(count,HistorySize);
        public int Total=>count;
        public int Session{get;private set;}
        public Stage Owner=>stage;
        public bool Connected=>isActiveAndEnabled&&stage!=null&&stage.MonitorRunning;
        public Mix Settings=>Connected?stage.MonitorMix:default;
        public Signal Read()=>Connected?stage.MonitorSignal():default;
        public bool Apply(Mix next){
            if(!Connected||stage.MonitorTesting)return false;
            stage.MonitorMix=next;
            return true;
        }
        public bool ResetMix()=>Apply(initial);
        public Strike Last(int back=0)=>back>=0&&back<Count?history[(count-1-back)%HistorySize]:default;
        private Mix initial;
        private bool touched;
        private void OnEnable(){
            if(!Application.isPlaying)return;
            stage=GetComponent<Stage>();
            initial=stage.MonitorMix;
            stage.monitor=this;
            ClearHistory();touched=false;
        }
        private void OnDisable(){
            if(stage!=null&&stage.monitor==this){
                stage.monitor=null;
                if(touched&&stage.MonitorRunning)stage.MonitorMix=initial;
            }
            stage=null;
        }
        internal void MarkEdit(){touched=true;}
        internal void ClearHistory(){count=0;Session++;}
        internal void Push(Strike strike){
            strike.serial=count+1;
            history[count%HistorySize]=strike;
            count++;
        }
#endif
    }
}
