using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// FloorTransition で使う 1F と 2F のシーンを、ビルド設定(Build Profiles のシーン一覧)に自動で登録する。
/// スクリプトの読み込み時に自動で実行されます。手動なら Tools > Floor Transition > シーンをビルド設定に登録。
/// </summary>
[InitializeOnLoad]
static class FloorTransitionBuildSetup
{
    static FloorTransitionBuildSetup()
    {
        EditorApplication.delayCall += () => Register(false);
    }

    [MenuItem("Tools/Floor Transition/シーンをビルド設定に登録")]
    static void RegisterFromMenu() { Register(true); }

    static void Register(bool verbose)
    {
        string[] need = { FloorTransition.StartScenePath, FloorTransition.NextScenePath };
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        var before = string.Join("|", list.ConvertAll(s => s.path + ":" + s.enabled));

        // 1F を 0 番、2F を 1 番にする(他のシーンはその後ろに残す)
        for (int i = need.Length - 1; i >= 0; i--)
        {
            string path = need[i];
            if (!File.Exists(path))
            {
                Debug.LogWarning("[FloorTransition] シーンが見つかりません: " + path);
                continue;
            }
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
        }

        var after = string.Join("|", list.ConvertAll(s => s.path + ":" + s.enabled));
        if (after != before)
        {
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[FloorTransition] ビルド設定に登録しました: " + string.Join(", ", need));
        }
        else if (verbose)
        {
            Debug.Log("[FloorTransition] すでに登録済みです: " + string.Join(", ", need));
        }
    }
}
