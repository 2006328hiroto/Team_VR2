// 204教室: 生成した部屋のルート。設定ファイルの場所とマテリアル一覧を保持する
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Room204
{
    [Serializable]
    public class MaterialDef
    {
        public string key;
        public string jp;
        public Color color = Color.white;     // sRGB
        public float smoothness = 0.2f;
        public float metallic = 0f;
        public bool hasEmission;
        public Color emission = Color.black;
    }

    [DisallowMultipleComponent]
    public class Room204Root : MonoBehaviour
    {
        [Tooltip("設定ファイル(JSON)のパス。Assets/ からの相対パス")]
        public string configPath = "Assets/Room204/Config/room204_config.json";
        public List<MaterialDef> materials = new List<MaterialDef>();
        [Tooltip("推定パーツを色分け表示中か")] public bool showSourceColors;
        [Tooltip("メッシュを Assets/Room204/Meshes に .asset として保存する(プレハブ化・共有に必要)")]
        public bool saveMeshAssets = true;

        public MaterialDef FindMaterial(string key)
        {
            foreach (var m in materials) if (m.key == key) return m;
            return null;
        }
    }
}
