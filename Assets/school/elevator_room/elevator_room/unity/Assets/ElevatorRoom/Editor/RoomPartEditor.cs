// パーツを選ぶと出る Inspector。位置・回転・寸法・マテリアルを数値で編集し、ボタンで再生成。
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ElevatorRoom
{
    [CustomEditor(typeof(RoomPart))]
    [CanEditMultipleObjects]
    public class RoomPartEditor : Editor
    {
        const string AutoKey = "ElevatorRoom.AutoRebuild";

        public override void OnInspectorGUI()
        {
            if (targets.Length > 1) { MultiGUI(); return; }
            var rp = (RoomPart)target;
            var b = rp.Builder;
            if (rp.def == null) rp.def = new PartDef();
            rp.def.Sanitize();

            // ギズモで動かした分を定義へ取り込む
            if (rp.TransformDiffers()) { Undo.RecordObject(rp, "Transform取り込み"); rp.PullTransform(); }

            var d = rp.def;
            EditorGUILayout.LabelField(d.nameJp, EditorStyles.boldLabel);
            Color badge = d.source == RoomBuilderUtil.Measured ? new Color(0.55f, 0.8f, 0.55f)
                        : d.sourceDetail == "JIS規格" ? new Color(0.45f, 0.65f, 1f) : new Color(1f, 0.6f, 0.2f);
            var old = GUI.backgroundColor; GUI.backgroundColor = badge;
            EditorGUILayout.HelpBox(string.Format("{0}({1})  {2}\n変更の目安: {3}", d.source, d.sourceDetail, d.basis, d.tolerance),
                d.source == RoomBuilderUtil.Measured ? MessageType.Info : MessageType.Warning);
            GUI.backgroundColor = old;
            if (rp.IsArrayInstance)
                EditorGUILayout.HelpBox(string.Format("繰り返しパーツ「{0}」の {1} 番目。変更は個別上書き(overrides)として保存されます。", rp.arrayName, rp.arrayIndex), MessageType.None);
            if (b == null) EditorGUILayout.HelpBox("親に RoomBuilder がありません。", MessageType.Error);

            EditorGUI.BeginChangeCheck();
            var name = EditorGUILayout.TextField("名前", d.name);
            var nameJp = EditorGUILayout.TextField("日本語名", d.nameJp);
            int ti = System.Array.IndexOf(RoomBuilderUtil.TypeOptions, d.type);
            ti = EditorGUILayout.Popup("形状の種類", Mathf.Max(0, ti), RoomBuilderUtil.TypeOptions);
            var cat = EditorGUILayout.TextField("カテゴリ(フォルダ)", d.category);
            EditorGUILayout.Space();
            var pos = EditorGUILayout.Vector3Field("位置 (m)", V3(d.position));
            var rot = EditorGUILayout.Vector3Field("回転 (度)", V3(d.rotation));
            string type = RoomBuilderUtil.TypeOptions[ti];
            string sizeLabel = type == "cylinder" ? "寸法 (直径, 長さ, 直径)" : "寸法 (幅X, 高さY, 奥行Z)";
            var size = EditorGUILayout.Vector3Field(sizeLabel, V3(d.size));
            float border = d.border; bool openBottom = d.openBottom; int seg = d.segments;
            Vector2 hole = new Vector2(d.hole[0], d.hole[1]), hoff = new Vector2(d.holeOffset[0], d.holeOffset[1]);
            if (type == "frame")
            {
                border = EditorGUILayout.FloatField("枠幅 (m)", d.border);
                openBottom = EditorGUILayout.Toggle("下辺なし", d.openBottom);
            }
            if (type == "panelWithHole")
            {
                hole = EditorGUILayout.Vector2Field("穴 (幅, 高さ)", hole);
                hoff = EditorGUILayout.Vector2Field("穴の中心 (X, Y)", hoff);
            }
            if (type == "cylinder") seg = EditorGUILayout.IntSlider("分割数", d.segments, 3, 48);

            string mat = d.material;
            if (b != null && b.config.materials.Count > 0)
            {
                var names = b.config.materials.ConvertAll(m => m.name).ToArray();
                var labels = b.config.materials.ConvertAll(m => m.name + "  (" + m.nameJp + ")").ToArray();
                int mi = System.Array.IndexOf(names, d.material);
                mi = EditorGUILayout.Popup("マテリアル", Mathf.Max(0, mi), labels);
                mat = names[mi];
            }
            else mat = EditorGUILayout.TextField("マテリアル", d.material);

            EditorGUILayout.Space();
            int si = Mathf.Max(0, System.Array.IndexOf(RoomBuilderUtil.SourceOptions, d.source));
            si = EditorGUILayout.Popup("実測か推定か", si, RoomBuilderUtil.SourceOptions);
            int sdi = Mathf.Max(0, System.Array.IndexOf(RoomBuilderUtil.SourceDetailOptions, d.sourceDetail));
            sdi = EditorGUILayout.Popup("根拠の種類", sdi, RoomBuilderUtil.SourceDetailOptions);
            var basis = EditorGUILayout.TextField("根拠", d.basis);
            var tol = EditorGUILayout.TextField("変更してよい範囲", d.tolerance);

            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObjects(new Object[] { rp, rp.transform }, "パーツ編集");
                if (!rp.IsArrayInstance) d.name = name;
                d.nameJp = nameJp; d.type = type; d.category = cat;
                d.position = A(pos); d.rotation = A(rot); d.size = A(size);
                d.border = border; d.openBottom = openBottom; d.segments = seg;
                d.hole = new[] { hole.x, hole.y }; d.holeOffset = new[] { hoff.x, hoff.y };
                d.material = mat; d.source = RoomBuilderUtil.SourceOptions[si];
                d.sourceDetail = RoomBuilderUtil.SourceDetailOptions[sdi]; d.basis = basis; d.tolerance = tol;
                rp.ApplyTransform();       // 位置・回転は即時反映
                EditorUtility.SetDirty(rp);
                if (EditorPrefs.GetBool(AutoKey, false)) RoomBuilderUtil.ApplyPart(rp, true);
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("位置・回転はすぐ反映。寸法・形状・マテリアルは「このパーツだけ再生成」で反映します。", MessageType.None);
            EditorPrefs.SetBool(AutoKey, EditorGUILayout.ToggleLeft("値を変えたら自動で再生成", EditorPrefs.GetBool(AutoKey, false)));

            using (new EditorGUI.DisabledScope(b == null))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("このパーツだけ再生成", GUILayout.Height(28))) RoomBuilderUtil.RebuildPart(rp);
                    if (GUILayout.Button("全体を再生成", GUILayout.Height(28))) RoomBuilderUtil.RebuildAll(b);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("設定ファイルに保存")) RoomBuilderUtil.Save(b);
                    if (GUILayout.Button("このパーツのOBJを書き出し…"))
                    {
                        string f = EditorUtility.SaveFolderPanel("OBJ 書き出し先", RoomBuilderUtil.ProjectRoot, "ElevatorRoom_OBJ");
                        if (!string.IsNullOrEmpty(f)) RoomBuilderUtil.ExportObj(b, f, new[] { rp });
                    }
                }
                if (rp.IsArrayInstance && GUILayout.Button("単独パーツに切り離す(繰り返し定義から外す)"))
                    RoomBuilderUtil.DetachFromArray(rp);
            }
        }

        void MultiGUI()
        {
            EditorGUILayout.HelpBox(targets.Length + " 個のパーツを選択中", MessageType.None);
            if (GUILayout.Button("選択したパーツを再生成", GUILayout.Height(28)))
            {
                Undo.SetCurrentGroupName("選択パーツを再生成");
                int g = Undo.GetCurrentGroup();
                foreach (var t in targets) RoomBuilderUtil.ApplyPart((RoomPart)t, true);
                Undo.CollapseUndoOperations(g);
            }
            var b = ((RoomPart)target).Builder;
            if (b != null && GUILayout.Button("全体を再生成")) RoomBuilderUtil.RebuildAll(b);
            if (b != null && GUILayout.Button("設定ファイルに保存")) RoomBuilderUtil.Save(b);
        }

        static Vector3 V3(float[] a) { return new Vector3(a[0], a[1], a[2]); }
        static float[] A(Vector3 v) { return new[] { v.x, v.y, v.z }; }
    }
}
