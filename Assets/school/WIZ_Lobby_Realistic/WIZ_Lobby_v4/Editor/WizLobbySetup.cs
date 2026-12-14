// WIZ Lobby セットアップ (Unity 2021.3 以降 / Built-in・URP 対応, HDRPはマテリアルのみ)
// 使い方: シーンに lobby.obj を置いて選択 → メニュー Tools > WIZ Lobby > 1. Setup (Materials, Lights, Reflections)
//         その後 Tools > WIZ Lobby > 2. Bake Lighting でライトをベイクすると一番リアルになります。
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class WizLobbySetup
{
    const string MatFolder = "Assets/WizLobby_Materials";

    class MatDef
    {
        public Color color; public string tex; public float smooth; public float metal;
        public float emission; public bool transparent; public float alpha = 1f; public bool decal; public bool cutout;
        public MatDef(Color c, string t, float s, float m = 0f, float e = 0f, bool tr = false, float a = 1f, bool dc = false, bool co = false)
        { color = c; tex = t; smooth = s; metal = m; emission = e; transparent = tr; alpha = a; decal = dc; cutout = co; }
    }

    static Color C(float r, float g, float b) { return new Color(r, g, b); }

    // smoothness: 床は磨かれた御影石なので高め(映り込みが出る)
    static readonly Dictionary<string, MatDef> Defs = new Dictionary<string, MatDef>
    {
        {"Floor_Granite",     new MatDef(Color.white, "Floor",     0.88f)},
        {"Wall_Granite",      new MatDef(Color.white, "Wall",      0.78f)},
        {"Ceiling_White",     new MatDef(Color.white, "Ceiling",   0.15f)},
        {"Wood_Pine",         new MatDef(Color.white, "WoodPlank", 0.45f)},
        {"Wood_Top",          new MatDef(Color.white, "WoodBlock", 0.62f)},
        {"Wood_Shelf",        new MatDef(Color.white, "WoodBlock", 0.55f)},
        {"White_Paint",       new MatDef(C(0.95f,0.95f,0.94f), null, 0.35f)},
        {"Light_Panel",       new MatDef(C(1f,0.98f,0.95f), null, 0.5f, 0f, 2.2f)},
        {"Light_Frame",       new MatDef(C(0.92f,0.92f,0.92f), null, 0.4f)},
        {"Metal_Silver",      new MatDef(C(0.75f,0.76f,0.78f), null, 0.75f, 0.9f)},
        {"Glass",             new MatDef(C(0.80f,0.88f,0.92f), null, 0.96f, 0f, 0f, true, 0.18f)},
        {"Furniture_White",   new MatDef(C(0.96f,0.96f,0.96f), null, 0.55f)},
        {"TV_Screen",         new MatDef(C(0.03f,0.03f,0.06f), null, 0.92f, 0f, 0.0f)},
        {"Black_Plastic",     new MatDef(C(0.05f,0.05f,0.05f), null, 0.5f)},
        {"Door_Mauve",        new MatDef(C(0.42f,0.30f,0.34f), null, 0.55f)},
        {"Door_Gray",         new MatDef(C(0.62f,0.62f,0.60f), null, 0.45f)},
        {"AED_Red",           new MatDef(C(0.78f,0.08f,0.10f), null, 0.6f)},
        {"Paper",             new MatDef(C(0.97f,0.97f,0.95f), null, 0.15f)},
        {"Plant_Green",       new MatDef(C(0.16f,0.38f,0.18f), null, 0.4f)},
        {"Pot_Beige",         new MatDef(C(0.72f,0.62f,0.46f), null, 0.3f)},
        {"Accent_Orange",     new MatDef(C(0.93f,0.47f,0.13f), null, 0.3f)},
        {"Booklet_Blue",      new MatDef(C(0.25f,0.45f,0.70f), null, 0.4f)},
        {"Booklet_Yellow",    new MatDef(C(0.92f,0.80f,0.25f), null, 0.4f)},
        {"Mat_Dark",          new MatDef(C(0.13f,0.14f,0.15f), null, 0.05f)},
        {"Tactile_Yellow",    new MatDef(C(0.55f,0.55f,0.52f), null, 0.4f)},
        {"Exterior_Asphalt",  new MatDef(C(0.28f,0.28f,0.29f), null, 0.15f)},
        {"Exterior_Sidewalk", new MatDef(C(0.62f,0.60f,0.57f), null, 0.15f)},
        {"Exterior_Building", new MatDef(C(0.78f,0.76f,0.72f), null, 0.2f)},
        {"Exterior_Window",   new MatDef(C(0.25f,0.32f,0.40f), null, 0.9f, 0.3f)},
        // ---- 展示棚の小物 ----
        {"Wood_Diagonal",     new MatDef(Color.white, "WoodDiagonal", 0.5f)},
        {"Cert_A",            new MatDef(Color.white, "Certificate_A", 0.2f, dc: true)},
        {"Cert_B",            new MatDef(Color.white, "Certificate_B", 0.2f, dc: true)},
        {"Doc_Page",          new MatDef(Color.white, "DocPage", 0.15f, dc: true)},
        {"Poster",            new MatDef(Color.white, "Poster", 0.5f, dc: true)},
        {"IT_Pop",            new MatDef(Color.white, "ITPop", 0.3f, dc: true)},
        {"Screen",            new MatDef(Color.white, "Screen", 0.95f, dc: true)},
        {"Navy_Cover",        new MatDef(C(0.08f,0.10f,0.22f), null, 0.35f)},
        {"Metal_Gold",        new MatDef(C(0.80f,0.65f,0.30f), null, 0.7f, 1f)},
        {"Metal_Dark",        new MatDef(C(0.25f,0.25f,0.27f), null, 0.5f, 0.8f)},
        {"Acrylic",           new MatDef(C(0.95f,0.97f,1f), null, 0.97f, 0f, 0f, true, 0.08f)},
        {"Orange_Plastic",    new MatDef(C(0.98f,0.45f,0.05f), null, 0.6f)},
        {"Pumpkin_Orange",    new MatDef(C(0.95f,0.42f,0.06f), null, 0.45f)},
        {"Pumpkin_Face",      new MatDef(C(0.05f,0.04f,0.03f), null, 0.3f)},
        {"Toy_Orange",        new MatDef(C(0.95f,0.40f,0.08f), null, 0.6f)},
        {"Toy_Yellow",        new MatDef(C(0.95f,0.78f,0.10f), null, 0.6f)},
        {"Toy_White",         new MatDef(C(0.93f,0.93f,0.92f), null, 0.6f)},
        {"Toy_Red",           new MatDef(C(0.75f,0.08f,0.08f), null, 0.7f)},
        {"Toy_Window",        new MatDef(C(0.10f,0.13f,0.16f), null, 0.9f)},
        {"Rubber_Black",      new MatDef(C(0.06f,0.06f,0.06f), null, 0.2f)},
        {"Trunk_Brown",       new MatDef(C(0.42f,0.33f,0.22f), null, 0.2f)},
        {"Leaf_Green",        new MatDef(C(0.12f,0.33f,0.28f), null, 0.45f)},
        {"Succulent_Green",   new MatDef(C(0.35f,0.55f,0.35f), null, 0.3f)},
        {"Soil",              new MatDef(C(0.20f,0.15f,0.10f), null, 0.05f)},
        {"Pot_Wicker",        new MatDef(C(0.55f,0.48f,0.38f), null, 0.2f)},
        {"Persimmon",         new MatDef(C(0.95f,0.45f,0.05f), null, 0.6f)},
        {"Maple_Red",         new MatDef(C(0.80f,0.15f,0.05f), null, 0.3f)},
        {"Maple_Orange",      new MatDef(C(0.95f,0.50f,0.08f), null, 0.3f)},
        {"Chestnut",          new MatDef(C(0.35f,0.18f,0.08f), null, 0.5f)},
        {"Speaker_Gray",      new MatDef(C(0.22f,0.24f,0.26f), null, 0.3f)},
        {"Hat_Purple",        new MatDef(C(0.50f,0.25f,0.70f), null, 0.3f)},
        // ---- 追加分 (ホワイトボード・模型・ポスターなど) ----
        {"Felt_Black",        new MatDef(C(0.06f,0.06f,0.06f), null, 0.05f)},
        {"Felt_Orange",       new MatDef(C(0.95f,0.45f,0.08f), null, 0.05f)},
        {"Felt_Purple",       new MatDef(C(0.50f,0.30f,0.80f), null, 0.05f)},
        {"Pumpkin_Yellow",    new MatDef(C(0.98f,0.70f,0.08f), null, 0.6f)},
        {"Frame_Brown",       new MatDef(C(0.25f,0.14f,0.10f), null, 0.55f)},
        {"Carbon",            new MatDef(C(0.10f,0.10f,0.11f), null, 0.6f)},
        {"Model_Stone",       new MatDef(C(0.55f,0.53f,0.50f), null, 0.2f)},
        {"Model_Wood_Dark",   new MatDef(C(0.22f,0.17f,0.14f), null, 0.3f)},
        {"Model_Roof",        new MatDef(C(0.15f,0.15f,0.16f), null, 0.35f)},
        {"Model_Gold",        new MatDef(C(0.72f,0.60f,0.38f), null, 0.5f, 0.5f)},
        {"Model_Pink",        new MatDef(C(0.88f,0.72f,0.68f), null, 0.2f)},
        {"Lamp_Red",          new MatDef(C(0.95f,0.10f,0.08f), null, 0.9f, 0f, 1.5f)},
        {"Whiteboard_Gloss",  new MatDef(C(0.96f,0.97f,0.97f), null, 0.85f)},
        {"Acrylic_Sheet",     new MatDef(C(0.95f,0.97f,1f), null, 0.97f, 0f, 0f, true, 0.1f)},
        {"Wood_Laminate",     new MatDef(Color.white, "WoodLaminate", 0.45f)},
        {"Notices",           new MatDef(Color.white, "Notices", 0.3f, dc: true)},
        {"Felt_Halloween",    new MatDef(Color.white, "FeltHalloween", 0.05f, dc: true, co: true)},
        {"ThankYou",          new MatDef(Color.white, "ThankYou", 0.2f, dc: true)},
        {"Award",             new MatDef(Color.white, "Award", 0.2f, dc: true)},
        {"Mokuroku",          new MatDef(Color.white, "Mokuroku", 0.2f, dc: true)},
        {"Banner",            new MatDef(Color.white, "Banner", 0.3f, dc: true)},
        {"EaselPoster",       new MatDef(Color.white, "EaselPoster", 0.4f, dc: true)},
        {"HangingPoster",     new MatDef(Color.white, "HangingPoster", 0.3f, dc: true)},
    };

    enum Pipe { Builtin, URP, HDRP }

    static Pipe DetectPipe()
    {
        var rp = GraphicsSettings.currentRenderPipeline;
        if (rp == null) return Pipe.Builtin;
        string n = rp.GetType().Name;
        if (n.Contains("Universal")) return Pipe.URP;
        if (n.Contains("HD")) return Pipe.HDRP;
        return Pipe.URP;
    }

    [MenuItem("Tools/WIZ Lobby/1. Setup (Materials, Lights, Reflections)")]
    public static void Setup()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null || root.transform.Find("Floor") == null)
        {
            foreach (var go in Object.FindObjectsOfType<Transform>())
                if (go.name == "Floor" && go.parent != null) { root = go.parent.gameObject; break; }
        }
        if (root == null) { EditorUtility.DisplayDialog("WIZ Lobby", "シーンに lobby.obj を置いて選択してから実行してください。", "OK"); return; }

        Pipe pipe = DetectPipe();
        EnableLightmapUVs(root);
        FixNormalMaps();
        var mats = BuildMaterials(pipe);
        AssignMaterials(root, mats);
        MakeStatic(root);
        CreateLights(root, pipe);
        CreateReflectionProbe(root);
        SetupEnvironment();
        EditorUtility.DisplayDialog("WIZ Lobby",
            "セットアップ完了 (" + pipe + ")\n\n仕上げに Tools > WIZ Lobby > 2. Bake Lighting を実行すると、間接光と影がベイクされて一番リアルになります。", "OK");
    }

    [MenuItem("Tools/WIZ Lobby/2. Bake Lighting")]
    public static void Bake()
    {
        LightingSettings ls = null;
        try { ls = Lightmapping.lightingSettings; } catch { ls = null; }
        if (ls == null)
        {
            if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets", "WizLobby_Materials");
            ls = new LightingSettings { name = "WizLobbyLighting" };
            AssetDatabase.CreateAsset(ls, MatFolder + "/WizLobbyLighting.lighting");
            Lightmapping.lightingSettings = ls;
        }
        ls.bakedGI = true; ls.realtimeGI = false;
        ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        ls.lightmapResolution = 12; ls.lightmapPadding = 2;
        ls.directSampleCount = 32; ls.indirectSampleCount = 256; ls.maxBounces = 3;
        Lightmapping.BakeAsync();
    }

    // ---------- インポート設定 ----------
    static void EnableLightmapUVs(GameObject root)
    {
        var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(root);
        string path = src ? AssetDatabase.GetAssetPath(src) : null;
        if (string.IsNullOrEmpty(path)) return;
        var mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi != null && !mi.generateSecondaryUV)
        {
            mi.generateSecondaryUV = true;
            mi.SaveAndReimport();
        }
    }

    static Texture2D FindTex(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Texture2D"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    static void FixNormalMaps()
    {
        foreach (var guid in AssetDatabase.FindAssets("Lobby_ t:Texture2D"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            bool changed = false;
            if (p.Contains("_Normal") && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
            if (ti.anisoLevel < 8) { ti.anisoLevel = 8; changed = true; }   // 床を斜めから見たときのボケを防ぐ
            if (ti.maxTextureSize < 1024) { ti.maxTextureSize = 1024; changed = true; }
            if (changed) ti.SaveAndReimport();
        }
    }

    // ---------- マテリアル ----------
    static Dictionary<string, Material> BuildMaterials(Pipe pipe)
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets", "WizLobby_Materials");
        string shaderName = pipe == Pipe.URP ? "Universal Render Pipeline/Lit" : pipe == Pipe.HDRP ? "HDRP/Lit" : "Standard";
        Shader sh = Shader.Find(shaderName);
        var result = new Dictionary<string, Material>();
        foreach (var kv in Defs)
        {
            string path = MatFolder + "/" + kv.Key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            Apply(m, kv.Value, pipe);
            EditorUtility.SetDirty(m);
            result[kv.Key] = m;
        }
        AssetDatabase.SaveAssets();
        return result;
    }

    static void Apply(Material m, MatDef d, Pipe pipe)
    {
        Texture2D alb = d.tex == null ? null : FindTex(d.decal ? "Lobby_" + d.tex : "Lobby_" + d.tex + "_Albedo");
        Texture2D nrm = (d.tex == null || d.decal) ? null : FindTex("Lobby_" + d.tex + "_Normal");
        Color col = d.color; col.a = d.alpha;

        if (pipe == Pipe.Builtin)
        {
            m.SetColor("_Color", col);
            m.SetTexture("_MainTex", alb);
            m.SetFloat("_Glossiness", d.smooth);
            m.SetFloat("_Metallic", d.metal);
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 0.6f); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            if (d.transparent)
            {
                m.SetFloat("_Mode", 3);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHABLEND_ON"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
        }
        else if (pipe == Pipe.URP)
        {
            m.SetColor("_BaseColor", col);
            m.SetTexture("_BaseMap", alb);
            m.SetFloat("_Smoothness", d.smooth);
            m.SetFloat("_Metallic", d.metal);
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 0.6f); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            if (d.transparent)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 1); // Premultiply
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
        }
        else // HDRP (基本プロパティのみ)
        {
            m.SetColor("_BaseColor", col);
            m.SetTexture("_BaseColorMap", alb);
            m.SetFloat("_Smoothness", d.smooth);
            m.SetFloat("_Metallic", d.metal);
            if (nrm) { m.SetTexture("_NormalMap", nrm); m.EnableKeyword("_NORMALMAP"); }
        }

        if (d.cutout)
        {
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            if (pipe == Pipe.Builtin) { m.SetFloat("_Mode", 1); m.SetOverrideTag("RenderType", "TransparentCutout"); }
            else if (pipe == Pipe.URP) { m.SetFloat("_AlphaClip", 1); m.SetOverrideTag("RenderType", "TransparentCutout"); }
            else { m.SetFloat("_AlphaCutoffEnable", 1); }
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }

        if (d.emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            Color e = d.color * d.emission;
            m.SetColor("_EmissionColor", e);
            if (pipe == Pipe.HDRP) m.SetColor("_EmissiveColor", e * 1000f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
    }

    static string BaseName(Material m)
    {
        string n = m.name.Replace(" (Instance)", "");
        int i = n.IndexOf(' '); if (i > 0) n = n.Substring(0, i);
        return n;
    }

    static void AssignMaterials(GameObject root, Dictionary<string, Material> mats)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var arr = r.sharedMaterials;
            bool glass = false;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] == null) continue;
                string n = BaseName(arr[i]);
                if (mats.TryGetValue(n, out var nm)) { arr[i] = nm; if (n == "Glass" || n == "Acrylic" || n == "Acrylic_Sheet") glass = true; }
            }
            Undo.RecordObject(r, "Assign Lobby Materials");
            r.sharedMaterials = arr;
            if (glass && arr.Length == 1) r.shadowCastingMode = ShadowCastingMode.Off;   // ガラスは影を落とさない
        }
    }

    static void MakeStatic(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            bool movable = t.name.StartsWith("Chair_") || t.name.StartsWith("Table_") || t.name.StartsWith("Prop_");
            var flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
            if (!movable) flags |= StaticEditorFlags.BatchingStatic;
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }
    }

    // ---------- ライト ----------
    static void CreateLights(GameObject root, Pipe pipe)
    {
        var old = root.transform.Find("_Lights");
        if (old) Object.DestroyImmediate(old.gameObject);
        var holder = new GameObject("_Lights");
        holder.transform.SetParent(root.transform, false);
        Undo.RegisterCreatedObjectUndo(holder, "Lobby Lights");

        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            bool panel = r.name.StartsWith("LightPanel_");
            bool down = r.name.StartsWith("Downlight_");
            if (!panel && !down) continue;
            var go = new GameObject(r.name + "_Light");
            go.transform.SetParent(holder.transform, true);
            go.transform.position = r.bounds.center + Vector3.down * 0.05f;
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = new Color(1f, 0.96f, 0.90f);       // 少し暖色寄りの白
            l.spotAngle = panel ? 150f : 95f;
            l.innerSpotAngle = panel ? 60f : 40f;
            l.range = 7.5f;
            l.intensity = pipe == Pipe.HDRP ? (panel ? 1500f : 800f) : (panel ? 1.6f : 1.0f);
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Mixed;
            l.bounceIntensity = 1.2f;
        }

        // 外光 (ガラス越しの日差し)
        var sun = new GameObject("Sun");
        sun.transform.SetParent(holder.transform, false);
        sun.transform.rotation = Quaternion.Euler(38, 70, 0);
        var sl = sun.AddComponent<Light>();
        sl.type = LightType.Directional;
        sl.color = new Color(1f, 0.95f, 0.88f);
        sl.intensity = pipe == Pipe.HDRP ? 30000f : 0.9f;
        sl.shadows = LightShadows.Soft;
        sl.lightmapBakeType = LightmapBakeType.Mixed;
        RenderSettings.sun = sl;
    }

    static void CreateReflectionProbe(GameObject root)
    {
        var old = root.transform.Find("_ReflectionProbe");
        if (old) Object.DestroyImmediate(old.gameObject);
        var floor = root.transform.Find("Floor");
        var ceil = root.transform.Find("Ceiling");
        if (!floor) return;
        Bounds b = floor.GetComponent<Renderer>().bounds;
        float top = ceil ? ceil.GetComponent<Renderer>().bounds.max.y : b.min.y + 4.2f;
        var go = new GameObject("_ReflectionProbe");
        go.transform.SetParent(root.transform, true);
        go.transform.position = new Vector3(b.center.x, b.min.y + 1.6f, b.center.z);
        var p = go.AddComponent<ReflectionProbe>();
        p.mode = ReflectionProbeMode.Realtime;
        p.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        p.boxProjection = true;                                   // 床の映り込みが正しい位置に出る
        p.size = new Vector3(b.size.x, top - b.min.y, b.size.z);
        p.center = new Vector3(0, (top - b.min.y) / 2f - 1.6f, 0);
        p.resolution = 512;
        p.hdr = true;
        p.intensity = 1f;
        Undo.RegisterCreatedObjectUndo(go, "Lobby Reflection Probe");
    }

    static void SetupEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.63f, 0.66f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.53f, 0.50f);
        RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.31f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 0.8f;
    }
}
