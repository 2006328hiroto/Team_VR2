using System;
using System.Collections.Generic;
using UnityEngine;

// 妖精が化けられる物の一覧(名簿)。
// 作り方: Project で右クリック > Create > Fairy > Disguise Catalog
//         (または、メニューの Tools > Fairy > 2. Add Selected Models To Catalog が自動で作る)
[CreateAssetMenu(menuName = "Fairy/Disguise Catalog", fileName = "DisguiseCatalog")]
public class DisguiseCatalog : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public GameObject prefab;                     // 化ける物(OBJ や プレハブ)
        public SpawnSurface surface = SpawnSurface.Floor;   // どこに置く物か
    }

    public List<Entry> entries = new List<Entry>();
}
