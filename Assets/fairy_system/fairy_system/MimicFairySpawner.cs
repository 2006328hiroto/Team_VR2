using System;
using System.Collections.Generic;
using UnityEngine;

// 妖精を、ランダムな場所に、その場所に合った物に化けさせて出す。
// 使い方: 空のGameObjectにこのスクリプトを付ける。
//   ・Fairy Prefab : MimicFairy のプレハブ(Tools > Fairy > 1. Create Fairy Prefab で作れる)
//   ・Catalog      : 化ける物の一覧(DisguiseCatalog)
//   ・Spawn Points : 空のままなら、シーンの中の FairySpawnPoint を、全部自動で使う
//   ・Auto Find Spots をオンにすると、目印が無くても、床や机・カウンターの上から
//     隠れ場所を自動で探す(毎回場所が変わるので、見つけにくくなる)
// 場所の種類(床・台の上)と、物の種類が合うものだけが選ばれる。
public class MimicFairySpawner : MonoBehaviour
{
    public MimicFairy fairyPrefab;
    public DisguiseCatalog catalog;
    public FairySpawnPoint[] spawnPoints;

    [Header("妖精の数")]
    [Min(1)] public int fairyCount = 10;
    public bool spawnOnStart = true;
    [Tooltip("妖精どうしを、少なくともこれだけ離す(m)")]
    public float minSpacing = 1.5f;

    [Header("隠れ場所を自動で探す")]
    public bool autoFindSpots = true;
    [Tooltip("ロビーの親オブジェクトの名前。この中の床タイルの上だけに出す(ロビーの外には出さない)")]
    public string lobbyRootName = "akito";
    [Tooltip("ロビーの床タイルの名前に含まれる文字")]
    public string lobbyFloorKeyword = "FloorTile";
    [Tooltip("目印(FairySpawnPoint)のどれかから、壁越しでなく直接見える場所だけに出す(別の部屋や外に出さない)")]
    public bool mustBeVisibleFromPoints = true;
    [Tooltip("ロビーの床が見つからないときだけ使う: 目印(FairySpawnPoint)の範囲から、これだけ外側まで広げる(m)")]
    public float autoAreaPadding = 2f;
    [Tooltip("自動で探す候補の数")]
    public int autoSpotCount = 60;
    [Tooltip("スタート地点から、これより近い場所には出さない(m)")]
    public float keepAwayFromStart = 2.5f;

    [Header("出さない範囲")]
    [Tooltip("名前にこの文字が入っている物(とそのまわり)には出さない。大文字・小文字は区別しない")]
    public string[] excludeKeywords = { "stair", "階段" };
    [Tooltip("出さない物のまわり、どれだけ離すか(m)")]
    public float excludeMargin = 0.5f;

    [Header("埋まり防止")]
    [Tooltip("当たり判定(Collider)が無い壁やガラスにも、出す瞬間だけ仮の当たり判定を付けてチェックする")]
    public bool useTemporaryColliders = true;
    [Tooltip("仮の当たり判定を付ける範囲(目印のまわり、m)")]
    public float temporaryColliderRadius = 25f;
    [Tooltip("壁や物の中に埋まる場所(外から見えない場所)には出さない")]
    public bool skipBlockedPoints = true;
    [Tooltip("化けた物を、真下の床や机にぴったり合わせる")]
    public bool snapToFloor = true;

    public List<MimicFairy> Fairies { get; } = new List<MimicFairy>();
    public event Action AllCaptured;

    // 昔の名前(count)でも使えるように
    public int count { get => fairyCount; set => fairyCount = value; }

    public int RemainingCount
    {
        get
        {
            int n = 0;
            foreach (MimicFairy f in Fairies)
                if (f != null && f.state != FairyState.Captured) n++;
            return n;
        }
    }

    struct Spot
    {
        public Vector3 pos;
        public Quaternion rot;
        public SpawnSurface surface;
        public UnityEngine.Object source;   // 目印のときは、その FairySpawnPoint
        public string name;
    }

    void Start()
    {
        if (spawnOnStart) Spawn();
    }

