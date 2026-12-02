// シーン上の1パーツ。Inspector で数値編集 → 「このパーツだけ再生成」で反映。
using UnityEngine;

namespace ElevatorRoom
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RoomPart : MonoBehaviour
    {
        public PartDef def = new PartDef();
        /// <summary>繰り返し定義から生成された場合の定義名(単独パーツは空)</summary>
        public string arrayName = "";
        /// <summary>繰り返しの何番目か(1始まり)。単独パーツは 0</summary>
        public int arrayIndex;

        public bool IsArrayInstance { get { return !string.IsNullOrEmpty(arrayName); } }
        public bool IsEstimated { get { return def != null && def.source != "実測"; } }

        public RoomBuilder Builder { get { return GetComponentInParent<RoomBuilder>(); } }

        /// <summary>ギズモ等で Transform が定義と違う値になっているか</summary>
        public bool TransformDiffers()
        {
            if (def == null || def.position == null || def.position.Length != 3 || def.rotation == null || def.rotation.Length != 3) return false;
            var p = transform.localPosition;
            if (Mathf.Abs(p.x - def.position[0]) > 1e-5f || Mathf.Abs(p.y - def.position[1]) > 1e-5f || Mathf.Abs(p.z - def.position[2]) > 1e-5f) return true;
            var cur = Quaternion.Euler(def.rotation[0], def.rotation[1], def.rotation[2]);
            return Quaternion.Angle(cur, transform.localRotation) > 0.01f;
        }

        /// <summary>Transform(ギズモで動かした値)を定義側へ取り込む</summary>
        public bool PullTransform()
        {
            var p = transform.localPosition; var r = transform.localEulerAngles;
            bool changed = false;
            changed |= Set(ref def.position, new[] { p.x, p.y, p.z });
            var cur = Quaternion.Euler(def.rotation[0], def.rotation[1], def.rotation[2]);
            if (Quaternion.Angle(cur, transform.localRotation) > 0.01f)
            {
                def.rotation = new[] { Norm(r.x), Norm(r.y), Norm(r.z) };
                changed = true;
            }
            return changed;
        }

        public void ApplyTransform()
        {
            transform.localPosition = new Vector3(def.position[0], def.position[1], def.position[2]);
            transform.localRotation = Quaternion.Euler(def.rotation[0], def.rotation[1], def.rotation[2]);
            transform.localScale = Vector3.one;
        }

        static float Norm(float a)
        {
            a = Mathf.Repeat(a + 180f, 360f) - 180f;
            return Mathf.Round(a * 1000f) / 1000f;
        }

        static bool Set(ref float[] a, float[] b)
        {
            bool diff = false;
            for (int i = 0; i < 3; i++) if (Mathf.Abs(a[i] - b[i]) > 1e-5f) diff = true;
            if (diff) a = new[] { Round(b[0]), Round(b[1]), Round(b[2]) };
            return diff;
        }

        static float Round(float v) { return Mathf.Round(v * 10000f) / 10000f; }
    }
}
