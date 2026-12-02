// 部屋ルート(RoomBuilder)の Inspector。読み込み・全体再生成・保存・OBJ書き出し・マテリアル/繰り返し定義の編集。
using UnityEditor;
using UnityEngine;

namespace ElevatorRoom
{
    [CustomEditor(typeof(RoomBuilder))]
    public class RoomBuilderEditor : Editor
    {
        bool showMats, showArrays;

        public override void OnInspectorGUI()
        {
            var b = (RoomBuilder)target;
            var cfg = b.config;
            EditorGUILayout.LabelField(string.IsNullOrEmpty(cfg.meta.nameJp) ? "Elevator Room" : cfg.meta.nameJp, EditorStyles.boldLabel);
            if (cfg.room != null && cfg.room.width > 0)
                EditorGUILayout.HelpBox(string.Format("かご内寸 {0} × {1} × 高さ {2} m ({3})\n{4}", cfg.room.width, cfg.room.depth, cfg.room.height,
                    cfg.room.source, cfg.room.basis), MessageType.Info);

            EditorGUI.BeginChangeCheck();
            using (new EditorGUILayout.HorizontalScope())
            {
                var p = EditorGUILayout.TextField("設定ファイル", b.jsonPath);
                if (p != b.jsonPath) { Undo.RecordObject(b, "パス変更"); b.jsonPath = p; }
                if (GUILayout.Button("…", GUILayout.Width(26)))
                {
                    string f = EditorUtility.OpenFilePanel("設定ファイル(JSON)", Application.dataPath, "json");
                    if (!string.IsNullOrEmpty(f)) { Undo.RecordObject(b, "パス変更"); b.jsonPath = RoomBuilderUtil.ToProjectRelative(f); }
                }
            }
            var mf = EditorGUILayout.TextField("マテリアル保存先", b.materialFolder);
            var hl = EditorGUILayout.Toggle("推定パーツを色分け", b.highlightEstimated);
            var col = EditorGUILayout.Toggle("コライダーを付ける", b.addColliders);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(b, "設定変更");
                bool hlChanged = hl != b.highlightEstimated, colChanged = col != b.addColliders;
                b.materialFolder = mf; b.highlightEstimated = hl; b.addColliders = col;
                if (hlChanged) RoomBuilderUtil.RefreshAllMaterials(b);
                if (colChanged) RoomBuilderUtil.RebuildAll(b);
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("設定ファイルを読み込んで全体を生成", GUILayout.Height(28)))
            {
                if (EditorUtility.DisplayDialog("全体を生成", "シーン上の未保存の編集は破棄されます(Undoで戻せます)。続けますか?", "生成", "キャンセル"))
                {
                    try { RoomBuilderUtil.BuildFromJson(b); }
                    catch (System.Exception e) { EditorUtility.DisplayDialog("読み込み失敗", e.Message, "OK"); }
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("全体を再生成(現在の値)", GUILayout.Height(24))) RoomBuilderUtil.RebuildAll(b);
                if (GUILayout.Button("マテリアル更新", GUILayout.Height(24))) RoomBuilderUtil.RefreshAllMaterials(b);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("設定ファイルに保存")) RoomBuilderUtil.Save(b);
                if (GUILayout.Button("名前を付けて保存…"))
                {
                    string f = EditorUtility.SaveFilePanel("設定ファイルを保存", Application.dataPath, "elevator_room", "json");
                    if (!string.IsNullOrEmpty(f)) RoomBuilderUtil.Save(b, f);
                }
            }
            if (GUILayout.Button("OBJ を書き出し(パーツ別+結合)…"))
            {
                string f = EditorUtility.SaveFolderPanel("OBJ 書き出し先", RoomBuilderUtil.ProjectRoot, "ElevatorRoom_OBJ");
                if (!string.IsNullOrEmpty(f)) RoomBuilderUtil.ExportObj(b, f);
            }

            int n = 0, est = 0;
            foreach (var rp in b.GetComponentsInChildren<RoomPart>(true)) { n++; if (rp.IsEstimated) est++; }
            EditorGUILayout.LabelField(string.Format("パーツ {0} 個(うち推定 {1} 個)", n, est));

            // ---- materials
            showMats = EditorGUILayout.Foldout(showMats, "マテリアル(色は写真から採取)", true);
            if (showMats)
            {
                EditorGUI.BeginChangeCheck();
                foreach (var m in cfg.materials)
                {
                    EditorGUILayout.LabelField(m.name + "  " + m.nameJp, EditorStyles.miniBoldLabel);
                    EditorGUI.indentLevel++;
                    var c = EditorGUILayout.ColorField("色", RoomBuilderUtil.HexToColor(m.color));
                    var met = EditorGUILayout.Slider("メタリック", m.metallic, 0, 1);
                    var sm = EditorGUILayout.Slider("スムース", m.smoothness, 0, 1);
                    var em = EditorGUILayout.Slider("発光", m.emission, 0, 5);
                    var al = EditorGUILayout.Slider("不透明度", m.alpha, 0, 1);
                    EditorGUI.indentLevel--;
                    string hex = RoomBuilderUtil.ColorToHex(c);
                    if (hex != m.color.ToUpperInvariant() || met != m.metallic || sm != m.smoothness || em != m.emission || al != m.alpha)
                    {
                        Undo.RecordObject(b, "マテリアル編集");
                        m.color = hex; m.metallic = met; m.smoothness = sm; m.emission = em; m.alpha = al;
                    }
                }
                if (EditorGUI.EndChangeCheck()) RoomBuilderUtil.RefreshAllMaterials(b);
            }

            // ---- arrays
            showArrays = EditorGUILayout.Foldout(showArrays, "繰り返しパーツの定義(個数・間隔)", true);
            if (showArrays)
            {
                foreach (var a in cfg.arrays)
                {
                    EditorGUILayout.LabelField(a.name + "  " + a.nameJp, EditorStyles.miniBoldLabel);
                    EditorGUI.indentLevel++;
                    EditorGUI.BeginChangeCheck();
                    int count = EditorGUILayout.IntField("個数", a.count);
                    var step = EditorGUILayout.Vector3Field("間隔 (m)", new Vector3(a.step[0], a.step[1], a.step[2]));
                    var pos = EditorGUILayout.Vector3Field("1個目の位置", new Vector3(a.position[0], a.position[1], a.position[2]));
                    var size = EditorGUILayout.Vector3Field("寸法(共通)", new Vector3(a.size[0], a.size[1], a.size[2]));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(b, "繰り返し定義の編集");
                        a.count = Mathf.Max(0, count);
                        a.step = new[] { step.x, step.y, step.z };
                        a.position = new[] { pos.x, pos.y, pos.z };
                        a.size = new[] { size.x, size.y, size.z };
                    }
                    if (GUILayout.Button("この定義で作り直す(個別の上書きは維持)")) RoomBuilderUtil.ReexpandArray(b, a);
                    EditorGUI.indentLevel--;
                }
                EditorGUILayout.HelpBox("個別に動かしたパーツの上書きを残したまま作り直すには、先に「設定ファイルに保存」してください。", MessageType.None);
            }
        }
    }
}
