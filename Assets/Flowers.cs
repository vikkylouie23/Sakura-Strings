// SPDX-License-Identifier: GPL-3.0-only
using System;
using UnityEngine;
namespace Sakura {
public partial class Stage {
    [Header("Full Bloom | 154 BPM")]
    public bool orchestra=true,silkOn=true,petalOn=true;
    [Range(-24,4.5f)]public float silkDb=2.5f,petalDb=4f;
    readonly FlowerScore flower=new FlowerScore();
    readonly AudioSource[] parts=new AudioSource[2];
    readonly StemFader[] gates=new StemFader[2];
    int lastShown;
    bool playingParts;
    void CreateParts(){
        for(int i=0;i<2;i++){
            string id=i==0?"Silk":"Petal";
            var go=new GameObject(id);go.transform.SetParent(transform,false);
            var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;
            s.clip=Resources.Load<AudioClip>(id);
            if(s.clip==null||s.clip.frequency!=track.frequency||s.clip.samples!=track.samples)
                throw new InvalidOperationException("Check alignment "+id);
            s.clip.LoadAudioData();
            parts[i]=s;gates[i]=go.AddComponent<StemFader>();gates[i].Prepare(i==1);
        }
    }
    void ResetParts(){
        playingParts=false;lastShown=0;flower.Clear();
        for(int i=0;i<2;i++){parts[i].Stop();gates[i].Prepare(i==1);}
    }
    void BeginParts(){
        playingParts=true;
        for(int i=0;i<2;i++){
            gates[i].Silent=debugDir!=null||solo;
            parts[i].volume=0;parts[i].PlayScheduled(start);
        }
    }
    void Charge(int grade){
        if(!playingParts||!flower.Note(grade,clock))return;
        gates[0].Open(start+flower.Entry,start+flower.Exit);
        gates[1].Open(start+flower.Entry+FlowerScore.Bar,start+flower.Exit);
        Debug.Log($"Full Bloom {flower.Triggers} in {flower.Entry:F5} pluck {flower.Entry+FlowerScore.Bar:F5} out {flower.Exit:F5}");
    }
    void MixParts(){
        if(!playingParts)return;
        flower.Advance(clock);
        for(int i=0;i<2;i++){
            bool on=orchestra&&(i==0?silkOn:petalOn);
            float target=on?music.volume*Mathf.Pow(10,(i==0?silkDb:petalDb)/20):0;
            parts[i].volume=Mathf.MoveTowards(parts[i].volume,target,Time.unscaledDeltaTime*6);
            gates[i].Silent=debugDir!=null||solo;
        }
        if(flower.Active(clock)&&flower.Triggers!=lastShown){
            lastShown=flower.Triggers;
            if(debugDir!=null)Debug.Log(FormattableString.Invariant($"Music gain {silkDb:F2} {petalDb:F2} levels {parts[0].volume:F5} {parts[1].volume:F5}"));
            if(debugDir!=null)Debug.Log("Bloom sync samples "+(parts[0].timeSamples-music.timeSamples)+" / "+(parts[1].timeSamples-music.timeSamples));
        }
    }
    void CheckParts(){
        Debug.Log($"Bloom QA count={flower.Triggers} peaks={gates[0].Peak:F5}/{gates[1].Peak:F5}");
    }
    void FlowerMeter(){
        if(!playingParts||!orchestra){Art("bud",540,990,.39f);return;}
        bool active=flower.Active(clock);
        if(!flower.Armed&&clock>14*FlowerScore.Bar-.1){Art("bud",540,990,.39f);return;}
        float fill=active?(float)((flower.Exit-clock)/(flower.Exit-flower.Entry)):flower.Units/(float)FlowerScore.Required;
        Block(373,1008,334,3,Alpha(Milk,.26f));Block(373,1008,334*fill,3,active?Gold:Rose);
        if(Blooming&&BloomAge<1.36f&&WithFilm){
            for(int i=-2;i<=2;i++)Art("bud",540+53*i,984,.33f+.10f*Mathf.Cos(BloomAge*12-i),.95f);
        }else if(flower.Armed){
            Label(active?"FULL  BLOOM":"READY",540,982,29,active?Gold:Milk,2);
            for(int d=-1;d<=1;d+=2)Art("bud",540+d*149,983,.39f);
        }else for(int j=0;j<5;j++){
            float x=540+64*(j-2);
            bool lit=fill*5>=j+1;
            Art(lit?"bud":"unlit",x,980,lit?.41f:.36f);
        }
    }
}
}
