using System;
using System.Collections;
using UnityEngine;

// エレベーター全体の動き。
//   1. ボタンが押される → その階の扉が開く
//   2. プレイヤーが、箱の中(Cabin Zone)に入って、少し待つ
//   3. 扉が閉まる → 画面が暗くなる → 別の階の「到着地点」へワープ → 明るくなる → その階の扉が開く
// 使い方: 空のGameObjectに付けて、Floors を2つ(0=1階、1=2階)設定する。
public class ElevatorController : MonoBehaviour
{
    [Serializable]
    public class Floor
    {
        public string label = "1F";
        [Tooltip("この階の扉(ElevatorDoor)")]
        public ElevatorDoor door;
        [Tooltip("この階のエレベーターの中に立つ場所(Box Collider)。プレイヤーの頭が入ったら、乗ったことにする")]
        public Collider cabinZone;
        [Tooltip("この階に到着したとき、プレイヤーが立つ場所(床の上に置く。青い矢印の向きを向く)")]
        public Transform arrivePoint;
    }

    public Floor[] floors = new Floor[2];

    [Header("動かす物")]
    [Tooltip("ワープで動かす物。今のカメラ操作なら Main Camera、VRなら XR Origin")]
    public Transform player;
    [Tooltip("プレイヤーの頭(カメラ)。乗ったかどうかの判定に使う")]
    public Transform head;
    [Tooltip("player が Main Camera のときは 1.6(目の高さ)、XR Origin のときは 0")]
    public float extraHeight = 0f;
    [Tooltip("ワープ先で、到着地点の向きに合わせる")]
    public bool matchRotation = true;

    [Header("タイミング(秒)")]
    public float insideWait = 1.0f;      // 中に立ってから、扉が閉まるまで
    public float autoCloseTime = 6.0f;   // 誰も乗らないとき、扉が自動で閉まるまで
    public float rideTime = 0.8f;        // 暗い状態で待つ時間(移動中の演出)
    public float fadeTime = 0.4f;

    [Header("画面を暗くする(なくてもOK)")]
    public ScreenFader fader;

    int openFloor = -1;        // 今、扉が開いている階(-1 = どこも閉まっている)
    bool riding;
    bool mustLeaveZone;        // 到着直後は、いったん外に出るまで、また乗ったことにしない
    float insideTimer;
    float openTimer;

    // ボタンから呼ぶ。floorIndex: 0 = 1階、1 = 2階
    public void CallFloor(int floorIndex)
    {
        if (riding || floorIndex < 0 || floorIndex >= floors.Length) return;

        if (openFloor == floorIndex)
        {
            openTimer = 0f;   // 既に開いている。開いている時間を延長
            return;
        }

        if (openFloor >= 0 && floors[openFloor].door != null) floors[openFloor].door.Close();
        if (floors[floorIndex].door != null) floors[floorIndex].door.Open();

        openFloor = floorIndex;
        openTimer = 0f;
        insideTimer = 0f;
        mustLeaveZone = false;
    }

    // エレベーターの中のボタンから呼ぶと、すぐに出発する
    public void RideNow()
    {
        if (riding || openFloor < 0) return;
        StartCoroutine(Ride(openFloor));
    }

    void Update()
    {
        if (riding || openFloor < 0) return;

        Floor f = floors[openFloor];
        if (f.door != null && (!f.door.IsOpen || f.door.IsMoving)) return;

        bool inside = f.cabinZone != null && head != null && f.cabinZone.bounds.Contains(head.position);

        if (mustLeaveZone)
        {
            if (!inside) mustLeaveZone = false;
            return;
        }

        if (inside)
        {
            openTimer = 0f;
            insideTimer += Time.deltaTime;
            if (insideTimer >= insideWait) StartCoroutine(Ride(openFloor));
        }
        else
        {
            insideTimer = 0f;
            openTimer += Time.deltaTime;
            if (openTimer >= autoCloseTime)
            {
                if (f.door != null) f.door.Close();
                openFloor = -1;
            }
        }
    }

    IEnumerator Ride(int from)
    {
        riding = true;
        int to = (from + 1) % floors.Length;

        // 1. 扉を閉める
        if (floors[from].door != null)
        {
            floors[from].door.Close();
            while (floors[from].door.IsMoving) yield return null;
        }

        // 2. 暗くして、移動中の時間を待つ
        if (fader != null) yield return fader.FadeTo(1f, fadeTime);
        yield return new WaitForSeconds(rideTime);

        // 3. ワープ
        Teleport(floors[to].arrivePoint);

        // 4. 明るくして、到着した階の扉を開ける
        if (floors[to].door != null) floors[to].door.Open();
        if (fader != null) yield return fader.FadeTo(0f, fadeTime);

        openFloor = to;
        openTimer = 0f;
        insideTimer = 0f;
        mustLeaveZone = true;
        riding = false;
    }

    void Teleport(Transform target)
    {
        if (target == null || player == null) return;

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;   // 動かす間だけ止める

        Transform h = head != null ? head : player;

        if (matchRotation)
        {
            float yawDelta = Mathf.DeltaAngle(h.eulerAngles.y, target.eulerAngles.y);
            player.Rotate(0f, yawDelta, 0f, Space.World);
        }

        // 頭が到着地点に来るように、頭と player のずれ(横方向)を引く
        Vector3 offset = h.position - player.position;
        offset.y = 0f;
        player.position = new Vector3(
            target.position.x - offset.x,
            target.position.y + extraHeight,
            target.position.z - offset.z);

        if (cc != null) cc.enabled = true;
    }
}
