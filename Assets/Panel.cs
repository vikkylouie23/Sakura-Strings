// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine;
using System;
using System.Collections.Generic;
namespace Sakura {
public partial class Stage {
    private static Color Hex(string s){ColorUtility.TryParseHtmlString("#"+s,out Color c);return c;}
    private static Color Alpha(Color c,float a){c.a=Mathf.Clamp01(a);return c;}
    private static readonly Color Rose=Hex("ff5487"),Gold=Hex("ffcf86"),Milk=Hex("fff6e8"),Soft=Hex("cfb6ce"),Ink=Hex("22132d"),Mint=Hex("78f1dc");
    private static readonly Color[] Tints={Milk,Hex("ff789e"),Hex("ffb344"),Hex("28f2ec"),Hex("ae89ff"),Hex("72bcff"),Hex("ff87c8")};
    private static readonly string[] Tuning={"","e","B","G","D","A","D"},Letters={"C","C#","D","D#","E","F","F#","G","G#","A","A#","B"};
    private static string PitchName(int n)=>Letters[n%12]+(n/12-1);
    // Use local system fonts. No packaged font atlas or system font files.
    Font localFont;
    GUIStyle type;
    readonly GUIContent caption=new GUIContent();
    struct Stamp{public Rect uv;public float w,h;}
    readonly Dictionary<string,Stamp> sprites=new Dictionary<string,Stamp>();
    struct Spark{public float begin,y,vx,vy,spin,size;public int type;}
    struct Hit{public float begin,y,hold;public int index;public bool special,holdVisible;}
    readonly Spark[] pool=new Spark[150];
    readonly Hit[] rings=new Hit[6];
    int head,flowerIndex;
    float comboBlossom=-10;
    const float X=255;
    static float Lane(int s)=>1125+49.5f*(s-1);
    void Spawn(int index,int combo){
        int str=chart.Notes[index].String;
        bool emph=combo%10==0;
        if(emph)comboBlossom=Now;
        // Snapshot the judged target. chart.Next has already advanced in this callback.
        float hold=hitStopMs*.001f;
        for(int i=0;i<rings.Length;i++){
            if(rings[i].y==Lane(str))rings[i].holdVisible=false;
        }
        rings[flowerIndex++%rings.Length]=new Hit{holdVisible=true,index=index,begin=Now,y=Lane(str),hold=hold,special=emph};
        if(reduced||burst<=0)return;
        int count=Mathf.RoundToInt((emph?22:11)*burst);
        for(int j=0;j<count;j++){
            float a=UnityEngine.Random.value*6.283f,v=UnityEngine.Random.Range(500,960);
            float vx=Mathf.Cos(a)*v;
            pool[head++%pool.Length]=new Spark{begin=Now+hold*.87f,y=Lane(str),vx=vx>0?vx*.62f:vx,vy=Mathf.Sin(a)*v-122,spin=UnityEngine.Random.Range(-460,460),size=UnityEngine.Random.Range(15,emph?42:29),type=j%5};
        }
    }
    void Art(string key,float x,float y,float scale=1,float alpha=1,float angle=0,float squash=1){
        if(Event.current.type!=EventType.Repaint||alpha<=0||scale<=0)return;
        Stamp s=sprites[key];var mat=GUI.matrix;
        if(angle!=0)GUI.matrix=mat*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(new Vector3(-x,-y,0));
        GUI.color=Alpha(Color.white,alpha);
        float w=s.w*scale*squash,h=s.h*scale;
        GUI.DrawTextureWithTexCoords(new Rect(x-w/2,y-h/2,w,h),atlas,s.uv);
        GUI.color=Color.white;GUI.matrix=mat;
    }
    private void InitFonts(){
        localFont=Font.CreateDynamicFontFromOSFont(new[]{
            "Arial","Hiragino Sans","PingFang SC","Hiragino Sans GB","Yu Gothic","Microsoft YaHei","Noto Sans CJK JP","Noto Sans CJK SC","DejaVu Sans"
        },42);
        foreach(string row in atlasMap.text.Trim().Split('\n')){
            var r=row.Split(' ');float x=int.Parse(r[1]),y=int.Parse(r[2]),w=int.Parse(r[3]),h=int.Parse(r[4]);
            sprites[r[0]]=new Stamp{w=w,h=h,uv=new Rect(x/2048f,1-(y+h)/2048f,w/2048f,h/2048f)};
        }
    }
    private float Width(string s,int size,int style){
        if(type==null)type=new GUIStyle(GUIStyle.none){font=localFont,alignment=TextAnchor.MiddleCenter,wordWrap=false,richText=false};
        type.fontSize=Mathf.Max(1,size);
        type.fontStyle=style==1||style==2||size>=40?FontStyle.Bold:FontStyle.Normal;
        caption.text=s;
        return type.CalcSize(caption).x;
    }
    private void Label(string s,float x,float y,int size,Color c,int style=0,int align=0){
        if(Event.current.type!=EventType.Repaint||string.IsNullOrEmpty(s))return;
        float width=Width(s,size,style)+4;
        if(align>=0)x-=(align==0?.5f:1)*width;
        type.normal.textColor=c;
        type.Draw(new Rect(x,y-size,width,size*2),caption,false,false,false,false);
    }
    private void Block(float x,float y,float w,float h,Color c){
        if(Event.current.type!=EventType.Repaint||c.a<=0||w<=0)return;
        GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
    }
    private void Image(Texture tex,float x,float y,float w,float h,Color c,float rot=0){
        if(Event.current.type!=EventType.Repaint||c.a<=0)return;
        var mat=GUI.matrix;
        if(rot!=0)GUI.matrix=mat*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,rot),Vector3.one)*Matrix4x4.Translate(new Vector3(-x,-y,0));
        GUI.color=c;GUI.DrawTexture(new Rect(x-w*.5f,y-h*.5f,w,h),tex);GUI.color=Color.white;GUI.matrix=mat;
    }
    bool Btn(string s,float x,float y,float w,bool active=false,bool enabled=true,int fs=38,float h=116){
        var rect=new Rect(x,y,w,h);
        bool hover=!menuOpen&&enabled&&rect.Contains(Event.current.mousePosition);
        if(w==312){
            fs=Fit(s,fs,w-54);
            if(hover)Image(glow,x+w/2,y+h/2,470,204,Alpha(Rose,.68f));
            Art(active||hover?"vermilion":enabled?"lacquer":"dim",x+w/2,y+h/2,h/116,1,0,116/h);
            Label(s,x+w/2,y+h/2+3,fs,Ink);
            Label(s,x+w/2,y+h/2,fs,active||hover?Hex("fff0bf"):enabled?Milk:Hex("bea0af"));
            return !menuOpen&&enabled&&GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        Color edge=active?Gold:hover?Rose:Hex("99516d");
        Color fill=active?(hover?Milk:Gold):hover?Hex("722748"):Hex("391b36");
        if(!enabled&&!active){edge=Hex("613248");fill=Hex("2d172f");}
        for(int j=0;j<2;j++){
            float b=j*3;var c=j==0?edge:fill;
            Block(x+12,y+b,w-24,h-2*b,c);Block(x+b,y+12,w-2*b,h-24,c);
            for(int k=0;k<4;k++)Image(Texture2D.whiteTexture,x+(k%2==0?12:w-12),y+(k<2?12:h-12),17-b*1.42f,17-b*1.42f,c,45);
        }
        Label(s,x+w/2,y+h/2,fs,active?Ink:!enabled?Hex("ab889b"):Milk);
        return !menuOpen&&enabled&&GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    bool WithFilm=>!ai&&mode==Mode.Demo&&video!=null&&showTake&&video.texture!=null&&video.frame>=0;
    void OnGUI(){
        Rect a=Screen.safeArea;
        if(a.width<1||a.height<1)a=new Rect(0,0,Screen.width,Screen.height);
        float k=Mathf.Min(a.width/1080f,a.height/1920f);if(k<=0)return;
        var orig=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3(a.center.x-k*540,Screen.height-a.center.y-k*960,0),Quaternion.identity,Vector3.one*k);
        GUI.BeginGroup(new Rect(0,0,1080,1920));
        Image(night,540,960,1080,1920,Color.white);
        if(WithFilm){
            Image(video.texture,540,960,1080,1920,Color.white);
            Block(0,0,1080,214,Alpha(Ink,.71f));Block(0,1460,1080,460,Alpha(Ink,.88f));
        }
        Petals();DrawFlowers();Header();
        if(mode==Mode.End)Summary();else{Stats();Highway();ShowPhrase();}
        if(options)Settings();else Controls();
        if(labOpen&&!options){DrawLab();MusicLab();}
        LanguageMenu();
        GUI.EndGroup();GUI.matrix=orig;
    }
    void Petals(){
        if(reduced||Event.current.type!=EventType.Repaint)return;
        for(int j=0;j<36;j++){
            float t=Now*(66+j%9*9)+j*721,y=t%1590-60;
            float x=j<16?540+(j%2==0?-1:1)*(451+78*Mathf.Cos(t*.008f)):Mathf.Repeat(312+j*191-t*.21f+42*Mathf.Sin(t*.008f),1100);
            Art(leaves[j%3],x,y,.12f+.054f*(j%6),j<16?.86f:.58f,t*.94f,.35f+.65f*Mathf.Abs(Mathf.Sin(t*.017f)));
        }
    }
    void Header(){
        Label("桜  弦",52,68,49,Milk,FixedDefaultFace,-1);
        Label("SAKURA   STRINGS",217,72,22,Gold,2,-1);
        string info=Online?(sr/1000f).ToString("0.#")+" kHz":available?"":T("input.offline");
        if(info!="")Label(info,516,72,Fit(info,27,136),Online?Mint:Soft);
        string mic=Online?T("input.disconnect"):waiting?T("input.pending"):string.Format(T("input.connect"),DeviceName);
        if(Btn(mic,589,17,312,!Online,!waiting,35,106))Connect();
        float p=(float)chart.Next/Total;
        for(int i=0;i<3;i++)Block(104,166-8+i*3,872,16-i*6,i==0?Ink:i==1?Gold:Ink);
        Block(104,163,p*872,6,Rose);
        for(int i=1;i<40;i++)if(i%10!=0)Image(Texture2D.whiteTexture,104+21.8f*i,166,6,6,i<=p*40?Milk:Gold,45);
        for(int i=0;i<5;i++){
            float x=104+218*i;
            bool lit=i<=p*4&&chart.Next>0;
            if(lit)Image(glow,x,166,139,139,Alpha(Rose,.84f));
            Art(lit?"bud":"unlit",x,166,(i==0||i==4?.74f:.56f)*(lit?.81f:1f));
        }
        if(p>0)Art("star",104+872*p,166,.62f);
        float wiggle=reduced?0:3*Mathf.Sin(Now);
        Art("tree",48,230,1.32f,1,22+wiggle);Art("treeR",1032,230,1.32f,1,-22-wiggle);
    }
    void ComboSpray(float y,float age,float pulse){
        // Let the milestone petals finish even when the next sixteenth arrives.
        bool accent=chart.Streak>0&&Now-comboBlossom<.36f;
        if(accent)age=Now-comboBlossom;
        float x=chart.Streak>=100?237:chart.Streak>=10?223:205;
        float rise=reduced?0:Mathf.Exp(-age*12);
        Art("spray",x-6,y-67,.76f,1,-9);
        Image(glow,x,y-60,151,137,Alpha(Rose,.68f));
        Art("bud",x,y-65,(accent?.68f:.55f)*pulse,1,9+rise*15);
        Art("star",x+32,y-91,.27f+rise*.11f);
        if(grade<=0||age>.42f||reduced)return;
        if(accent)Art("crest",x,y-65,.23f+.38f*(1-rise),1-age/.42f,-age*100);
        for(int i=0;i<(accent?7:2);i++){
            float t=age/.42f;
            float dx=(1-rise)*(i%2==0?1:-1)*(31+10*i);
            float dy=-(1-rise)*(37+8*i)+t*t*115;
            Art(leaves[i%3],x+dx,y-62+dy,.19f+i*.016f,1-t,age*300+i*50);
        }
    }
    void Stats(){
        var n=chart.Notes[Math.Min(Total-1,chart.Next)];
        bool got=tracker!=null&&mode!=Mode.Idle&&tracker.Pitch>0;
        float u=Now-flash;
        if(!WithFilm){
            if(!Blooming||BloomAge>=1.40f){
                Art("crest",540,300,.62f,.4f);
                string song=ai?"Moonrise":"Petal Rush";
                Label(song,540,305,86,Ink,2);Label(song,540,301,86,Milk,2);
                Label(ai?"F R E E    P H R A S E":"F U L L    B L O O M",540,388,25,Gold,2);
            }
            Label(T(InFree?"cal.free":"note.target"),540,553,32,Ink);
            if(!InFree)Label(PitchName(n.Midi),540,662,147,Ink,1);
            string target=string.Format(T("note.fret"),n.String,n.Fret);
            if(!InFree)Label(target,540,777,Fit(target,38,340),Ink);
        }
        float y=WithFilm?355:558;
        float pulse=reduced?1:1+Mathf.Exp(-17*u)*.19f;
        Image(glow,148,y+50,420,460,Alpha(Ink,.84f));
        ComboSpray(y,u,pulse);
        string num=chart.Streak.ToString();float size=num.Length==3?.81f:1.03f;
        for(int i=0;i<num.Length;i++){
            float dx=(i-(num.Length-1)*.5f)*74*size;
            Art(num[i].ToString(),148+dx,y-dx*.068f,size*pulse,1,-4);
        }
        Art("COMBO",148,y+89,1,1,-4);
        Art(u<.55f?(grade==2?"PERFECT":grade>0?"GOOD":"MISS"):mode==Mode.Idle?"READY":"bud",148,y+150,u<.55f?pulse:mode==Mode.Idle?1:.45f,1,-4);
        if(Timed&&grade>0&&u<.45f)Label(string.Format(T(dt<0?"note.early":"note.late"),Mathf.Abs((int)(1000*dt))),148,y+205,29,Milk);
        if(!WithFilm){
            Image(glow,931,621,435,470,Alpha(Ink,.96f));
            Label(T("input.label"),931,531,29,Gold);
            Label(got?PitchName((int)Math.Round(tracker.Pitch)):"—",931,618,98,Milk,1);
            if(got)Label(tracker.Hz.ToString("0.0")+" Hz",931,697,32,Milk);
            int count=mode==Mode.Idle?0:Mathf.RoundToInt(Mathf.Clamp01((float)(tracker.Level+68)/65)*18);
            for(int i=0;i<18;i++)Block(824+i*12,748,8,18,i<count?(i>15?Rose:Mint):Alpha(Milk,.4f));
            if(got)Label(tracker.Cents.ToString("+0;-0;0")+" ct",931,802,30,Milk);
        }
        // Keep the centre clear outside the count-in or a corrective pitch hint.
        Block(0,953,1080,67,Alpha(Ink,.58f));
        Block(48,1020,984,2,Alpha(Gold,.48f));
        Label(ai?"DROP D   /   137 BPM":"DROP D   /   154 BPM",52,987,27,Gold,2,-1);
        Label(chart.Next.ToString("D3")+"   /   "+Total,1021,987,30,Gold,2,1);
        if(mode==Mode.Tap&&clock>=chart.Notes[0].Take&&ai)Label("TAP",540,984,32,Gold,2);
        else if(Timed&&clock<chart.Notes[0].Take)
            Label(Mathf.Clamp(Mathf.CeilToInt((float)((chart.Notes[0].Take-clock)/Beat)),1,4).ToString(),540,981,58,Milk,1);
        else if(mode==Mode.Step&&Now-hitTime<.7f)Label(T(recent),540,981,34,Milk);
        else FlowerMeter();
    }
    void Fret(Target n,float x,float y,bool lit,float a,float size=1.09f,float squash=1){
        string key="k"+n.String+"_"+n.Label+(lit?"1":"0");
        if(sprites.ContainsKey(key))Art(key,x,y,size,a,0,squash);
        else{Block(x-30,y-21,60,42,Alpha(Tints[n.String],a));Label(n.Label,x,y,32,Alpha(Ink,a),2);}
    }
    void DrawPins(){
        // Last pass, above the light and petals. A repeated fret replaces its own older pin.
        for(int j=0;j<rings.Length;j++){
            var h=rings[(flowerIndex+j)%rings.Length];
            float t=Now-h.begin;
            if(!h.holdVisible||t<0||t>h.hold+.024f)continue;
            float a=1-Mathf.Clamp01((t-h.hold)/.024f);
            float kick=reduced?0:Mathf.Exp(-t*32);
            if(!reduced&&burst>0){
                Image(glow,X,h.y,200,90,Alpha(Gold,a*.92f*burst));
                Block(X-3,h.y-70*kick,6,140*kick,Alpha(Milk,kick));
            }
            Fret(chart.Notes[h.index],X,h.y,true,a,1.1f+.28f*kick,1-.22f*kick);
        }
    }
    readonly string[] leaves={"leaf0","leaf1","leaf2"};
    void Highway(){
        if(Event.current.type!=EventType.Repaint)return;
        Art("tab",X+(480-226)*1.1f,Lane(1)+(222-106)*1.1f,1.1f);
        GildLane();
        DrawBranch();
        // The next fret must stay legible inside the previous blossom.
        if(!reduced&&burst>0)DrawBlooms();
        // A missed note keeps travelling even if another target was judged early.
        int first=chart.Next;
        if(Timed)while(first>0&&chart.Notes[first-1].Take>=clock-.20)first--;
        float last=0;
        // Keep the next step clear of the pinned fret, including two notes on one string.
        float stepShift=approach*approach*84;
        if(mode==Mode.Step&&grade>0){
            float v=Mathf.Clamp01((Now-flash-hitStopMs*.001f)/.082f);
            stepShift=84*(1-v*v*(3-2*v));
        }
        for(int j=first;j<Total;j++){
            if(chart.Result[j]>0)continue;
            Target n=chart.Notes[j];
            float d=(float)n.Take-clock;
            if(Timed&&d>1.62f)break;
            // During pitch detection the fret continues through the line, but within its own width.
            // Beyond that short interval it exits quickly with no impact or lock.
            float past=Mathf.Max(0,-d-.085f);
            float x=Timed?X+(d<=0?d*245-8500*past*past:651*d+157*acceleration*(1-Mathf.Exp(-d/.058f))):
                X+(float)(n.Beat-chart.Notes[chart.Next].Beat)*831+stepShift;
            bool passed=Timed&&(d<=0||chart.Result[j]<0);
            if(!passed){x=Mathf.Max(x,last+61);last=x;}
            if(x>1042)break;
            float y=Lane(n.String),a=Mathf.Clamp01((1042-x)/63);
            if(passed)a*=Mathf.Clamp01((x-109)/90);
            if(a<=0)continue;
            bool active=Timed?!passed&&d<=goodMs*.001f:j==chart.Next;
            if(Timed&&!passed&&!reduced&&x<500){
                float q=Mathf.Clamp01(1-(x-X)/245);
                Image(glow,x+60,y,253,60,Alpha(Tints[n.String],q));Block(x,y-2,134*q,4,Alpha(Milk,.78f*q));
            }
            if(active){
                Image(glow,X,y,185,88,Alpha(Gold,.83f));
                for(int sign=-1;sign<=1;sign+=2)Block(X-33,y+sign*23,66,3,Gold);
            }
            if(Timed&&!passed&&x<X+64){
                // Cross-fade only the incoming chip on the same string during the short pin.
                foreach(var pin in rings){
                    if(pin.holdVisible&&pin.y==y&&Now-pin.begin<pin.hold+.024f)
                        a*=Mathf.SmoothStep(0,1,Mathf.Clamp01((x-X-20)/44));
                }
            }
            Fret(n,x,y,active,a);
        }
        DrawPins();
    }
    void DrawBlooms(){
        foreach(var h in rings){
            float u=Now-h.begin-h.hold*.87f;if(h.y==0||u>.32f||u<0)continue;
            float k=1-u/.32f,r=(1-k*k*k)*(h.special?1.15f:.88f),y=h.y;
            Image(glow,X,y,440,295,Alpha(Rose,k*k*burst));
            Image(glow,X-24,y,570,90,Alpha(Gold,k*k*burst));
            Art("crest",X,y,.32f+.74f*r,k*1.4f*burst,-u*90);
            Art("ring",X,y,.22f+.56f*r,k*k*burst,u*580);
            float v=Mathf.Clamp01(1-u/.115f);
            Block(X-3,y-135*v,6,270*v,Alpha(Milk,v));
            Block(X-164*v,y-2,240*v,4,Alpha(Milk,v));
            Art("star",X-107+71*v,y,.88f*v);
        }
        foreach(var b in pool){
            float l=Now-b.begin;if(l>.43f||l<0||b.size<=0)continue;
            float v=1-l/.43f,t=(1-Mathf.Exp(-4.4f*l))/4.4f;
            float x=X+b.vx*t-90*l,y=b.y+b.vy*t+390*l*l;
            if(b.type<3)Art(leaves[b.type],x,y,b.size/92,v*1.55f,l*b.spin,.38f+.62f*Mathf.Abs(Mathf.Sin(l*17)));
            else if(b.type==3)Art("star",x,y,b.size/74*v,v*1.7f);
            else Image(Texture2D.whiteTexture,x,y,35*v,4*v,Alpha(Gold,v),Mathf.Atan2(b.vy,b.vx)*Mathf.Rad2Deg);
        }
    }
    void Summary(){
        float u=reduced?1:Now-finish;
        Block(0,255,1080,1205,Alpha(Ink,.78f));
        string title=T(lastMode==Mode.Demo?"result.replay":lastMode==Mode.Step?"result.step":lastMode==Mode.Tap?"tap.play":"result.live");
        Label(title,540,388,Fit(title,43,960),Milk);
        if(chart.Miss<=Total*.30f){
            Image(glow,540,720,1360,950,Alpha(Rose,.54f));
            Art("wings",540,724,.98f,u*7);
            for(int i=0;i<2;i++){
                float z=u-i*.083f;if(z<0)continue;
                Art(i==0?"top":"bottom",540+(i==0?-1:1)*490*Mathf.Pow(Mathf.Max(0,1-z/.146f),3),614+i*135,1-.42f*Mathf.Cos(z*26)*Mathf.Exp(-z*16),z*24);
            }
            if(chart.Miss==0)Art("FULLCOMBO",540,875,1,(u-.2f)*10,-4);
            if(!reduced)for(int j=0;j<24;j++){
                float x=540+(j%2==0?-1:1)*(80+(j*103)%411),y=710-(x-540)*.073f+(j%4<=1?-1:1)*(145+32*Mathf.Sin(j*9+u*2));
                Art("star",x,y,Mathf.Max(0,Mathf.Sin(j*8.73f+7*u))*.75f);
            }
        }else Art("TRYAGAIN",540,710);
        if(ai&&style.Honors>0)Label("STYLE  +"+style.Honors,540,965,38,Gold,2);
        string[] labels={"PERFECT","GOOD","MISS","MAX COMBO"};int[] ns={chart.Perfect,chart.Good,chart.Miss,chart.Best};
        for(int j=0;j<4;j++){Label(labels[j],166+j*247,1050,31,Gold,2);Label(ns[j].ToString(),166+j*247,1150,97,Milk,1);}
        Label(string.Format(T("result.accuracy"),((Total-chart.Miss)*100f/Total).ToString("0.0")),540,1330,58,Mint);
    }
    void Controls(){
        for(int sign=-1;sign<=1;sign+=2){
            for(int i=0;i<3;i++){
                float x=540+sign*(86+i*23);
                Image(Texture2D.whiteTexture,x,1835,10-i*2,10-i*2,Gold,45);
            }
            Block(sign==1?690:96,1834,294,2,Alpha(Gold,.6f));
            Block(sign==1?690:146,1843,244,1,Alpha(Rose,.6f));
        }
        SongRow();
        if(Btn(T("play.step"),48,1490,312,mode==Mode.Step,Online))Begin(Mode.Step);
        if(Btn(T(Online?"play.live":"tap.play"),384,1490,312,mode==Mode.Tap||Online&&mode!=Mode.Step,!waiting&&mode!=Mode.Tap))Begin(Online?Mode.Live:Mode.Tap);
        if(Btn(mode==Mode.Demo?T("play.playing"):T("play.replay"),720,1490,312,mode==Mode.Idle||mode==Mode.Demo,!waiting&&mode!=Mode.Demo))StartReplay();
        if(Btn(T("play.restart"),48,1640,312,false,mode!=Mode.Idle))Begin(mode==Mode.End?lastMode:mode);
        if(Btn(T("play.settings"),384,1640,312,false,mode!=Mode.Live&&mode!=Mode.Tap&&!Testing)){if(labOpen)ToggleLab();Preview("Confirm");options=true;}
        if(Btn(mode==Mode.Step?T("play.skip"):mode==Mode.End?T("play.back"):T("play.stop"),720,1640,312,false,mode!=Mode.Idle)){
            if(mode==Mode.Step)chart.Skip();else Begin(Online?Mode.Step:Mode.Idle);
        }
        if(status!=""){
            string msg=status=="input.failed"?string.Format(T(status),DeviceName,statusCode):T(status);
            Label(msg,540,1892,Fit(msg,30,980),Gold);
        }
    }
    int Adjust(string title,int y,int value,int step,int min,int max,string unit){
        Label(title,93,y,Fit(title,39,354),Milk,0,-1);
        if(Btn("-",467,y-57,119,false,true,53,114))value-=step;
        if(Btn("+",872,y-57,119,false,true,53,114))value+=step;
        Label(value+" "+unit,730,y,43,Gold,2);return Mathf.Clamp(value,min,max);
    }
    void Settings(){
        Block(0,212,1080,1708,Ink);
        if(routing){DevicePanel();return;}
        if(calibrating||finished){DrawGuide();return;}
        Art("bud",540,334);
        Label(T("settings.title"),540,475,59,Milk);
        Label(T("settings.practice"),540,595,34,Gold);
        Label(T("settings.timing"),540,646,Fit(T("settings.timing"),34,970),Gold);
        cents=Adjust(T("settings.pitch"),777,cents,5,30,90,"ct");
        offset=Adjust(T("settings.offset"),947,offset,5,-150,150,"ms");
        gate=Adjust(T("settings.gate"),1117,gate,3,-75,-30,"dB");
        Label("PERFECT   ±"+perfectMs+" ms       /       GOOD   ±"+goodMs+" ms",540,1254,33,Milk,2);
        InputOptions();
        if(Btn(reduced?T("settings.reduced"):T("settings.normal"),90,1480,900))reduced=!reduced;
        if(Btn(T("settings.done"),90,1650,900,true)){
            if(!Application.isEditor){
                PlayerPrefs.SetInt("Tolerance",cents);PlayerPrefs.SetInt("Gate",gate);PlayerPrefs.SetInt("InputMs",offset);PlayerPrefs.SetInt("Reduced",reduced?1:0);PlayerPrefs.Save();
            }
            Preview("Confirm");options=false;
        }
    }
}
}
