#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 分割したパーツ(FBX)を ElevatorLayout.json の位置どおりに組み立てます。
/// メニュー: Tools > Elevator > Assemble From Parts
/// 必ず Assets 内の「Editor」という名前のフォルダに置いてください。
/// </summary>
public static class ElevatorAssembler
{
    [System.Serializable] class Item { public string name, parent, group; public bool isMesh; public float[] localPosition; }
    [System.Serializable] class Layout { public Item[] items; }

    [MenuItem("Tools/Elevator/Assemble From Parts")]
    static void Assemble()
    {
        var jsonGuid = AssetDatabase.FindAssets("ElevatorLayout t:TextAsset");
        if (jsonGuid.Length == 0) { EditorUtility.DisplayDialog("Elevator", "ElevatorLayout.json が Assets 内に見つかりません。", "OK"); return; }
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>(AssetDatabase.GUIDToAssetPath(jsonGuid[0]));
        var layout = JsonUtility.FromJson<Layout>(json.text);

        var made = new Dictionary<string, Transform>();
        foreach (var it in layout.items)
        {
            GameObject go = null;
            if (it.isMesh)
            {
                var prefab = FindModel(it.name);
                if (prefab == null) { Debug.LogWarning($"[Elevator] パーツが見つかりません: {it.name}.fbx"); continue; }
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = it.name;
            }
            else go = new GameObject(it.name);

            if (!string.IsNullOrEmpty(it.parent) && made.TryGetValue(it.parent, out var p)) go.transform.SetParent(p, false);
            var lp = it.localPosition;
            go.transform.localPosition = new Vector3(lp[0], lp[1], lp[2]);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            made[it.name] = go.transform;
        }

        if (made.TryGetValue("Elevator_Root", out var root))
        {
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Assemble Elevator");
            Selection.activeTransform = root;
        }
    }

    static GameObject FindModel(string name)
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:Model"))
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name && path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
    }
}
#endif
