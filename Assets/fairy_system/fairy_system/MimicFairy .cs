using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public enum FairyState { Disguised, Revealed, Captured }

// 妖精1匹ぶんの本体。物に化けて、見つかったら正体を現し、捕まえると消える。
// 使い方: 空のGameObjectにこのスクリプトを付け、子に「妖精のモデル」を置いて、
//         Inspector の True Form にそのモデルをドラッグする。
//         (入れ忘れても、「TrueForm」という名前の子、または最初の子を、正体として使う)
public class MimicFairy : MonoBehaviour
{
    [Header("正体(妖精のモデル)。最初は自動で非表示になります")]
    public GameObject trueForm;

    [Header("見つかった後、フェードアウトして消える")]
    public bool fadeOutAfterReveal = true;
    [Tooltip("正体を現してから、消え始めるまでの時間(秒)")]
    public float showTime = 1.2f;
    [Tooltip("消えるのにかかる時間(秒)")]
    public float fadeOutTime = 1.0f;
    [Tooltip("消えながら上に浮く高さ(m)")]
    public float riseHeight = 0.3f;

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

        // プレハブの中の部品が原点から離れた場所に置かれていても(例: chair は約17m離れている)、
        // 化けた物の「底の真ん中」が、妖精の位置(目印の位置)に来るように寄せる
        Bounds raw = GetLocalBounds(disguiseInstance);
        disguiseInstance.transform.localPosition = -new Vector3(raw.center.x, raw.min.y, raw.center.z);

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

        if (fadeOutAfterReveal) StartCoroutine(FadeOutRoutine());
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

    // 正体を現して少したったら、薄くなりながら浮いて消える(捕まえた扱いになる)
    IEnumerator FadeOutRoutine()
    {
        yield return new WaitForSeconds(0.25f + showTime);
        if (state != FairyState.Revealed) yield break;

        state = FairyState.Captured;
        Captured?.Invoke(this);

        if (trueForm == null) { gameObject.SetActive(false); yield break; }

        // 妖精のマテリアルを、透明にできる設定に切り替える(この妖精だけのコピーを使う)
        Renderer[] renderers = trueForm.GetComponentsInChildren<Renderer>();
        var mats = new System.Collections.Generic.List<Material>();
        var baseColors = new System.Collections.Generic.List<Color>();
        foreach (Renderer r in renderers)
        {
            foreach (Material m in r.materials)
            {
                MakeTransparent(m);
                mats.Add(m);
                baseColors.Add(GetColor(m));
            }
        }

        Vector3 startPos = trueForm.transform.localPosition;
        float t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fadeOutTime);
            float eased = k * k * (3f - 2f * k);

            for (int i = 0; i < mats.Count; i++)
            {
                Color c = baseColors[i];
                c.a = baseColors[i].a * (1f - eased);
                SetColor(mats[i], c);
            }
            trueForm.transform.localPosition = startPos + Vector3.up * (riseHeight * eased);
            trueForm.transform.localScale = trueBaseScale * Mathf.Lerp(1f, 0.6f, eased);
            yield return null;
        }

        gameObject.SetActive(false);
    }

    static void MakeTransparent(Material m)
    {
        if (m.HasProperty("_Surface"))          // URP の Lit / Unlit
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        else if (m.HasProperty("_Mode"))         // ビルトインの Standard
        {
            m.SetFloat("_Mode", 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
    }

    static Color GetColor(Material m)
    {
        if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
        if (m.HasProperty("_Color")) return m.GetColor("_Color");
        return Color.white;
    }

    static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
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
