// SPDX-License-Identifier: GPL-3.0-only
using System;
namespace Sakura {
    public sealed class FlowerScore {
        public const double Bar=240.0/154, Duration=4*Bar;
        public const int Required=48;
        public int Units,Triggers;
        public double Entry=double.PositiveInfinity,Exit;
        public bool Armed=>!double.IsInfinity(Entry);
        public bool Active(double t)=>t>=Entry&&t<Exit;
        public void Clear(){Units=Triggers=0;Entry=double.PositiveInfinity;Exit=0;}
        public void Advance(double t){
            if(Armed&&t>=Exit){Entry=double.PositiveInfinity;Units=0;}
        }
        public bool Note(int grade,double now){
            Advance(now);
            if(Armed)return false;
            double next=Math.Ceiling((now+.100)/Bar)*Bar;
            if(next>14*Bar+.0001)return false;
            Units=Math.Max(0,Units+(grade==2?2:grade==1?1:-6));
            if(Units<Required)return false;
            Entry=next;Exit=Math.Min(16*Bar,next+Duration);Triggers++;
            return true;
        }
        public static double Envelope(double t,double start,double end,bool pluck){
            if(t<start||t>=end)return 0;
            double f=Math.Min(1,Math.Min((t-start)/(pluck?.006:.24),(end-t)/(pluck?.29:.44)));
            return f*f*(3-2*f);
        }
    }
}
