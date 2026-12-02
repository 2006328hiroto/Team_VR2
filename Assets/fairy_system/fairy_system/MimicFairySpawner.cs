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
            f.Captured += OnCaptured;
            Fairies.Add(f);
        }

        if (Fairies.Count < count)
            Debug.LogWarning(count + "匹のうち、" + Fairies.Count + "匹だけ出しました。隠れる場所(FairySpawnPoint)を増やしてください。");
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
