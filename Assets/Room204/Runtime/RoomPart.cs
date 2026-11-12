// 204教室: 1パーツの定義を保持するコンポーネント (位置・回転は Transform が正)
using System.Collections.Generic;
using UnityEngine;

namespace Room204
{
    [DisallowMultipleComponent]
    public class RoomPart : MonoBehaviour
    {
        [Tooltip("パーツ名(英数字・設定ファイルのキー)")] public string partName;
        [Tooltip("日本語名")] public string jp;
        [Tooltip("形状の種類")] public string shape = "box";
        [Tooltip("役割別フォルダ")] public string category = "Fixtures";
        [Tooltip("寸法 (ローカルX,Y,Z) m")] public Vector3 size = Vector3.one;
        [Tooltip("形状ごとの追加パラメータ")] public List<PartParam> parameters = new List<PartParam>();
        [Tooltip("マテリアル名(設定ファイルの materials のキー)")] public string material;
        [Tooltip("実測 / 一部推定 / 推定")] public string source = "実測";
        [Tooltip("変更してよい範囲の目安")] public string tolerance;
        [TextArea] public string note;
        [Tooltip("繰り返し定義から生成された場合: 定義名")] public string arrayName;
        [Tooltip("繰り返し定義から生成された場合: 何番目か(1始まり)")] public int arrayIndex;

        public bool IsEstimated { get { return source != "実測"; } }

        public float GetParam(string key, float def)
        {
            foreach (var p in parameters) if (p.key == key) return p.value;
            return def;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = source == "推定" ? new Color(1f, 0.36f, 0.2f) : source == "一部推定" ? new Color(1f, 0.84f, 0.2f) : new Color(0.3f, 0.8f, 1f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
