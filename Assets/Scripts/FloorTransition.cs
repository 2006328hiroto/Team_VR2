using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// 1F をクリア(妖精を全部見つける)したら、エレベーターをクリックして 2F に移動する。
///
/// ・シーンに置かなくても、1F_Scene を再生すると自動で動きます(手作業の設定は不要)。
/// ・クリア前にエレベーターをクリック → 「まだ妖精が残っています(あとN匹)」と表示。
/// ・クリア後にクリック → 扉が開く → 暗転 → 2F を読み込む → プレイヤーを 2F に連れていく → 明るくなる。
/// ・2F でのプレイヤーの出現位置は、2F のシーンに「PlayerSpawn」という名前の空の GameObject を置くとそこになります。
///   (無い場合は 2F の Main Camera の位置。2F 側のカメラは自動で無効にします)
/// ・テスト用: エディタで再生中に F9 キーを押すと、妖精を見つけなくてもクリア扱いになります。
///
/// 行き先を変えたいときは、下の NextScenePath を書き換えてください(ビルド設定にも自動で登録されます)。
/// </summary>
public class FloorTransition : MonoBehaviour
{
    // ===== ここを書き換えれば行き先が変わります =====
    public const string StartScenePath = "Assets/1F_Scene.unity";
    public const string NextScenePath = "Assets/2F_Scene.unity";
    // ================================================

    [Tooltip("2F でプレイヤーを置く場所の名前(2F のシーンにこの名前の空の GameObject を置く)")]
    public string spawnPointName = "PlayerSpawn";
    [Tooltip("エレベーターをクリックできる距離(m)")]
    public float clickDistance = 8f;
    [Tooltip("扉が開いてから暗くなるまでの時間(秒)")]
    public float doorWait = 1.4f;
    [Tooltip("暗くなる/明るくなる時間(秒)")]
    public float fadeTime = 0.6f;

    [Tooltip("画面右上に「妖精 あとN匹」を出す")]
    public bool showCounter = true;
    [Tooltip("H キーで、まだ見つけていない妖精の場所を表示できる(テスト用)")]
    public bool allowHintKey = true;

    static FloorTransition instance;
    bool showHints, loggedSpawns;

    string startSceneName, nextSceneName;
    MimicFairySpawner spawner;
    XRAndClickFairyReveal vrReveal;
    bool cleared, moving;
    string message;
    float messageUntil;
    float fade;

    readonly List<Transform> elevatorParts = new List<Transform>();
    readonly HashSet<Collider> clickAreas = new HashSet<Collider>();

    // 1F_Scene を再生したとき、自動で作られる
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string start = Path.GetFileNameWithoutExtension(StartScenePath);
        string next = Path.GetFileNameWithoutExtension(NextScenePath);

