// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine;
namespace Sakura {
public partial class Stage {
    private const float FreeEnd=(float)Expression.Return-.115f;
    private const float FreeFrom=(float)Expression.FreeStart;
    private const float BranchOrigin=240,BranchTop=1120;
    private const float ClusterGap=.105f;
    private struct Blossom {
        public float at, pitch, last;
        public int count;
    }
    private readonly Blossom[] blossoms=new Blossom[32];
    private int pen;
    private void TraceFree(double at,double pitch){
        // Preserve every strike for the game. Rapid ornaments share a blossom on screen.
        float t=(float)at;
        if(pen>0 && t-blossoms[pen-1].at<ClusterGap){
            blossoms[pen-1].last=t;
            blossoms[pen-1].count++;
        }else if(pen<blossoms.Length){
            blossoms[pen++]=new Blossom{at=t,last=t,pitch=(float)pitch,count=1};
        }
    }
    private static float BranchY(float local){
        float u=(770-local)/720;
        return BranchTop+178-99*u+17*Mathf.Sin(8*u)+9*Mathf.Sin(18*u);
    }
    private void PrintBranch(Rect uv,Vector2 pos,float w,float h,float angle,float alpha){
        var old=GUI.matrix;
        if(angle!=0)GUI.matrix=old*Matrix4x4.TRS(new Vector3(pos.x,pos.y,0),Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(new Vector3(-pos.x,-pos.y,0));
        GUI.color=Alpha(Color.white,alpha);
        GUI.DrawTextureWithTexCoords(new Rect(pos.x-w*.5f,pos.y-h*.5f,w,h),bough,uv);
        GUI.matrix=old;GUI.color=Color.white;
    }
    private void OpenFlower(Vector2 pos,float diameter,float angle,float alpha,bool blush){
        PrintBranch(new Rect((blush?170:10)/800f,10/440f,140/800f,140/440f),pos,diameter,diameter,angle,alpha);
    }
    private void DrawBranch(){
        if(!ai||!Timed||labOpen||options||pen==0||clock<FreeFrom||clock>=Expression.Return+.12f||bough==null)return;
        float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(FreeEnd-.08f,FreeEnd+.22f,clock));
        // The clock drives the reveal. Stopping the phrase leaves the branch where it grew.
        float travel=Mathf.Min(blossoms[pen-1].at+.24f,clock+.11f);
        float left=Mathf.Lerp(769,22,Mathf.InverseLerp(FreeFrom,FreeEnd,travel));
        float width=783-left;
        PrintBranch(new Rect(left/800,174/440f,width/800,266/440f),
            new Vector2(BranchOrigin+left+width*.5f,BranchTop+133),width,266,0,fade);
        for(int i=0;i<pen;i++){
            Blossom note=blossoms[i];
            float age=clock-note.at;
            if(age<0)continue;
            float open=reduced?1:1-Mathf.Pow(1-Mathf.Clamp01((age+.012f)/.155f),3);
            float flash=reduced?0:Mathf.Clamp01(1-(clock-note.last)/.26f);
            float local=735-659*Mathf.InverseLerp(FreeFrom,FreeEnd,note.at);
            Vector2 origin=new Vector2(BranchOrigin+local,BranchY(local));
            float height=Mathf.Clamp(1255-(note.pitch-67)*11,1148,1362);
            // Alternate nearby buds across the twig so repeated pitches don't overlap.
            float delta=height-origin.y;
            if(Mathf.Abs(delta)<32)delta=(i%2==0?-34:34)+delta*.24f;
            Vector2 twig=new Vector2(-22-Mathf.Repeat(17*i,23),delta);
            Vector2 tip=origin+twig*open;
            float size=(i%3==0?65:47)+6*Mathf.Min(2,note.count-1);
            size*=open*(1+.2f*flash);
            float rot=Mathf.Atan2(twig.y,twig.x)*Mathf.Rad2Deg;
            if(open>.05f)PrintBranch(new Rect(343/800f,14/440f,140/800f,128/440f),
                (origin+tip)*.5f,twig.magnitude*open*1.11f,Mathf.Min(83,twig.magnitude)*open,rot,fade);
            if(!reduced){
                Image(glow,tip.x,tip.y,145,131,Alpha(Rose,(.38f+.61f*flash)*fade));
                if(flash>0)Art("star",tip.x+21,tip.y-18,.54f*flash,fade*flash,age*170);
                float fly=clock-note.last;
                if(fly>0&&fly<.56f){
                    Art(leaves[i%3],tip.x+91*fly,tip.y-190*fly+255*fly*fly,.23f,
                        fade*(1-fly/.56f),fly*280+i*51,.72f);
                }
            }
            OpenFlower(tip,size,37*i+24*open,fade,i%3!=0);
            if(note.count>1||i%3==0){
                Vector2 side=Vector2.Lerp(origin,tip,.46f)+new Vector2(12,9)*open;
                OpenFlower(side,size*.51f,59*i,fade,i%3==0);
            }
        }
    }
    private void FlowerClock(float progress){
        if(bough==null||Event.current.type!=EventType.Repaint)return;
        for(int i=0;i<7;i++){
            float f=Mathf.Clamp01(progress*7-i);
            Vector2 p=new Vector2(540+(i-3)*43,798-(i-3)*(i-3)*3.6f);
            if(f==0)Art("unlit",p.x,p.y,.28f,.67f);
            else OpenFlower(p,31+(reduced?0:8*Mathf.Sin(f*Mathf.PI)),18*i,1,true);
        }
    }
}
}
