// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace Sakura {
public partial class Stage {
    struct Route {public string key,name;public int channels;}
    readonly List<Route> routes=new List<Route>();
    readonly Calibration calibration=new Calibration();
    int selectedRoute,selectedInput,deviceIndex,channel;
    string selectedKey="";
    bool routing;
    bool calibrating,finished;
    double reference;
    AudioClip ticks;
    AudioSource guide;
    Texture2D routeName;string renderedName;
    void PrepareGuide(){
        guide=gameObject.AddComponent<AudioSource>();guide.playOnAwake=false;
        const int rate=48000;
        float[] pcm=new float[345600];
        for(int beat=0;beat<12;beat++)for(int i=0;i<3300;i++){
            float t=i/(float)rate;
            pcm[beat*28800+i]=.16f*Mathf.Min(1,t*2400)*Mathf.Sin(t*2*Mathf.PI*(beat%4==0?1568:1046.5f))*Mathf.Exp(-t*110);
        }
        ticks=AudioClip.Create("100 BPM | 4 + 8",pcm.Length,1,rate,false);ticks.SetData(pcm,0);guide.clip=ticks;
    }
    void StartGuide(){
        calibration.Reset();calibrating=true;finished=false;
        guide.Stop();reference=TimeBase+.25;guide.mute=debugDir!=null;guide.PlayScheduled(reference);
    }
    void CancelGuide(){
        if(guide!=null)guide.Stop();
        calibrating=finished=routing=false;
    }
    void AdvanceGuide(){
        if(calibrating&&TimeBase>=reference+Calibration.Finish){
            calibration.Compute();finished=true;calibrating=false;
        }
    }
    void Routes(){
#if SAKURA_COREAUDIO && (UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX)
        if(Online||waiting||Timed)return;
        routes.Clear();
        routes.Add(new Route{key="",name="Apollo  /  MIC 1",channels=1});
        var bytes=new byte[65536];
        if(Apollo.SGRoutes(bytes,bytes.Length)!=0){
            foreach(var line in Encoding.UTF8.GetString(bytes).TrimEnd('\0').Split('\n')){
                var v=line.Split('\t');
                if(v.Length!=3||!int.TryParse(v[2],out int n)||n<1)continue;
                string label=Encoding.UTF8.GetString(Convert.FromBase64String(v[1]));
                if(label=="Universal Audio Thunderbolt"){routes[0]=new Route{key="",name=label,channels=n};continue;}
                routes.Add(new Route{key=v[0],name=label,channels=n});
            }
        }
        selectedRoute=routes.FindIndex(r=>r.key==selectedKey);
        deviceIndex=Math.Max(0,selectedRoute);channel=selectedRoute<0?0:Math.Min(selectedInput,routes[deviceIndex].channels-1);
        routing=true;
#endif
    }
    void DevicePanel(){
#if SAKURA_COREAUDIO && (UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX)
        if(!routing||routes.Count==0)return;
        Label(T("cal.route"),540,432,55,Gold);
        Art("bud",540,578,.72f);
        if(Btn("<",95,741,112,false,true,44,112)){deviceIndex=(deviceIndex+routes.Count-1)%routes.Count;channel=0;}
        if(Btn(">",873,741,112,false,true,44,112)){deviceIndex=(deviceIndex+1)%routes.Count;channel=0;}
        var route=routes[deviceIndex];
        if(renderedName!=route.name){
            if(routeName==null)routeName=new Texture2D(1280,200,TextureFormat.RGBA32,false);
            var pixels=new byte[1280*200*4];
            if(Apollo.SGLabel(route.name,pixels,pixels.Length)!=0){
                routeName.LoadRawTextureData(pixels);routeName.Apply();renderedName=route.name;
            }
        }
        if(renderedName==route.name)Image(routeName,540,795,640,100,Milk);
        else Label(route.name,540,795,Fit(route.name,36,616),Milk);
        Label((deviceIndex+1)+"   /   "+routes.Count,540,918,30,Soft,2);
        channel=Adjust("CH",1080,channel+1,1,1,route.channels,"")-1;
        Label(T("cal.scope"),540,1270,Fit(T("cal.scope"),34,936),Gold);
        if(Btn(T("play.back"),87,1500,430,false,true,38))routing=false;
        if(Btn(T("cal.apply"),563,1500,430,true,true,38)){
            if(Apollo.SGSelect(route.key,channel)!=0){
                selectedKey=route.key;selectedInput=channel;available=Apollo.SGAvailable()!=0;status=available?"":"cal.absent";
            }
            routing=false;
        }
#endif
    }
    void DrawGuide(){
        float t=(float)(TimeBase-reference);
        int pulse=Mathf.FloorToInt(t/.6f);
        Label(T("cal.run"),540,448,55,Gold);
        string label=T(finished?(calibration.Stable?"cal.result":"cal.fail"):pulse<4?"cal.wait":"cal.play");
        Label(label,540,625,Fit(label,44,940),Milk);
        float size=reduced||finished||pulse<0?1:1+.2f*Mathf.Exp(-13*(t-.6f*pulse));
        Art("crest",540,900,1.4f*size,.82f);
        string value=finished?(calibration.Stable?calibration.Suggestion+" ms":"—"):pulse<0?"—":pulse<4?(4-pulse).ToString():(1+Math.Min(7,pulse-4)).ToString();
        Label(value,540,900,Fit(value,108,315),Milk,2);
        Label(calibration.Count+"  /  8",540,1170,40,Mint,2);
        Label(T("cal.desc"),540,1328,Fit(T("cal.desc"),34,950),Soft);
        if(Btn(T("play.back"),80,1540,280))CancelGuide();
        if(finished){
            if(Btn(T("play.restart"),395,1540,290,false,true,32))StartGuide();
            if(Btn(T("cal.apply"),720,1540,280,true,calibration.Stable,32)){offset=calibration.Suggestion;CancelGuide();}
        }
    }
    void InputOptions(){
#if SAKURA_COREAUDIO && (UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX)
        if(Btn(T("cal.route"),90,1338,426,false,!Online&&!Timed&&!waiting,34,99))Routes();
#endif
        if(Btn(T("cal.run"),564,1338,426,false,Online&&mode==Mode.Step,34,99))StartGuide();
    }
}
}
