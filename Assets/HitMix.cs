// SPDX-License-Identifier: GPL-3.0-only
using System;
namespace Sakura {
    // Parameters are sampled at note-on. No changes to pitch detection or judgement.
    public sealed class HitMix {
        public struct Frame {
            public float Combo,Precision,Density;
            public int Count,Rate,Grade;
            public double Offset,Gap;
            public bool Edge,Bloom,Air,Timed;
        }
        double lastBell=-10,lastAir=-10,lastHit=-10;
        readonly double[] history=new double[64];
        int cursor;
        public void Reset(){lastBell=lastAir=lastHit=-10;cursor=0;}
        static float Unit(double d)=>(float)Math.Min(1,Math.Max(0,d));
        public Frame Evaluate(Target[] notes,int j,int grade,int streak,double delta,double window,double now,bool timed){
            if(now<lastHit-.25)Reset();
            int rate=0;
            double gap=0;
            if(timed){
                // Centred one-second chart window and local forward space.
                double at=notes[j].Take;
                for(int k=j;k>=0&&notes[k].Take>at-.5;k--)rate++;
                for(int k=j+1;k<notes.Length&&notes[k].Take<=at+.5;k++)rate++;
                gap=j+1<notes.Length?notes[j+1].Take-at:1;
            }else{
                if(grade>0)history[cursor++%history.Length]=now;
                for(int k=0;k<Math.Min(cursor,history.Length);k++)if(now-history[k]<1)rate++;
                gap=now-lastHit;
            }
            var f=new Frame{Rate=rate,Count=streak,Grade=grade,Offset=delta,Gap=gap,Timed=timed,
                Combo=Unit(streak/50.0),Precision=grade<0?0:timed?Unit(1-Math.Abs(delta)/window):.68f,
                Density=.56f*Unit((rate-4)/6.0)+.44f*Unit((.20-gap)/.115)};
            if(grade<0){lastBell=lastAir=-10;return f;}
            lastHit=now;
            f.Edge=timed&&f.Precision>.05;
            // Leave each ten-note accent its own attack. Don't pile a bell onto it.
            bool accent=streak%10==0;
            if(accent)lastBell=now;
            f.Bloom=streak>10&&!accent&&now-lastBell>=.135+.185*f.Density;
            if(f.Bloom)lastBell=now;
            f.Air=streak>=10&&gap>=.146&&now-lastAir>=.32+.16*f.Density;
            if(f.Air)lastAir=now;
            return f;
        }
    }
}
