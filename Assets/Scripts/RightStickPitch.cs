using UnityEngine;
using UnityEngine.InputSystem;

public class RightStickPitch : MonoBehaviour
{
    [SerializeField] private InputActionProperty rightStickInput;
    [SerializeField] private float pitchSpeed = 60f;
    [SerializeField] private float minPitch = -75f;
    [SerializeField] private float maxPitch = 75f;
    [SerializeField] private bool invertY = false;

    private float currentPitch;

    private void OnEnable()
    {
        if (rightStickInput.action != null)
        {
            rightStickInput.action.Enable();
        }
    }

    private void Start()
    {
        float initialX = transform.localEulerAngles.x;
        currentPitch = initialX > 180f ? initialX - 360f : initialX;
    }

    private void Update()
    {
        if (rightStickInput.action == null) return;

        Vector2 stick = rightStickInput.action.ReadValue<Vector2>();
        float direction = invertY ? -1f : 1f;

        // 右スティック上下(y)でX軸回転を更新
        currentPitch -= stick.y * direction * pitchSpeed * Time.deltaTime;
        currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);

        Vector3 euler = transform.localEulerAngles;
        transform.localEulerAngles = new Vector3(currentPitch, euler.y, euler.z);
    }
}