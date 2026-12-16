// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
namespace Sakura {
    public sealed class Calibration {
        const double Tick=.6;
        public const double Finish=7.2;
        readonly double[] offsets=new double[8];
        public int Count{get;private set;}
        public int Suggestion{get;private set;}
        public bool Stable{get;private set;}
        public void Reset(){Stable=false;Count=0;for(int i=0;i<8;i++)offsets[i]=double.NaN;}
        public void Add(double t){
            int index=(int)Math.Round(t/Tick)-4;
            double dt=t-(index+4)*Tick;
            if(index<0||index>=8||Math.Abs(dt)>.18||!double.IsNaN(offsets[index]))return;
            offsets[index]=dt*1000;Count++;
        }
        static double Median(List<double> v){v.Sort();return .5*(v[(v.Count-1)/2]+v[v.Count/2]);}
        public void Compute(){
            if(Count<5)return;
            var valid=new List<double>();
            foreach(var dt in offsets)if(!double.IsNaN(dt))valid.Add(dt);
            double mid=Median(valid);
            for(int i=0;i<valid.Count;i++)valid[i]=Math.Abs(valid[i]-mid);
            Stable=Median(valid)<=32&&Math.Abs(mid)<=150;
            Suggestion=(int)Math.Round(mid);
        }
    }
}
