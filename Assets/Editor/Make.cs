// SPDX-License-Identifier: GPL-3.0-only
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public static class Make {
    [MenuItem("Sakura/Open portrait stage")]
    public static void OpenStage(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Sakura.unity");
        Selection.activeGameObject=GameObject.Find("Sakura");
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
    public static void Export(){
        Directory.CreateDirectory("Build");
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Sakura.unity"},Path.GetFullPath("Build/Sakura.app"),BuildTarget.StandaloneOSX,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception(report.summary.result.ToString());
    }
}