        // 1F と 2F を両方 Hierarchy に入れたまま再生したときは、2F を外して重なりを防ぐ
        bool startLoaded = false;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).name == start) startLoaded = true;
        if (!startLoaded) return;

        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.name == next && s.isLoaded)
            {
                Debug.LogWarning("[FloorTransition] " + next + " も一緒に読み込まれていたので外しました。再生前に Hierarchy から 2F を外しておくと確実です。");
                SceneManager.UnloadSceneAsync(s);
            }
        }
        Scene startScene = SceneManager.GetSceneByName(start);
        if (startScene.IsValid()) SceneManager.SetActiveScene(startScene);

        if (FindFirstObjectByType<FloorTransition>() == null)
            new GameObject("FloorTransition (auto)").AddComponent<FloorTransition>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        startSceneName = Path.GetFileNameWithoutExtension(StartScenePath);
        nextSceneName = Path.GetFileNameWithoutExtension(NextScenePath);
    }

    void Start()
    {
        SetupElevator();
    }

    // ---------- エレベーターをクリックできるようにする ----------
    void SetupElevator()
    {
        elevatorParts.Clear();
        clickAreas.Clear();
        spawner = FindFirstObjectByType<MimicFairySpawner>();
        vrReveal = FindFirstObjectByType<XRAndClickFairyReveal>();

        foreach (ElevatorButton b in FindObjectsByType<ElevatorButton>(FindObjectsSortMode.None)) AddPart(b.transform, 0.12f);
        foreach (ElevatorDoor d in FindObjectsByType<ElevatorDoor>(FindObjectsSortMode.None)) AddPart(d.transform, 0f);
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "Elevator" || t.name.StartsWith("Button_Up")) AddPart(t, t.name == "Elevator" ? 0f : 0.12f);

        if (elevatorParts.Count == 0)
            Debug.LogWarning("[FloorTransition] 1F にエレベーター(ElevatorButton / ElevatorDoor / 名前が Elevator の物)が見つかりません。");
        else
            Debug.Log("[FloorTransition] エレベーターの部品 " + elevatorParts.Count + " 個をクリックできるようにしました。妖精を全部見つけたら、エレベーターをクリックで 2F へ。");
    }

    void AddPart(Transform part, float minSize)
    {
        if (part == null || elevatorParts.Contains(part)) return;
        elevatorParts.Add(part);

        // 見た目の大きさに合わせて、クリック判定用の透明な箱を作る(歩く邪魔にならない Trigger、妖精のクリックも邪魔しない Ignore Raycast レイヤー)
        Renderer[] rs = part.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        Vector3 size = new Vector3(Mathf.Max(b.size.x, minSize), Mathf.Max(b.size.y, minSize), Mathf.Max(b.size.z, minSize));

        GameObject area = new GameObject("ClickArea_" + part.name);
        SceneManager.MoveGameObjectToScene(area, part.gameObject.scene);
        area.layer = 2; // Ignore Raycast
        area.transform.position = b.center;
        BoxCollider box = area.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        clickAreas.Add(box);
    }

    bool IsElevator(Collider c)
    {
        if (c == null) return false;
        if (clickAreas.Contains(c)) return true;
        foreach (Transform p in elevatorParts)
            if (p != null && (c.transform == p || c.transform.IsChildOf(p))) return true;
        return false;
    }

    // ---------- 毎フレーム ----------
    void Update()
    {
        if (moving) return;
        if (SceneManager.GetActiveScene().name != startSceneName) return;

        // クリア判定(妖精が全部つかまったか)
        if (!cleared)
        {
            if (spawner == null) spawner = FindFirstObjectByType<MimicFairySpawner>();
            if (spawner != null && spawner.Fairies.Count > 0 && NotFoundCount() == 0) OnCleared();
            // 妖精が1匹も出なかった(出せる場所が無かった)ときは、進めなくならないようクリア扱いにする
            if (spawner != null && spawner.Fairies.Count == 0 && Time.timeSinceLevelLoad > 2f)
            {
                Debug.LogWarning("[FloorTransition] 妖精が1匹も出ていないので、クリア扱いにしました。FairySpawnPoint の位置を確認してください。");
                OnCleared();
            }
#if UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame)
            {
                Debug.Log("[FloorTransition] F9: テスト用にクリア扱いにしました");
                OnCleared();
            }
#endif
        }

        // 出てきた妖精の場所を Console に1回だけ書き出す(どこに隠れたか確認用)
        if (!loggedSpawns && spawner != null && spawner.Fairies.Count > 0)
        {
            loggedSpawns = true;
            int i = 1;
            foreach (MimicFairy f in spawner.Fairies)
                if (f != null) Debug.Log("[FloorTransition] 妖精" + (i++) + ": " + f.transform.position.ToString("F2") + " に出現", f);
            Debug.Log("[FloorTransition] 妖精は全部で " + spawner.Fairies.Count + " 匹。H キーで、まだ見つけていない妖精の場所を表示できます。");
        }

        // H キーで、残りの妖精の場所を表示/非表示
        if (allowHintKey && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            showHints = !showHints;

        // クリック(PC: 画面中央の照準 / VR: コントローラーのレイ+トリガー)
        Ray ray;
        bool vrPressed = vrReveal != null && vrReveal.rayOrigin != null &&
                         vrReveal.vrTriggerAction.action != null && vrReveal.vrTriggerAction.action.WasPressedThisFrame();
        bool mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (vrPressed) ray = new Ray(vrReveal.rayOrigin.position, vrReveal.rayOrigin.forward);
        else if (mousePressed && Camera.main != null) ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        else return;

        if (!Physics.Raycast(ray, out RaycastHit hit, clickDistance, ~0, QueryTriggerInteraction.Collide)) return;
        if (!IsElevator(hit.collider)) return;

        if (cleared) StartCoroutine(GoToNextFloor());
        else
        {
            int left = spawner != null ? NotFoundCount() : -1;
            ShowMessage(left >= 0 ? "まだ妖精が残っています(あと " + left + " 匹)" : "まだ 2F には行けません", 2.5f);
        }
    }

    // まだ見つかっていない(化けたままの)妖精の数。正体を現した(Revealed)か捕まえた(Captured)妖精は「見つけた」と数える
    int NotFoundCount()
    {
        int n = 0;
        foreach (MimicFairy f in spawner.Fairies)
            if (f != null && f.state == FairyState.Disguised) n++;
        return n;
    }

    void OnCleared()
    {
        if (cleared) return;
        cleared = true;
        ShowMessage("妖精を全部見つけた! エレベーターをクリックして 2F へ", 5f);
    }

    // ---------- 2F へ移動 ----------
    IEnumerator GoToNextFloor()
    {
        moving = true;
        ShowMessage("2F へ移動します", 2f);

        ElevatorDoor[] doors = FindObjectsByType<ElevatorDoor>(FindObjectsSortMode.None);
        foreach (ElevatorDoor d in doors) d.Open();
        if (doors.Length > 0) yield return new WaitForSeconds(doorWait);

        yield return Fade(1f);

        // プレイヤーを 2F に連れていく
        GameObject player = FindPlayer();
        if (player != null)
        {
            player.transform.SetParent(null, true);
            DontDestroyOnLoad(player);
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(nextSceneName, LoadSceneMode.Single);
        if (op == null)
        {
            Debug.LogError("[FloorTransition] " + nextSceneName + " を読み込めません。File > Build Profiles のシーン一覧に入っているか確認してください。");
            if (player != null) SceneManager.MoveGameObjectToScene(player, SceneManager.GetActiveScene());
            yield return Fade(0f);
            moving = false;
            yield break;
        }
        while (!op.isDone) yield return null;
        yield return null;

        PlacePlayer(player, SceneManager.GetActiveScene());
        elevatorParts.Clear();
        clickAreas.Clear();

        yield return Fade(0f);
        ShowMessage("2F に着きました", 2.5f);
        moving = false;
    }

    GameObject FindPlayer()
    {
        DesktopTestController desktop = FindFirstObjectByType<DesktopTestController>();
        if (desktop != null) return desktop.gameObject;          // XR Origin
        if (vrReveal != null) return vrReveal.gameObject;
        return Camera.main != null ? Camera.main.gameObject : null;
    }

    void PlacePlayer(GameObject player, Scene scene)
    {
        if (player == null) return;

        // 2F 側にもプレイヤー(XR Origin)が置いてあるなら、そちらを使う
        foreach (DesktopTestController d in FindObjectsByType<DesktopTestController>(FindObjectsSortMode.None))
        {
            if (d.gameObject != player && d.gameObject.scene == scene)
            {
                Destroy(player);
                return;
            }
        }

        // 2F に置いてあるカメラは止める(カメラが2つになるのを防ぐ)
        Camera sceneCam = null;
        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (c.gameObject.scene != scene) continue;
            if (sceneCam == null) sceneCam = c;
            c.enabled = false;
            AudioListener al = c.GetComponent<AudioListener>();
            if (al != null) al.enabled = false;
        }

        // 出現位置: PlayerSpawn → 2F のカメラの真下の床 → 原点
        Vector3 pos = Vector3.zero;
        float yaw = 0f;
        Transform spawn = FindInScene(scene, spawnPointName);
        if (spawn != null)
        {
            pos = spawn.position;
            yaw = spawn.eulerAngles.y;
        }
        else if (sceneCam != null)
        {
            Vector3 cp = sceneCam.transform.position;
            pos = Physics.Raycast(cp, Vector3.down, out RaycastHit floor, 20f, ~0, QueryTriggerInteraction.Ignore)
                ? floor.point : cp - Vector3.up * 1.5f;
            yaw = sceneCam.transform.eulerAngles.y;
            Debug.Log("[FloorTransition] 2F に「" + spawnPointName + "」が無いので、2F のカメラの位置に出しました。");
        }

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        if (cc != null) cc.enabled = true;

        SceneManager.MoveGameObjectToScene(player, scene);   // DontDestroyOnLoad から 2F のシーンへ戻す
    }

    static Transform FindInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }

    // ---------- 表示(暗転・メッセージ) ----------
    IEnumerator Fade(float target)
    {
        float from = fade, t = 0f;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            fade = Mathf.Lerp(from, target, Mathf.Clamp01(t / fadeTime));
            yield return null;
        }
        fade = target;
    }

    void ShowMessage(string text, float seconds)
    {
        message = text;
        messageUntil = Time.time + seconds;
        Debug.Log("[FloorTransition] " + text);
    }

    void OnGUI()
    {
        bool inStart = SceneManager.GetActiveScene().name == startSceneName;

        // 右上の残り数
        if (showCounter && inStart && !moving && spawner != null && spawner.Fairies.Count > 0)
        {
            int left = NotFoundCount();
            string text = left > 0 ? "妖精 あと " + left + " / " + spawner.Fairies.Count + " 匹" : "クリア! エレベーターへ";
            GUIStyle box = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            box.normal.textColor = Color.white;
            GUI.Box(new Rect(Screen.width - 290, 10, 280, 40), text, box);
        }

        // H キー: まだ見つけていない妖精の場所に印を出す
        if (showHints && inStart && spawner != null && Camera.main != null)
        {
            GUIStyle hint = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            hint.normal.textColor = Color.yellow;
            int i = 0;
            foreach (MimicFairy f in spawner.Fairies)
            {
                if (f == null || f.state != FairyState.Disguised) continue;
                i++;
                Collider col = f.GetComponent<Collider>();
                Vector3 wp = col != null ? new Vector3(col.bounds.center.x, col.bounds.max.y + 0.3f, col.bounds.center.z)
                                         : f.transform.position + Vector3.up * 0.6f;
                Vector3 sp = Camera.main.WorldToScreenPoint(wp);
                float dist = Vector3.Distance(Camera.main.transform.position, wp);
                if (sp.z > 0f)
                    GUI.Label(new Rect(sp.x - 80, Screen.height - sp.y - 30, 160, 30), "▼ 妖精 " + dist.ToString("F0") + "m", hint);
                GUI.Label(new Rect(Screen.width - 290, 50 + i * 26, 280, 26), "妖精" + i + ": " + dist.ToString("F0") + "m 先", hint);
            }
        }

        if (fade > 0.001f)
        {
            GUI.color = new Color(0f, 0f, 0f, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (!string.IsNullOrEmpty(message) && Time.time < messageUntil)
        {
            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(2, Screen.height * 0.62f + 2, Screen.width, 60), message, style);
            style.normal.textColor = Color.white;
            GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 60), message, style);
        }
    }
}
