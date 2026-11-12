using UnityEngine;

/// <summary>
/// 呼び出しボタン（簡易トリガー方式）。Button_Up / Button_Up_Wheelchair に付けてください。
/// VRの手（Collider + Rigidbody）が触れると押し込まれて点灯し、扉が開きます。
/// </summary>
public class ElevatorCallButton : MonoBehaviour
{
    [Tooltip("空なら親から自動取得")] public ElevatorDoorController controller;
    [Tooltip("このタグのColliderだけ反応（空ならすべて反応）")] public string handTag = "";

    [Header("見た目（空なら子から自動取得）")]
    public Transform cap;          // *_Cap
    public Renderer arrow;         // *_Arrow
    [Tooltip("押し込む深さ (m)")] public float pressDepth = 0.003f;
    public Color litColor = new Color(1f, 0.55f, 0.15f) * 3f;
    [Tooltip("連続反応を防ぐ間隔（秒）")] public float cooldown = 0.5f;

    Vector3 _capRest, _pressDir;
    float _pressAnim, _lastPress = -99f;

    void Awake()
    {
        if (!controller) controller = GetComponentInParent<ElevatorDoorController>();
        if (!cap) cap = ElevatorDoorController.FindDeep(transform, name + "_Cap");
        if (!arrow) { var a = ElevatorDoorController.FindDeep(transform, name + "_Arrow"); if (a) arrow = a.GetComponent<Renderer>(); }

        _capRest = cap.localPosition;
        // 押し込む方向 = キャップから台座(Bezel)へ向かう方向（壁の奥）
        var bezel = ElevatorDoorController.FindDeep(transform, name + "_Bezel");
        _pressDir = bezel ? (bezel.localPosition - _capRest).normalized : Vector3.forward;

        // 当たり判定（トリガー）を自動追加：少し大きめにして押しやすく
        var col = cap.GetComponent<Collider>();
        if (!col)
        {
            var bc = cap.gameObject.AddComponent<BoxCollider>();
            bc.size *= 1.6f;
            col = bc;
        }
        col.isTrigger = true;
        var rb = cap.GetComponent<Rigidbody>();
        if (rb == null) rb = cap.gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true; rb.useGravity = false;
        cap.gameObject.AddComponent<ElevatorButtonTriggerRelay>().owner = this;

        if (controller) controller.OnFullyClosed += () => SetLit(false);
        SetLit(false);
    }

    internal void OnHandEnter(Collider other)
    {
        if (!string.IsNullOrEmpty(handTag) && !other.CompareTag(handTag)) return;
        Press();
    }

    /// <summary>コードやUIからも呼べます</summary>
    public void Press()
    {
        if (Time.time - _lastPress < cooldown) return;
        _lastPress = Time.time;
        _pressAnim = 1f;
        SetLit(true);
        if (controller) controller.Open();
    }

    void Update()
    {
        if (_pressAnim > 0f) _pressAnim = Mathf.MoveTowards(_pressAnim, 0f, Time.deltaTime * 5f);
        cap.localPosition = _capRest + _pressDir * (pressDepth * Mathf.Sin(_pressAnim * Mathf.PI * 0.5f));
    }

    void SetLit(bool on)
    {
        if (!arrow) return;
        var m = arrow.material;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", on ? litColor : Color.black);
    }
}

/// <summary>Cap 側の OnTriggerEnter をボタン本体へ中継（自動で付きます）</summary>
public class ElevatorButtonTriggerRelay : MonoBehaviour
{
    public ElevatorCallButton owner;
    void OnTriggerEnter(Collider other) { if (owner) owner.OnHandEnter(other); }
}
