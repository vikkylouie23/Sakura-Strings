// SPDX-License-Identifier: GPL-3.0-only
using UnityEditor;
using UnityEngine;
using System.IO;
using Sakura;

[InitializeOnLoad]
public static class BranchEditor {
    private const string Preview="SakuraStrings.Preview";
    private const string Label="Sakura Strings";
    static BranchEditor(){
        EditorApplication.updateMainWindowTitle+=info=>{
            if(!info.title.StartsWith(Label))info.title=Label+"   |   "+info.title;
        };
        EditorApplication.playModeStateChanged+=OnMode;
    }
    [MenuItem("Sakura/Preview · 満開")]
    public static void PlayBloom(){
        if(EditorApplication.isPlaying){Run(false,true);return;}
        Launch(false,true);
    }
    [MenuItem("Sakura/Preview · 自由乐句")]
    public static void PlayBranch(){
        if(EditorApplication.isPlaying){Run(false);return;}
        Launch(false);
    }
    public static void Verify(){Launch(true);}
    private static void Launch(bool verify,bool bloom=false){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        Make.OpenStage();
        if(!(Selection.activeGameObject && Selection.activeGameObject.GetComponent<Stage>()))return;
        SessionState.SetInt(Preview,bloom?3:verify?2:1);
        EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
    }
    private static void OnMode(PlayModeStateChange state){
        int task=SessionState.GetInt(Preview,0);
        if(state==PlayModeStateChange.EnteredEditMode)SessionState.EraseInt(Preview);
        if(task==0||state!=PlayModeStateChange.EnteredPlayMode)return;
        SessionState.EraseInt(Preview);
        EditorApplication.delayCall+=()=>Run(task==2,task==3);
    }
    private static void Run(bool verify,bool bloom=false){
        var stage=Object.FindFirstObjectByType<Stage>();
        if(stage==null||!stage.CanPreviewBranch){
            Debug.LogWarning("请打开 Sakura 场景并断开实时输入后再预览。");
            return;
        }
        Selection.activeGameObject=stage.gameObject;
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        if(verify){
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Build/qa"));
            Directory.CreateDirectory(folder);
            stage.StartCoroutine(stage.CheckEditorBranch(Path.Combine(folder,"Unity-花枝.png")));
        }else if(bloom)stage.PreviewBloom();
        else stage.PreviewBranch();
    }
}
