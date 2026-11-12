// 204教室: パーツ形状の生成 (Python版 tools/build_room.py と同じロジック)
// 座標: Unity左手系・Y-up・メートル。ピボット=パーツ中心。UV: 1UV = 1m (面ごとの平面投影)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Room204
{
    [Serializable]
    public class PartParam
    {
        public string key;
        public float value;
        public PartParam() { }
        public PartParam(string k, float v) { key = k; value = v; }
    }

    /// <summary>生成途中のメッシュ(フラットシェーディング: 面ごとに頂点を持つ)</summary>
    public class MeshData
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();

        static Vector2 PlanarUV(Vector3 p, Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ax >= ay && ax >= az) return new Vector2(p.z, p.y);
            if (ay >= az) return new Vector2(p.x, p.z);
            return new Vector2(p.x, p.y);
        }

        /// <summary>凸多角形を追加。want(外向きの目安)に合わせて巻き順を揃える。表向き = Cross(b-a, c-a)</summary>
        public void Poly(IList<Vector3> pts, Vector3 want)
        {
            var list = new List<Vector3>(pts);
            Vector3 n = Vector3.Cross(list[1] - list[0], list[2] - list[0]);
            if (Vector3.Dot(n, want) < 0) list.Reverse();
            n = Vector3.Cross(list[1] - list[0], list[2] - list[0]).normalized;
            int b = v.Count;
            foreach (var p in list) { v.Add(p); uv.Add(PlanarUV(p, n)); }
            for (int i = 1; i < list.Count - 1; i++) { t.Add(b); t.Add(b + i); t.Add(b + i + 1); }
        }

        public void Box(Vector3 c, Vector3 s)
        {
            float x0 = c.x - s.x / 2, x1 = c.x + s.x / 2, y0 = c.y - s.y / 2, y1 = c.y + s.y / 2, z0 = c.z - s.z / 2, z1 = c.z + s.z / 2;
            Poly(new[] { V(x1, y0, z0), V(x1, y1, z0), V(x1, y1, z1), V(x1, y0, z1) }, Vector3.right);
            Poly(new[] { V(x0, y0, z0), V(x0, y0, z1), V(x0, y1, z1), V(x0, y1, z0) }, Vector3.left);
            Poly(new[] { V(x0, y1, z0), V(x0, y1, z1), V(x1, y1, z1), V(x1, y1, z0) }, Vector3.up);
            Poly(new[] { V(x0, y0, z0), V(x1, y0, z0), V(x1, y0, z1), V(x0, y0, z1) }, Vector3.down);
            Poly(new[] { V(x0, y0, z1), V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1) }, Vector3.forward);
            Poly(new[] { V(x0, y0, z0), V(x0, y1, z0), V(x1, y1, z0), V(x1, y0, z0) }, Vector3.back);
        }

        public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }

    public static class MeshGen
    {
        public static readonly string[] Shapes = { "box", "cylinder", "frame", "openbox", "curtain", "arc_panel", "corner_counter" };
        public static readonly string[] ShapesJp = { "直方体", "円柱", "枠", "箱棚(前面開放)", "カーテン", "円弧パネル", "L字カウンター" };

        static float P(List<PartParam> ps, string key, float def)
        {
            if (ps != null) foreach (var p in ps) if (p.key == key) return p.value;
            return def;
        }

        /// <summary>形状を生成。arc_panel は外接寸法を size に書き戻す。</summary>
        public static MeshData Build(string shape, ref Vector3 size, List<PartParam> ps)
        {
            switch (shape)
            {
                case "box": { var m = new MeshData(); m.Box(Vector3.zero, size); return m; }
                case "cylinder": return Cylinder(size, ps);
                case "frame": return Frame(size, ps);
                case "openbox": return OpenBox(size, ps);
                case "curtain": return Curtain(size, ps);
                case "arc_panel": return ArcPanel(ref size, ps);
                case "corner_counter": return CornerCounter(size, ps);
            }
            throw new ArgumentException("未対応の形状: " + shape);
        }

        static MeshData Cylinder(Vector3 s, List<PartParam> ps)
        {
            int n = (int)P(ps, "segments", 20); var m = new MeshData();
            float rx = s.x / 2, rz = s.z / 2, h = s.y / 2;
            var ring = new Vector2[n];
            for (int i = 0; i < n; i++) { float a = 2 * Mathf.PI * i / n; ring[i] = new Vector2(rx * Mathf.Cos(a), rz * Mathf.Sin(a)); }
            for (int i = 0; i < n; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % n];
                var mid = new Vector3((a.x + b.x) / 2, 0, (a.y + b.y) / 2);
                m.Poly(new[] { MeshData.V(a.x, -h, a.y), MeshData.V(b.x, -h, b.y), MeshData.V(b.x, h, b.y), MeshData.V(a.x, h, a.y) }, mid);
            }
            var top = new List<Vector3>(); var bot = new List<Vector3>();
            foreach (var p in ring) { top.Add(MeshData.V(p.x, h, p.y)); bot.Add(MeshData.V(p.x, -h, p.y)); }
            m.Poly(top, Vector3.up); m.Poly(bot, Vector3.down);
            return m;
        }

        static MeshData Frame(Vector3 s, List<PartParam> ps)
        {
            float b = P(ps, "border", 0.04f);
            float bt = P(ps, "border_top", b), bb = P(ps, "border_bottom", b), bs = P(ps, "border_side", b);
            var m = new MeshData();
            if (bt > 0) m.Box(new Vector3(0, s.y / 2 - bt / 2, 0), new Vector3(s.x, bt, s.z));
            if (bb > 0) m.Box(new Vector3(0, -s.y / 2 + bb / 2, 0), new Vector3(s.x, bb, s.z));
            float ih = s.y - bt - bb, cy = (bb - bt) / 2;
            if (bs > 0 && ih > 0)
            {
                m.Box(new Vector3(-s.x / 2 + bs / 2, cy, 0), new Vector3(bs, ih, s.z));
                m.Box(new Vector3(s.x / 2 - bs / 2, cy, 0), new Vector3(bs, ih, s.z));
            }
            return m;
        }

        static MeshData OpenBox(Vector3 s, List<PartParam> ps)
        {
            float t = P(ps, "thickness", 0.02f); int shelves = (int)P(ps, "shelves", 0); bool back = P(ps, "back", 1) > 0.5f;
            var m = new MeshData();
            m.Box(new Vector3(0, s.y / 2 - t / 2, 0), new Vector3(s.x, t, s.z));
            m.Box(new Vector3(0, -s.y / 2 + t / 2, 0), new Vector3(s.x, t, s.z));
            m.Box(new Vector3(-s.x / 2 + t / 2, 0, 0), new Vector3(t, s.y - 2 * t, s.z));
            m.Box(new Vector3(s.x / 2 - t / 2, 0, 0), new Vector3(t, s.y - 2 * t, s.z));
            if (back) m.Box(new Vector3(0, 0, -s.z / 2 + t / 2), new Vector3(s.x - 2 * t, s.y - 2 * t, t));
            for (int i = 0; i < shelves; i++)
            {
                float y = -s.y / 2 + t + (s.y - 2 * t) * (i + 1) / (shelves + 1);
                m.Box(new Vector3(0, y, 0), new Vector3(s.x - 2 * t, t, s.z - (back ? t : 0)));
            }
            return m;
        }

        static MeshData Curtain(Vector3 s, List<PartParam> ps)
        {
            int folds = (int)P(ps, "folds", Mathf.Max(2, Mathf.Round(s.x / 0.14f)));
            int segs = folds * 6; float amp = s.z / 2; var m = new MeshData();
            var xs = new float[segs + 1]; var zs = new float[segs + 1];
            for (int i = 0; i <= segs; i++) { xs[i] = -s.x / 2 + s.x * i / segs; zs[i] = amp * Mathf.Sin(2 * Mathf.PI * folds * i / segs); }
            for (int i = 0; i < segs; i++)
            {
                var a = MeshData.V(xs[i], -s.y / 2, zs[i]); var b = MeshData.V(xs[i + 1], -s.y / 2, zs[i + 1]);
                var c = MeshData.V(xs[i + 1], s.y / 2, zs[i + 1]); var d = MeshData.V(xs[i], s.y / 2, zs[i]);
                var tg = b - a; var nrm = new Vector3(-tg.z, 0, tg.x);
                m.Poly(new[] { a, b, c, d }, nrm);
                m.Poly(new[] { a, b, c, d }, -nrm);   // 裏面
            }
            return m;
        }

        /// <summary>円弧の点列(外周, 内周)と外接箱の中心・寸法</summary>
        public static void ArcPoints(List<PartParam> ps, out Vector4[] pts, out float cx, out float cz, out float w, out float d)
        {
            float r = P(ps, "radius", 0.5f), a0 = P(ps, "angle_start", 90), a1 = P(ps, "angle_end", 180);
            float th = P(ps, "thickness", 0.05f); int n = (int)P(ps, "segments", 8);
            pts = new Vector4[n + 1];
            float minx = float.MaxValue, maxx = float.MinValue, minz = float.MaxValue, maxz = float.MinValue;
            for (int i = 0; i <= n; i++)
            {
                float a = (a0 + (a1 - a0) * i / n) * Mathf.Deg2Rad;
                pts[i] = new Vector4(r * Mathf.Cos(a), r * Mathf.Sin(a), (r - th) * Mathf.Cos(a), (r - th) * Mathf.Sin(a));
                minx = Mathf.Min(minx, Mathf.Min(pts[i].x, pts[i].z)); maxx = Mathf.Max(maxx, Mathf.Max(pts[i].x, pts[i].z));
                minz = Mathf.Min(minz, Mathf.Min(pts[i].y, pts[i].w)); maxz = Mathf.Max(maxz, Mathf.Max(pts[i].y, pts[i].w));
            }
            cx = (minx + maxx) / 2; cz = (minz + maxz) / 2; w = maxx - minx; d = maxz - minz;
        }

        static MeshData ArcPanel(ref Vector3 size, List<PartParam> ps)
        {
            Vector4[] pts; float cx, cz, w, d;
            ArcPoints(ps, out pts, out cx, out cz, out w, out d);
            size = new Vector3(Mathf.Round(w * 10000) / 10000, size.y, Mathf.Round(d * 10000) / 10000);
            float h = size.y / 2; var m = new MeshData();
            for (int i = 0; i < pts.Length; i++) pts[i] -= new Vector4(cx, cz, cx, cz);
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 o0 = new Vector2(pts[i].x, pts[i].y), o1 = new Vector2(pts[i + 1].x, pts[i + 1].y);
                Vector2 i0 = new Vector2(pts[i].z, pts[i].w), i1 = new Vector2(pts[i + 1].z, pts[i + 1].w);
                Vector2 mo = (o0 + o1) / 2, mi = (i0 + i1) / 2;
                var outv = new Vector3(mo.x - mi.x, 0, mo.y - mi.y);
                m.Poly(new[] { MeshData.V(o0.x, -h, o0.y), MeshData.V(o1.x, -h, o1.y), MeshData.V(o1.x, h, o1.y), MeshData.V(o0.x, h, o0.y) }, outv);
                m.Poly(new[] { MeshData.V(i0.x, -h, i0.y), MeshData.V(i1.x, -h, i1.y), MeshData.V(i1.x, h, i1.y), MeshData.V(i0.x, h, i0.y) }, -outv);
                m.Poly(new[] { MeshData.V(o0.x, h, o0.y), MeshData.V(o1.x, h, o1.y), MeshData.V(i1.x, h, i1.y), MeshData.V(i0.x, h, i0.y) }, Vector3.up);
                m.Poly(new[] { MeshData.V(o0.x, -h, o0.y), MeshData.V(o1.x, -h, o1.y), MeshData.V(i1.x, -h, i1.y), MeshData.V(i0.x, -h, i0.y) }, Vector3.down);
            }
            int last = pts.Length - 1;
            foreach (int k in new[] { 0, last })
            {
                Vector4 p = pts[k], q = k == 0 ? pts[1] : pts[k - 1];
                var dir = new Vector3(p.x - q.x, 0, p.y - q.y);
                m.Poly(new[] { MeshData.V(p.x, -h, p.y), MeshData.V(p.z, -h, p.w), MeshData.V(p.z, h, p.w), MeshData.V(p.x, h, p.y) }, dir);
            }
            return m;
        }

        public static List<Vector2> CornerCounterPolygon(Vector3 s, List<PartParam> ps)
        {
            float da = P(ps, "leg_a_depth", 0.3f), db = P(ps, "leg_b_depth", 0.3f), r = P(ps, "radius", 0.3f);
            int n = (int)P(ps, "segments", 8);
            float x0 = -s.x / 2, z0 = -s.z / 2;
            var pts = new List<Vector2> { new Vector2(x0, z0), new Vector2(x0 + s.x, z0), new Vector2(x0 + s.x, z0 + da) };
            if (r > 0)
            {
                float cx = x0 + db + r, cz = z0 + da + r;
                for (int i = 0; i <= n; i++)
                {
                    float a = (270f - 90f * i / n) * Mathf.Deg2Rad;
                    pts.Add(new Vector2(cx + r * Mathf.Cos(a), cz + r * Mathf.Sin(a)));
                }
            }
            else pts.Add(new Vector2(x0 + db, z0 + da));
            pts.Add(new Vector2(x0 + db, z0 + s.z)); pts.Add(new Vector2(x0, z0 + s.z));
            return pts;
        }

        static MeshData CornerCounter(Vector3 s, List<PartParam> ps)
        {
            var pts = CornerCounterPolygon(s, ps); float h = s.y / 2; var m = new MeshData();
            Vector2 c = pts[0];
            for (int i = 1; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                m.Poly(new[] { MeshData.V(c.x, h, c.y), MeshData.V(a.x, h, a.y), MeshData.V(b.x, h, b.y) }, Vector3.up);
                m.Poly(new[] { MeshData.V(c.x, -h, c.y), MeshData.V(a.x, -h, a.y), MeshData.V(b.x, -h, b.y) }, Vector3.down);
            }
            int N = pts.Count;
            for (int i = 0; i < N; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % N];
                var outv = new Vector3(b.y - a.y, 0, -(b.x - a.x));
                m.Poly(new[] { MeshData.V(a.x, -h, a.y), MeshData.V(b.x, -h, b.y), MeshData.V(b.x, h, b.y), MeshData.V(a.x, h, a.y) }, outv);
            }
            return m;
        }
    }
}
