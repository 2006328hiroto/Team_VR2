using System;
using System.Collections;
using UnityEngine;

public enum FairyState { Disguised, Revealed, Captured }

// 妖精1匹ぶんの本体。物に化けて、見つかったら正体を現し、捕まえると消える。
// 使い方: 空のGameObjectにこのスクリプトを付け、子に「妖精のモデル」を置いて、
//         Inspector の True Form にそのモデルをドラッグする。
//         (入れ忘れても、「TrueForm」という名前の子、または最初の子を、正体として使う)
public class MimicFairy : MonoBehaviour
{
    [Header("正体(妖精のモデル)。最初は自動で非表示になります")]
    public GameObject trueForm;

    [Header("状態(確認用)")]
    public FairyState state = FairyState.Disguised;

    public event Action<MimicFairy> Revealed;   // 正体を暴かれたとき
    public event Action<MimicFairy> Captured;   // 捕まえられたとき

    GameObject disguiseInstance;
    BoxCollider hitBox;
    Vector3 trueBaseScale = Vector3.one;

    void Awake()
    {
        // True Form が、プレハブの「中の子」ではなく、Project のモデルそのものを指していると、
        // 画面に出ている妖精を隠せない。その場合は、子の中から、同じ名前の物を探し直す。
        if (trueForm == null || !trueForm.transform.IsChildOf(transform) || trueForm == gameObject)
        {
            Transform t = null;
            if (trueForm != null) t = transform.Find(trueForm.name);
            if (t == null) t = transform.Find("TrueForm");
            if (t == null && transform.childCount > 0) t = transform.GetChild(0);   // 化ける物を足す前なので、子は妖精のモデルだけ

            if (t != null) trueForm = t.gameObject;
            else
            {
                trueForm = null;
                Debug.LogWarning(name + ": 妖精のモデル(True Form)が見つかりません。プレハブの子にモデルを置き、True Form に入れてください。");
            }
        }

        if (trueForm != null)
        {
            trueBaseScale = trueForm.transform.localScale;
            trueForm.SetActive(false);   // 見つかるまでは、見えないようにする
        }
    }

    // 化ける物を決める(スポナーが呼びます)
    public void SetDisguise(GameObject prefab)
    {
        if (disguiseInstance != null) Destroy(disguiseInstance);

        disguiseInstance = Instantiate(prefab, transform);
        disguiseInstance.transform.localPosition = Vector3.zero;
        disguiseInstance.transform.localRotation = Quaternion.identity;
        state = FairyState.Disguised;

        // 化けた物の大きさに合わせて、当たり判定(レーザーが当たる箱)を作る
        Bounds b = GetLocalBounds(disguiseInstance);
        if (hitBox == null) hitBox = gameObject.AddComponent<BoxCollider>();
        hitBox.center = b.center;
        hitBox.size = b.size;

        // 正体は、化けた物の足もとに出す
        if (trueForm != null)
        {
            trueForm.SetActive(false);
            trueForm.transform.localPosition = new Vector3(b.center.x, b.min.y, b.center.z);
            trueForm.transform.localRotation = Quaternion.identity;
        }
    }

    // 正体を暴く(1回目のクリック)
    public void Reveal()
    {
        if (state != FairyState.Disguised) return;
        state = FairyState.Revealed;

        if (disguiseInstance != null) disguiseInstance.SetActive(false);
        if (trueForm != null)
        {
            trueForm.SetActive(true);
            StartCoroutine(Anim(0.2f, 1f, 0.25f, false));   // ぽんっと現れる
        }
        Revealed?.Invoke(this);
    }

    // 捕まえる(2回目のクリック)
    public void Capture()
    {
        if (state != FairyState.Revealed) return;
        state = FairyState.Captured;
        Captured?.Invoke(this);

        if (trueForm != null) StartCoroutine(Anim(1f, 0f, 0.2f, true));   // 小さくなって消える
        else gameObject.SetActive(false);
    }

    IEnumerator Anim(float from, float to, float time, bool disableAtEnd)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            trueForm.transform.localScale = trueBaseScale * Mathf.Lerp(from, to, k);
            yield return null;
        }
        trueForm.transform.localScale = trueBaseScale * to;
        if (disableAtEnd) gameObject.SetActive(false);
    }

    // 化けた物全体の大きさを、この妖精のローカル座標で測る
    Bounds GetLocalBounds(GameObject root)
    {
        Matrix4x4 toLocal = transform.worldToLocalMatrix;
        bool first = true;
        Bounds result = new Bounds(Vector3.zero, Vector3.one * 0.3f);

        foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 m = toLocal * r.transform.localToWorldMatrix;

            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3(
                    (i & 1) == 0 ? -1f : 1f,
                    (i & 2) == 0 ? -1f : 1f,
                    (i & 4) == 0 ? -1f : 1f));
                Vector3 p = m.MultiplyPoint3x4(corner);

                if (first) { result = new Bounds(p, Vector3.zero); first = false; }
                else result.Encapsulate(p);
            }
        }
        return result;
    }
}
