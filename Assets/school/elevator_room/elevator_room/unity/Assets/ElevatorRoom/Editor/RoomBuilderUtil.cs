// 生成・再生成・保存・マテリアル作成・OBJ書き出し(エディタ専用)。すべて Undo 対応。
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElevatorRoom
{
    public static class RoomBuilderUtil
    {
        public const string Measured = "実測";
        public const string Estimated = "推定";
        public static readonly string[] SourceOptions = { Measured, Estimated };
        public static readonly string[] SourceDetailOptions = { "写真比率", "JIS規格", "目視推定" };
        public static readonly string[] TypeOptions = { "box", "cylinder", "frame", "panelWithHole" };
        static readonly Color TintJis = new Color(0.35f, 0.62f, 1f);
        static readonly Color TintEye = new Color(1f, 0.55f, 0.1f);

        // ------------------------------------------------------------------ paths / load

        public static string ProjectRoot { get { return Directory.GetParent(Application.dataPath).FullName; } }

        public static string FullPath(string p)
        {
            if (string.IsNullOrEmpty(p)) return p;
            return Path.IsPathRooted(p) ? p : Path.Combine(ProjectRoot, p);
        }

        public static string ToProjectRelative(string full)
        {
            string root = ProjectRoot.Replace('\\', '/').TrimEnd('/') + "/";
            string f = full.Replace('\\', '/');
            return f.StartsWith(root) ? f.Substring(root.Length) : f;
        }

        public static RoomConfig LoadConfig(string path)
        {
            string full = FullPath(path);
            if (!File.Exists(full)) throw new FileNotFoundException("設定ファイルが見つかりません: " + full);
            var cfg = JsonUtility.FromJson<RoomConfig>(File.ReadAllText(full, Encoding.UTF8));
            if (cfg.parts == null) cfg.parts = new List<PartDef>();
            if (cfg.arrays == null) cfg.arrays = new List<ArrayDef>();
            if (cfg.materials == null) cfg.materials = new List<MaterialDef>();
            if (cfg.meta == null) cfg.meta = new RoomMeta();
            if (cfg.room == null) cfg.room = new RoomDims();
            foreach (var p in cfg.parts) p.Sanitize();
            foreach (var a in cfg.arrays)
            {
                a.Sanitize();
                if (a.step == null || a.step.Length != 3) a.step = new float[3];
                if (a.overrides == null) a.overrides = new List<PartOverride>();
            }
            return cfg;
        }

        // ------------------------------------------------------------------ create / build

        public static RoomBuilder CreateFromJson(string path)
        {
            var go = new GameObject("ElevatorRoom");
            Undo.RegisterCreatedObjectUndo(go, "エレベーター生成");
            var b = go.AddComponent<RoomBuilder>();
            b.jsonPath = ToProjectRelative(path);
            BuildFromJson(b);
            Selection.activeGameObject = go;
            return b;
        }

        /// <summary>設定ファイルを読み直し、全パーツを作り直す(シーン上の未保存の編集は破棄)</summary>
        public static void BuildFromJson(RoomBuilder b)
        {
            var cfg = LoadConfig(b.jsonPath);
            Undo.SetCurrentGroupName("設定ファイルから全体を生成");
            int group = Undo.GetCurrentGroup();
            Undo.RecordObject(b, "設定読み込み");
            b.config = cfg;
            foreach (var rp in b.GetComponentsInChildren<RoomPart>(true))
                Undo.DestroyObjectImmediate(rp.gameObject);
            foreach (var mf in cfg.materials) EnsureMaterial(b, mf, null);
            foreach (var p in cfg.parts) CreatePart(b, p.Clone(), "", 0);
            foreach (var a in cfg.arrays) CreateArrayInstances(b, a);
            RemoveEmptyCategories(b);
            Undo.CollapseUndoOperations(group);
            MarkDirty(b);
            Debug.Log(string.Format("[ElevatorRoom] {0} パーツを生成しました ({1})", b.GetComponentsInChildren<RoomPart>(true).Length, b.jsonPath));
        }

        static void CreateArrayInstances(RoomBuilder b, ArrayDef a)
        {
            for (int i = 1; i <= a.count; i++)
            {
                var o = a.FindOverride(i);
                if (o != null && o.hidden) continue;
                CreatePart(b, a.Instance(i), a.name, i);
            }
        }

        public static RoomPart CreatePart(RoomBuilder b, PartDef def, string arrayName, int index)
        {
            def.Sanitize();
            var go = new GameObject(def.name, typeof(MeshFilter), typeof(MeshRenderer));
            Undo.RegisterCreatedObjectUndo(go, "パーツ生成");
            go.transform.SetParent(CategoryRoot(b, def.category), false);
            var rp = go.AddComponent<RoomPart>();
            rp.def = def; rp.arrayName = arrayName; rp.arrayIndex = index;
            ApplyPart(rp, false);
            return rp;
        }

        public static Transform CategoryRoot(RoomBuilder b, string category)
        {
            if (string.IsNullOrEmpty(category)) category = "misc";
            var t = b.transform.Find(category);
            if (t != null) return t;
            var go = new GameObject(category);
            Undo.RegisterCreatedObjectUndo(go, "カテゴリ生成");
            go.transform.SetParent(b.transform, false);
            return go.transform;
        }

        static void RemoveEmptyCategories(RoomBuilder b)
        {
            var empty = new List<GameObject>();
            foreach (Transform c in b.transform)
                if (c.GetComponent<RoomPart>() == null && c.GetComponentsInChildren<RoomPart>(true).Length == 0 && c.childCount == 0)
                    empty.Add(c.gameObject);
            foreach (var g in empty) Undo.DestroyObjectImmediate(g);
        }

        /// <summary>1パーツのメッシュ・位置・マテリアルを定義から作り直す</summary>
        public static void ApplyPart(RoomPart rp, bool recordUndo)
        {
            var b = rp.Builder;
            var mf = rp.GetComponent<MeshFilter>();
            var mr = rp.GetComponent<MeshRenderer>();
            if (recordUndo)
                Undo.RecordObjects(new Object[] { rp, rp.transform, mf, mr, rp.gameObject }, "パーツ再生成");
            rp.def.Sanitize();
            if (b != null && rp.transform.parent != CategoryRoot(b, rp.def.category))
            {
                if (recordUndo) Undo.SetTransformParent(rp.transform, CategoryRoot(b, rp.def.category), "カテゴリ変更");
                else rp.transform.SetParent(CategoryRoot(b, rp.def.category), false);
            }
            rp.gameObject.name = rp.def.name;
            rp.ApplyTransform();
            var mesh = RoomMeshFactory.Build(rp.def);
            mf.sharedMesh = mesh;
            if (b != null) mr.sharedMaterial = MaterialFor(b, rp.def);

            bool wantCollider = b != null && b.addColliders && (rp.def.category == "structure" || rp.def.category == "door");
            var mc = rp.GetComponent<MeshCollider>();
            if (wantCollider)
            {
                if (mc == null) mc = recordUndo ? Undo.AddComponent<MeshCollider>(rp.gameObject) : rp.gameObject.AddComponent<MeshCollider>();
                else if (recordUndo) Undo.RecordObject(mc, "コライダー更新");
                mc.sharedMesh = mesh;
            }
            else if (mc != null)
            {
                if (recordUndo) Undo.DestroyObjectImmediate(mc); else Object.DestroyImmediate(mc);
            }
            EditorUtility.SetDirty(rp);
        }

        public static void RebuildPart(RoomPart rp)
        {
            Undo.SetCurrentGroupName("このパーツだけ再生成");
            int g = Undo.GetCurrentGroup();
            ApplyPart(rp, true);
            Undo.CollapseUndoOperations(g);
            MarkDirty(rp);
        }

        /// <summary>シーン上の現在の値で全パーツを作り直す(編集内容は保持)</summary>
        public static void RebuildAll(RoomBuilder b)
        {
            Undo.SetCurrentGroupName("全体を再生成");
            int g = Undo.GetCurrentGroup();
            foreach (var mdef in b.config.materials) EnsureMaterial(b, mdef, null);
            foreach (var rp in b.GetComponentsInChildren<RoomPart>(true)) ApplyPart(rp, true);
            RemoveEmptyCategories(b);
            Undo.CollapseUndoOperations(g);
            MarkDirty(b);
        }

        /// <summary>繰り返し定義(個数・間隔・基準値)を変えたあと、その定義のパーツだけ作り直す</summary>
        public static void ReexpandArray(RoomBuilder b, ArrayDef a)
        {
            Undo.SetCurrentGroupName("繰り返しパーツを再展開");
            int g = Undo.GetCurrentGroup();
            Undo.RecordObject(b, "再展開");
            foreach (var rp in b.GetComponentsInChildren<RoomPart>(true))
                if (rp.arrayName == a.name) Undo.DestroyObjectImmediate(rp.gameObject);
            CreateArrayInstances(b, a);
            Undo.CollapseUndoOperations(g);
            MarkDirty(b);
        }

        /// <summary>繰り返しパーツの1つを単独パーツに切り離す(元の番号は hidden にする)</summary>
        public static void DetachFromArray(RoomPart rp)
        {
            var b = rp.Builder;
            if (b == null || !rp.IsArrayInstance) return;
            Undo.RecordObjects(new Object[] { b, rp }, "単独パーツに切り離し");
            var a = b.config.arrays.Find(x => x.name == rp.arrayName);
            if (a != null)
            {
                var o = a.FindOverride(rp.arrayIndex);
                if (o == null) { o = new PartOverride { index = rp.arrayIndex }; a.overrides.Add(o); }
                o.hidden = true;
            }
            rp.arrayName = ""; rp.arrayIndex = 0;
            MarkDirty(b);
        }

        static void MarkDirty(Component c)
        {
            EditorUtility.SetDirty(c);
            if (c.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
        }

        // ------------------------------------------------------------------ save

        /// <summary>シーン上の値を設定ファイル(JSON)へ保存する。path=null なら builder.jsonPath</summary>
        public static void Save(RoomBuilder b, string path = null)
        {
            if (path == null) path = b.jsonPath;
            Undo.RecordObject(b, "設定ファイルに保存");
            var old = b.config;
            var cfg = new RoomConfig { meta = old.meta, room = old.room, materials = old.materials };
            var all = new List<RoomPart>(b.GetComponentsInChildren<RoomPart>(true));
            var names = new HashSet<string>();
            var arrayInst = new Dictionary<string, RoomPart>();
            var standalone = new List<RoomPart>();
            var warnings = new List<string>();

            foreach (var rp in all)
            {
                if (rp.TransformDiffers()) { Undo.RecordObject(rp, "Transform取り込み"); rp.PullTransform(); }
                var a = rp.IsArrayInstance ? old.arrays.Find(x => x.name == rp.arrayName) : null;
                string key = rp.arrayName + "#" + rp.arrayIndex;
                if (a != null && rp.arrayIndex >= 1 && rp.arrayIndex <= a.count && !arrayInst.ContainsKey(key))
                    arrayInst[key] = rp;
                else
                {
                    if (rp.IsArrayInstance) { Undo.RecordObject(rp, "切り離し"); rp.arrayName = ""; rp.arrayIndex = 0; }
                    standalone.Add(rp);
                }
            }
            foreach (var kv in arrayInst) names.Add(kv.Value.def.name);

            foreach (var rp in standalone)
            {
                Undo.RecordObject(rp, "名前");
                string n = string.IsNullOrEmpty(rp.gameObject.name) ? rp.def.name : rp.gameObject.name;
                string baseName = n; int k = 2;
                while (names.Contains(n)) n = baseName + "_" + (k++);
                names.Add(n);
                rp.def.name = n; rp.gameObject.name = n;
                cfg.parts.Add(rp.def.Clone());
            }

            foreach (var a0 in old.arrays)
            {
                var a = (ArrayDef)a0.Clone();
                a.step = (float[])a0.step.Clone();
                a.overrides = new List<PartOverride>();
                for (int i = 1; i <= a.count; i++)
                {
                    var prev = a0.FindOverride(i);
                    RoomPart rp;
                    if (!arrayInst.TryGetValue(a.name + "#" + i, out rp))
                    {
                        // シーンに無い = 削除された or 元から hidden
                        a.overrides.Add(new PartOverride { index = i, hidden = true });
                        continue;
                    }
                    var o = Diff(a.Instance(i, false), rp.def, i, warnings);
                    if (prev != null && prev.hidden) o.hidden = false;
                    if (!o.IsEmpty) a.overrides.Add(o);
                }
                cfg.arrays.Add(a);
            }

            string full = FullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, RoomJsonWriter.Write(cfg), new UTF8Encoding(false));
            b.config = cfg;
            if (path != b.jsonPath) b.jsonPath = ToProjectRelative(full);
            string rel = ToProjectRelative(full);
            if (rel.StartsWith("Assets/")) AssetDatabase.ImportAsset(rel);
            MarkDirty(b);
            foreach (var w in warnings) Debug.LogWarning("[ElevatorRoom] " + w);
            Debug.Log(string.Format("[ElevatorRoom] 保存しました: {0}  (単独 {1} / 繰り返し定義 {2})", full, cfg.parts.Count, cfg.arrays.Count));
        }

        // Unity 側の PartDef は ArrayDef.Clone で ArrayDef 型のまま複製される(MemberwiseClone)

        static PartOverride Diff(PartDef baseDef, PartDef cur, int index, List<string> warnings)
        {
            var o = new PartOverride { index = index };
            if (!Eq(baseDef.position, cur.position)) o.position = (float[])cur.position.Clone();
            if (!Eq(baseDef.rotation, cur.rotation)) o.rotation = (float[])cur.rotation.Clone();
            if (!Eq(baseDef.size, cur.size)) o.size = (float[])cur.size.Clone();
            if (!Eq(baseDef.hole, cur.hole)) o.hole = (float[])cur.hole.Clone();
            if (!Eq(baseDef.holeOffset, cur.holeOffset)) o.holeOffset = (float[])cur.holeOffset.Clone();
            if (baseDef.material != cur.material) o.material = cur.material;
            if (baseDef.source != cur.source) o.source = cur.source;
            if (baseDef.sourceDetail != cur.sourceDetail) o.sourceDetail = cur.sourceDetail;
            if (baseDef.type != cur.type || baseDef.category != cur.category || Mathf.Abs(baseDef.border - cur.border) > 1e-5f
                || baseDef.openBottom != cur.openBottom || baseDef.segments != cur.segments
                || baseDef.basis != cur.basis || baseDef.tolerance != cur.tolerance)
                warnings.Add(cur.name + ": 繰り返しパーツでは 形状/カテゴリ/枠幅/分割数/根拠/目安 の個別変更は保存されません。" +
                             "Inspector の「単独パーツに切り離す」を使ってください。");
            return o;
        }

        static bool Eq(float[] a, float[] c)
        {
            if (a.Length != c.Length) return false;
            for (int i = 0; i < a.Length; i++) if (Mathf.Abs(a[i] - c[i]) > 1e-4f) return false;
            return true;
        }

        // ------------------------------------------------------------------ materials

        public static Material MaterialFor(RoomBuilder b, PartDef def)
        {
            var md = b.config.FindMaterial(def.material);
            if (md == null)
            {
                Debug.LogWarning("[ElevatorRoom] " + def.name + ": マテリアル '" + def.material + "' が設定ファイルにありません");
                md = new MaterialDef { name = string.IsNullOrEmpty(def.material) ? "missing" : def.material, color = "#FF00FF" };
            }
            string tint = null;
            if (b.highlightEstimated && def.source != Measured) tint = def.sourceDetail == "JIS規格" ? "jis" : "eye";
            return EnsureMaterial(b, md, tint);
        }

        public static Material EnsureMaterial(RoomBuilder b, MaterialDef md, string tint)
        {
            EnsureFolder(b.materialFolder);
            string path = b.materialFolder.TrimEnd('/') + "/" + md.name + (tint != null ? "__est_" + tint : "") + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = false;
            if (mat == null) { mat = new Material(PickShader()); created = true; }
            Color c = HexToColor(md.color);
            if (tint != null) c = Color.Lerp(c, tint == "jis" ? TintJis : TintEye, 0.65f);
            ApplyProps(mat, md, c);
            if (created) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void RefreshAllMaterials(RoomBuilder b)
        {
            foreach (var md in b.config.materials) { EnsureMaterial(b, md, null); EnsureMaterial(b, md, "jis"); EnsureMaterial(b, md, "eye"); }
            foreach (var rp in b.GetComponentsInChildren<RoomPart>(true))
            {
                var mr = rp.GetComponent<MeshRenderer>();
                Undo.RecordObject(mr, "マテリアル更新");
                mr.sharedMaterial = MaterialFor(b, rp.def);
            }
            AssetDatabase.SaveAssets();
        }

        static Shader PickShader()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            string tn = rp == null ? "" : rp.GetType().Name;
            Shader s = null;
            if (tn.Contains("Universal")) s = Shader.Find("Universal Render Pipeline/Lit");
            else if (tn.Contains("HD")) s = Shader.Find("HDRP/Lit");
            if (s == null) s = Shader.Find("Standard");
            return s;
        }

        static void ApplyProps(Material m, MaterialDef md, Color c)
        {
            c.a = md.alpha;
            bool urpHd = m.HasProperty("_BaseColor");
            if (urpHd) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", md.metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", md.smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", md.smoothness);

            if (md.emission > 0)
            {
                Color e = new Color(c.r, c.g, c.b) * md.emission;
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e);
                if (m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", e);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            else
            {
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
                m.DisableKeyword("_EMISSION");
            }

            bool transparent = md.alpha < 0.999f;
            if (m.HasProperty("_Surface"))          // URP
            {
                m.SetFloat("_Surface", transparent ? 1 : 0);
                m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
                m.SetFloat("_SrcBlend", transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
                m.SetFloat("_DstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", transparent ? 0 : 1);
                if (transparent) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
            }
            else if (m.HasProperty("_Mode"))        // Built-in Standard
            {
                m.SetFloat("_Mode", transparent ? 3 : 0);
                m.SetOverrideTag("RenderType", transparent ? "Transparent" : "");
                m.SetInt("_SrcBlend", transparent ? (int)BlendMode.One : (int)BlendMode.One);
                m.SetInt("_DstBlend", transparent ? (int)BlendMode.OneMinusSrcAlpha : (int)BlendMode.Zero);
                m.SetInt("_ZWrite", transparent ? 0 : 1);
                m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHABLEND_ON");
                if (transparent) m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); else m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
            }
            else if (m.HasProperty("_SurfaceType")) // HDRP(簡易。必要なら HDRP のマテリアル画面で再確認)
            {
                m.SetFloat("_SurfaceType", transparent ? 1 : 0);
            }
        }

        public static Color HexToColor(string hex)
        {
            Color c;
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out c)) return c;
            return Color.magenta;
        }

        public static string ColorToHex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

        static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        // ------------------------------------------------------------------ OBJ export

        /// <summary>パーツ別OBJ(役割別フォルダ)+ 結合OBJ + materials.mtl を書き出す</summary>
        public static void ExportObj(RoomBuilder b, string folder, IList<RoomPart> only = null)
        {
            var parts = only ?? (IList<RoomPart>)b.GetComponentsInChildren<RoomPart>(true);
            Directory.CreateDirectory(folder);
            WriteMtl(Path.Combine(folder, "materials.mtl"), b.config.materials);
            var combined = new StringBuilder(); int offset = 1;
            combined.Append("# ElevatorRoom combined (Unity export)\nmtllib ../materials.mtl\n");
            foreach (var rp in parts)
            {
                var mesh = rp.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                string dir = Path.Combine(folder, rp.def.category);
                Directory.CreateDirectory(dir);
                var sb = new StringBuilder("# ElevatorRoom part (Unity export). units=m, Y-up, right-handed\nmtllib ../materials.mtl\n");
                int o1 = 1;
                AppendObj(sb, rp, mesh, Matrix4x4.identity, ref o1);
                File.WriteAllText(Path.Combine(dir, rp.def.name + ".obj"), sb.ToString(), new UTF8Encoding(false));
                var m = b.transform.worldToLocalMatrix * rp.transform.localToWorldMatrix;
                AppendObj(combined, rp, mesh, m, ref offset);
            }
            if (only == null)
            {
                Directory.CreateDirectory(Path.Combine(folder, "_combined"));
                File.WriteAllText(Path.Combine(folder, "_combined/elevator_all.obj"), combined.ToString(), new UTF8Encoding(false));
            }
            Debug.Log("[ElevatorRoom] OBJ を書き出しました: " + folder);
        }

        static void AppendObj(StringBuilder sb, RoomPart rp, Mesh mesh, Matrix4x4 m, ref int offset)
        {
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            var v = mesh.vertices; var n = mesh.normals; var uv = mesh.uv; var t = mesh.triangles;
            sb.Append("o ").Append(rp.def.name).Append('\n');
            foreach (var p0 in v) { var p = m.MultiplyPoint3x4(p0); sb.AppendFormat(ic, "v {0:0.#####} {1:0.#####} {2:0.#####}\n", -p.x, p.y, p.z); }
            foreach (var q in uv) sb.AppendFormat(ic, "vt {0:0.#####} {1:0.#####}\n", q.x, q.y);
            foreach (var n0 in n) { var q = m.MultiplyVector(n0).normalized; sb.AppendFormat(ic, "vn {0:0.####} {1:0.####} {2:0.####}\n", -q.x, q.y, q.z); }
            sb.Append("usemtl ").Append(rp.def.material).Append("\ns off\n");
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = t[i] + offset, bb = t[i + 1] + offset, c = t[i + 2] + offset;   // X反転のため巻き順も反転
                sb.AppendFormat(ic, "f {0}/{0}/{0} {1}/{1}/{1} {2}/{2}/{2}\n", a, c, bb);
            }
            offset += v.Length;
        }

        static void WriteMtl(string path, List<MaterialDef> mats)
        {
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            foreach (var md in mats)
            {
                var c = HexToColor(md.color);
                float ks = 0.04f + 0.5f * md.metallic;
                sb.AppendFormat(ic, "newmtl {0}\nKd {1:0.####} {2:0.####} {3:0.####}\nKa 0 0 0\nKs {4:0.###} {4:0.###} {4:0.###}\nNs {5:0}\nd {6:0.###}\n",
                    md.name, c.r, c.g, c.b, ks, 10 + 900 * md.smoothness, md.alpha);
                if (md.emission > 0) sb.AppendFormat(ic, "Ke {0:0.####} {1:0.####} {2:0.####}\n", c.r, c.g, c.b);
                sb.Append("illum 2\n\n");
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        // ------------------------------------------------------------------ find

        public static RoomBuilder FindBuilder()
        {
            if (Selection.activeGameObject != null)
            {
                var b = Selection.activeGameObject.GetComponentInParent<RoomBuilder>();
                if (b != null) return b;
            }
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<RoomBuilder>();
#else
            return Object.FindObjectOfType<RoomBuilder>();
#endif
        }
    }
}
