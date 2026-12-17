using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class XRAndClickFairyReveal : MonoBehaviour
{
    [Header("狙うカメラ（未指定なら MainCamera を自動取得）")]
    public Camera targetCamera;

    [Header("VRでRayを飛ばす基準（Right Controller 推奨）")]
    public Transform rayOrigin;

    [Header("VRコントローラーのトリガー／ボタン入力")]
    public InputActionProperty vrTriggerAction;

    [Header("最大距離（0以下なら無制限）")]
    public float maxDistance = 100f;

    [Tooltip("Search this far (m) behind the first hit for a hidden fairy")]
    public float fairyPickDepth = 0.6f;

    [Tooltip("A fairy can only be revealed from this close (m). Walk up to it!")]
    public float revealDistance = 4f;

    [Header("常時エイム線設定")]
    public bool showAimLine = true;
    public float aimWidth = 0.004f;
    public Color aimColor = new Color(0f, 1f, 1f, 0.45f); // 通常時のエイム色（半透明シアン）
    public Color targetHoverColor = Color.yellow;          // 擬態対象に照準が合ったときの色

    [Header("攻撃時のフラッシュ設定")]
    public float shotFlashDuration = 0.1f;
    public float shotWidth = 0.018f;
    public Color shotColor = Color.white;

    private LineRenderer lineRenderer;
    private Material lineMaterial;
    private bool isFlashing;
    private Coroutine flashCoroutine;

    private void OnEnable()
    {
        if (vrTriggerAction.action != null)
        {
            vrTriggerAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (vrTriggerAction.action != null)
        {
            vrTriggerAction.action.Disable();
        }
    }

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        SetupLineRenderer();
    }

    private void SetupLineRenderer()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.numCapVertices = 4;

        // 半透明も反映できるように Sprites/Default を優先使用
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        if (shader != null)
        {
            lineMaterial = new Material(shader);
            lineRenderer.material = lineMaterial;
        }

        lineRenderer.enabled = showAimLine;
    }

    private void Update()
    {
        // 1. 常時エイム線の更新（VRコントローラー基準）
        UpdateAimLine();

        // 2. 攻撃入力の判定
        bool pcClick = Input.GetMouseButtonDown(0);
        bool vrTriggered = vrTriggerAction.action != null && vrTriggerAction.action.WasPressedThisFrame();

        if (!pcClick && !vrTriggered) return;

        Ray ray;
        if (vrTriggered && rayOrigin != null)
        {
            ray = new Ray(rayOrigin.position, rayOrigin.forward);
        }
        else
        {
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return;
            ray = cam.ScreenPointToRay(Input.mousePosition);
        }

        float dist = maxDistance > 0f ? maxDistance : Mathf.Infinity;
        Vector3 startPoint = ray.origin;
        Vector3 endPoint = ray.origin + ray.direction * (maxDistance > 0f ? maxDistance : 20f);

        // Look a little behind the first hit so a fairy overlapping a real object (e.g. a real chair) can still be found
        RaycastHit[] hits = Physics.RaycastAll(ray, dist);
        if (hits.Length > 0)
        {
            System.Array.Sort(hits, (a, c) => a.distance.CompareTo(c.distance));
            endPoint = hits[0].point;
            float limit = hits[0].distance + fairyPickDepth;
            foreach (RaycastHit h in hits)
            {
                if (h.distance > limit) break;
                MimicFairy fairy = h.collider.GetComponentInParent<MimicFairy>();
                if (fairy != null && fairy.state == FairyState.Disguised && h.distance <= revealDistance)
                {
                    endPoint = h.point;
                    fairy.Reveal();
                    break;
                }
            }
        }

        // 攻撃した瞬間に線を太く光らせる
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(FlashShotLine(startPoint, endPoint));
    }

    private void UpdateAimLine()
    {
        if (lineRenderer == null) return;

        // 発射フラッシュ中や、rayOrigin未設定・非表示設定ならエイム更新をスキップ
        if (isFlashing) return;
        if (!showAimLine || rayOrigin == null)
        {
            lineRenderer.enabled = false;
            return;
        }

        Ray aimRay = new Ray(rayOrigin.position, rayOrigin.forward);
        float dist = maxDistance > 0f ? maxDistance : Mathf.Infinity;
        Vector3 startPoint = aimRay.origin;
        Vector3 endPoint = aimRay.origin + aimRay.direction * (maxDistance > 0f ? maxDistance : 20f);

        Color currentColor = aimColor;

        if (Physics.Raycast(aimRay, out RaycastHit hit, dist))
        {
            endPoint = hit.point;

            // 擬態対象に重なったら照準色を変える
            if (hit.collider.GetComponentInParent<MimicFairy>() != null)
            {
                currentColor = targetHoverColor;
            }
        }

        lineRenderer.enabled = true;
        ApplyLineStyle(startPoint, endPoint, aimWidth, currentColor);
    }

    private IEnumerator FlashShotLine(Vector3 start, Vector3 end)
    {
        isFlashing = true;
        lineRenderer.enabled = true;
        ApplyLineStyle(start, end, shotWidth, shotColor);

        yield return new WaitForSeconds(shotFlashDuration);

        isFlashing = false;
        flashCoroutine = null;

        if (!showAimLine)
        {
            lineRenderer.enabled = false;
        }
    }

    private void ApplyLineStyle(Vector3 start, Vector3 end, float width, Color color)
    {
        lineRenderer.startWidth = width;
        lineRenderer.endWidth = width * 0.5f;
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;

        if (lineMaterial != null && lineMaterial.HasProperty("_Color"))
        {
            lineMaterial.color = color;
        }

        lineRenderer.SetPosition(0, start);
        lineRenderer.SetPosition(1, end);
    }
}