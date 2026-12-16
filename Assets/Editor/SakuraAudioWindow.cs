// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine;
using UnityEditor;
using Sakura;

public sealed class SakuraAudioWindow:EditorWindow {
    readonly SakuraMonitorPanel panel=new SakuraMonitorPanel();
    SakuraAudioMonitor monitor;
    Vector2 scroll;
    double refresh;
    [MenuItem("Sakura/音频开发者模式",false,1)]
    public static void Open(){
        bool exists=HasOpenInstances<SakuraAudioWindow>();
        var win=GetWindow<SakuraAudioWindow>("桜弦  /  Audio Director");
        if(!exists){
            Rect main=EditorGUIUtility.GetMainWindowPosition();
            win.position=new Rect(main.xMax-556,main.y+76,510,Mathf.Min(725,main.height-130));
        }
        win.Show();
        win.Focus();
    }
    void OnEnable(){
        minSize=new Vector2(380,200);wantsMouseMove=true;
        EditorApplication.playModeStateChanged+=Changed;
    }
    void OnDisable(){EditorApplication.playModeStateChanged-=Changed;}
    void Changed(PlayModeStateChange state){
        if(state==PlayModeStateChange.EnteredPlayMode)
            EditorApplication.delayCall+=()=>EditorApplication.delayCall+=RaiseFloating;
    }
    internal static void RaiseFloating(){
        foreach(var win in Resources.FindObjectsOfTypeAll<SakuraAudioWindow>())
            if(!win.docked)win.Focus();
    }
    void Update(){
        if(EditorApplication.timeSinceStartup<refresh)return;
        refresh=EditorApplication.timeSinceStartup+(Application.isPlaying?.05:.35);
        if(!monitor)monitor=Object.FindFirstObjectByType<SakuraAudioMonitor>();
        Repaint();
    }
    void OnGUI(){
        EditorGUI.DrawRect(new Rect(0,0,position.width,position.height),new Color32(25,22,32,255));
        scroll=GUILayout.BeginScrollView(scroll);
        panel.Draw(monitor,false);
        GUILayout.EndScrollView();
    }
}
