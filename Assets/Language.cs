// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Sakura {
public partial class Stage {
    const string LanguageKey="SakuraStrings.Language";
    readonly Dictionary<string,string[]> words=new Dictionary<string,string[]>();
    string[] languages;
    int language,statusCode;
    bool menuOpen;
    string DeviceName=>Apollo.Device=="MIC 1"?(selectedKey==""&&selectedInput==0?"MIC 1":"CH "+(selectedInput+1)):T("input.system");
    string T(string key)=>key==""?"":words[key][language];
    const int FixedDefaultFace=-1;
    static int Face(int index)=>index==1?3:index==3?4:FixedDefaultFace;
    void InitLanguages(){
        var rows=Resources.Load<TextAsset>("UIStrings").text.Split('\n');
        languages=rows[0].TrimEnd('\r').Split('|')[1..];
        for(int i=1;i<rows.Length;i++){
            var line=rows[i].TrimEnd('\r');
            if(line.Length==0)continue;
            string[] parts=line.Split('|');
            if(parts.Length!=languages.Length+1)throw new FormatException(parts[0]);
            words.Add(parts[0],parts[1..]);
        }
        language=ReadLanguage(LanguageKey);
    }
    int ReadLanguage(string key)=>Math.Max(0,Array.IndexOf(languages,PlayerPrefs.GetString(key,"en")));
    void ChooseLanguage(int index,string key=LanguageKey){
        menuOpen=false;
        language=index;
        PlayerPrefs.SetString(key,languages[index]);
        PlayerPrefs.Save();
    }
    int Fit(string s,int size,float maxWidth,int style=0){
        float width=Width(s,size,style);
        return width<=maxWidth?size:Mathf.Max(1,Mathf.FloorToInt(maxWidth*size/width));
    }
    void LanguageMenu(){
        var button=new Rect(918,17,114,106);
        var panel=new Rect(436,204,596,826);
        var evt=Event.current;
        bool hover=button.Contains(evt.mousePosition);
        if(GUI.Button(button,GUIContent.none,GUIStyle.none))menuOpen=!menuOpen;
        Art(menuOpen||hover?"vermilion":"lacquer",975,70,.86f,1,0,.43f);
        if(menuOpen){
            for(int d=-1;d<=1;d+=2)Image(Texture2D.whiteTexture,975,70,59,6,Milk,d*45);
        }else for(int j=-1;j<=1;j++)Block(950,67+16*j,50,6,Milk);
        if(!menuOpen)return;
        if((evt.type==EventType.MouseDown&&!panel.Contains(evt.mousePosition)&&!hover)
          ||(evt.type==EventType.KeyDown&&evt.keyCode==KeyCode.Escape)){
            menuOpen=false;evt.Use();return;
        }
        Block(0,140,1080,1780,Alpha(Ink,.42f));
        Block(446,216,596,826,Alpha(Ink,.65f));
        Block(436,204,596,826,Gold);
        Block(439,207,590,820,Ink);
        Block(448,216,572,802,Hex("9e5166"));
        Block(450,218,568,798,Hex("30162e"));
        for(int sign=-1;sign<=1;sign+=2){
            float x=734+sign*211;
            Block(x-36,280,72,2,Gold);
            Art("bud",x,281,.5f);
        }
        Label(T("menu.language"),734,281,46,Gold);
        for(int i=0;i<languages.Length;i++){
            var row=new Rect(472,348+i*129,524,113);
            bool active=language==i,over=row.Contains(evt.mousePosition);
            float y=row.center.y;
            Art(active||over?"vermilion":"lacquer",734,y,.91f,1,0,1.85f);
            // Use each language's own font even if a different UI language is active.
            Label(words["menu.name"][i],734,y,42,active?Hex("fff0bf"):Milk,Face(i));
            if(active){
                Image(Texture2D.whiteTexture,904,y+6,20,6,Milk,45);
                Image(Texture2D.whiteTexture,922,y-1,39,6,Milk,-51);
            }
            if(GUI.Button(row,GUIContent.none,GUIStyle.none)){
                ChooseLanguage(i);
                return;
            }
        }
        Block(492,867,484,2,Alpha(Gold,.52f));
        if(Btn(T("lab.title"),478,887,512,labOpen,true,38,100)){
            menuOpen=false;ToggleLab();
        }
    }
    IEnumerator CheckLanguages(){
        const string key=LanguageKey+".QA";
        string savedStatus=status;
        for(int i=0;i<languages.Length;i++){
            ChooseLanguage(i,key);
            if(ReadLanguage(key)!=i)throw new InvalidOperationException(languages[i]);
            foreach(var view in new[]{"home","menu","settings","status"}){
                options=view=="settings";menuOpen=view=="menu";
                status=view=="status"?"input.lost":"";
                yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(debugDir,view+"-"+i+".png"));
                yield return new WaitForSeconds(.11f);
            }
        }
        PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();
        language=0;options=menuOpen=false;status=savedStatus;
        Debug.Log("Language check "+string.Join(", ",languages));
    }
}
}
