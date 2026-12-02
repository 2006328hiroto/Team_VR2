using UnityEngine;
using UnityEngine.Events;

// エレベーターのボタン。Colliderがある物(Cubeなど)に付ける。
// 使い方: Controller に ElevatorController、Floor Index に階(0=1階、1=2階)を設定する。
// VRのときは、XR Simple Interactable の「Select Entered」から Press() を呼ぶ。
public class ElevatorButton : MonoBehaviour
{
    public ElevatorController controller;
    [Tooltip("0 = 1階、1 = 2階")]
    public int floorIndex = 0;

    [Header("押したとき(なくてもOK)")]
    public AudioClip pressSound;
    public UnityEvent onPressed;


    [ContextMenu("Press (テスト)")] // ←これを追加                                                                                                           
    public void Press()
    {
        if (controller != null) controller.CallFloor(floorIndex);
        if (pressSound != null) AudioSource.PlayClipAtPoint(pressSound, transform.position);
        onPressed?.Invoke();
    }
}
