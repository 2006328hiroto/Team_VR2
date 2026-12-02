// 設定ファイル(elevator_room.json)のデータ構造。JsonUtility で読み込む。
using System;
using System.Collections.Generic;

namespace ElevatorRoom
{
    [Serializable]
    public class RoomConfig
    {
        public RoomMeta meta = new RoomMeta();
        public RoomDims room = new RoomDims();
        public List<MaterialDef> materials = new List<MaterialDef>();
        public List<PartDef> parts = new List<PartDef>();
        public List<ArrayDef> arrays = new List<ArrayDef>();

        public MaterialDef FindMaterial(string name)
        {
            foreach (var m in materials) if (m.name == name) return m;
            return null;
        }
    }

    [Serializable]
    public class RoomMeta
    {
        public string name = "";
        public string nameJp = "";
        public string unit = "m";
        public string up = "Y";
        public string coordinate = "";
        public string detailLevel = "";
        public int version = 1;
        public string note = "";
    }

    [Serializable]
    public class RoomDims
    {
        public float width, depth, height;
        public string source = "";
        public string sourceDetail = "";
        public string basis = "";
    }

    [Serializable]
    public class MaterialDef
    {
        public string name = "";
        public string nameJp = "";
        public string color = "#FFFFFF";
        public float metallic;
        public float smoothness = 0.5f;
        public float emission;
        public float alpha = 1f;
    }

    /// <summary>1パーツの定義。type: box / cylinder / frame / panelWithHole</summary>
    [Serializable]
    public class PartDef
    {
        public string name = "";
        public string nameJp = "";
        public string type = "box";
        public string category = "structure";
        public float[] position = new float[3];
        public float[] rotation = new float[3];
        /// <summary>box/panelWithHole/frame: [幅X, 高さY, 奥行Z]、cylinder: [直径, 長さ(ローカルY), 直径]</summary>
        public float[] size = new float[] { 1, 1, 1 };
        /// <summary>frame の枠幅</summary>
        public float border;
        /// <summary>panelWithHole の穴 [幅, 高さ]</summary>
        public float[] hole = new float[2];
        /// <summary>panelWithHole の穴中心オフセット [X, Y](パーツ中心から)</summary>
        public float[] holeOffset = new float[2];
        /// <summary>frame の下辺なし(ドア枠など)</summary>
        public bool openBottom;
        /// <summary>cylinder の分割数</summary>
        public int segments = 16;
        public string material = "";
        /// <summary>"実測" または "推定"</summary>
        public string source = "推定";
        /// <summary>写真比率 / JIS規格 / 目視推定</summary>
        public string sourceDetail = "";
        public string basis = "";
        /// <summary>変更してよい範囲の目安</summary>
        public string tolerance = "";

        public PartDef Clone()
        {
            var c = (PartDef)MemberwiseClone();
            c.position = (float[])position.Clone();
            c.rotation = (float[])rotation.Clone();
            c.size = (float[])size.Clone();
            c.hole = (float[])hole.Clone();
            c.holeOffset = (float[])holeOffset.Clone();
            return c;
        }

        public void CopyFrom(PartDef o)
        {
            name = o.name; nameJp = o.nameJp; type = o.type; category = o.category;
            position = (float[])o.position.Clone(); rotation = (float[])o.rotation.Clone();
            size = (float[])o.size.Clone(); border = o.border;
            hole = (float[])o.hole.Clone(); holeOffset = (float[])o.holeOffset.Clone();
            openBottom = o.openBottom; segments = o.segments; material = o.material;
            source = o.source; sourceDetail = o.sourceDetail; basis = o.basis; tolerance = o.tolerance;
        }

        /// <summary>JsonUtility は欠けた配列を null/空にするので補正する</summary>
        public void Sanitize()
        {
            position = Fix(position, 3, 0); rotation = Fix(rotation, 3, 0); size = Fix(size, 3, 1);
            hole = Fix(hole, 2, 0); holeOffset = Fix(holeOffset, 2, 0);
            if (segments < 3) segments = 16;
            if (name == null) name = ""; if (nameJp == null) nameJp = ""; if (type == null) type = "box";
            if (category == null) category = "misc"; if (material == null) material = "";
            if (source == null) source = "推定"; if (sourceDetail == null) sourceDetail = "";
            if (basis == null) basis = ""; if (tolerance == null) tolerance = "";
        }

        static float[] Fix(float[] a, int n, float def)
        {
            if (a != null && a.Length == n) return a;
            var r = new float[n];
            for (int i = 0; i < n; i++) r[i] = (a != null && i < a.Length) ? a[i] : def;
            return r;
        }
    }

    /// <summary>繰り返しパーツ。count 個を step 間隔で生成し、overrides で個別に上書き。</summary>
    [Serializable]
    public class ArrayDef : PartDef
    {
        public int count = 1;
        public float[] step = new float[3];
        public List<PartOverride> overrides = new List<PartOverride>();

        public PartDef Instance(int index1, bool applyOverride = true)
        {
            var p = new PartDef();
            p.CopyFrom(this);
            for (int j = 0; j < 3; j++) p.position[j] = position[j] + step[j] * (index1 - 1);
            p.name = string.Format("{0}_{1:00}", name, index1);
            p.nameJp = nameJp + " " + index1;
            if (applyOverride)
            {
                var o = FindOverride(index1);
                if (o != null) o.ApplyTo(p);
            }
            return p;
        }

        public PartOverride FindOverride(int index1)
        {
            if (overrides == null) return null;
            foreach (var o in overrides) if (o.index == index1) return o;
            return null;
        }
    }

    /// <summary>空配列 / 空文字 = 上書きしない</summary>
    [Serializable]
    public class PartOverride
    {
        public int index;
        public float[] position = new float[0];
        public float[] rotation = new float[0];
        public float[] size = new float[0];
        public float[] hole = new float[0];
        public float[] holeOffset = new float[0];
        public string material = "";
        public string source = "";
        public string sourceDetail = "";
        /// <summary>true = この番号のパーツを生成しない(個別削除・単独パーツへ切り離し済み)</summary>
        public bool hidden;

        public void ApplyTo(PartDef p)
        {
            if (position != null && position.Length == 3) p.position = (float[])position.Clone();
            if (rotation != null && rotation.Length == 3) p.rotation = (float[])rotation.Clone();
            if (size != null && size.Length == 3) p.size = (float[])size.Clone();
            if (hole != null && hole.Length == 2) p.hole = (float[])hole.Clone();
            if (holeOffset != null && holeOffset.Length == 2) p.holeOffset = (float[])holeOffset.Clone();
            if (!string.IsNullOrEmpty(material)) p.material = material;
            if (!string.IsNullOrEmpty(source)) p.source = source;
            if (!string.IsNullOrEmpty(sourceDetail)) p.sourceDetail = sourceDetail;
        }

        public bool IsEmpty
        {
            get
            {
                return !hidden && (position == null || position.Length == 0) && (rotation == null || rotation.Length == 0)
                    && (size == null || size.Length == 0) && (hole == null || hole.Length == 0)
                    && (holeOffset == null || holeOffset.Length == 0) && string.IsNullOrEmpty(material)
                    && string.IsNullOrEmpty(source) && string.IsNullOrEmpty(sourceDetail);
            }
        }
    }
}
