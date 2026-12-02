using UnityEngine;
using UnityEngine.InputSystem;

// マウスの左クリックで、物を指す(VRに移すときは、レーザーの当たり判定から Interact を呼ぶ)。
//   1回目: 化けた物を指す → 正体を暴く
//   2回目: 現れた妖精を指す → 捕まえる
// 使い方: カメラ(プレイヤー)に付ける。前の ClickTest は外す。
public class FairyPointer : MonoBehaviour
{
    public Camera cam;
    public float maxDistance = 20f;

    void Start()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        if (cam == null || Mouse.current == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance)) return;

        MimicFairy fairy = hit.collider.GetComponentInParent<MimicFairy>();
        if (fairy != null) Interact(fairy);
    }

    // VRのレーザーからも、これを呼べば同じ動きになる
    public static void Interact(MimicFairy fairy)
    {
        if (fairy.state == FairyState.Disguised) fairy.Reveal();
        else if (fairy.state == FairyState.Revealed) fairy.Capture();
    }
}
