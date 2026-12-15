// IICT 3F — Unity builder. Put this file in Assets/Editor/ and choose menu: IICT > Build New 3F
// Generated from iict_3f_3d HTML (three.js). Units: metres. Origin = elevator centre at 3F floor level.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildNew3F
{
    const string MatFolder = "Assets/IICT/Materials";

    [MenuItem("IICT/Build New 3F")]
    public static void Build()
    {
        var old = GameObject.Find("IICT_3F");
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject("IICT_3F");
        Undo.RegisterCreatedObjectUndo(root, "Build New 3F");
        var groups = new Dictionary<string, Transform>();
        var mats = new Dictionary<string, Material>();
        var inv = CultureInfo.InvariantCulture;

        foreach (var line in PARTS.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var a = line.Trim().Split(',');
            string group = a[0], name = a[1];
            float F(int i) => float.Parse(a[i], inv);
            if (!groups.TryGetValue(group, out var parent))
            {
                parent = new GameObject(group).transform;
                parent.SetParent(root.transform, false);
                groups[group] = parent;
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(F(2), F(3), F(4));
            go.transform.localScale = new Vector3(F(5), F(6), F(7));
            go.transform.localRotation = Quaternion.Euler(0, F(8), 0);
            go.isStatic = group != "Furniture";
            go.GetComponent<Renderer>().sharedMaterial = GetMat(mats, a[9], F(10));
            if (group == "Glass" || group == "Ceiling") Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        var lab = new GameObject("Labels").transform;
        lab.SetParent(root.transform, false);
        foreach (var line in LABELS.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var a = line.Trim().Split(',');
            var go = new GameObject("Label_" + a[0]);
            go.transform.SetParent(lab, false);
            go.transform.localPosition = new Vector3(float.Parse(a[1], inv), float.Parse(a[2], inv), float.Parse(a[3], inv));
            go.transform.localRotation = Quaternion.Euler(90, 0, 0); // flat, readable from above
            var tm = go.AddComponent<TextMesh>();
            tm.text = a[0]; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.fontSize = 64; tm.characterSize = 0.05f; tm.color = Color.black;
        }

        Selection.activeGameObject = root;
        AssetDatabase.SaveAssets();
        Debug.Log("IICT 3F built: " + root.GetComponentsInChildren<Renderer>().Length + " parts");
    }

    static Material GetMat(Dictionary<string, Material> cache, string hex, float alpha)
    {
        string key = hex + "_" + Mathf.RoundToInt(alpha * 100);
        if (cache.TryGetValue(key, out var m)) return m;
        if (!AssetDatabase.IsValidFolder("Assets/IICT")) AssetDatabase.CreateFolder("Assets", "IICT");
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets/IICT", "Materials");
        string path = MatFolder + "/M3F_" + key + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            bool urp = GraphicsSettings.currentRenderPipeline != null;
            var sh = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard") ?? Shader.Find("Standard");
            m = new Material(sh);
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a = alpha;
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (alpha < 0.999f) MakeTransparent(m, urp);
            AssetDatabase.CreateAsset(m, path);
        }
        cache[key] = m;
        return m;
    }

    static void MakeTransparent(Material m, bool urp)
    {
        if (urp)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        else
        {
            m.SetFloat("_Mode", 3);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        m.SetInt("_SrcBlend", (int)BlendMode.One);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    // group,name,posX,posY,posZ,sizeX,sizeY,sizeZ,rotY,colorHex,opacity
    const string PARTS = @"
Floor,Floor_001,11.895,-0.2,-1.885,11.57,0.4,8.19,0,f0c58a,1
Wall,Wall_001,11.895,1.7,-5.98,11.57,3.4,0.15,0,e9e8e3,1
Wall,Wall_002,11.895,1.7,2.21,11.57,3.4,0.15,0,e9e8e3,1
Wall,Wall_003,17.68,1.7,-1.885,0.15,3.4,8.19,0,e9e8e3,1
Wall,Wall_004,6.11,1.7,-2.485,0.15,3.4,6.99,0,e9e8e3,1
Wall,Wall_005,6.11,2.75,1.56,0.15,1.3,1.1,0,e9e8e3,1
Furniture,Furniture_001,6.11,1.7,2.16,0.15,3.4,0.1,0,e9e8e3,1
Ceiling,Ceiling_001,11.895,3.24,-1.885,11.57,0.28,8.19,0,f3ecd6,1
Floor,Floor_002,11.895,-0.2,5.915,11.57,0.4,7.41,0,f0c58a,1
Wall,Wall_006,11.895,1.7,2.21,11.57,3.4,0.15,0,e9e8e3,1
Wall,Wall_007,11.895,1.7,9.62,11.57,3.4,0.15,0,e9e8e3,1
Wall,Wall_008,17.68,1.7,5.915,0.15,3.4,7.41,0,e9e8e3,1
Wall,Wall_009,6.11,1.7,4.2425,0.15,3.4,4.065,0,e9e8e3,1
Wall,Wall_010,6.11,2.75,6.825,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_011,6.11,1.7,8.4975,0.15,3.4,2.245,0,e9e8e3,1
Ceiling,Ceiling_002,11.895,3.24,5.915,11.57,0.28,7.41,0,f3ecd6,1
Floor,Floor_003,11.895,-0.2,13.26,11.57,0.4,7.28,0,f0c58a,1
Wall,Wall_012,11.895,1.7,9.62,11.57,3.4,0.15,0,e9e8e3,1
Wall,Wall_013,11.895,1.7,16.9,11.57,3.4,0.15,0,e9e8e3,1
Wall,Wall_014,17.68,1.7,13.26,0.15,3.4,7.28,0,e9e8e3,1
Wall,Wall_015,6.11,1.7,11.7175,0.15,3.4,4.195,0,e9e8e3,1
Wall,Wall_016,6.11,2.75,14.365,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_017,6.11,1.7,15.9075,0.15,3.4,1.985,0,e9e8e3,1
Ceiling,Ceiling_003,11.895,3.24,13.26,11.57,0.28,7.28,0,f3ecd6,1
Floor,Floor_004,11.895,-0.2,20.475,11.57,0.4,7.15,0,f0c58a,1
Wall,Wall_018,11.895,1.7,16.9,11.57,3.4,0.15,0,e9e8e3,1
Wall,Wall_019,11.895,1.7,24.05,11.57,3.4,0.15,0,e9e8e3,1
Wall,Wall_020,17.68,1.7,20.475,0.15,3.4,7.15,0,e9e8e3,1
Wall,Wall_021,6.11,1.7,17.225,0.15,3.4,0.65,0,e9e8e3,1
Wall,Wall_022,6.11,0.5,18.98,0.15,1,2.86,0,e9e8e3,1
Furniture,Furniture_002,6.11,3.2,18.98,0.15,0.4,2.86,0,e9e8e3,1
Wall,Wall_023,6.11,1.7,20.525,0.15,3.4,0.23,0,e9e8e3,1
Wall,Wall_024,6.11,2.75,21.19,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_025,6.11,1.7,21.855,0.15,3.4,0.23,0,e9e8e3,1
Wall,Wall_026,6.11,0.5,22.815,0.15,1,1.69,0,e9e8e3,1
Furniture,Furniture_003,6.11,3.2,22.815,0.15,0.4,1.69,0,e9e8e3,1
Wall,Wall_027,6.11,1.7,23.855,0.15,3.4,0.39,0,e9e8e3,1
Ceiling,Ceiling_004,11.895,3.24,20.475,11.57,0.28,7.15,0,f3ecd6,1
Floor,Floor_005,8.645,-0.2,28.6,18.07,0.4,9.1,0,f0c58a,1
Wall,Wall_028,10.5125,1.7,24.05,14.335,3.4,0.15,0,e9e8e3,1
Wall,Wall_029,2.795,2.75,24.05,1.1,1.3,0.15,0,e9e8e3,1
Wall,Wall_030,0.9275,1.7,24.05,2.635,3.4,0.15,0,e9e8e3,1
Wall,Wall_031,8.645,1.7,33.15,18.07,3.4,0.15,0,e9e8e3,1
Wall,Wall_032,17.68,1.7,28.6,0.15,3.4,9.1,0,e9e8e3,1
Wall,Wall_033,-0.39,1.7,28.6,0.15,3.4,9.1,0,e9e8e3,1
Ceiling,Ceiling_005,8.645,3.24,28.6,18.07,0.28,9.1,0,f3ecd6,1
Floor,Floor_006,-10.27,-0.2,-2.015,11.7,0.4,7.93,0,f0c58a,1
Wall,Wall_034,-10.27,1.7,-5.98,11.7,3.4,0.15,0,e9e8e3,1
Wall,Wall_035,-10.27,1.7,1.95,11.7,3.4,0.15,0,e9e8e3,1
Wall,Wall_036,-4.42,1.7,-2.6475,0.15,3.4,6.665,0,e9e8e3,1
Wall,Wall_037,-4.42,2.75,1.235,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_038,-4.42,1.7,1.8675,0.15,3.4,0.165,0,e9e8e3,1
Wall,Wall_039,-16.12,1.7,-2.015,0.15,3.4,7.93,0,e9e8e3,1
Ceiling,Ceiling_006,-10.27,3.24,-2.015,11.7,0.28,7.93,0,f3ecd6,1
Floor,Floor_007,-10.27,-0.2,5.6225,11.7,0.4,7.345,0,f0c58a,1
Wall,Wall_040,-10.27,1.7,1.95,11.7,3.4,0.15,0,e9e8e3,1
Wall,Wall_041,-10.27,1.7,9.295,11.7,3.4,0.15,0,e9e8e3,1
Wall,Wall_042,-4.42,1.7,3.6575,0.15,3.4,3.415,0,e9e8e3,1
Wall,Wall_043,-4.42,2.75,5.915,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_044,-4.42,1.7,7.88,0.15,3.4,2.83,0,e9e8e3,1
Wall,Wall_045,-16.12,1.7,5.6225,0.15,3.4,7.345,0,e9e8e3,1
Ceiling,Ceiling_007,-10.27,3.24,5.6225,11.7,0.28,7.345,0,f3ecd6,1
Floor,Floor_008,-10.27,-0.2,12.935,11.7,0.4,7.28,0,f0c58a,1
Wall,Wall_046,-10.27,1.7,9.295,11.7,3.4,0.15,0,e9e8e3,1
Wall,Wall_047,-10.27,1.7,16.575,11.7,3.4,0.15,0,e9e8e3,1
Wall,Wall_048,-4.42,1.7,10.19,0.15,3.4,1.79,0,e9e8e3,1
Wall,Wall_049,-4.42,2.75,11.635,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_050,-4.42,1.7,14.38,0.15,3.4,4.39,0,e9e8e3,1
Wall,Wall_051,-16.12,1.7,12.935,0.15,3.4,7.28,0,e9e8e3,1
Ceiling,Ceiling_008,-10.27,3.24,12.935,11.7,0.28,7.28,0,f3ecd6,1
Floor,Floor_009,-10.27,-0.2,20.085,11.7,0.4,7.02,0,f0c58a,1
Wall,Wall_052,-10.27,1.7,16.575,11.7,3.4,0.15,0,e9e8e3,1
Wall,Wall_053,-10.27,1.7,23.595,11.7,3.4,0.15,0,e9e8e3,1
Wall,Wall_054,-4.42,1.7,17.405,0.15,3.4,1.66,0,e9e8e3,1
Wall,Wall_055,-4.42,2.75,18.785,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_056,-4.42,1.7,21.465,0.15,3.4,4.26,0,e9e8e3,1
Wall,Wall_057,-16.12,1.7,20.085,0.15,3.4,7.02,0,e9e8e3,1
Ceiling,Ceiling_009,-10.27,3.24,20.085,11.7,0.28,7.02,0,f3ecd6,1
Floor,Floor_010,-13.0325,-0.2,28.3725,6.175,0.4,9.555,0,f0c58a,1
Wall,Wall_058,-13.0325,1.7,23.595,6.175,3.4,0.15,0,e9e8e3,1
Wall,Wall_059,-13.0325,1.7,33.15,6.175,3.4,0.15,0,e9e8e3,1
Wall,Wall_060,-9.945,1.7,28.3725,0.15,3.4,9.555,0,e9e8e3,1
Wall,Wall_061,-16.12,1.7,28.3725,0.15,3.4,9.555,0,e9e8e3,1
Ceiling,Ceiling_010,-13.0325,3.24,28.3725,6.175,0.28,9.555,0,f3ecd6,1
Floor,Floor_011,3.9325,-0.2,-2.6325,4.355,0.4,6.695,0,f0c58a,1
Wall,Wall_062,3.9325,1.7,-5.98,4.355,3.4,0.15,0,d98a8a,1
Wall,Wall_063,4.5325,1.7,0.715,3.155,3.4,0.15,0,d98a8a,1
Wall,Wall_064,2.405,2.75,0.715,1.1,1.3,0.15,0,d98a8a,1
Furniture,Furniture_004,1.805,1.7,0.715,0.1,3.4,0.15,0,d98a8a,1
Wall,Wall_065,6.11,1.7,-2.6325,0.15,3.4,6.695,0,d98a8a,1
Wall,Wall_066,1.755,1.7,-2.6325,0.15,3.4,6.695,0,d98a8a,1
Ceiling,Ceiling_011,3.9325,3.24,-2.6325,4.355,0.28,6.695,0,f3ecd6,1
Floor,Floor_012,-7.1175,-0.2,29.7375,5.655,0.4,6.825,0,f0c58a,1
Wall,Wall_067,-7.1175,1.7,26.325,5.655,3.4,0.15,0,d98a8a,1
Wall,Wall_068,-7.1175,1.7,33.15,5.655,3.4,0.15,0,d98a8a,1
Wall,Wall_069,-4.29,1.7,29.7375,0.15,3.4,6.825,0,d98a8a,1
Wall,Wall_070,-9.945,1.7,29.7375,0.15,3.4,6.825,0,d98a8a,1
Ceiling,Ceiling_012,-7.1175,3.24,29.7375,5.655,0.28,6.825,0,f3ecd6,1
Floor,Floor_013,-1.3325,-0.2,-3.64,6.175,0.4,4.68,0,f3e58a,1
Glass,Glass_001,-1.3325,1.7,-3.64,6.175,3.4,4.68,0,e9dc7a,0.6
Ceiling,Ceiling_013,-1.3325,3.24,-3.64,6.175,0.28,4.68,0,f3ecd6,1
Floor,Floor_014,0.845,-0.2,1.625,10.53,0.4,5.85,0,aab79a,1
Ceiling,Ceiling_014,0.845,3.24,1.625,10.53,0.28,5.85,0,f3ecd6,1
Floor,Floor_015,0.845,-0.2,22.8475,10.53,0.4,2.405,0,aab79a,1
Ceiling,Ceiling_015,0.845,3.24,22.8475,10.53,0.28,2.405,0,f3ecd6,1
Floor,Floor_016,-2.145,-0.2,28.6,3.9,0.4,9.1,0,aab79a,1
Ceiling,Ceiling_016,-2.145,3.24,28.6,3.9,0.28,9.1,0,f3ecd6,1
Floor,Floor_017,-7.1175,-0.2,24.96,5.395,0.4,2.73,0,aab79a,1
Ceiling,Ceiling_017,-7.1175,3.24,24.96,5.395,0.28,2.73,0,f3ecd6,1
Floor,Floor_018,4.9075,-0.2,13.0975,2.405,0.4,17.095,0,aab79a,1
Ceiling,Ceiling_018,4.9075,3.24,13.0975,2.405,0.28,17.095,0,f3ecd6,1
Floor,Floor_019,-3.38,-0.2,13.0975,2.08,0.4,17.095,0,aab79a,1
Ceiling,Ceiling_019,-3.38,3.24,13.0975,2.08,0.28,17.095,0,f3ecd6,1
Furniture,Furniture_005,0.715,0.05,13.065,6.045,0.1,17.095,0,222222,1
Wall,Wall_071,4.7775,1.7,0.715,2.665,3.4,0.15,0,e9e8e3,1
Wall,Wall_072,3.445,1.7,0,0.15,3.4,1.43,0,e9e8e3,1
Wall,Wall_073,2.6,1.7,-0.715,1.69,3.4,0.15,0,e9e8e3,1
Wall,Wall_074,1.755,1.7,-0.275,0.15,3.4,0.88,0,e9e8e3,1
Wall,Wall_075,1.755,2.75,0.715,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_076,1.755,1.7,1.4125,0.15,3.4,0.295,0,e9e8e3,1
Wall,Wall_077,1.0875,1.7,1.56,1.335,3.4,0.15,0,e9e8e3,1
Wall,Wall_078,-0.13,2.75,1.56,1.1,1.3,0.15,0,e9e8e3,1
Wall,Wall_079,-1.6075,1.7,1.56,1.855,3.4,0.15,0,e9e8e3,1
Wall,Wall_080,-2.535,1.7,0.13,0.15,3.4,2.86,0,e9e8e3,1
Wall,Wall_081,-3.4775,1.7,-1.3,1.885,3.4,0.15,0,e9e8e3,1
Wall,Wall_082,-4.42,1.7,-0.3075,0.15,3.4,1.985,0,e9e8e3,1
Wall,Wall_083,-4.42,2.75,1.235,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_084,-4.42,1.7,3.575,0.15,3.4,3.58,0,e9e8e3,1
Wall,Wall_085,-4.42,2.75,5.915,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_086,-4.42,1.7,8.775,0.15,3.4,4.62,0,e9e8e3,1
Wall,Wall_087,-4.42,2.75,11.635,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_088,-4.42,1.7,15.21,0.15,3.4,6.05,0,e9e8e3,1
Wall,Wall_089,-4.42,2.75,18.785,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_090,-4.42,1.7,21.465,0.15,3.4,4.26,0,e9e8e3,1
Wall,Wall_091,-7.1175,1.7,23.595,5.395,3.4,0.15,0,e9e8e3,1
Wall,Wall_092,-9.815,1.7,24.96,0.15,3.4,2.73,0,e9e8e3,1
Wall,Wall_093,-6.955,1.7,26.325,5.72,3.4,0.15,0,e9e8e3,1
Wall,Wall_094,-4.095,1.7,29.7375,0.15,3.4,6.825,0,e9e8e3,1
Wall,Wall_095,-2.145,1.7,33.15,3.9,3.4,0.15,0,e9e8e3,1
Wall,Wall_096,-0.195,1.7,28.6,0.15,3.4,9.1,0,e9e8e3,1
Wall,Wall_097,4.7275,1.7,24.05,2.765,3.4,0.15,0,e9e8e3,1
Wall,Wall_098,2.795,2.75,24.05,1.1,1.3,0.15,0,e9e8e3,1
Wall,Wall_099,1.025,1.7,24.05,2.44,3.4,0.15,0,e9e8e3,1
Wall,Wall_100,6.11,1.7,0.8625,0.15,3.4,0.295,0,e9e8e3,1
Wall,Wall_101,6.11,2.75,1.56,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_102,6.11,1.7,4.1925,0.15,3.4,4.165,0,e9e8e3,1
Wall,Wall_103,6.11,2.75,6.825,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_104,6.11,1.7,10.595,0.15,3.4,6.44,0,e9e8e3,1
Wall,Wall_105,6.11,2.75,14.365,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_106,6.11,1.7,16.2325,0.15,3.4,2.635,0,e9e8e3,1
Wall,Wall_107,6.11,0.5,18.98,0.15,1,2.86,0,e9e8e3,1
Furniture,Furniture_006,6.11,3.2,18.98,0.15,0.4,2.86,0,e9e8e3,1
Wall,Wall_108,6.11,1.7,20.525,0.15,3.4,0.23,0,e9e8e3,1
Wall,Wall_109,6.11,2.75,21.19,0.15,1.3,1.1,0,e9e8e3,1
Wall,Wall_110,6.11,1.7,21.855,0.15,3.4,0.23,0,e9e8e3,1
Wall,Wall_111,6.11,0.5,22.815,0.15,1,1.69,0,e9e8e3,1
Furniture,Furniture_007,6.11,3.2,22.815,0.15,0.4,1.69,0,e9e8e3,1
Wall,Wall_112,6.11,1.7,23.855,0.15,3.4,0.39,0,e9e8e3,1
Furniture,Furniture_008,0.715,0.45,4.615,5.72,0.9,0.3,0,efeeea,1
Furniture,Furniture_009,0.715,0.93,4.515,6.02,0.06,0.5,0,f4f2ee,1
Furniture,Furniture_010,0.715,0.99,4.615,5.72,0.06,0.12,0,b7bcc2,1
Furniture,Furniture_011,0.715,3.09,4.615,5.72,0.06,0.12,0,b7bcc2,1
Furniture,Furniture_012,0.715,3.28,4.615,5.72,0.24,0.3,0,aeb2b7,1
Glass,Glass_002,2.86,2.04,4.615,1.33,2.04,0.06,0,a9d6f0,0.28
Glass,Glass_003,1.43,2.04,4.615,1.33,2.04,0.06,0,a9d6f0,0.28
Glass,Glass_004,0,2.04,4.615,1.33,2.04,0.06,0,a9d6f0,0.28
Glass,Glass_005,-1.43,2.04,4.615,1.33,2.04,0.06,0,a9d6f0,0.28
Furniture,Furniture_013,3.575,2.04,4.615,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_014,2.145,2.04,4.615,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_015,0.715,2.04,4.615,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_016,-0.715,2.04,4.615,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_017,-2.145,2.04,4.615,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_018,0.715,0.45,21.385,5.72,0.9,0.3,0,efeeea,1
Furniture,Furniture_019,0.715,0.93,21.485,6.02,0.06,0.5,0,f4f2ee,1
Furniture,Furniture_020,0.715,0.99,21.385,5.72,0.06,0.12,0,b7bcc2,1
Furniture,Furniture_021,0.715,3.09,21.385,5.72,0.06,0.12,0,b7bcc2,1
Furniture,Furniture_022,0.715,3.28,21.385,5.72,0.24,0.3,0,aeb2b7,1
Glass,Glass_006,2.86,2.04,21.385,1.33,2.04,0.06,0,a9d6f0,0.28
Glass,Glass_007,1.43,2.04,21.385,1.33,2.04,0.06,0,a9d6f0,0.28
Glass,Glass_008,0,2.04,21.385,1.33,2.04,0.06,0,a9d6f0,0.28
Glass,Glass_009,-1.43,2.04,21.385,1.33,2.04,0.06,0,a9d6f0,0.28
Furniture,Furniture_023,3.575,2.04,21.385,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_024,2.145,2.04,21.385,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_025,0.715,2.04,21.385,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_026,-0.715,2.04,21.385,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_027,-2.145,2.04,21.385,0.08,2.16,0.14,0,f2f2f0,1
Furniture,Furniture_028,3.575,0.45,13,0.3,0.9,16.77,0,efeeea,1
Furniture,Furniture_029,3.675,0.93,13,0.5,0.06,17.07,0,f4f2ee,1
Furniture,Furniture_030,3.575,0.99,13,0.12,0.06,16.77,0,b7bcc2,1
Furniture,Furniture_031,3.575,3.09,13,0.12,0.06,16.77,0,b7bcc2,1
Furniture,Furniture_032,3.575,3.28,13,0.3,0.24,16.77,0,aeb2b7,1
Glass,Glass_010,3.575,2.04,5.3773,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_011,3.575,2.04,6.9018,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_012,3.575,2.04,8.4264,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_013,3.575,2.04,9.9509,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_014,3.575,2.04,11.4755,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_015,3.575,2.04,13,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_016,3.575,2.04,14.5245,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_017,3.575,2.04,16.0491,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_018,3.575,2.04,17.5736,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_019,3.575,2.04,19.0982,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_020,3.575,2.04,20.6227,0.06,2.04,1.4245,0,a9d6f0,0.28
Furniture,Furniture_033,3.575,2.04,4.615,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_034,3.575,2.04,6.1395,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_035,3.575,2.04,7.6641,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_036,3.575,2.04,9.1886,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_037,3.575,2.04,10.7132,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_038,3.575,2.04,12.2377,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_039,3.575,2.04,13.7623,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_040,3.575,2.04,15.2868,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_041,3.575,2.04,16.8114,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_042,3.575,2.04,18.3359,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_043,3.575,2.04,19.8605,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_044,3.575,2.04,21.385,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_045,-2.145,0.45,13,0.3,0.9,16.77,0,efeeea,1
Furniture,Furniture_046,-2.245,0.93,13,0.5,0.06,17.07,0,f4f2ee,1
Furniture,Furniture_047,-2.145,0.99,13,0.12,0.06,16.77,0,b7bcc2,1
Furniture,Furniture_048,-2.145,3.09,13,0.12,0.06,16.77,0,b7bcc2,1
Furniture,Furniture_049,-2.145,3.28,13,0.3,0.24,16.77,0,aeb2b7,1
Glass,Glass_021,-2.145,2.04,5.3773,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_022,-2.145,2.04,6.9018,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_023,-2.145,2.04,8.4264,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_024,-2.145,2.04,9.9509,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_025,-2.145,2.04,11.4755,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_026,-2.145,2.04,13,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_027,-2.145,2.04,14.5245,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_028,-2.145,2.04,16.0491,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_029,-2.145,2.04,17.5736,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_030,-2.145,2.04,19.0982,0.06,2.04,1.4245,0,a9d6f0,0.28
Glass,Glass_031,-2.145,2.04,20.6227,0.06,2.04,1.4245,0,a9d6f0,0.28
Furniture,Furniture_050,-2.145,2.04,4.615,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_051,-2.145,2.04,6.1395,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_052,-2.145,2.04,7.6641,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_053,-2.145,2.04,9.1886,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_054,-2.145,2.04,10.7132,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_055,-2.145,2.04,12.2377,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_056,-2.145,2.04,13.7623,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_057,-2.145,2.04,15.2868,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_058,-2.145,2.04,16.8114,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_059,-2.145,2.04,18.3359,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_060,-2.145,2.04,19.8605,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_061,-2.145,2.04,21.385,0.14,2.16,0.08,0,f2f2f0,1
Furniture,Furniture_062,6.01,0.55,4.1925,0.04,0.9,4.165,0,d9b98a,1
Furniture,Furniture_063,6.02,1.025,4.1925,0.06,0.05,4.165,0,8a6a45,1
Furniture,Furniture_064,6.025,0.05,4.1925,0.02,0.1,4.165,0,3a3d3f,1
Furniture,Furniture_065,6.02,1.65,4.1925,0.03,0.9,3.765,0,c9cbc8,1
Furniture,Furniture_066,6.015,2.14,4.1925,0.04,0.04,3.825,0,8a6a45,1
Furniture,Furniture_067,6.005,1.47,2.56,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_068,6.005,1.87,3.06,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_069,6.005,1.47,3.56,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_070,6.005,1.87,4.06,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_071,6.005,1.47,4.56,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_072,6.005,1.87,5.06,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_073,6.01,0.55,10.595,0.04,0.9,6.44,0,d9b98a,1
Furniture,Furniture_074,6.02,1.025,10.595,0.06,0.05,6.44,0,8a6a45,1
Furniture,Furniture_075,6.025,0.05,10.595,0.02,0.1,6.44,0,3a3d3f,1
Furniture,Furniture_076,6.02,1.65,10.595,0.03,0.9,6.04,0,c9cbc8,1
Furniture,Furniture_077,6.015,2.14,10.595,0.04,0.04,6.1,0,8a6a45,1
Furniture,Furniture_078,6.005,1.47,7.825,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_079,6.005,1.87,8.325,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_080,6.005,1.47,8.825,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_081,6.005,1.87,9.325,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_082,6.005,1.47,9.825,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_083,6.005,1.87,10.325,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_084,6.005,1.47,10.825,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_085,6.005,1.87,11.325,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_086,6.005,1.47,11.825,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_087,6.005,1.87,12.325,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_088,6.005,1.47,12.825,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_089,6.01,0.55,17.7775,0.04,0.9,5.725,0,d9b98a,1
Furniture,Furniture_090,6.02,1.025,17.7775,0.06,0.05,5.725,0,8a6a45,1
Furniture,Furniture_091,6.025,0.05,17.7775,0.02,0.1,5.725,0,3a3d3f,1
Furniture,Furniture_092,6.02,1.65,17.7775,0.03,0.9,5.325,0,c9cbc8,1
Furniture,Furniture_093,6.015,2.14,17.7775,0.04,0.04,5.385,0,8a6a45,1
Furniture,Furniture_094,6.005,1.47,15.365,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_095,6.005,1.87,15.865,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_096,6.005,1.47,16.365,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_097,6.005,1.87,16.865,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_098,6.005,1.47,17.365,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_099,6.005,1.87,17.865,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_100,6.005,1.47,18.365,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_101,6.005,1.87,18.865,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_102,6.005,1.47,19.365,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_103,-4.32,0.55,3.4625,0.04,0.9,3.805,0,d9b98a,1
Furniture,Furniture_104,-4.33,1.025,3.4625,0.06,0.05,3.805,0,8a6a45,1
Furniture,Furniture_105,-4.335,0.05,3.4625,0.02,0.1,3.805,0,3a3d3f,1
Furniture,Furniture_106,-4.33,1.65,3.4625,0.03,0.9,3.405,0,c9cbc8,1
Furniture,Furniture_107,-4.325,2.14,3.4625,0.04,0.04,3.465,0,8a6a45,1
Furniture,Furniture_108,-4.315,1.47,2.01,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_109,-4.315,1.87,2.51,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_110,-4.315,1.47,3.01,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_111,-4.315,1.87,3.51,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_112,-4.315,1.47,4.01,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_113,-4.32,0.55,8.775,0.04,0.9,4.62,0,d9b98a,1
Furniture,Furniture_114,-4.33,1.025,8.775,0.06,0.05,4.62,0,8a6a45,1
Furniture,Furniture_115,-4.335,0.05,8.775,0.02,0.1,4.62,0,3a3d3f,1
Furniture,Furniture_116,-4.33,1.65,8.775,0.03,0.9,4.22,0,c9cbc8,1
Furniture,Furniture_117,-4.325,2.14,8.775,0.04,0.04,4.28,0,8a6a45,1
Furniture,Furniture_118,-4.315,1.47,6.915,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_119,-4.315,1.87,7.415,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_120,-4.315,1.47,7.915,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_121,-4.315,1.87,8.415,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_122,-4.315,1.47,8.915,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_123,-4.315,1.87,9.415,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_124,-4.315,1.47,9.915,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_125,-4.32,0.55,15.21,0.04,0.9,6.05,0,d9b98a,1
Furniture,Furniture_126,-4.33,1.025,15.21,0.06,0.05,6.05,0,8a6a45,1
Furniture,Furniture_127,-4.335,0.05,15.21,0.02,0.1,6.05,0,3a3d3f,1
Furniture,Furniture_128,-4.33,1.65,15.21,0.03,0.9,5.65,0,c9cbc8,1
Furniture,Furniture_129,-4.325,2.14,15.21,0.04,0.04,5.71,0,8a6a45,1
Furniture,Furniture_130,-4.315,1.47,12.635,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_131,-4.315,1.87,13.135,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_132,-4.315,1.47,13.635,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_133,-4.315,1.87,14.135,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_134,-4.315,1.47,14.635,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_135,-4.315,1.87,15.135,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_136,-4.315,1.47,15.635,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_137,-4.315,1.87,16.135,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_138,-4.315,1.47,16.635,0.012,0.34,0.34,0,f6f6f3,1
Furniture,Furniture_139,-4.315,1.87,17.135,0.012,0.34,0.34,0,e1ecf5,1
Furniture,Furniture_140,-4.32,0.55,20.49,0.04,0.9,2.31,0,d9b98a,1
Furniture,Furniture_141,-4.33,1.025,20.49,0.06,0.05,2.31,0,8a6a45,1
Furniture,Furniture_142,-4.335,0.05,20.49,0.02,0.1,2.31,0,3a3d3f,1
Glass,Glass_032,6.11,2,18.98,0.08,2,2.86,0,a9d6f0,0.28
Furniture,Furniture_143,6.11,0.985,18.98,0.14,0.05,2.86,0,b7bcc2,1
Furniture,Furniture_144,6.11,3.015,18.98,0.14,0.05,2.86,0,b7bcc2,1
DoorLeaf,DoorLeaf_001,6.11,2,17.55,0.14,2,0.06,0,b7bcc2,1
DoorLeaf,DoorLeaf_002,6.11,2,18.98,0.14,2,0.06,0,b7bcc2,1
DoorLeaf,DoorLeaf_003,6.11,2,20.41,0.14,2,0.06,0,b7bcc2,1
Glass,Glass_033,6.11,2,22.815,0.08,2,1.69,0,a9d6f0,0.28
Furniture,Furniture_145,6.11,0.985,22.815,0.14,0.05,1.69,0,b7bcc2,1
Furniture,Furniture_146,6.11,3.015,22.815,0.14,0.05,1.69,0,b7bcc2,1
DoorLeaf,DoorLeaf_004,6.11,2,21.97,0.14,2,0.06,0,b7bcc2,1
DoorLeaf,DoorLeaf_005,6.11,2,23.66,0.14,2,0.06,0,b7bcc2,1
Furniture,Furniture_147,6.11,1.05,0.98,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_148,6.11,1.05,2.14,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_149,6.11,2.13,1.56,0.12,0.06,1.22,0,b89558,1
Furniture,Furniture_150,6.11,1.05,6.245,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_151,6.11,1.05,7.405,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_152,6.11,2.13,6.825,0.12,0.06,1.22,0,b89558,1
Furniture,Furniture_153,6.11,1.05,13.785,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_154,6.11,1.05,14.945,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_155,6.11,2.13,14.365,0.12,0.06,1.22,0,b89558,1
Furniture,Furniture_156,6.11,1.05,20.61,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_157,6.11,1.05,21.77,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_158,6.11,2.13,21.19,0.12,0.06,1.22,0,b89558,1
Furniture,Furniture_159,-4.42,1.05,0.655,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_160,-4.42,1.05,1.815,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_161,-4.42,2.13,1.235,0.12,0.06,1.22,0,b89558,1
Furniture,Furniture_162,-4.42,1.05,5.335,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_163,-4.42,1.05,6.495,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_164,-4.42,2.13,5.915,0.12,0.06,1.22,0,b89558,1
Furniture,Furniture_165,-4.42,1.05,11.055,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_166,-4.42,1.05,12.215,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_167,-4.42,2.13,11.635,0.12,0.06,1.22,0,b89558,1
Furniture,Furniture_168,-4.42,1.05,18.205,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_169,-4.42,1.05,19.365,0.12,2.1,0.06,0,b89558,1
Furniture,Furniture_170,-4.42,2.13,18.785,0.12,0.06,1.22,0,b89558,1
Furniture,Furniture_171,3.375,1.05,24.05,0.06,2.1,0.12,0,b89558,1
Furniture,Furniture_172,2.215,1.05,24.05,0.06,2.1,0.12,0,b89558,1
Furniture,Furniture_173,2.795,2.13,24.05,1.22,0.06,0.12,0,b89558,1
Furniture,Furniture_174,2.985,1.05,0.715,0.06,2.1,0.12,0,b89558,1
Furniture,Furniture_175,1.825,1.05,0.715,0.06,2.1,0.12,0,b89558,1
Furniture,Furniture_176,2.405,2.13,0.715,1.22,0.06,0.12,0,b89558,1
Furniture,Furniture_177,3.952,0.715,6.045,0.45,0.03,1.8,0,5a4636,1
Furniture,Furniture_178,3.952,0.645,6.045,0.38,0.05,1.6,0,3b3f44,1
Furniture,Furniture_179,4.142,0.35,5.245,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_180,4.142,0.35,6.845,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_181,3.762,0.35,5.245,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_182,3.762,0.35,6.845,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_183,3.952,0.715,7.995,0.45,0.03,1.8,0,5a4636,1
Furniture,Furniture_184,3.952,0.645,7.995,0.38,0.05,1.6,0,3b3f44,1
Furniture,Furniture_185,4.142,0.35,7.195,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_186,4.142,0.35,8.795,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_187,3.762,0.35,7.195,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_188,3.762,0.35,8.795,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_189,3.952,0.715,9.945,0.45,0.03,1.8,0,5a4636,1
Furniture,Furniture_190,3.952,0.645,9.945,0.38,0.05,1.6,0,3b3f44,1
Furniture,Furniture_191,4.142,0.35,9.145,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_192,4.142,0.35,10.745,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_193,3.762,0.35,9.145,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_194,3.762,0.35,10.745,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_195,3.952,0.715,11.895,0.45,0.03,1.8,0,e7e5e0,1
Furniture,Furniture_196,3.952,0.645,11.895,0.38,0.05,1.6,0,3b3f44,1
Furniture,Furniture_197,4.142,0.35,11.095,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_198,4.142,0.35,12.695,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_199,3.762,0.35,11.095,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_200,3.762,0.35,12.695,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_201,3.952,0.715,13.845,0.45,0.03,1.8,0,e7e5e0,1
Furniture,Furniture_202,3.952,0.645,13.845,0.38,0.05,1.6,0,3b3f44,1
Furniture,Furniture_203,4.142,0.35,13.045,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_204,4.142,0.35,14.645,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_205,3.762,0.35,13.045,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_206,3.762,0.35,14.645,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_207,3.952,0.715,15.795,0.45,0.03,1.8,0,e7e5e0,1
Furniture,Furniture_208,3.952,0.645,15.795,0.38,0.05,1.6,0,3b3f44,1
Furniture,Furniture_209,4.142,0.35,14.995,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_210,4.142,0.35,16.595,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_211,3.762,0.35,14.995,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_212,3.762,0.35,16.595,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_213,3.952,0.715,17.745,0.45,0.03,1.8,0,e7e5e0,1
Furniture,Furniture_214,3.952,0.645,17.745,0.38,0.05,1.6,0,3b3f44,1
Furniture,Furniture_215,4.142,0.35,16.945,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_216,4.142,0.35,18.545,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_217,3.762,0.35,16.945,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_218,3.762,0.35,18.545,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_219,3.952,0.715,19.695,0.45,0.03,1.8,0,e7e5e0,1
Furniture,Furniture_220,3.952,0.645,19.695,0.38,0.05,1.6,0,3b3f44,1
Furniture,Furniture_221,4.142,0.35,18.895,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_222,4.142,0.35,20.495,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_223,3.762,0.35,18.895,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_224,3.762,0.35,20.495,0.035,0.7,0.035,0,3b3f44,1
Furniture,Furniture_225,4.433,0.455,6.24,0.42,0.05,0.42,0,4f7fc4,1
Furniture,Furniture_226,4.633,0.65,6.24,0.04,0.34,0.4,0,4f7fc4,1
Furniture,Furniture_227,4.603,0.215,6.07,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_228,4.603,0.215,6.41,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_229,4.263,0.215,6.07,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_230,4.263,0.215,6.41,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_231,4.633,0.63,6.07,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_232,4.633,0.63,6.41,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_233,4.433,0.455,8.19,0.42,0.05,0.42,0,4f7fc4,1
Furniture,Furniture_234,4.633,0.65,8.19,0.04,0.34,0.4,0,4f7fc4,1
Furniture,Furniture_235,4.603,0.215,8.02,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_236,4.603,0.215,8.36,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_237,4.263,0.215,8.02,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_238,4.263,0.215,8.36,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_239,4.633,0.63,8.02,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_240,4.633,0.63,8.36,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_241,4.433,0.455,10.14,0.42,0.05,0.42,0,4f7fc4,1
Furniture,Furniture_242,4.633,0.65,10.14,0.04,0.34,0.4,0,4f7fc4,1
Furniture,Furniture_243,4.603,0.215,9.97,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_244,4.603,0.215,10.31,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_245,4.263,0.215,9.97,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_246,4.263,0.215,10.31,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_247,4.633,0.63,9.97,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_248,4.633,0.63,10.31,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_249,4.433,0.455,12.09,0.42,0.05,0.42,0,4f7fc4,1
Furniture,Furniture_250,4.633,0.65,12.09,0.04,0.34,0.4,0,4f7fc4,1
Furniture,Furniture_251,4.603,0.215,11.92,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_252,4.603,0.215,12.26,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_253,4.263,0.215,11.92,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_254,4.263,0.215,12.26,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_255,4.633,0.63,11.92,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_256,4.633,0.63,12.26,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_257,4.433,0.455,15.99,0.42,0.05,0.42,0,4f7fc4,1
Furniture,Furniture_258,4.633,0.65,15.99,0.04,0.34,0.4,0,4f7fc4,1
Furniture,Furniture_259,4.603,0.215,15.82,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_260,4.603,0.215,16.16,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_261,4.263,0.215,15.82,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_262,4.263,0.215,16.16,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_263,4.633,0.63,15.82,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_264,4.633,0.63,16.16,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_265,4.433,0.455,17.94,0.42,0.05,0.42,0,4f7fc4,1
Furniture,Furniture_266,4.633,0.65,17.94,0.04,0.34,0.4,0,4f7fc4,1
Furniture,Furniture_267,4.603,0.215,17.77,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_268,4.603,0.215,18.11,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_269,4.263,0.215,17.77,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_270,4.263,0.215,18.11,0.03,0.43,0.03,0,5a5f66,1
Furniture,Furniture_271,4.633,0.63,17.77,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_272,4.633,0.63,18.11,0.03,0.4,0.03,0,5a5f66,1
Furniture,Furniture_273,-2.4765,0.22,11.895,0.36,0.44,3,0,d8b88a,1
Furniture,Furniture_274,-2.4765,0.455,11.895,0.4,0.03,3.04,0,e6c99a,1
Furniture,Furniture_275,-2.4765,0.22,15.34,0.36,0.44,3,0,d8b88a,1
Furniture,Furniture_276,-2.4765,0.455,15.34,0.4,0.03,3.04,0,e6c99a,1
Furniture,Furniture_277,-2.4765,0.22,18.785,0.36,0.44,3,0,d8b88a,1
Furniture,Furniture_278,-2.4765,0.455,18.785,0.4,0.03,3.04,0,e6c99a,1
Furniture,Furniture_279,-4.095,0.45,8.125,0.5,0.9,2.4,0,c79a62,1
Furniture,Furniture_280,-4.095,0.92,8.125,0.56,0.04,2.5,0,dcb98a,1
Furniture,Furniture_281,-3.8545,0.45,7.125,0.02,0.8,0.36,0,f2f2f0,1
Furniture,Furniture_282,-3.8545,0.45,7.525,0.02,0.8,0.36,0,f2f2f0,1
Furniture,Furniture_283,-3.8545,0.45,7.925,0.02,0.8,0.36,0,f2f2f0,1
Furniture,Furniture_284,-3.8545,0.45,8.325,0.02,0.8,0.36,0,f2f2f0,1
Furniture,Furniture_285,-3.8545,0.45,8.725,0.02,0.8,0.36,0,f2f2f0,1
Furniture,Furniture_286,-3.8545,0.45,9.125,0.02,0.8,0.36,0,f2f2f0,1
Furniture,Furniture_287,-4.3095,1.625,7.325,0.03,0.65,0.5,0,3a3a3a,1
Furniture,Furniture_288,-4.2965,1.625,7.325,0.03,0.57,0.42,0,c3cfd8,1
Furniture,Furniture_289,-4.3095,1.625,8.125,0.03,0.65,0.5,0,3a3a3a,1
Furniture,Furniture_290,-4.2965,1.625,8.125,0.03,0.57,0.42,0,c3cfd8,1
Furniture,Furniture_291,-4.3095,1.625,8.925,0.03,0.65,0.5,0,3a3a3a,1
Furniture,Furniture_292,-4.2965,1.625,8.925,0.03,0.57,0.42,0,c3cfd8,1
Furniture,Furniture_293,1.17,0.46,23.725,2.2,0.92,0.5,0,c9cdc9,1
Furniture,Furniture_294,1.17,0.94,23.725,2.3,0.04,0.56,0,f2f2f0,1
Furniture,Furniture_295,2.0306,0.475,23.478,0.012,0.85,0.01,0,6f7371,1
Furniture,Furniture_296,1.7861,0.475,23.478,0.012,0.85,0.01,0,6f7371,1
Furniture,Furniture_297,1.5417,0.475,23.478,0.012,0.85,0.01,0,6f7371,1
Furniture,Furniture_298,1.2972,0.475,23.478,0.012,0.85,0.01,0,6f7371,1
Furniture,Furniture_299,1.0528,0.475,23.478,0.012,0.85,0.01,0,6f7371,1
Furniture,Furniture_300,0.8083,0.475,23.478,0.012,0.85,0.01,0,6f7371,1
Furniture,Furniture_301,0.5639,0.475,23.478,0.012,0.85,0.01,0,6f7371,1
Furniture,Furniture_302,0.3194,0.475,23.478,0.012,0.85,0.01,0,6f7371,1
Furniture,Furniture_303,1.17,0.476,23.478,2.2,0.012,0.01,0,6f7371,1
Furniture,Furniture_304,1.885,1.06,23.725,0.2,0.2,0.2,0,e8e8e8,1
Furniture,Furniture_305,1.43,1.06,23.725,0.12,0.2,0.12,0,d24b6a,1
Furniture,Furniture_306,0.91,1.06,23.725,0.14,0.2,0.14,0,3a3a3a,1
Furniture,Furniture_307,0.455,1.06,23.725,0.1,0.2,0.1,0,d9d9d9,1
Furniture,Furniture_308,-3.77,0.425,26.52,0.5,0.85,0.9,0,b8bcc0,1
Furniture,Furniture_309,-3.77,0.865,26.52,0.42,0.03,0.8,0,8a8f94,1
Furniture,Furniture_310,-4.004,0.99,26.52,0.04,0.22,0.9,0,b8bcc0,1
Furniture,Furniture_311,-3.9325,1.05,26.52,0.03,0.3,0.03,0,9a9fa4,1
DoorLeaf,DoorLeaf_006,-0.299,1,29.12,0.05,2,0.9,0,9aa3ac,1
Furniture,Furniture_312,-0.299,2.03,29.12,0.1,0.06,1,0,b89558,1
Furniture,Furniture_313,-0.325,2.325,29.12,0.04,0.15,0.4,0,2f9e5a,1
Furniture,Furniture_314,-4.043,1.3,29.77,0.04,1.6,0.8,0,f0efe9,1
Furniture,Furniture_315,5.18,0.9,23.66,0.03,1.8,0.35,0,dcb47c,1
Furniture,Furniture_316,4.31,0.9,23.66,0.03,1.8,0.35,0,dcb47c,1
Furniture,Furniture_317,4.745,0.015,23.66,0.9,0.03,0.35,0,dcb47c,1
Furniture,Furniture_318,4.745,0.4575,23.66,0.9,0.03,0.35,0,dcb47c,1
Furniture,Furniture_319,4.745,0.9,23.66,0.9,0.03,0.35,0,dcb47c,1
Furniture,Furniture_320,4.745,1.3425,23.66,0.9,0.03,0.35,0,dcb47c,1
Furniture,Furniture_321,4.745,1.785,23.66,0.9,0.03,0.35,0,dcb47c,1
Furniture,Furniture_322,4.745,0.9,23.825,0.9,1.8,0.02,0,c9a068,1
Furniture,Furniture_323,5.2,1.1,23.66,0.14,0.2,0.2,0,5a7fb0,1
Furniture,Furniture_324,4.875,1.1,23.66,0.14,0.2,0.2,0,d9d9d9,1
Furniture,Furniture_325,4.42,1.6,23.66,0.14,0.2,0.2,0,c0504d,1
Furniture,Furniture_326,4.615,0.6,23.66,0.14,0.2,0.2,0,8aa05a,1
Furniture,Furniture_327,5.785,0.175,23.01,0.3,0.35,0.3,0,8a7355,1
Furniture,Furniture_328,5.785,0.65,23.01,0.45,0.6,0.45,0,3f8f4a,1
Furniture,Furniture_329,5.785,1.125,23.01,0.3,0.35,0.3,0,4aa35a,1
Furniture,Furniture_330,4.81,0.915,1.155,0.78,1.83,0.72,0,f3f3f3,1
Furniture,Furniture_331,4.81,0.975,1.515,0.74,1.45,0.03,0,2a4fa8,1
Furniture,Furniture_332,4.81,0.15,1.525,0.7,0.14,0.03,0,1d1d1d,1
Glass,Glass_034,3.9,0.475,1.3,0.5,0.75,0.5,0,ffffff,0.35
Furniture,Furniture_333,3.9,0.08,1.3,0.5,0.04,0.5,0,cfd2d4,1
Furniture,Furniture_334,3.9,0.87,1.3,0.46,0.04,0.46,0,f2d03a,1
Glass,Glass_035,3.9,0.475,1.95,0.5,0.75,0.5,0,ffffff,0.35
Furniture,Furniture_335,3.9,0.08,1.95,0.5,0.04,0.5,0,cfd2d4,1
Furniture,Furniture_336,3.9,0.87,1.95,0.46,0.04,0.46,0,f2d03a,1
Furniture,Furniture_337,3.055,1.825,0.8125,0.15,0.25,0.02,0,d23b3b,1
Furniture,Furniture_338,5.33,1.225,20.15,0.03,0.85,0.6,0,f2f2f2,1
Furniture,Furniture_339,5.35,1.225,20.15,0.02,0.89,0.64,0,2c4f8f,1
Furniture,Furniture_340,5.33,0.4,19.9,0.04,0.8,0.04,0,6b4f33,1
Furniture,Furniture_341,5.33,0.4,20.4,0.04,0.8,0.04,0,6b4f33,1
Furniture,Furniture_342,5.46,1.225,5.72,0.03,0.85,0.6,0,f2f2f2,1
Furniture,Furniture_343,5.48,1.225,5.72,0.02,0.89,0.64,0,2c4f8f,1
Furniture,Furniture_344,5.46,0.4,5.47,0.04,0.8,0.04,0,6b4f33,1
Furniture,Furniture_345,5.46,0.4,5.97,0.04,0.8,0.04,0,6b4f33,1
Furniture,Furniture_346,-3.64,1.225,6.11,0.03,0.85,0.6,0,f2f2f2,1
Furniture,Furniture_347,-3.62,1.225,6.11,0.02,0.89,0.64,0,2c4f8f,1
Furniture,Furniture_348,-3.64,0.4,5.86,0.04,0.8,0.04,0,6b4f33,1
Furniture,Furniture_349,-3.64,0.4,6.36,0.04,0.8,0.04,0,6b4f33,1
Furniture,Furniture_350,-3.185,0.465,3.77,0.4,0.05,0.4,0,e8742c,1
Furniture,Furniture_351,-3.385,0.74,3.77,0.04,0.5,0.4,0,e8742c,1
Furniture,Furniture_352,-3.185,0.22,3.77,0.3,0.44,0.3,0,e8742c,1
Furniture,Furniture_353,7.41,0.735,18.2,0.7,0.03,1.4,0,d9d2c4,1
Furniture,Furniture_354,7.41,0.36,17.55,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_355,7.41,0.36,18.85,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_356,7.51,0.9,18.2,0.05,0.3,0.5,0,1f2328,1
Furniture,Furniture_357,7.31,0.755,18.2,0.18,0.01,0.4,0,2a2d31,1
Furniture,Furniture_358,7.41,0.735,20.15,0.7,0.03,1.4,0,d9d2c4,1
Furniture,Furniture_359,7.41,0.36,19.5,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_360,7.41,0.36,20.8,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_361,7.51,0.9,20.15,0.05,0.3,0.5,0,1f2328,1
Furniture,Furniture_362,7.31,0.755,20.15,0.18,0.01,0.4,0,2a2d31,1
Furniture,Furniture_363,7.41,0.735,22.1,0.7,0.03,1.4,0,d9d2c4,1
Furniture,Furniture_364,7.41,0.36,21.45,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_365,7.41,0.36,22.75,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_366,7.51,0.9,22.1,0.05,0.3,0.5,0,1f2328,1
Furniture,Furniture_367,7.31,0.755,22.1,0.18,0.01,0.4,0,2a2d31,1
Furniture,Furniture_368,8.84,0.735,18.2,0.7,0.03,1.4,0,d9d2c4,1
Furniture,Furniture_369,8.84,0.36,17.55,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_370,8.84,0.36,18.85,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_371,8.94,0.9,18.2,0.05,0.3,0.5,0,1f2328,1
Furniture,Furniture_372,8.74,0.755,18.2,0.18,0.01,0.4,0,2a2d31,1
Furniture,Furniture_373,8.84,0.735,20.15,0.7,0.03,1.4,0,d9d2c4,1
Furniture,Furniture_374,8.84,0.36,19.5,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_375,8.84,0.36,20.8,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_376,8.94,0.9,20.15,0.05,0.3,0.5,0,1f2328,1
Furniture,Furniture_377,8.74,0.755,20.15,0.18,0.01,0.4,0,2a2d31,1
Furniture,Furniture_378,8.84,0.735,22.1,0.7,0.03,1.4,0,d9d2c4,1
Furniture,Furniture_379,8.84,0.36,21.45,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_380,8.84,0.36,22.75,0.6,0.72,0.04,0,9a9fa4,1
Furniture,Furniture_381,8.94,0.9,22.1,0.05,0.3,0.5,0,1f2328,1
Furniture,Furniture_382,8.74,0.755,22.1,0.18,0.01,0.4,0,2a2d31,1
Furniture,Furniture_383,6.383,0.015,18.98,0.4,0.03,1.8,0,e3c08f,1
Furniture,Furniture_384,6.383,0.45,18.98,0.4,0.03,1.8,0,e3c08f,1
Furniture,Furniture_385,6.383,0.885,18.98,0.4,0.03,1.8,0,e3c08f,1
Furniture,Furniture_386,6.383,0.45,18.08,0.4,0.9,0.03,0,e3c08f,1
Furniture,Furniture_387,6.383,0.45,19.88,0.4,0.9,0.03,0,e3c08f,1
Furniture,Furniture_388,6.573,0.45,18.98,0.02,0.9,1.8,0,c9a068,1
Furniture,Furniture_389,6.383,1.03,18.59,0.14,0.2,0.14,0,c0282d,1
Furniture,Furniture_390,6.383,1,19.045,0.18,0.14,0.18,0,222222,1
Furniture,Furniture_391,6.383,1.01,19.435,0.22,0.16,0.22,0,eeeeee,1
Furniture,Furniture_392,6.383,1.055,19.76,0.25,0.25,0.05,0,d23b3b,1
Furniture,Furniture_393,6.383,0.955,18.2,0.25,0.05,0.5,0,e8dcc8,1
Furniture,Furniture_394,4.875,3.08,3.12,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_395,4.875,3.08,8.97,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_396,4.875,3.08,14.82,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_397,4.875,3.08,20.345,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_398,-3.38,3.08,3.77,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_399,-3.38,3.08,9.62,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_400,-3.38,3.08,15.47,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_401,-3.38,3.08,19.695,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_402,4.81,3.08,2.795,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_403,-0.845,3.08,2.795,0.3,0.04,1.2,0,fffff0,1
Furniture,Furniture_404,4.875,3.09,6.045,0.25,0.02,1,0,3a3d40,1
Furniture,Furniture_405,4.875,3.09,17.745,0.25,0.02,1,0,3a3d40,1
Furniture,Furniture_406,-3.38,3.09,12.87,0.25,0.02,1,0,3a3d40,1
Furniture,Furniture_407,4.875,3.085,11.57,0.1,0.03,0.1,0,f5f5f5,1
Furniture,Furniture_408,-3.38,3.085,7.02,0.1,0.03,0.1,0,f5f5f5,1
Furniture,Furniture_409,2.795,3.085,22.62,0.1,0.03,0.1,0,f5f5f5,1
DoorLeaf,DoorLeaf_007,6.56,1,1.01,0.9,2,0.05,0,9aa3ac,1
DoorLeaf,DoorLeaf_008,6.56,1,6.275,0.9,2,0.05,0,9aa3ac,1
DoorLeaf,DoorLeaf_009,6.56,1,13.815,0.9,2,0.05,0,9aa3ac,1
DoorLeaf,DoorLeaf_010,6.56,1,20.64,0.9,2,0.05,0,9aa3ac,1
DoorLeaf,DoorLeaf_011,-4.87,1,0.685,0.9,2,0.05,0,9aa3ac,1
DoorLeaf,DoorLeaf_012,-4.87,1,5.365,0.9,2,0.05,0,9aa3ac,1
DoorLeaf,DoorLeaf_013,-4.87,1,11.085,0.9,2,0.05,0,9aa3ac,1
DoorLeaf,DoorLeaf_014,-4.87,1,18.235,0.9,2,0.05,0,9aa3ac,1
DoorLeaf,DoorLeaf_015,3.345,1,24.5,0.05,2,0.9,0,9aa3ac,1
DoorLeaf,DoorLeaf_016,2.955,1,0.265,0.05,2,0.9,0,9aa3ac,1
EVShaft,EVShaft_001,0,1.7,0,2.9,3.4,2.9,0,8a949e,1
EVDoor,EVDoor_001,0,1.05,1.5,1.5,2.1,0.12,0,4a5058,1
";

    // text,posX,posY,posZ
    const string LABELS = @"
301教室,11.895,1.69,-1.885
302教室,11.895,1.69,5.915
303教室,11.895,1.69,13.26
ゲーム開発室B,11.895,1.69,20.475
ゲーム開発室A,8.645,1.69,28.6
ソフトウェア開発室,-10.27,1.69,-2.015
306教室,-10.27,1.69,5.6225
307教室,-10.27,1.69,12.935
308教室,-10.27,1.69,20.085
ゲームデザイン室,-13.0325,1.69,28.3725
吹抜,0.715,1.6,13.065
";
}
#endif
