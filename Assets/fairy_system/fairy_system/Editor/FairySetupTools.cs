using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 妖精の設定を、メニューから簡単にするための道具。
// このファイルは、必ず Assets/Editor フォルダに入れる。
public static class FairySetupTools
{
    const string PrefabFolder = "Assets/Prefabs";

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string name = System.IO.Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, name);
    }

    // ---------- 1. 妖精のプレハブを作る ----------
    [MenuItem("Tools/Fairy/1. Create Fairy Prefab")]
    static void CreateFairyPrefab()
    {
        GameObject model = Selection.activeObject as GameObject;
        if (model == null)
        {
            EditorUtility.DisplayDialog("妖精のプレハブ", "Project で、妖精のモデル(Fairy_TrueForm)を選んでから、もう一度押してください。", "OK");
            return;
        }

        EnsureFolder(PrefabFolder);

        GameObject root = new GameObject("MimicFairy");
        MimicFairy fairy = root.AddComponent<MimicFairy>();

        GameObject inst = PrefabUtility.InstantiatePrefab(model) as GameObject;
        inst.name = "TrueForm";
        inst.transform.SetParent(root.transform, false);
        fairy.trueForm = inst;

        string path = PrefabFolder + "/MimicFairy.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Debug.Log("妖精のプレハブを作りました: " + path);
    }

    // ---------- 2. 化ける物を、名簿に追加する ----------
    [MenuItem("Tools/Fairy/2. Add Selected Models To Catalog")]
    static void AddToCatalog()
    {
        DisguiseCatalog catalog = FindOrCreateCatalog();
        int added = 0;

        foreach (GameObject obj in Selection.GetFiltered<GameObject>(SelectionMode.Assets))
        {
            if (catalog.entries.Exists(e => e.prefab == obj)) continue;
            DisguiseCatalog.Entry entry = new DisguiseCatalog.Entry();
            entry.prefab = obj;
            entry.surface = GuessSurface(obj.name);
            catalog.entries.Add(entry);
            added++;
        }

        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Selection.activeObject = catalog;
        Debug.Log("名簿に " + added + " 個を追加しました(合計 " + catalog.entries.Count + " 個)。置く場所の種類は、名前から決めたものです。違うときは、Inspector で直してください。");
    }

    static DisguiseCatalog FindOrCreateCatalog()
    {
        string[] guids = AssetDatabase.FindAssets("t:DisguiseCatalog");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<DisguiseCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));

        EnsureFolder(PrefabFolder);
        DisguiseCatalog catalog = ScriptableObject.CreateInstance<DisguiseCatalog>();
        AssetDatabase.CreateAsset(catalog, PrefabFolder + "/DisguiseCatalog.asset");
        return catalog;
    }

    static readonly string[] WallWords =
    {
        "Clock", "TV_Wall", "PictureFrame", "Poster", "AED", "WallLight", "SwitchPlate", "WallPlate",
        "ExitSign", "FireAlarm", "WallCard", "Certificate_Frame", "Plaque"
    };
    static readonly string[] TableWords =
    {
        "Tablet", "Pumpkin", "Ghost", "Succulent", "Keyboard", "Mouse", "Remote", "Flyer", "Acrylic",
        "Drawer", "Sanitizer", "Reed", "Persimmon", "Leaves", "Easel", "Trophy", "Model", "Controller",
        "Goggles", "Drone", "Phone", "Console", "CubeBox", "GlassBlock", "BlueGlass", "PinkFrame",
        "WitchHat", "CertFrame", "InfoCard", "Folder", "Mic"
    };

    static SpawnSurface GuessSurface(string name)
    {
        foreach (string w in WallWords) if (name.Contains(w)) return SpawnSurface.Wall;
        foreach (string w in TableWords) if (name.Contains(w)) return SpawnSurface.Table;
        return SpawnSurface.Floor;
    }

    // ---------- 3. 隠れる場所の目印を作る ----------
    [MenuItem("Tools/Fairy/3. Create Spawn Point (Floor)")]
    static void CreateFloorPoint() { CreatePoint(SpawnSurface.Floor); }

    [MenuItem("Tools/Fairy/3. Create Spawn Point (Table)")]
    static void CreateTablePoint() { CreatePoint(SpawnSurface.Table); }

    [MenuItem("Tools/Fairy/3. Create Spawn Point (Wall)")]
    static void CreateWallPoint() { CreatePoint(SpawnSurface.Wall); }

    static void CreatePoint(SpawnSurface surface)
    {
        GameObject go = new GameObject("FairySpawn_" + surface);
        FairySpawnPoint sp = go.AddComponent<FairySpawnPoint>();
        sp.surface = surface;

        SceneView view = SceneView.lastActiveSceneView;
        go.transform.position = view != null ? view.pivot : Vector3.zero;

        Undo.RegisterCreatedObjectUndo(go, "Create Fairy Spawn Point");
        Selection.activeGameObject = go;
    }

    // ---------- 4. 妖精の素材に、色をつける ----------
    struct FairyColor
    {
        public string hex; public float smoothness; public float alpha; public bool emission;
        public FairyColor(string hex, float smoothness, float alpha = 1f, bool emission = false)
        { this.hex = hex; this.smoothness = smoothness; this.alpha = alpha; this.emission = emission; }
    }

    static readonly Dictionary<string, FairyColor> FairyColors = new Dictionary<string, FairyColor>
    {
        { "Fairy_Dress", new FairyColor("F8A0C0", 0.3f) },
        { "Fairy_Body",  new FairyColor("FFE0C8", 0.2f) },
        { "Fairy_Head",  new FairyColor("FFE0C8", 0.2f) },
        { "Fairy_Hair",  new FairyColor("F5D050", 0.3f) },
        { "Fairy_Wing",  new FairyColor("AEE2FF", 0.6f, 0.7f) },
        { "Fairy_Wand",  new FairyColor("FAE678", 0.5f, 1f, true) },
        { "Fairy_Glow",  new FairyColor("FFF2A0", 0.0f, 0.22f, true) },
    };

    [MenuItem("Tools/Fairy/4. Color Selected Fairy Materials")]
    static void ColorFairyMaterials()
    {
        Material[] mats = Selection.GetFiltered<Material>(SelectionMode.Assets);
        if (mats.Length == 0)
        {
            Debug.LogWarning("妖精のモデルで Extract Materials をしてから、取り出した素材を選んで実行してください。");
            return;
        }

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        int done = 0;

        foreach (Material m in mats)
        {
            if (!FairyColors.TryGetValue(m.name, out FairyColor s)) continue;
            if (lit != null && m.shader != lit) m.shader = lit;

            ColorUtility.TryParseHtmlString("#" + s.hex, out Color c);
            c.a = s.alpha;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", s.smoothness);

            if (s.emission)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.2f);
            }

            if (s.alpha < 0.99f)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }

            EditorUtility.SetDirty(m);
            done++;
        }

        AssetDatabase.SaveAssets();
        Debug.Log("色をつけた妖精の素材: " + done + " 個");
    }
}
