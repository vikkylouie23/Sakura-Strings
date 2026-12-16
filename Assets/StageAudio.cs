// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakura {
    /// Open build. The 12 slots mirror the layering policy of the studio setup.
    public sealed class StageAudio : IDisposable {
        public static readonly string[] Cues={"Perfect","Good","Miss","Combo10","Count","Accent","Step","Confirm","Clear","Edge","Bloom","Air"};
        readonly AudioSource[] voices=new AudioSource[12];
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        int index,lastIndex,ornament;
        public bool Ready {get;private set;}
        public bool Muted;
        public int Active {
            get {int n=0;foreach(var v in voices)if(v&&v.isPlaying)n++;return n;}
        }
        public bool Playing=>Ready&&voices[lastIndex].isPlaying;
        public void Open(GameObject stage){
            for(int i=0;i<voices.Length;i++){
                var source=stage.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=0;
                voices[i]=source;
            }
            int[] midi={86,81,38,93,74,86,81,74,86,98,93,81};
            for(int i=0;i<Cues.Length;i++){
                string cue=Cues[i];
                if(cue=="Clear"){clips.Add(cue,stage.GetComponent<Stage>().clear);continue;}
                const int rate=24000;
                float time=cue=="Edge"?.042f:cue=="Air"?.42f:cue=="Bloom"?.25f:cue=="Combo10"?.32f:.112f;
                float hz=440*Mathf.Pow(2,(midi[i]-69)/12f);
                var pcm=new float[Mathf.RoundToInt(time*rate)];
                for(int j=0;j<pcm.Length;j++){
                    float t=(float)j/rate,phase=2*Mathf.PI*hz*t;
                    float a=Mathf.Min(1,t*(cue=="Air"?35:1200))*Mathf.Exp(-6*t/time);
                    float tone=Mathf.Sin(phase)+.32f*Mathf.Sin(phase*2.01f);
                    if(cue=="Air")tone=Mathf.Sin(phase*1.5f)+.5f*Mathf.Sin(phase*2);
                    if(cue=="Edge")tone=Mathf.Sin(phase*(1.55f-10*t));
                    if(cue=="Miss")tone=Mathf.Sin(phase*(1.22f-3*t));
                    if(cue=="Combo10")tone+=.7f*Mathf.Sin(phase*1.3333f);
                    pcm[j]=a*tone*.28f;
                }
                var clip=AudioClip.Create(cue,pcm.Length,1,rate,false);
                clip.SetData(pcm,0);
                clips.Add(cue,clip);
            }
            Ready=true;
        }
        public bool Play(string cue,float gain,float combo=0,float precision=1,float density=0){
            if(!Ready||!clips.TryGetValue(cue,out var clip)||!clip)return false;
            if(cue=="Clear")lastIndex=11;
            else if(cue=="Bloom"||cue=="Edge"||cue=="Air"){
                int tries=5;
                do{
                    lastIndex=6+ornament++%5;
                    if(!voices[lastIndex].isPlaying)break;
                    if(--tries==0)return false;
                }while(true);
            }else lastIndex=index++%6;
            if(cue=="Bloom")gain*=Mathf.Lerp(.55f,1.25f,combo);
            if(cue=="Air")gain*=Mathf.Lerp(1,.45f,density);
            if(cue=="Edge")gain*=Mathf.Lerp(.35f,1,precision);
            var p=voices[lastIndex];
            p.Stop();
            p.clip=clip;
            p.volume=Muted?0:Mathf.Clamp01(gain);
            p.Play();
            return true;
        }
        public void Stop(){foreach(var v in voices)if(v)v.Stop();}
        public void Dispose(){
            Ready=false;
            Stop();
            foreach(var pair in clips)if(pair.Key!="Clear")UnityEngine.Object.Destroy(pair.Value);
            clips.Clear();
        }
    }
}
