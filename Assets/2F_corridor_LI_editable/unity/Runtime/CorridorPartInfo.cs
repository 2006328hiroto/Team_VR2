// パーツの情報(ID・元モデル・分類・出典)を Inspector に表示するだけの小さなコンポーネント。
// 動作には影響しません。Editor フォルダ以外(例: Assets/2F_Corridor_LI_Editable/Scripts/)に置いてください。
using UnityEngine;

public class CorridorPartInfo : MonoBehaviour
{
    public string partId;
    public string model;
    public string category;
    public string nameJp;
    [TextArea] public string source;

    public void Set(string id, string model, string category, string nameJp, string source)
    {
        partId = id; this.model = model; this.category = category; this.nameJp = nameJp; this.source = source;
    }

#if UNITY_EDITOR
    // 選択中のパーツの外形(全部材の外接箱)を黄色の枠で表示
    void OnDrawGizmosSelected()
    {
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(b.center, b.size);
    }
#endif
}
