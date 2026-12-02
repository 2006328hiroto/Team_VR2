using System.Collections;
using UnityEngine;

/// <summary>
/// エレベーター扉の開閉（センターオープン）。Elevator_Root に付けてください。
/// Door_L / Door_R は自動で探します。扉は左右それぞれ外側へスライドします。
/// </summary>
public class ElevatorDoorController : MonoBehaviour
{
    [Header("扉（空なら子から名前で自動取得）")]
    public Transform leftDoor;
    public Transform rightDoor;

    [Header("動き")]
    [Tooltip("片側の扉が動く距離 (m)")] public float openDistance = 0.40f;
    [Tooltip("開閉にかかる秒数")] public float moveTime = 1.6f;
    [Tooltip("開いてから自動で閉まるまでの秒数（0以下で自動で閉じない）")] public float autoCloseDelay = 4f;

    [Header("階数表示（任意）")]
    public Renderer directionIndicator;   // Indicator_Direction
    public Color directionOnColor = new Color(1f, 0.15f, 0.1f) * 2f;

    public bool IsOpen => _target > 0.5f;
    public event System.Action OnFullyClosed;

    Vector3 _lClosed, _rClosed, _lDir, _rDir;
    float _t, _target;
    Coroutine _autoClose;

    void Awake()
    {
        if (!leftDoor) leftDoor = FindDeep(transform, "Door_L");
        if (!rightDoor) rightDoor = FindDeep(transform, "Door_R");
        if (!directionIndicator) { var t = FindDeep(transform, "Indicator_Direction"); if (t) directionIndicator = t.GetComponent<Renderer>(); }

        _lClosed = leftDoor.localPosition;
        _rClosed = rightDoor.localPosition;
        // 中央から外側へ向かう方向（親のローカル空間）。左右の扉の位置差から自動で決まります
        _rDir = (_rClosed - _lClosed).normalized;
        _lDir = -_rDir;

        AddColliderIfMissing(leftDoor);
        AddColliderIfMissing(rightDoor);
    }

    public void Open()
    {
        _target = 1f;
        if (_autoClose != null) StopCoroutine(_autoClose);
        if (autoCloseDelay > 0) _autoClose = StartCoroutine(AutoClose());
    }

    public void Close() { _target = 0f; }

    IEnumerator AutoClose()
    {
        while (_t < 1f) yield return null;
        yield return new WaitForSeconds(autoCloseDelay);
        Close();
    }

    void Update()
    {
        float prev = _t;
        _t = Mathf.MoveTowards(_t, _target, Time.deltaTime / Mathf.Max(0.01f, moveTime));
        float e = Mathf.SmoothStep(0f, 1f, _t);
        leftDoor.localPosition = _lClosed + _lDir * (openDistance * e);
        rightDoor.localPosition = _rClosed + _rDir * (openDistance * e);
        if (prev > 0f && _t == 0f) OnFullyClosed?.Invoke();
        SetDirectionLamp(_target > 0.5f || _t > 0f);
    }

    void SetDirectionLamp(bool on)
    {
        if (!directionIndicator) return;
        var m = directionIndicator.material;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", on ? directionOnColor : Color.black);
    }

    static void AddColliderIfMissing(Transform t)
    {
        if (!t.GetComponent<Collider>()) t.gameObject.AddComponent<BoxCollider>();
    }

    public static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform c in parent.GetComponentsInChildren<Transform>(true))
            if (c.name == name) return c;
        return null;
    }
}
