// SPDX-License-Identifier: GPL-3.0-only
using System;
namespace Sakura {
    // Pitch contours only. The chart determines the expected gesture, not its fingering.
    public sealed class Expression {
        public const double FreeStart=16.386,Return=19.488825;
        public static bool Free(double at)=>at>=FreeStart&&at<Return-.115;
        public int Honors,FreeNotes;
        public Action<string> Award;
        int focus=-1,phase;
        double continuous=-1,last=-10,from,until;
        bool touched;
        public void Reset(){focus=-1;phase=Honors=FreeNotes=0;continuous=-1;last=-10;touched=false;}
        public void Anchor(Target n,int grade){
            if(grade>0&&Math.Abs(n.Take-Return)<.002&&FreeNotes>=2)Earn("FREE PHRASE");
        }
        void Earn(string name){Honors++;Award?.Invoke(name);}
        public void Trace(Chart c,double at,double pitch){
            if(Free(at))return;
            if(at>until){
                int next=focus+1;
                while(next<c.Notes.Length){
                    Target n=c.Notes[next];
                    if((n.Tech=="bend"||n.Tech=="slide"||n.Length>=.38)&&n.Take+.06>at)break;
                    next++;
                }
                focus=next;
                if(focus>=c.Notes.Length){until=double.PositiveInfinity;return;}
                Target target=c.Notes[focus];from=target.Take-.065;
                until=target.Take+(target.Tech=="slide"?.235:target.Length+.035);
                continuous=-1;phase=0;touched=false;
            }
            if(focus<0||focus>=c.Notes.Length||at<from||touched)return;
            var note=c.Notes[focus];
            if(at-last>.048){phase=0;continuous=-1;}
            last=at;
            double d=pitch-note.Midi;
            if(note.Tech=="slide"||note.Tech=="bend"){
                double dest=note.Tech=="bend"?2:c.Notes[focus+1].Midi-note.Midi;
                if(Math.Abs(dest)<1)return;
                if(phase==0&&Math.Abs(d)<.54){
                    phase=1;
                    if(c.Next==focus&&Math.Abs(at-note.Take)<=c.Window)c.Play(at,pitch,false);
                }else if(phase==1&&d/dest>.27&&d/dest<.78)phase=2;
                else if(phase==2&&Math.Abs(d-dest)<.36&&at>=note.Take){
                    touched=true;Earn(note.Tech=="bend"?"BEND":"SLIDE");
                }
            }else if(Math.Abs(d)<=.69){
                if(continuous<0)continuous=at;
                if(at-continuous>=Math.Min(.44,.56*note.Length)&&c.Result[focus]>0){touched=true;Earn("HOLD");}
            }else continuous=-1;
        }
    }
}
