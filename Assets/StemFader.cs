// SPDX-License-Identifier: GPL-3.0-only
using System;
using UnityEngine;
namespace Sakura {
    // Each filter lives on its own 2D AudioSource. Publish both DSP boundaries as one snapshot.
    public sealed class StemFader:MonoBehaviour {
        sealed class Interval {
            public double on,off;
        }
        volatile Interval window;
        volatile int rate;
        volatile bool pluck;
        public volatile float Peak,BlockPeak;
        public volatile bool Silent;
        public void Prepare(bool isPluck){
            rate=AudioSettings.outputSampleRate;pluck=isPluck;window=null;Peak=BlockPeak=0;
        }
        public void Open(double on,double off){window=new Interval{on=on,off=off};}
        void OnAudioFilterRead(float[] data,int channels){
            var w=window;
            double now=AudioSettings.dspTime;
            if(w==null||rate<=0||now>=w.off||now+data.Length/(double)(rate*channels)<=w.on){
                BlockPeak=0;Array.Clear(data,0,data.Length);return;
            }
            double step=1.0/rate;bool fast=pluck;
            float peak=0;
            for(int i=0;i<data.Length;i+=channels,now+=step){
                float a=(float)FlowerScore.Envelope(now,w.on,w.off,fast);
                for(int c=0;c<channels;c++){
                    data[i+c]*=a;
                    peak=Math.Max(peak,Math.Abs(data[i+c]));
                }
            }
            BlockPeak=peak;
            if(peak>Peak)Peak=peak;
            if(Silent)Array.Clear(data,0,data.Length);
        }
    }
}
