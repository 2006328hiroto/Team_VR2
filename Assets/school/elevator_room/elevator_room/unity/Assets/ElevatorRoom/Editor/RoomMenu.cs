// メニュー: Tools > Elevator Room
using UnityEditor;
using UnityEngine;

namespace ElevatorRoom
{
    public static class RoomMenu
    {
        const string Root = "Tools/Elevator Room/";

        [MenuItem(Root + "設定ファイル(JSON)から生成…", false, 1)]
        static void CreateFromJson()
        {
            string def = Application.dataPath + "/ElevatorRoom/Config";
            string f = EditorUtility.OpenFilePanel("設定ファイル(JSON)を選択", def, "json");
            if (string.IsNullOrEmpty(f)) return;
            try { RoomBuilderUtil.CreateFromJson(f); }
            catch (System.Exception e) { EditorUtility.DisplayDialog("読み込み失敗", e.Message, "OK"); }
        }

        [MenuItem(Root + "同梱の設定で生成", false, 2)]
        static void CreateDefault()
        {
            try { RoomBuilderUtil.CreateFromJson(RoomBuilderUtil.FullPath("Assets/ElevatorRoom/Config/elevator_room.json")); }
            catch (System.Exception e) { EditorUtility.DisplayDialog("読み込み失敗", e.Message, "OK"); }
        }

        [MenuItem(Root + "全体を再生成", false, 20)]
        static void RebuildAll() { var b = Need(); if (b) RoomBuilderUtil.RebuildAll(b); }

        [MenuItem(Root + "設定ファイルを読み直して生成", false, 21)]
        static void Reload() { var b = Need(); if (b) RoomBuilderUtil.BuildFromJson(b); }

        [MenuItem(Root + "設定ファイルに保存", false, 22)]
        static void Save() { var b = Need(); if (b) RoomBuilderUtil.Save(b); }

        [MenuItem(Root + "OBJ を書き出し…", false, 40)]
        static void Export()
        {
            var b = Need(); if (!b) return;
            string f = EditorUtility.SaveFolderPanel("OBJ 書き出し先", RoomBuilderUtil.ProjectRoot, "ElevatorRoom_OBJ");
            if (!string.IsNullOrEmpty(f)) RoomBuilderUtil.ExportObj(b, f);
        }

        [MenuItem(Root + "推定パーツの色分け 切替", false, 41)]
        static void ToggleHighlight()
        {
            var b = Need(); if (!b) return;
            Undo.RecordObject(b, "色分け切替");
            b.highlightEstimated = !b.highlightEstimated;
            RoomBuilderUtil.RefreshAllMaterials(b);
        }

        static RoomBuilder Need()
        {
            var b = RoomBuilderUtil.FindBuilder();
            if (b == null) EditorUtility.DisplayDialog("Elevator Room", "シーンに RoomBuilder がありません。先に「設定ファイル(JSON)から生成」を実行してください。", "OK");
            return b;
        }
    }
}
