// SPDX-License-Identifier: GPL-3.0-only
using UnityEditor;
using UnityEngine;
using Sakura;
using Monitor=Sakura.SakuraAudioMonitor;
using Layer=Sakura.SakuraAudioMonitor.Layer;

[CustomEditor(typeof(Monitor))]
public sealed class AudioMonitorEditor:Editor {
    readonly SakuraMonitorPanel panel=new SakuraMonitorPanel();
    double refresh;
    public override bool RequiresConstantRepaint(){
        if(!Application.isPlaying||EditorApplication.timeSinceStartup<refresh)return false;
        refresh=EditorApplication.timeSinceStartup+.06;
        return true;
    }
    public override void OnInspectorGUI(){
        if(GUILayout.Button("音频开发者模式    /    打开独立窗口",GUILayout.Height(26)))
            SakuraAudioWindow.Open();
        panel.Draw((Monitor)target,true);
    }
}

internal sealed class SakuraMonitorPanel {
    static Color RGB(int n)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
    static readonly Color bg=RGB(0x191620),panel=RGB(0x25212F),slot=RGB(0x393243),
        gold=RGB(0xffd294),pink=RGB(0xff9eb6),mint=RGB(0x81ebd5),sub=RGB(0xbfb6cb),white=RGB(0xfff6ed),
        muted=RGB(0x88728f),red=RGB(0xff634d);
    static readonly string[] names={"判定","十连","Edge","Bloom","Air"};
    static readonly Color[] tones={white,gold,mint,pink,RGB(0xb8abff)};
    static readonly string[] keys={"C","C#","D","D#","E","F","F#","G","G#","A","A#","B"};
    static string Note(int n)=>n>0?keys[n%12]+(n/12-1):"—";
    static string Db(float peak)=>peak<.0001f?"—":(20*Mathf.Log10(peak)).ToString("0.0");
    static string Grade(Monitor.Strike s)=>s.mix.Grade<0?"MISS":!s.mix.Timed?"STEP":s.mix.Grade==2?"PERFECT":"GOOD";
    static string Delta(Monitor.Strike s)=>s.mix.Grade<0||!s.mix.Timed?"":(1000*s.mix.Offset).ToString("+0;-0;0")+" ms";
    readonly Monitor.Strike[] drawn=new Monitor.Strike[32];
    Monitor.Strike held;
    int session,owner;
    float w;
    GUIStyle font;
    static void Box(float x,float y,float width,float h,Color c){
        if(Event.current.type==EventType.Repaint&&width>0)EditorGUI.DrawRect(new Rect(x,y,width,h),c);
    }
    void Text(float x,float y,float width,string str,Color color,int size=12,int align=0,bool bold=false){
        if(Event.current.type!=EventType.Repaint)return;
        if(font==null)font=new GUIStyle(GUIStyle.none){clipping=TextClipping.Clip,wordWrap=false};
        font.fontSize=size;font.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        font.normal.textColor=color;
        font.alignment=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleRight:TextAnchor.MiddleCenter;
        GUI.Label(new Rect(x,y,width,22),str,font);
    }
    bool Key(float x,float y,float width,string caption,bool on,Color tone,bool enabled=true){
        var r=new Rect(x,y,width,26);
        bool hover=enabled&&r.Contains(Event.current.mousePosition);
        Box(x,y,width,26,!enabled?panel:on?Color.Lerp(slot,tone,.24f):hover?RGB(0x514255):slot);
        Box(x,y+24,width,2,enabled&&on?tone:panel);
        Text(x,y+1,width,caption,!enabled?muted:on?tone:sub,12,2,on);
        if(!enabled)return false;
        EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void Meter(float x,float y,float width,float val,Color tone){
        Box(x,y,width,4,slot);
        Box(x,y,width*Mathf.Clamp01(val),4,tone);
    }
    void Stat(float x,float width,string name,string value,float amount,Color c){
        Text(x,149,width,name,sub,11);
        Text(x,168,width*.62f,value,c,15,0,true);
        Text(x+width*.6f,168,width*.4f,amount.ToString("0.00"),sub,11,1);
        Meter(x,194,width,amount,c);
    }
    void Stem(float x,float width,string title,float peak,bool on){
        Text(x,363,width,title,on?white:muted,12);
        Text(x+width-76,363,76,on?Db(peak)+" dBFS":"OFF",on?gold:muted,11,1);
        Meter(x,388,width,peak<.0001f?0:1+Mathf.Log10(peak)/3,gold);
    }
    public void Draw(Monitor m,bool compact){
        bool live=m&&m.Connected;
        Rect r=GUILayoutUtility.GetRect(100,live?(compact?408:699):102,GUILayout.ExpandWidth(true));
        if(Event.current.type==EventType.Layout||r.width<15)return;
        w=r.width-28;
        GUI.BeginGroup(r);
        try{
            Box(0,0,r.width,r.height,bg);
            Box(0,0,r.width,2,pink);
            if(w<284){Text(12,10,w,"请拉宽面板或打开独立窗口",pink);return;}
            if(!live){
                held=default;
                Text(14,9,w,"SAKURA   /   AUDIO  DIRECTOR",pink,13,0,true);
                Text(14,33,w,!m?"打开 Sakura 场景，选择 Sakura 对象":!m.isActiveAndEnabled?"请启用 Sakura Audio Monitor":Application.isPlaying?"等待舞台初始化…":"进入 Play 模式，或直接选择一段演示",sub);
                Preview(63,m&&m.isActiveAndEnabled&&!Application.isPlaying);
                return;
            }
            if(owner!=m.GetInstanceID()||session!=m.Session){
                owner=m.GetInstanceID();session=m.Session;held=default;
                System.Array.Clear(drawn,0,drawn.Length);
            }
            var s=m.Read();
            Text(14,9,w-122,"桜弦    /    "+s.song+"    ·    "+s.mode,white,14,0,true);
            Text(14+w-122,9,122,s.audioReady?$"Unity    {s.players:00} / 12":"Unity   OFFLINE",s.audioReady?mint:red,12,1,true);
            Text(14,33,w*.56f,$"{Mathf.Max(0,s.clock):0.00} s    /    {s.duration:0.00} s",sub);
            Text(14,33,w,$"{s.progress} / {s.targets}    ·    {s.combo}  COMBO",gold,12,1);
            Meter(14,58,w,s.clock/Mathf.Max(s.duration,.01f),pink);
            Box(8,72,w+12,68,panel);
            string info=s.signal?$"{s.source}   {s.sampleRate/1000f:0.#} kHz    {s.device}":s.source;
            Text(16,75,w-(w>400?186:95),info,sub,11);
            if(s.signal&&w>400)Text(14,75,w-102,$"Gate {s.gate} dB",sub,11,1);
            Text(14,75,w-2,s.signal?$"{s.inputDb:0.0} dBFS":"—",mint,12,1);
            Text(16,98,w-103,s.hasPitch?$"{Note(Mathf.RoundToInt(s.pitch))}     {s.hz:0.0} Hz    {s.cents:+0;-0;0} ct":"—     Hz",white,14,0,true);
            Text(14,98,w-2,"目标    "+Note(s.nextMidi),pink,13,1,true);
            Meter(16,127,w-4,s.signal?(s.inputDb+72)/72:0,mint);
            if(s.signal)Box(16+(w-4)*Mathf.Clamp01((s.gate+72)/72f),124,1,10,gold);
            float a=(w-24)/3;
            var last=m.Last();
            Stat(14,a,"COMBO  /  Bloom",s.latest.Count.ToString(),s.latest.Combo,pink);
            Stat(26+a,a,"PRECISION  /  Edge",last.serial>0&&s.latest.Grade!=0?Delta(last):"—",s.latest.Precision,mint);
            Stat(38+2*a,a,"DENSITY  /  Air",s.rate+" n/s",s.latest.Density,tones[4]);
            Controls(m,s);
            if(!compact){
                History(m);
                Preview(659,!s.testing&&m.Owner.CanPreviewBranch);
            }
        }finally{GUI.EndGroup();}
    }
    void Preview(float y,bool allow){
        float half=(w-6)/2;
        if(Key(14,y,half,"Petal Rush   /   満開",false,gold,allow))EditorApplication.delayCall+=()=>{BranchEditor.PlayBloom();SakuraAudioWindow.RaiseFloating();};
        if(Key(20+half,y,half,"Moonrise   /   自由乐句",false,pink,allow))EditorApplication.delayCall+=()=>{BranchEditor.PlayBranch();SakuraAudioWindow.RaiseFloating();};
    }
    void Controls(Monitor m,Monitor.Signal s){
        var mix=m.Settings;
        bool can=!s.testing;
        var before=Event.current.type;
        bool dyn=can?mix.dynamic:s.mode.StartsWith("B");
        float p=(w+5)/4;
        if(Key(14,213,p-5,"A  基础",!dyn,gold,can))mix.dynamic=false;
        if(Key(14+p,213,p-5,"B  动态",dyn,mint,can))mix.dynamic=true;
        if(Key(14+p*2,213,p-5,"只听音效",mix.solo,pink,can))mix.solo=!mix.solo;
        if(Key(14+p*3,213,p-5,"还原",false,sub,can)){m.ResetMix();return;}
        float q=(w+5)/5;
        if(Key(14,246,q-5,names[0],mix.hit,tones[0],can))mix.hit=!mix.hit;
        if(Key(14+q,246,q-5,names[1],mix.ten,tones[1],can))mix.ten=!mix.ten;
        if(Key(14+q*2,246,q-5,names[2],mix.edge,mint,can&&dyn))mix.edge=!mix.edge;
        if(Key(14+q*3,246,q-5,names[3],mix.bell,pink,can&&dyn))mix.bell=!mix.bell;
        if(Key(14+q*4,246,q-5,names[4],mix.air,tones[4],can&&dyn))mix.air=!mix.air;
        Box(8,285,w+12,117,panel);
        if(s.ai){
            Text(16,293,w,"EXPRESSION    /    "+s.phase,gold,13,0,true);
            Text(16,325,w,$"自由音   {s.freeNotes}       STYLE   +{s.awards}",mint,16,0,true);
            Text(16,362,w,s.style,white);
        }else{
            Text(16,291,w,"FULL BLOOM    /    "+s.phase,gold,12,0,true);
            Text(14,291,w-2,s.remaining>0?$"{s.remaining:0.00} s":s.charge.ToString("0%"),gold,12,1);
            Meter(16,317,w-4,s.charge,gold);
            float t=(w+5)/3;
            if(Key(14,330,t-5,"満開编曲",mix.orchestra,gold,can))mix.orchestra=!mix.orchestra;
            if(Key(14+t,330,t-5,"Silk  弦乐",mix.silk,pink,can&&mix.orchestra))mix.silk=!mix.silk;
            if(Key(14+2*t,330,t-5,"Petal  拨弦",mix.petal,mint,can&&mix.orchestra))mix.petal=!mix.petal;
            Stem(16,(w-20)/2,"Silk",s.silk,mix.orchestra&&mix.silk&&!mix.solo);
            Stem(24+w/2,(w-20)/2,"Petal",s.pluck,mix.orchestra&&mix.petal&&!mix.solo);
        }
        if(before==EventType.MouseUp&&Event.current.type==EventType.Used&&can)m.Apply(mix);
    }
    static Color State(Monitor.Strike e,int row){
        var mask=(Layer)(1<<row);
        if((e.sent&mask)!=0)return tones[row];
        if((e.eligible&mask)==0)return slot;
        return (e.enabled&mask)==0?muted:red;
    }
    static string Explain(Monitor.Strike e,Layer bit){
        if((e.sent&bit)!=0)return "已提交";
        if((e.eligible&bit)!=0){
            if((e.enabled&bit)!=0)return "未提交";
            return !e.dynamic?"A 基础":"手动关";
        }
        var f=e.mix;
        if(f.Grade<0)return "Miss";
        if(bit==Layer.Edge)return f.Timed?"精度低":"逐音";
        if(f.Count<10)return "未到十连";
        if(bit==Layer.Bell)return f.Count%10==0?"让给十连":"冷却中";
        return f.Gap<.146?"间隔过短":"冷却中";
    }
    void History(Monitor m){
        Text(14,411,w-90,"CUE  TRACE    /    逐音记录",white,13,0,true);
        if(Key(14+w-80,410,80,held.serial>0?"回到实时":"实时",held.serial==0,mint))held=default;
        int n=Mathf.Clamp((int)((w-54)/10),12,drawn.Length);
        float cell=(w-54)/n;
        for(int j=0;j<5;j++)Text(14,437+j*15,53,names[j],tones[j],11);
        for(int i=0;i<n;i++){
            // Hit test against what was actually displayed, even as the ring advances.
            if(Event.current.type==EventType.Repaint)drawn[i]=m.Last(n-i-1);
            var e=drawn[i];
            float x=68+i*cell;
            Rect r=new Rect(x,439,cell,77);
            bool over=r.Contains(Event.current.mousePosition);
            if(e.serial>0){
                EditorGUIUtility.AddCursorRect(r,MouseCursor.Link);
                if(over&&Event.current.type==EventType.MouseDown&&Event.current.button==0){
                    held=e;Event.current.Use();
                }
                if(over||held.serial==e.serial)Box(x,439,cell,78,over?muted:gold);
            }
            for(int j=0;j<5;j++)Box(x+1,443+j*15,cell-2,10,e.serial==0?panel:State(e,j));
        }
        Text(14,519,w,"彩色 已提交     灰紫 已关     暗格 未触发",sub,11);
        Text(14,519,w,"红色 未提交",red,11,1);
        var selected=held.serial>0?held:m.Last();
        if(selected.serial==0){
            Text(14,569,w,"等第一个音…  点击任一列可锁定详情",sub,13,2);
            return;
        }
        Box(8,547,w+12,100,panel);
        Text(16,550,w,$"{(held.serial>0?"锁定":"最近")}   #{selected.note}   {Note(selected.midi)}    {Grade(selected)}   {Delta(selected)}",white,13,0,true);
        Text(14,550,w-2,(selected.dynamic?"B":"A")+"    "+selected.at.ToString("0.00")+" s",gold,12,1);
        Text(16,574,w,$"Combo  {selected.mix.Count}      Precision  {selected.mix.Precision:0.00}      Density  {selected.mix.Density:0.00}",sub,11);
        for(int j=2;j<5;j++){
            float width=w/3,x=16+(j-2)*width;
            Text(x,595,width,names[j],tones[j],11);
            Text(x,616,width,Explain(selected,(Layer)(1<<j)),white,12,0,true);
        }
    }
}
