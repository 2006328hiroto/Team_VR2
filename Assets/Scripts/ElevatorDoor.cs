using System.Collections;
using UnityEngine;

public class ElevatorDoor : MonoBehaviour
{
    [Header("扉の板(片方だけでも、2枚でもOK)")]
    public Transform leftPanel;
    public Transform rightPanel;

    [Header("【重要】閉じたときの正しいローカル座標（高さや位置のズレを防ぐためここで固定）")]
    public Vector3 leftClosedPosition = new Vector3(-0.2025f, 0.1775f, 1.0075f);
    public Vector3 rightClosedPosition = new Vector3(0.2025f, 0.1775f, 1.0075f);

    [Header("開いたときに各板が動く量(板の親から見た、ローカル座標のメートル)")]
    public Vector3 leftOpenOffset = new Vector3(-0.5f, 0f, 0f);
    public Vector3 rightOpenOffset = new Vector3(0.5f, 0f, 0f);

    [Header("開閉にかかる時間(秒)")]
    public float duration = 1.2f;

    [Header("音(なくてもOK)")]
    public AudioClip openSound;
    public AudioClip closeSound;

    public bool IsOpen { get; private set; }
    public bool IsMoving { get; private set; }

    AudioSource audioSource;
    Coroutine running;

    void Start()
    {
        // プレイ開始（または有効化）された瞬間に、高さを強制的に正しい位置へスナップさせる
        ApplyClosedPositions();
    }

    void ApplyClosedPositions()
    {
        if (leftPanel != null)
        {
            Vector3 pos = leftPanel.localPosition;
            pos.y = leftClosedPosition.y; // 高さが勝手に変わるのを防ぐためYを固定
            leftPanel.localPosition = pos;
            leftClosedPosition = leftPanel.localPosition;
        }

        if (rightPanel != null)
        {
            Vector3 pos = rightPanel.localPosition;
            pos.y = rightClosedPosition.y; // 高さが勝手に変わるのを防ぐためYを固定
            rightPanel.localPosition = pos;
            rightClosedPosition = rightPanel.localPosition;
        }
    }

    [ContextMenu("Open(テスト)")]
    public void Open() { Move(true); }

    [ContextMenu("Close(テスト)")]
    public void Close() { Move(false); }

    void Move(bool open)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(MoveRoutine(open));
    }

    IEnumerator MoveRoutine(bool open)
    {
        IsOpen = open;
        IsMoving = true;

        AudioClip clip = open ? openSound : closeSound;
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);

        Vector3 lFrom = leftPanel != null ? leftPanel.localPosition : Vector3.zero;
        Vector3 rFrom = rightPanel != null ? rightPanel.localPosition : Vector3.zero;
        Vector3 lTo = open ? leftClosedPosition + leftOpenOffset : leftClosedPosition;
        Vector3 rTo = open ? rightClosedPosition + rightOpenOffset : rightClosedPosition;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            if (leftPanel != null) leftPanel.localPosition = Vector3.Lerp(lFrom, lTo, k);
            if (rightPanel != null) rightPanel.localPosition = Vector3.Lerp(rFrom, rTo, k);
            yield return null;
        }

        if (leftPanel != null) leftPanel.localPosition = lTo;
        if (rightPanel != null) rightPanel.localPosition = rTo;
        IsMoving = false;
        running = null;
    }
}