using System.Collections;
using UnityEngine;

// 画面を暗くしたり、明るくしたりする(エレベーターで移動する瞬間に、ワープを目立たなくする)。
// 使い方: カメラ(Main Camera、VRなら XR Origin の中のカメラ)に付ける。
// VRでも見えるよう、カメラの前に黒い板を置いて、透明度を変える方式です。
public class ScreenFader : MonoBehaviour
{
    public float distance = 0.5f;   // カメラの前に置く距離(カメラの Near より遠くにする)
    public float size = 4f;

    Material mat;
    GameObject quad;
    float alpha;

    void Awake()
    {
        quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "FadeQuad";
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(transform, false);
        quad.transform.localPosition = new Vector3(0f, 0f, distance);
        quad.transform.localScale = new Vector3(size, size, 1f);

        mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = new Color(0f, 0f, 0f, 0f);
        mat.renderQueue = 4000;

        MeshRenderer r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        quad.SetActive(false);
    }

    // alpha: 1 = 真っ暗、0 = 見える
    public IEnumerator FadeTo(float target, float time)
    {
        quad.SetActive(true);
        float from = alpha;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            alpha = Mathf.Lerp(from, target, Mathf.Clamp01(t / time));
            mat.color = new Color(0f, 0f, 0f, alpha);
            yield return null;
        }
        alpha = target;
        mat.color = new Color(0f, 0f, 0f, alpha);
        if (alpha <= 0.001f) quad.SetActive(false);
    }
}
