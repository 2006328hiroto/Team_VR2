// パーツ定義からメッシュを生成する(tools/generate.py と同じ形状・同じUV規則: 1UV = 1m)。
using System.Collections.Generic;
using UnityEngine;

namespace ElevatorRoom
{
    public static class RoomMeshFactory
    {
        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();

            public void Quad(Vector3[] p, Vector3 normal, Vector2[] uvs, Vector3[] normals = null)
            {
                if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), normal) < 0)
                {
                    System.Array.Reverse(p); System.Array.Reverse(uvs);
                    if (normals != null) System.Array.Reverse(normals);
                }
                int b = v.Count;
                for (int i = 0; i < 4; i++)
                {
                    v.Add(p[i]); n.Add(normals != null ? normals[i] : normal); uv.Add(uvs[i]);
                }
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }

            public void Tri(Vector3[] p, Vector3 normal, Vector2[] uvs)
            {
                if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), normal) < 0)
                {
                    System.Array.Reverse(p); System.Array.Reverse(uvs);
                }
                int b = v.Count;
                for (int i = 0; i < 3; i++) { v.Add(p[i]); n.Add(normal); uv.Add(uvs[i]); }
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
        }

        // 法線, U軸, V軸
        static readonly Vector3[,] Faces =
        {
            { Vector3.right,   Vector3.back,  Vector3.up },
            { Vector3.left,    Vector3.forward, Vector3.up },
            { Vector3.up,      Vector3.right, Vector3.back },
            { Vector3.down,    Vector3.right, Vector3.forward },
            { Vector3.forward, Vector3.right, Vector3.up },
            { Vector3.back,    Vector3.left,  Vector3.up },
        };

        static readonly int[,] Corners = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } };

        static void Box(Builder m, Vector3 size, Vector3 c)
        {
            Vector3 s = size * 0.5f;
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = Faces[f, 0], u = Faces[f, 1], w = Faces[f, 2];
                float hn = Vector3.Dot(Abs(n), s), hu = Vector3.Dot(Abs(u), s), hv = Vector3.Dot(Abs(w), s);
                var p = new Vector3[4]; var uvs = new Vector2[4];
                for (int k = 0; k < 4; k++)
                {
                    p[k] = c + n * hn + u * (hu * Corners[k, 0]) + w * (hv * Corners[k, 1]);
                    uvs[k] = new Vector2(Vector3.Dot(p[k], u), Vector3.Dot(p[k], w));
                }
                m.Quad(p, n, uvs);
            }
        }

        static Vector3 Abs(Vector3 a) { return new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z)); }

        static void Cylinder(Builder m, float diameter, float length, int segments)
        {
            float r = diameter * 0.5f, h = length * 0.5f;
            int seg = Mathf.Max(3, segments);
            for (int i = 0; i < seg; i++)
            {
                float a0 = 2 * Mathf.PI * i / seg, a1 = 2 * Mathf.PI * (i + 1) / seg;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0), c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                var p = new[] { new Vector3(r * c0, -h, r * s0), new Vector3(r * c1, -h, r * s1),
                                new Vector3(r * c1, h, r * s1), new Vector3(r * c0, h, r * s0) };
                var nr = new[] { new Vector3(c0, 0, s0), new Vector3(c1, 0, s1), new Vector3(c1, 0, s1), new Vector3(c0, 0, s0) };
                var uvs = new[] { new Vector2(a0 * r, -h), new Vector2(a1 * r, -h), new Vector2(a1 * r, h), new Vector2(a0 * r, h) };
                m.Quad(p, new Vector3((c0 + c1) * 0.5f, 0, (s0 + s1) * 0.5f), uvs, nr);
                for (int k = 0; k < 2; k++)
                {
                    float y = k == 0 ? h : -h;
                    var tp = new[] { new Vector3(0, y, 0), new Vector3(r * c0, y, r * s0), new Vector3(r * c1, y, r * s1) };
                    var tuv = new[] { new Vector2(tp[0].x, tp[0].z), new Vector2(tp[1].x, tp[1].z), new Vector2(tp[2].x, tp[2].z) };
                    m.Tri(tp, k == 0 ? Vector3.up : Vector3.down, tuv);
                }
            }
        }

        static void Frame(Builder m, Vector3 s, float b, bool openBottom)
        {
            Box(m, new Vector3(b, s.y, s.z), new Vector3(-(s.x - b) * 0.5f, 0, 0));
            Box(m, new Vector3(b, s.y, s.z), new Vector3((s.x - b) * 0.5f, 0, 0));
            Box(m, new Vector3(s.x - 2 * b, b, s.z), new Vector3(0, (s.y - b) * 0.5f, 0));
            if (!openBottom) Box(m, new Vector3(s.x - 2 * b, b, s.z), new Vector3(0, -(s.y - b) * 0.5f, 0));
        }

        static void PanelWithHole(Builder m, Vector3 s, Vector2 hole, Vector2 off)
        {
            float w = s.x, h = s.y, d = s.z, hw = hole.x, hh = hole.y;
            float l = off.x - hw * 0.5f, r = off.x + hw * 0.5f, bt = off.y - hh * 0.5f, tp = off.y + hh * 0.5f;
            if (l > -w * 0.5f) Box(m, new Vector3(l + w * 0.5f, h, d), new Vector3((-w * 0.5f + l) * 0.5f, 0, 0));
            if (r < w * 0.5f) Box(m, new Vector3(w * 0.5f - r, h, d), new Vector3((r + w * 0.5f) * 0.5f, 0, 0));
            if (bt > -h * 0.5f) Box(m, new Vector3(hw, bt + h * 0.5f, d), new Vector3(off.x, (-h * 0.5f + bt) * 0.5f, 0));
            if (tp < h * 0.5f) Box(m, new Vector3(hw, h * 0.5f - tp, d), new Vector3(off.x, (tp + h * 0.5f) * 0.5f, 0));
        }

        public static Mesh Build(PartDef p)
        {
            p.Sanitize();
            var m = new Builder();
            var size = new Vector3(p.size[0], p.size[1], p.size[2]);
            switch (p.type)
            {
                case "cylinder": Cylinder(m, size.x, size.y, p.segments); break;
                case "frame": Frame(m, size, p.border, p.openBottom); break;
                case "panelWithHole":
                    PanelWithHole(m, size, new Vector2(p.hole[0], p.hole[1]), new Vector2(p.holeOffset[0], p.holeOffset[1])); break;
                case "box": Box(m, size, Vector3.zero); break;
                default:
                    Debug.LogWarning("[ElevatorRoom] 未対応の形状 '" + p.type + "' (" + p.name + ")。box で生成します。");
                    Box(m, size, Vector3.zero); break;
            }
            var mesh = new Mesh { name = p.name };
            mesh.SetVertices(m.v);
            mesh.SetNormals(m.n);
            mesh.SetUVs(0, m.uv);
            mesh.SetTriangles(m.t, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
