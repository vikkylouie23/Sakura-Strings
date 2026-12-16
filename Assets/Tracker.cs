// SPDX-License-Identifier: GPL-3.0-only
using System;
namespace Sakura {
public sealed class Tracker {
    public Action<double,double> Note,Trace;
    public Action<double> Attack;
    public double Hz, Cents, Level=-96, Pitch, Quality;
    public double Gate=-58;
    private readonly int div,win,hop,min,max;
    private readonly double rate;
    private readonly double[] data=new double[2048],df=new double[256];
    private double acc,s1,s2,dc,last,previousEnergy,prevPitch,stable,edge=-10,changedAt,played=-10,low=-10;
    private int pos,idx,n,valid;
    public Tracker(int sr){
        div=Math.Max(1,(int)Math.Round(sr/12000.0)); rate=(double)sr/div;
        win=(int)(rate*.014); hop=(int)(rate*.003); min=(int)(rate/1040);max=(int)(rate/151);
    }
    public void Feed(float[] buf,int start,int length,double at,int sr){
        for(int i=0;i<length;i++){
            acc+=buf[start+i];if(++idx<div)continue;
            s1+=.52*(acc/div-s1);s2+=.52*(s1-s2);double x=s2; idx=0;acc=0;
            dc=x-last+.975*dc;last=x;
            data[pos++ & 2047]=dc;
            if(++n>=hop){n=0;Step(at+(double)i/sr);}
        }
    }
    private void Step(double now){
        double eng=0;
        for(int i=1;i<=hop;i++){double a=data[(pos-i)&2047];eng+=a*a;}
        eng/=hop;
        double gate=Math.Pow(10,Gate/10);
        Level=Math.Max(Level-1.7,10*Math.Log10(eng+1e-12));
        if(eng>gate&&eng>previousEnergy*3.2 && now-edge>.036){
            edge=now-.002;Attack?.Invoke(edge);
        }
        previousEnergy=.78*previousEnergy+.22*eng;
        if(eng<gate*.7){
            if(now-low>.018){stable=0;valid=0;Hz=0;Pitch=0;Quality=0;}
            return;
        }
        low=now;
        double sum=0,best=1;int pick=0;
        for(int lag=1;lag<=max+1;lag++){
            double d=0;
            for(int j=1;j<=win;j++){
                double v=data[(pos-j)&2047]-data[(pos-j-lag)&2047];d+=v*v;
            }
            sum+=d;df[lag]=d*lag/(sum+1e-15);
            int k=lag-1;
            if(k>=min&&df[k]<df[k-1]&&df[k]<=df[lag]&&df[k]<best){
                best=df[k];pick=k;if(best<.205)break;
            }
        }
        Quality=1-best;
        if(pick==0||best>.38){valid=0;return;}
        double a1=df[pick-1]-df[pick],a2=df[pick+1]-df[pick];
        double hz=rate/(pick+.5*(a1-a2)/(a1+a2+1e-15));
        double p=69+12*Math.Log(hz/440,2);
        if(Math.Abs(prevPitch-p)>.44||valid==0){
            changedAt=now-.009;valid=1;prevPitch=p;return;
        }
        prevPitch=(prevPitch+p)*.5;
        Hz=440*Math.Pow(2,(prevPitch-69)/12);Pitch=prevPitch;Cents=100*(Pitch-Math.Round(Pitch));
        valid++;
        if(valid>=3)Trace?.Invoke(now-.009,Pitch);
        bool changed=Math.Abs(stable-Pitch)>.68;
        bool picked=edge>played+.043 && now-edge>=.017 && now-edge<.036;
        if((stable>0||now-edge>.020)&&valid>=4&&(changed||picked)&&now-played>.046){
            double time=(edge>played+.035&&Math.Abs(changedAt-edge)<.025||picked)?edge:changedAt;
            if(time<played+.032){if(!changed)return; time=now-.006;}
            stable=Pitch;played=time;Note?.Invoke(time,Pitch);
        }
    }
}
}
