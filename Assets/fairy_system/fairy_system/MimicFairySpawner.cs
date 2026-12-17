using System;
using System.Collections.Generic;
using UnityEngine;

// 妖精を、ランダムな場所に、その場所に合った物に化けさせて出す。
// 使い方: 空のGameObjectにこのスクリプトを付ける。
//   ・Fairy Prefab : MimicFairy のプレハブ(Tools > Fairy > 1. Create Fairy Prefab で作れる)
//   ・Catalog      : 化ける物の一覧(DisguiseCatalog)
//   ・Spawn Points : 空のままなら、シーンの中の FairySpawnPoint を、全部自動で使う
// 場所の種類(床・台の上・壁)と、物の種類が合うものだけが選ばれる。
public class MimicFairySpawner : MonoBehaviour
{
    public MimicFairy fairyPrefab;
    public DisguiseCatalog catalog;
    public FairySpawnPoint[] spawnPoints;
    [Min(1)] public int count = 3;
    public bool spawnOnStart = true;

    [Header("埋まり防止")]
    [Tooltip("壁や物の中に埋まる場所(外から見えない場所)には出さない")]
    public bool skipBlockedPoints = true;
    [Tooltip("床に置く物は、真下の床にぴったり合わせる")]
    public bool snapToFloor = true;

    public List<MimicFairy> Fairies { get; } = new List<MimicFairy>();
    public event Action AllCaptured;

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

        List<FairySpawnPoint> points = new List<FairySpawnPoint>();
        if (spawnPoints != null && spawnPoints.Length > 0) points.AddRange(spawnPoints);
        else points.AddRange(FindObjectsByType<FairySpawnPoint>(FindObjectsSortMode.None));

        List<GameObject> used = new List<GameObject>();

        for (int i = 0; i < count && points.Count > 0; i++)
        {
            int p = UnityEngine.Random.Range(0, points.Count);
            FairySpawnPoint sp = points[p];
            points.RemoveAt(p);

            GameObject disguise = PickDisguise(sp.surface, used);
            if (disguise == null)
            {
                Debug.LogWarning(sp.name + " に合う化ける物がありません(場所の種類: " + sp.surface + ")。");
                continue;
            }
            used.Add(disguise);

            MimicFairy f = Instantiate(fairyPrefab, sp.transform.position, sp.transform.rotation);
            f.SetDisguise(disguise);
            Physics.SyncTransforms();
            if (snapToFloor && sp.surface != SpawnSurface.Wall && sp.surface != SpawnSurface.Table) SnapToFloor(f);

            // 壁や物の中に埋まっていたら、その場所は使わず、別の場所で出し直す
            if (skipBlockedPoints && !IsPlacementOK(f))
            {
                Debug.LogWarning("[妖精] " + sp.name + " は壁や物の中に埋まってしまうので使いませんでした。Scene ビューで、この目印を少し外に動かしてください。(ここをクリックすると目印が選ばれます)", sp);
                f.gameObject.SetActive(false);
                Destroy(f.gameObject);
                used.Remove(disguise);
                i--;
                continue;
            }

            f.Captured += OnCaptured;
            Fairies.Add(f);
        }

        if (Fairies.Count < count)
            Debug.LogWarning(count + "匹のうち、" + Fairies.Count + "匹だけ出しました。隠れる場所(FairySpawnPoint)を増やしてください。");
    }

    // 化けた物の下に床があれば、床の上にぴったり置く
    void SnapToFloor(MimicFairy f)
    {
        BoxCollider box = f.GetComponent<BoxCollider>();
        if (box == null) return;
        Bounds b = box.bounds;
        Vector3 from = new Vector3(b.center.x, b.max.y + 0.5f, b.center.z);
        RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, b.size.y + 3f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, c) => a.distance.CompareTo(c.distance));
        foreach (RaycastHit h in hits)
        {
            if (h.collider.GetComponentInParent<MimicFairy>() == f) continue;
            if (h.point.y > b.min.y + b.size.y * 0.5f) continue;   // 自分より上にある物(机の天板など)は床ではない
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
