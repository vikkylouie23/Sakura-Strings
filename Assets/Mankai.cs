// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine;
namespace Sakura {
public partial class Stage {
    [Header("満開 / Arcade")]
    public Texture2D mankai;
    [Range(0,1.5f)] public float bloomLight=1;
    [Range(0,1.5f)] public float bloomShower=1;
    private static Rect Sheet(float x,float y,float w,float h)=>new Rect(x/1024,1-(y+h)/1024,w/1024,h/1024);
    private static readonly Rect BlossomArt=Sheet(1,1,498,498), HaloArt=Sheet(517,1,498,498),
        GoldType=Sheet(39,502,390,193), Sensu=Sheet(556,518,425,322),
        Ribbon=Sheet(22,760,376,64),Glint=Sheet(416,716,136,136),
        PetalArt=Sheet(604,871,100,118),Streak=Sheet(705,894,314,80);
    private bool Festive=>playingParts&&orchestra&&Timed&&!reduced&&mankai!=null&&!labOpen&&!options&&!menuOpen;
    private bool Blooming=>Festive&&flower.Active(clock);
    private float BloomAge=>clock-(float)flower.Entry;
    private static float EaseOut(float t){float u=1-Mathf.Clamp01(t);return 1-u*u*u;}
    private static float Ramp(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
    private void Motif(Rect uv,float x,float y,float size,float opacity=1,float angle=0,float stretch=1){
        if(opacity<.008f||size<.1f)return;
        var old=GUI.matrix;
        if(angle!=0)GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(new Vector3(-x,-y,0));
        float w=size*stretch,h=size*uv.height/uv.width;
        GUI.color=Alpha(Color.white,opacity);
        GUI.DrawTextureWithTexCoords(new Rect(x-w*.5f,y-h*.5f,w,h),mankai,uv);
        GUI.color=Color.white;
        GUI.matrix=old;
    }
    private void Rosette(float x,float y,float size,float spin,float alpha){
        Motif(BlossomArt,x,y,size,alpha,spin);
        Motif(BlossomArt,x,y,size*.68f,alpha,spin+36);
        Motif(Glint,x,y,size*.43f,alpha*bloomLight,-spin);
    }
    private void DrawFlowers(){
        if(Event.current.type!=EventType.Repaint||!Festive||!flower.Armed)return;
        float t=BloomAge,remain=(float)flower.Exit-clock;
        if(t<-.35f||remain<=0)return;
        float y=WithFilm?868:339;
        if(t<0){
            float gather=Ramp(1+t/.35f);
            for(int d=-1;d<=1;d+=2)
                Motif(Streak,540+d*(1-gather)*420,y,180+240*gather,gather*bloomLight,-d*9);
            Motif(Glint,540,y,130*gather,gather,100*gather);
            return;
        }
        float bar=(float)FlowerScore.Bar;
        float wave=t-bar,beat=bar*.25f;
        float pulse=Mathf.Exp(-Mathf.Repeat(t,beat)*9);
        float fade=Ramp(remain/.46f),a=EaseOut(t/.28f)*fade;
        float second=wave<0?0:Mathf.Exp(-wave*2.4f);
        float impact=Mathf.Exp(-t*5)+second;
        for(int side=-1;side<=1;side+=2){
            float edge=540+side*543;
            Image(glow,edge,710,380+330*impact,1470,Alpha(Rose,(.75f+.25f*pulse)*a*bloomLight));
            Image(glow,edge,410,350,690,Alpha(Gold,.52f*a*bloomLight));
            // Cascading sprays curl inwards from the upper corners.
            for(int i=0;i<5;i++){
                float u=t-.065f*i;
                float s=EaseOut(u/.36f);
                float x=edge-side*(20+28*Mathf.Sin(i*1.9f)+Mathf.Sin(2.6f*t+i)*9);
                float cy=218+i*62+7*Mathf.Cos(t*2+i);
                float sz=(i==0?124:i==2?97:65)*s*(1+.12f*pulse);
                if(side==-1&&WithFilm&&i>0)x-=44;
                Motif(BlossomArt,x,cy,sz,a*.94f,side*(i*44+t*15));
                if(i%2==0)Motif(Glint,x-side*sz*.36f,cy+13,40+41*pulse,a*bloomLight);
            }
            // The plucked part opens a second set of fans. Keep the central sight line open.
            float v=wave-(side>0?0:.09f);
            float open=EaseOut(v/.31f);
            if(v>0){
                float x=edge-side*(57+29*second);
                float cy=WithFilm?779:855;
                float spin=side*(v*19+25);
                Motif(HaloArt,x,cy,open*(342+190*second+26*pulse),a*.93f,-spin);
                Image(glow,x,cy,390,396,Alpha(Rose,a*.94f*bloomLight));
                Rosette(x,cy,open*(198+133*second+18*pulse),spin,a);
                for(int j=0;j<5;j++){
                    float h=v-.059f*j;
                    float l=EaseOut(h/.28f);
                    float px=x-side*(83+j*41)*l,py=cy+87+31*Mathf.Sin(j*1.38f+side*.6f)+7*Mathf.Cos(3*t+j);
                    float sz=(j%2==0?73:42)*l;
                    if(!WithFilm)py-=38;
                    Motif(BlossomArt,px,py,sz,a,spin+j*27);
                    if(j%2==0)Motif(Glint,px,py,26+32*pulse,a*bloomLight);
                }
            }
            // Moving filaments stop before the six-string lane.
            for(int k=0;k<3;k++){
                float p=Mathf.Repeat(t*.82f+k/3f,1);
                Motif(Streak,edge-side*(12+17*k),976-771*p,255,a*.75f*Mathf.Sin(p*Mathf.PI)*bloomLight,90);
            }
        }
        // The final two beats lift the flowers off the side sprays and into the air.
        if(remain<2*beat){
            float part=1-remain/(2*beat);
            for(int i=0;i<22;i++){
                float u=Mathf.Clamp01((part-(i%6)*.049f)*1.34f);
                float px=540+(i%2==0?-1:1)*(412-146*u+81*Mathf.Cos(6*u+i*37));
                float py=871-(280+i%7*54)*EaseOut(u);
                float opacity=Ramp(u*7)*Ramp((1-u)*2)*a*bloomShower;
                Motif(i%4==0?Glint:PetalArt,px,py,31+i%5*9,opacity,u*225+23*i);
            }
        }
        BloomRain(t,a);
        if(t<1.46f)GrandBloom(t,y);
        if(wave>=0&&wave<1.22f){
            for(int d=-1;d<=1;d+=2)BloomVolley(540+455*d,WithFilm?790:848,wave,1.15f,-d);
        }
        if(t>bar*2){
            float u=t-bar*2;
            if(u<1)BloomVolley(540,960,u,.68f,0);
            if(u>bar&&u<bar+.94f)BloomVolley(540,960,u-bar,.63f,0);
        }
    }
    private void GrandBloom(float t,float y){
        float exit=Ramp((t-1.06f)/.4f),a=1-exit;
        float lift=EaseOut(t/.24f),snap=Mathf.Exp(-t*6);
        float open=lift*(1+.24f*Mathf.Sin(14*t)*Mathf.Exp(-t*4));
        y+=36*(1-lift)-32*exit;
        float shape=WithFilm?.93f:.83f;
        Image(glow,540,y,1150,530,Alpha(Rose,a*bloomLight));
        // Use a broad, shallow corona in the live take to keep the performer's face visible.
        float haloH=WithFilm?310:375;
        Motif(HaloArt,540,y,haloH*open,a*.83f,0,1.92f+.58f*exit);
        for(int i=0;i<8;i++){
            float ang=i*.785398f+t*.85f;
            Motif(Glint,540+Mathf.Cos(ang)*354*lift,y+Mathf.Sin(ang)*97,52+23*Mathf.Cos(t*8+i),a*bloomLight,45*t);
        }
        // Hinges stay in the centre as each folded wing fans out.
        for(int side=-1;side<=1;side+=2){
            float span=EaseOut((t-.042f)/.235f);
            float degrees=side*(-8+19*(1-span)-2*exit);
            float w=420*span*(1+.19f*exit);
            float cx=540+side*(43+.5f*w);
            Motif(Sensu,cx,y-16*span,w*.57f,a,degrees,1.755f);
            Motif(Streak,540+side*328*span,y-38,480,a*.89f*bloomLight,side*-6);
            for(int j=0;j<4;j++){
                float u=t-.09f-j*.043f;
                float l=EaseOut(u/.22f);
                float x=540+side*(201+65*j)*l;
                float cy=y+34*Mathf.Cos(j*1.56f)-13;
                float size=(j%2==0?106:68)*l;
                Motif(BlossomArt,x,cy,size,a,side*(23*j+28*t));
                Motif(Glint,x+side*9,cy-14,size*.71f,a*bloomLight);
            }
        }
        float diameter=(309+100*snap)*shape*open;
        Rosette(540,y,diameter,-14+29*lift+9*t,a);
        Image(glow,540,y,980,210,Alpha(Ink,.88f*a));
        float uType=Mathf.Max(0,t-.078f);
        float stamp=EaseOut(uType/.115f)*(1+.22f*Mathf.Exp(-uType*6)*Mathf.Sin(uType*22));
        Motif(GoldType,540,y-15,408*stamp*shape,a*(1-exit),-2+5*(1-lift));
        Motif(Ribbon,540,y+77*shape,314*EaseOut((t-.14f)/.15f),a);
        if(t<.41f){
            float flare=Mathf.Pow(1-t/.41f,3)*bloomLight;
            Motif(Streak,540,y,1390,flare);
            Motif(Glint,540,y,723,flare,23*t);
        }
        if(t>.21f&&t<.91f){
            float f=(t-.21f)/.7f;
            Motif(Glint,332+419*f,y+30-122*f,106,Mathf.Sin(f*Mathf.PI)*bloomLight*.77f,-45*f);
        }
        BloomVolley(540,y,t,1,0);
    }
    private void BloomVolley(float x,float y,float t,float power,int direction){
        int count=Mathf.RoundToInt((direction==0?42:24)*bloomShower*power);
        for(int i=0;i<count;i++){
            float u=(t-i%5*.021f)/(.65f+.08f*(i%7));
            if(u<=0||u>=1)continue;
            float theta=direction==0?i*2.39996f:-1.42f+Mathf.Repeat(i*1.607f,2.02f);
            float r=power*(204+43*(i%9))*EaseOut(u);
            float px=x+Mathf.Cos(theta)*r*(direction==0?1:direction);
            float py=y+Mathf.Sin(theta)*r*.82f+135*u*u;
            float a=Ramp((1-u)*2.3f)*Ramp((964-py)/65);
            if(direction==0&&t>.14f&&y<910)a*=.18f+.82f*Ramp((Mathf.Abs(px-540)+Mathf.Abs(py-y)*1.5f-100)/140);
            if(WithFilm&&py<783)a*=.16f+.84f*Ramp((Mathf.Abs(px-530)-163)/159);
            if(!WithFilm)a*=Ramp((py-164)/99)*(1-.85f*Ramp((py-420)/80)*Ramp((849-py)/70));
            float rot=theta*57.3f;
            if(i%4==0)Motif(Glint,px,py,36+62*(1-u),a*bloomLight,u*75);
            else if(i%4==1)Motif(Streak,px,py,173*(1-u),a*bloomLight,rot);
            else Motif(PetalArt,px,py,28+i%6*7,a,rot+327*u,.33f+.61f*Mathf.Abs(Mathf.Cos(i+7*u)));
        }
    }
    private void BloomRain(float t,float a){
        int count=Mathf.RoundToInt(43*bloomShower);
        for(int i=0;i<count;i++){
            float age=Mathf.Repeat(t*(.34f+i%5*.067f)+i*.618034f,1);
            float x=540+(i%2==0?-1:1)*(391+134*Mathf.Sin(age*5+i*2.4f)+23*Mathf.Cos(age*12+i));
            float y=169+801*age;
            float alpha=a*Ramp(age*9)*Ramp((1-age)*8);
            if(i%5==0)Motif(Glint,x,y,45+34*Mathf.Sin(t*6+i),alpha*bloomLight);
            else if(i%3==0)Motif(PetalArt,x,y,27+i%5*8,alpha,i*17+t*148,.21f+.66f*Mathf.Abs(Mathf.Cos(t*5+i)));
            else Art(leaves[i%3],x,y,.27f+.064f*(i%5),alpha,i*13+139*t,.43f+.54f*Mathf.Abs(Mathf.Cos(5*age)));
        }
    }
    private void GildLane(){
        if(!Blooming)return;
        float a=EaseOut(BloomAge/.18f)*Ramp(((float)flower.Exit-clock)/.42f);
        float pulse=Mathf.Exp(-Mathf.Repeat(BloomAge,(float)FlowerScore.Bar/4)*10);
        for(int i=0;i<2;i++){
            float y=i==0?1021:1438;
            Block(70,y-2,940,4,Alpha(Gold,.83f*a));
            float x=70+940*Mathf.Repeat(BloomAge/(float)FlowerScore.Bar+i*.5f,1);
            Motif(Streak,x,y,350,a*bloomLight);
            Motif(Glint,x,y,69,a*bloomLight);
            Motif(BlossomArt,X,y,52+13*pulse,a,(i*2-1)*BloomAge*54);
        }
        Image(glow,X,1240,145,580,Alpha(Gold,(.35f+.38f*pulse)*a*bloomLight));
        if(grade>0&&Now-flash<.19f){
            float age=(Now-flash)/.19f;
            Motif(HaloArt,X,Lane(chart.Notes[Mathf.Max(0,chart.Next-1)].String),129+127*EaseOut(age),.82f*(1-age)*a,age*35);
        }
    }
}
}
