// 設定ファイルの書き出し(日本語をそのまま、数値は小数4桁までで見やすく)。
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ElevatorRoom
{
    public static class RoomJsonWriter
    {
        static readonly CultureInfo IC = CultureInfo.InvariantCulture;

        public static string Write(RoomConfig c)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"meta\": {");
            Kv(sb, "name", c.meta.name, true); Kv(sb, "nameJp", c.meta.nameJp); Kv(sb, "unit", c.meta.unit);
            Kv(sb, "up", c.meta.up); Kv(sb, "coordinate", c.meta.coordinate); Kv(sb, "detailLevel", c.meta.detailLevel);
            KvRaw(sb, "version", c.meta.version.ToString(IC)); Kv(sb, "note", c.meta.note);
            sb.Append("},\n");
            sb.Append("  \"room\": {");
            KvRaw(sb, "width", F(c.room.width), true); KvRaw(sb, "depth", F(c.room.depth)); KvRaw(sb, "height", F(c.room.height));
            Kv(sb, "source", c.room.source); Kv(sb, "sourceDetail", c.room.sourceDetail); Kv(sb, "basis", c.room.basis);
            sb.Append("},\n");
            sb.Append("  \"materials\": [\n");
            for (int i = 0; i < c.materials.Count; i++)
            {
                var m = c.materials[i];
                sb.Append("    {");
                Kv(sb, "name", m.name, true); Kv(sb, "nameJp", m.nameJp); Kv(sb, "color", m.color);
                KvRaw(sb, "metallic", F(m.metallic)); KvRaw(sb, "smoothness", F(m.smoothness));
                KvRaw(sb, "emission", F(m.emission)); KvRaw(sb, "alpha", F(m.alpha));
                sb.Append(i < c.materials.Count - 1 ? "},\n" : "}\n");
            }
            sb.Append("  ],\n");
            sb.Append("  \"parts\": [\n");
            for (int i = 0; i < c.parts.Count; i++)
            {
                sb.Append("    {"); Part(sb, c.parts[i]);
                sb.Append(i < c.parts.Count - 1 ? "},\n" : "}\n");
            }
            sb.Append("  ],\n");
            sb.Append("  \"arrays\": [\n");
            for (int i = 0; i < c.arrays.Count; i++)
            {
                var a = c.arrays[i];
                sb.Append("    {"); Part(sb, a);
                KvRaw(sb, "count", a.count.ToString(IC)); KvRaw(sb, "step", Arr(a.step));
                sb.Append(", \"overrides\": [");
                var ovs = new List<PartOverride>();
                if (a.overrides != null) foreach (var o in a.overrides) if (o != null && !o.IsEmpty) ovs.Add(o);
                for (int k = 0; k < ovs.Count; k++)
                {
                    var o = ovs[k];
                    sb.Append(k == 0 ? "\n      {" : ",\n      {");
                    KvRaw(sb, "index", o.index.ToString(IC), true);
                    if (o.position != null && o.position.Length == 3) KvRaw(sb, "position", Arr(o.position));
                    if (o.rotation != null && o.rotation.Length == 3) KvRaw(sb, "rotation", Arr(o.rotation));
                    if (o.size != null && o.size.Length == 3) KvRaw(sb, "size", Arr(o.size));
                    if (o.hole != null && o.hole.Length == 2) KvRaw(sb, "hole", Arr(o.hole));
                    if (o.holeOffset != null && o.holeOffset.Length == 2) KvRaw(sb, "holeOffset", Arr(o.holeOffset));
                    if (!string.IsNullOrEmpty(o.material)) Kv(sb, "material", o.material);
                    if (!string.IsNullOrEmpty(o.source)) Kv(sb, "source", o.source);
                    if (!string.IsNullOrEmpty(o.sourceDetail)) Kv(sb, "sourceDetail", o.sourceDetail);
                    if (o.hidden) KvRaw(sb, "hidden", "true");
                    sb.Append("}");
                }
                sb.Append(ovs.Count > 0 ? "\n    ]" : "]");
                sb.Append(i < c.arrays.Count - 1 ? "},\n" : "}\n");
            }
            sb.Append("  ]\n}\n");
            return sb.ToString();
        }

        static void Part(StringBuilder sb, PartDef p)
        {
            Kv(sb, "name", p.name, true); Kv(sb, "nameJp", p.nameJp); Kv(sb, "type", p.type); Kv(sb, "category", p.category);
            KvRaw(sb, "position", Arr(p.position)); KvRaw(sb, "rotation", Arr(p.rotation)); KvRaw(sb, "size", Arr(p.size));
            KvRaw(sb, "border", F(p.border)); KvRaw(sb, "hole", Arr(p.hole)); KvRaw(sb, "holeOffset", Arr(p.holeOffset));
            KvRaw(sb, "openBottom", p.openBottom ? "true" : "false"); KvRaw(sb, "segments", p.segments.ToString(IC));
            Kv(sb, "material", p.material); Kv(sb, "source", p.source); Kv(sb, "sourceDetail", p.sourceDetail);
            Kv(sb, "basis", p.basis); Kv(sb, "tolerance", p.tolerance);
        }

        static void Kv(StringBuilder sb, string k, string v, bool first = false)
        {
            KvRaw(sb, k, Q(v), first);
        }

        static void KvRaw(StringBuilder sb, string k, string raw, bool first = false)
        {
            if (!first) sb.Append(", ");
            sb.Append('"').Append(k).Append("\": ").Append(raw);
        }

        public static string F(float v)
        {
            if (System.Math.Abs(v) < 5e-6f) return "0";
            return System.Math.Round((double)v, 4).ToString("0.####", IC);
        }

        static string Arr(float[] a)
        {
            if (a == null) return "[]";
            var parts = new string[a.Length];
            for (int i = 0; i < a.Length; i++) parts[i] = F(a[i]);
            return "[" + string.Join(", ", parts) + "]";
        }

        static string Q(string s)
        {
            if (s == null) s = "";
            var sb = new StringBuilder("\"");
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20) sb.AppendFormat("\\u{0:x4}", (int)ch); else sb.Append(ch);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
