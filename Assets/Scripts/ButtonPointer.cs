using UnityEngine;
using UnityEngine.InputSystem;

// マウスの左クリックで、ElevatorButton を押す(VRに移すときは、レーザーから Press() を呼ぶ)。
// 使い方: カメラ(プレイヤー)に付ける。
public class ButtonPointer : MonoBehaviour
{
    public Camera cam;
    public float maxDistance = 5f;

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

        ElevatorButton button = hit.collider.GetComponentInParent<ElevatorButton>();
        if (button != null) button.Press();
    }
}
