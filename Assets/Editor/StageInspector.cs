// SPDX-License-Identifier: GPL-3.0-only
using UnityEngine;
using UnityEditor;
using Sakura;
[CustomEditor(typeof(Stage))]
public class StageInspector:Editor {
    public override void OnInspectorGUI(){
        var s=(Stage)target;
        EditorGUILayout.LabelField("Sakura Strings", EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(Application.isPlaying && !s.CanPreviewBranch)){
            if(GUILayout.Button("Petal Rush  /  预览満開", GUILayout.Height(30)))
                EditorApplication.delayCall+=BranchEditor.PlayBloom;
            if(GUILayout.Button("Moonrise  /  预览自由乐句", GUILayout.Height(30)))
                EditorApplication.delayCall+=BranchEditor.PlayBranch;
        }
        if(Application.isPlaying && !s.CanPreviewBranch)
            EditorGUILayout.HelpBox("请断开实时输入后再预览。",MessageType.Info);
        EditorGUILayout.HelpBox(s.AudioReady?"Unity Audio  ·  已加载":"按 Play 后可以直接试听 Cue。连接输入后再拨弦。",MessageType.Info);
        using(new EditorGUI.DisabledScope(!s.AudioReady)){
            for(int j=0;j<StageAudio.Cues.Length;j+=3){
                GUILayout.BeginHorizontal();
                for(int i=j;i<j+3;i++){
                    string cue=StageAudio.Cues[i];
                    if(GUILayout.Button(cue))s.Preview(cue);
                }
                GUILayout.EndHorizontal();
            }
        }
        using(new EditorGUI.DisabledScope(!Application.isPlaying)){
            if(GUILayout.Button("示范回放  /  断开实时输入"))s.StartReplay();
        }
        if(Application.isPlaying) {
            if(GUILayout.Button("音效调试  /  Audio lab"))s.ToggleLab();
            EditorGUILayout.LabelField(s.MixInfo);
            Repaint();
        }
        DrawDefaultInspector();
    }
}
