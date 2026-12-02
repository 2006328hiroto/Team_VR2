using UnityEngine;

public class XRAndClickFairyReveal : MonoBehaviour
{
    [Header("狙うカメラ（未指定なら MainCamera を自動取得）")]
    public Camera targetCamera;

    [Header("最大距離（0以下なら無制限）")]
    public float maxDistance = 100f;

    void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    void Update()
    {
        // 左クリック（PCでの確認用）
        if (Input.GetMouseButtonDown(0))
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            float dist = maxDistance > 0f ? maxDistance : Mathf.Infinity;

            if (Physics.Raycast(ray, out RaycastHit hit, dist))
            {
                // 当たったオブジェクト自身、または親階層から MimicFairy を探す
                MimicFairy fairy = hit.collider.GetComponentInParent<MimicFairy>();
                if (fairy != null)
                {
                    fairy.Reveal();
                }
            }
        }
    }
}