// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Globalization;
namespace Sakura {
public struct Target {
    public int String,Fret,Midi;
    public double Beat,Take;
    public string Label,Tech; public double Length;
}
public class Chart {
    public readonly Target[] Notes;
    public readonly int[] Result;
    public int Next,Streak,Best,Perfect,Good,Miss;
    public double Window=.115,Exact=.056,Cents=65;
    public Action<int,int,double> Feedback;
    public Chart(string text){
        var rows=text.Trim().Split('\n'); Notes=new Target[rows.Length];Result=new int[rows.Length];
        for(int i=0;i<rows.Length;i++){
            var p=rows[i].Split(' ');
            Notes[i]=new Target{Length=p.Length>5?double.Parse(p[5],CultureInfo.InvariantCulture):0,Tech=p.Length>6?p[6]:"",String=int.Parse(p[0]),Fret=int.Parse(p[1]),Label=p[1],Midi=int.Parse(p[2]),Beat=double.Parse(p[3],CultureInfo.InvariantCulture),Take=double.Parse(p[4],CultureInfo.InvariantCulture)};
        }
    }
    public void Reset(){Array.Clear(Result,0,Result.Length);Next=Streak=Best=Perfect=Good=Miss=0;}
    public bool Play(double at,double midi,bool wait){
        int sel=-1;double cost=double.PositiveInfinity;
        for(int i=Next;i<Notes.Length;i++){
            var note=Notes[i];if(!wait&&note.Take>at+Window)break;
            double err=Math.Abs(midi-note.Midi)*100;
            double dt=wait?0:Math.Abs(note.Take-at);
            if(Result[i]==0&&err<=Cents&&dt<=Window && (dt+err*.00065)<cost){sel=i;cost=dt+err*.00065;}
            if(wait)break;
        }
        if(sel<0)return false;
        double delta=wait?0:at-Notes[sel].Take;
        // Once a later note is unambiguously played, retire older missed targets first.
        for(int i=Next;i<sel;i++)if(Result[i]==0)Finish(i,-1,0);
        Finish(sel,Math.Abs(delta)<=Exact?2:1,delta);
        return true;
    }
    public void Skip(){if(Next<Notes.Length)Finish(Next,-1,0);}
    public void Expire(double now){
        while(Next<Notes.Length&&now>Notes[Next].Take+Window+.052)Finish(Next,-1,0);
    }
    private void Finish(int j,int grade,double delta){
        Result[j]=grade;
        if(grade<0){Streak=0;Miss++;}else{if(grade==2)Perfect++;else Good++;Best=Math.Max(Best,++Streak);}
        while(Next<Result.Length&&Result[Next]!=0)Next++;
        Feedback?.Invoke(j,grade,delta);
    }
}
}