    [ContextMenu("Spawn(やり直し)")]
    public void Spawn()
    {
        Clear();

        if (fairyPrefab == null || catalog == null || catalog.entries.Count == 0)
        {
            Debug.LogWarning("Fairy Prefab と Catalog(化ける物が1つ以上)を設定してください。");
            return;
        }

        // 1. 候補の場所を集める(目印 + 自動で探した場所)
        List<FairySpawnPoint> points = new List<FairySpawnPoint>();
        if (spawnPoints != null && spawnPoints.Length > 0) points.AddRange(spawnPoints);
        else points.AddRange(FindObjectsByType<FairySpawnPoint>(FindObjectsSortMode.None));

        // 壁やガラスに当たり判定が無いと、埋まりチェックがすり抜けるので、出す間だけ仮の当たり判定を付ける
        List<Collider> temp = useTemporaryColliders ? AddTemporaryColliders(points) : new List<Collider>();
        try
        {
            SpawnInternal(points);
        }
        finally
        {
            foreach (Collider c in temp) if (c != null) Destroy(c);
            if (temp.Count > 0) Debug.Log("[妖精] チェック用の仮の当たり判定 " + temp.Count + " 個を外しました。");
        }
    }

    void SpawnInternal(List<FairySpawnPoint> points)
    {
        List<Spot> spots = new List<Spot>();
        foreach (FairySpawnPoint sp in points)
        {
            if (sp == null) continue;
            spots.Add(new Spot
            {
                pos = sp.transform.position,
                rot = sp.transform.rotation,
                surface = sp.surface == SpawnSurface.Any ? SpawnSurface.Floor : sp.surface,
                source = sp,
                name = sp.name
            });
        }
        int manual = spots.Count;
        if (autoFindSpots) spots.AddRange(FindAutoSpots(points));

        // 階段など、出さない範囲にある場所を外す
        List<Bounds> excluded = FindExcludedAreas();
        int removed = spots.RemoveAll(x => InExcluded(excluded, x.pos));
        if (removed > 0) Debug.Log("[妖精] 階段などの近くの候補 " + removed + " か所を外しました。");

        // 2. シャッフルして、順番に出していく
        for (int i = spots.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (spots[i], spots[j]) = (spots[j], spots[i]);
        }

        List<GameObject> used = new List<GameObject>();
        foreach (Spot s in spots)
        {
            if (Fairies.Count >= fairyCount) break;
            if (TooCloseToOthers(s.pos)) continue;

            GameObject disguise = PickDisguise(s.surface, used);
            if (disguise == null) continue;

            MimicFairy f = Instantiate(fairyPrefab, s.pos, s.rot);
            f.SetDisguise(disguise);
            Physics.SyncTransforms();
            if (snapToFloor && s.surface != SpawnSurface.Wall) SnapToFloor(f);
            if (InExcluded(excluded, f.GetComponent<Collider>() != null ? f.GetComponent<Collider>().bounds.center : f.transform.position))
            {
                f.gameObject.SetActive(false);
                Destroy(f.gameObject);
                continue;
            }

            // 壁や物の中に埋まっていたら、その場所は使わない
            if (skipBlockedPoints && !IsPlacementOK(f))
            {
                if (s.source != null)
                    Debug.LogWarning("[妖精] " + s.name + " は壁や物の中に埋まってしまうので使いませんでした。Scene ビューで、この目印を少し外に動かしてください。(ここをクリックすると目印が選ばれます)", s.source);
                f.gameObject.SetActive(false);
                Destroy(f.gameObject);
                continue;
            }

            used.Add(disguise);
            f.Captured += OnCaptured;
            Fairies.Add(f);
            Physics.SyncTransforms();
        }

        Debug.Log("[妖精] " + Fairies.Count + " 匹を出しました(候補: 目印 " + manual + " か所 + 自動 " + (spots.Count - manual) + " か所)。");
        if (Fairies.Count < fairyCount)
            Debug.LogWarning("[妖精] " + fairyCount + "匹のうち、" + Fairies.Count + "匹だけ出しました。隠れる場所(FairySpawnPoint)を増やすか、Auto Spot Count を増やしてください。");
    }

    bool TooCloseToOthers(Vector3 p)
    {
        foreach (MimicFairy f in Fairies)
            if (f != null && Vector3.Distance(f.transform.position, p) < minSpacing) return true;
        return false;
    }

    // 床や、机・カウンター・棚の天板の上から、隠れ場所を自動で探す
    List<Spot> FindAutoSpots(List<FairySpawnPoint> points)
    {
        List<Spot> result = new List<Spot>();
        Camera cam = Camera.main;
        Vector3 refPos = cam != null ? cam.transform.position : transform.position;

        // ロビーの床タイルを集める(この上だけに出す)
        List<Bounds> tiles = FindLobbyTiles(points);

        Bounds area;
        float floorY;
        if (tiles.Count > 0)
        {
            area = tiles[0];
            foreach (Bounds t in tiles) area.Encapsulate(t);
            floorY = area.max.y;
            Vector3 c = new Vector3(area.center.x, area.max.y + 2f, area.center.z);
            if (RaycastIgnoringPlayer(c, Vector3.down, 4f, out RaycastHit fh) && Mathf.Abs(fh.point.y - area.max.y) < 0.3f) floorY = fh.point.y;
        }
        else
        {
            Debug.LogWarning("[妖精] ロビー(" + lobbyRootName + " の中の " + lobbyFloorKeyword + ")が見つからないので、目印のまわり " + autoAreaPadding + "m だけで探します。");
            floorY = refPos.y - 1.5f;
            if (RaycastIgnoringPlayer(refPos + Vector3.up * 0.1f, Vector3.down, 6f, out RaycastHit fh2)) floorY = fh2.point.y;
            if (points.Count > 0)
            {
                area = new Bounds(points[0].transform.position, Vector3.zero);
                foreach (FairySpawnPoint p in points) if (p != null) area.Encapsulate(p.transform.position);
                area.Expand(new Vector3(autoAreaPadding * 2f, 0f, autoAreaPadding * 2f));
            }
            else area = new Bounds(refPos, new Vector3(10f, 0f, 10f));
        }

        // ロビーの中から見る位置(目印の上、目の高さ)
        List<Vector3> eyes = new List<Vector3>();
        if (mustBeVisibleFromPoints && points.Count > 0)
        {
            Vector3 sum = Vector3.zero; int n = 0;
            foreach (FairySpawnPoint p in points)
            {
                if (p == null) continue;
                Vector3 e = new Vector3(p.transform.position.x, floorY + 1.6f, p.transform.position.z);
                sum += e; n++;
                if (!Physics.CheckSphere(e, 0.05f, ~0, QueryTriggerInteraction.Ignore)) eyes.Add(e);
            }
            if (n > 0)
            {
                Vector3 mid = sum / n;
                if (!Physics.CheckSphere(mid, 0.05f, ~0, QueryTriggerInteraction.Ignore)) eyes.Add(mid);
            }
        }

        int attempts = 0;
        while (result.Count < autoSpotCount && attempts < autoSpotCount * 40)
        {
            attempts++;
            float x = UnityEngine.Random.Range(area.min.x, area.max.x);
            float z = UnityEngine.Random.Range(area.min.z, area.max.z);
            Vector3 origin = new Vector3(x, floorY + 2.3f, z);

            if (Physics.CheckSphere(origin, 0.05f, ~0, QueryTriggerInteraction.Ignore)) continue;   // 物の中から始まる
            if (!RaycastIgnoringPlayer(origin, Vector3.down, 3f, out RaycastHit hit)) continue;
            if (hit.normal.y < 0.85f) continue;                                                   // 平らでない

            if (tiles.Count > 0 && !OnTile(tiles, hit.point)) continue;                          // ロビーの外
            if (eyes.Count > 0 && !VisibleFrom(eyes, hit.point + Vector3.up * 0.3f)) continue;   // 壁の向こう(別の部屋・外)

            float dy = hit.point.y - floorY;
            SpawnSurface surface;
            if (Mathf.Abs(dy) < 0.12f) surface = SpawnSurface.Floor;
            else if (dy > 0.3f && dy < 1.9f) surface = SpawnSurface.Table;
            else continue;

            Vector2 flat = new Vector2(hit.point.x - refPos.x, hit.point.z - refPos.z);
            if (flat.magnitude < keepAwayFromStart) continue;

            // 上に物を置けるだけの空きがあるか
            float h = surface == SpawnSurface.Floor ? 0.8f : 0.25f;
            Vector3 boxC = hit.point + Vector3.up * (h * 0.5f + 0.03f);
            if (Physics.CheckBox(boxC, new Vector3(0.15f, h * 0.5f, 0.15f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;

            bool near = false;
            foreach (Spot s in result) if (Vector3.Distance(s.pos, hit.point) < 0.8f) { near = true; break; }
            if (near) continue;

            result.Add(new Spot
            {
                pos = hit.point,
                rot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f),
                surface = surface,
                source = null,
                name = "AutoSpot"
            });
        }
        return result;
    }

    // ロビーの親オブジェクトの中から、床タイルの範囲を集める
    List<Bounds> FindLobbyTiles(List<FairySpawnPoint> points)
    {
        List<Bounds> tiles = new List<Bounds>();
        if (string.IsNullOrEmpty(lobbyRootName)) return tiles;

        // 同じ名前が複数あるときは、目印に一番近いものをロビーとする
        Vector3 hint = points.Count > 0 && points[0] != null ? points[0].transform.position : transform.position;
        Transform root = null;
        float best = float.MaxValue;
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name != lobbyRootName) continue;
            float d = Vector3.Distance(t.position, hint);
            if (d < best) { best = d; root = t; }
        }
        if (root == null) return tiles;

        string key = lobbyFloorKeyword.ToLowerInvariant();
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            for (Transform t = r.transform; t != null && t != root.parent; t = t.parent)
            {
                if (t.name.ToLowerInvariant().Contains(key)) { tiles.Add(r.bounds); break; }
            }
        }
        if (tiles.Count > 0) Debug.Log("[妖精] ロビーの床タイル " + tiles.Count + " 枚の上だけに出します。");
        return tiles;
    }

    // 名前に excludeKeywords が入っている物(階段など)の範囲を集める
    List<Bounds> FindExcludedAreas()
    {
        List<Bounds> list = new List<Bounds>();
        if (excludeKeywords == null || excludeKeywords.Length == 0) return list;
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.GetComponentInParent<MimicFairy>() != null) continue;
            if (!NameMatches(r.transform)) continue;
            Bounds b = r.bounds;
            b.Expand(excludeMargin * 2f);
            list.Add(b);
        }
        return list;
    }

    bool NameMatches(Transform t)
    {
        for (; t != null; t = t.parent)
        {
            string n = t.name.ToLowerInvariant();
            foreach (string k in excludeKeywords)
                if (!string.IsNullOrEmpty(k) && n.Contains(k.ToLowerInvariant())) return true;
        }
        return false;
    }

    static bool InExcluded(List<Bounds> areas, Vector3 p)
    {
        foreach (Bounds b in areas)
            if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z && p.y >= b.min.y && p.y <= b.max.y) return true;
        return false;
    }

    // 目印のまわりの、当たり判定が無い物(壁・ガラス・カウンターなど)に、仮の当たり判定を付ける
    List<Collider> AddTemporaryColliders(List<FairySpawnPoint> points)
    {
        List<Collider> added = new List<Collider>();
        Vector3 center;
        if (points.Count > 0)
        {
            center = Vector3.zero; int n = 0;
            foreach (FairySpawnPoint p in points) if (p != null) { center += p.transform.position; n++; }
            center /= Mathf.Max(1, n);
        }
        else center = Camera.main != null ? Camera.main.transform.position : transform.position;

        foreach (MeshFilter mf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            Mesh mesh = mf.sharedMesh;
            if (mesh == null) continue;
            MeshRenderer mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || !mr.enabled) continue;
            if (mf.GetComponent<Collider>() != null) continue;
            if (mf.GetComponentInParent<MimicFairy>() != null) continue;
            if (mf.GetComponentInParent<CharacterController>() != null) continue;

            Bounds b = mr.bounds;
            Vector2 flat = new Vector2(b.center.x - center.x, b.center.z - center.z);
            if (flat.magnitude - b.extents.magnitude > temporaryColliderRadius) continue;
            if (b.max.y < center.y - 2f || b.min.y > center.y + 4.5f) continue;   // 上の階・下の階は対象外

            if (mesh.isReadable)
            {
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                added.Add(mc);
            }
            else
            {
                // 形を読めないメッシュは箱で代用。ただし大きくて厚みのある物(ロビー全体の一体モデルなど)は、箱にすると全部ふさいでしまうので使わない
                Vector3 size = b.size;
                float minDim = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
                float maxDim = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (minDim > 0.35f && maxDim > 4f) continue;
                BoxCollider bc = mf.gameObject.AddComponent<BoxCollider>();
                bc.center = mesh.bounds.center;
                bc.size = mesh.bounds.size;
                added.Add(bc);
            }
        }
        Physics.SyncTransforms();
        return added;
    }

    static bool VisibleFrom(List<Vector3> eyes, Vector3 target)
    {
        foreach (Vector3 e in eyes)
        {
            Vector3 d = target - e;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            if (!Physics.Raycast(e, d / len, len - 0.05f, ~0, QueryTriggerInteraction.Ignore)) return true;
        }
        return false;
    }

    static bool OnTile(List<Bounds> tiles, Vector3 p)
    {
        foreach (Bounds b in tiles)
            if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z) return true;
        return false;
    }

    static bool RaycastIgnoringPlayer(Vector3 from, Vector3 dir, float dist, out RaycastHit result)
    {
        RaycastHit[] hits = Physics.RaycastAll(from, dir, dist, ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, c) => a.distance.CompareTo(c.distance));
        foreach (RaycastHit h in hits)
        {
            if (h.collider is CharacterController) continue;
            if (h.collider.GetComponentInParent<MimicFairy>() != null) continue;
            result = h;
            return true;
        }
        result = default;
        return false;
    }

    // 化けた物の下に床(や机)があれば、その上にぴったり置く
    void SnapToFloor(MimicFairy f)
    {
        BoxCollider box = f.GetComponent<BoxCollider>();
        if (box == null) return;
        Bounds b = box.bounds;
        Vector3 from = new Vector3(b.center.x, b.max.y + 0.5f, b.center.z);
        RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, b.size.y + 3f, ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, c) => a.distance.CompareTo(c.distance));
        foreach (RaycastHit h in hits)
        {
            if (h.collider.GetComponentInParent<MimicFairy>() == f) continue;
            if (h.collider is CharacterController) continue;
            if (h.point.y > b.min.y + b.size.y * 0.5f) continue;   // 自分より上にある物は床ではない
            f.transform.position += Vector3.up * (h.point.y - b.min.y + 0.005f);
            Physics.SyncTransforms();
            return;
        }
    }

    // 壁や物に埋まっていないか、どこかの方向から見えるかを調べる
    bool IsPlacementOK(MimicFairy f)
    {
        BoxCollider box = f.GetComponent<BoxCollider>();
        if (box == null) return true;
        Bounds b = box.bounds;

        // 1. 他の物と大きく重なっていないか(床に触れているのは OK)
        Vector3 ext = new Vector3(b.extents.x * 0.7f, b.extents.y * 0.6f, b.extents.z * 0.7f);
        Vector3 center = b.center + Vector3.up * (b.extents.y * 0.2f);
        foreach (Collider c in Physics.OverlapBox(center, ext, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c.GetComponentInParent<MimicFairy>() == f) continue;
            if (c is CharacterController) continue;
            return false;
        }

        // 2. まわり8方向のどれかから、妖精が見えるか
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI / 4f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 eye = b.center + dir * (Mathf.Max(b.extents.x, b.extents.z) + 1.5f) + Vector3.up * 0.6f;
            if (Physics.CheckSphere(eye, 0.05f, ~0, QueryTriggerInteraction.Ignore)) continue;   // 見る位置が壁の中
            Vector3 toFairy = b.center - eye;
            if (Physics.Raycast(eye, toFairy.normalized, out RaycastHit hit, toFairy.magnitude + 1f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<MimicFairy>() == f)
                return true;
        }
        return false;
    }

    // 場所に合う物を選ぶ。同じ物が重ならないよう、できるだけ避ける
    GameObject PickDisguise(SpawnSurface surface, List<GameObject> used)
    {
        List<GameObject> fresh = new List<GameObject>();
        List<GameObject> any = new List<GameObject>();

        foreach (DisguiseCatalog.Entry e in catalog.entries)
        {
            if (e.prefab == null) continue;
            bool match = surface == SpawnSurface.Any || e.surface == SpawnSurface.Any || e.surface == surface;
            if (!match) continue;
            any.Add(e.prefab);
            if (!used.Contains(e.prefab)) fresh.Add(e.prefab);
        }

        List<GameObject> pool = fresh.Count > 0 ? fresh : any;
        if (pool.Count == 0) return null;
        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    public void Clear()
    {
        foreach (MimicFairy f in Fairies)
            if (f != null) Destroy(f.gameObject);
        Fairies.Clear();
    }

    void OnCaptured(MimicFairy f)
    {
        Debug.Log("妖精を捕まえた! 残り " + RemainingCount + " 匹");
        if (RemainingCount == 0)
        {
            Debug.Log("全部見つけた!");
            AllCaptured?.Invoke();
        }
    }
}
