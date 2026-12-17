using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

/// <summary>
/// 妖精センサー。まだ見つけていない妖精に近づくと、音と色で知らせる。
///   遠い(7m より先) : 反応なし(灰色・音なし)
///   近づく          : 緑 → 黄 → 赤 と色が変わり、「ピッ」の間隔が短く、音が高くなる
///   すぐそば(1.5m)  : 赤く点滅、画面のふちが赤く光る
/// ・妖精(MimicFairySpawner)がいるシーンを再生すると、自動で動きます(シーンに置かなくてOK)。
/// ・PC: 画面左下にセンサーのメーター / VR: 視界の右下に小さなランプ
/// ・どの方向にいるかは教えないので、歩き回って探す必要があります。
/// </summary>
public class FairyDetector : MonoBehaviour
{
    [Header("反応する距離(m)")]
    public float range = 7f;
    public float strongRange = 1.5f;

    [Header("音")]
    public float minInterval = 0.1f;   // すぐそばのときの「ピッ」の間隔(秒)
    public float maxInterval = 1.1f;   // ぎりぎり反応するときの間隔(秒)
    public float nearPitch = 1.9f;
    public float farPitch = 0.9f;
    [Range(0f, 1f)] public float volume = 0.5f;

    [Header("表示")]
    public bool showScreenGauge = true;
    public bool showVrLamp = true;

    MimicFairySpawner spawner;
    AudioSource source;
    AudioClip beep;
    Texture2D circle;
    float timer, flash, level;
    Color color = Color.gray;
    GameObject lamp;
    Material lampMat;

    // 妖精のいるシーンが読み込まれたら、自動で作る
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindFirstObjectByType<FairyDetector>() != null) return;
        if (FindFirstObjectByType<MimicFairySpawner>() == null) return;
        new GameObject("FairyDetector (auto)").AddComponent<FairyDetector>();
    }

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        beep = MakeBeep(1000f, 0.07f);
        circle = MakeCircle(64);

        // 古いセンサー(FairySensor)が付いていたら止める(音が二重にならないように)
        foreach (FairySensor old in FindObjectsByType<FairySensor>(FindObjectsSortMode.None)) old.enabled = false;
    }

    void Update()
    {
        if (spawner == null) spawner = FindFirstObjectByType<MimicFairySpawner>();
        Camera cam = Camera.main;
        if (spawner == null || cam == null) { level = 0f; return; }

        // 一番近い「まだ化けたままの妖精」までの距離
        Vector3 me = cam.transform.position;
        float nearest = float.MaxValue;
        foreach (MimicFairy f in spawner.Fairies)
        {
            if (f == null || f.state != FairyState.Disguised) continue;
            Collider c = f.GetComponent<Collider>();
            Vector3 p = c != null ? c.ClosestPoint(me) : f.transform.position;
            float d = Vector3.Distance(me, p);
            if (d < nearest) nearest = d;
        }

        level = nearest >= range ? 0f : Mathf.Clamp01(1f - (nearest - strongRange) / Mathf.Max(0.01f, range - strongRange));

        // 色: 灰 → 緑 → 黄 → 赤
        if (level <= 0f) color = new Color(0.45f, 0.5f, 0.55f);
        else if (level < 0.5f) color = Color.Lerp(new Color(0.2f, 0.9f, 0.3f), new Color(1f, 0.9f, 0.1f), level / 0.5f);
        else color = Color.Lerp(new Color(1f, 0.9f, 0.1f), new Color(1f, 0.15f, 0.1f), (level - 0.5f) / 0.5f);

        // 音: 近いほど速く・高く
        if (level > 0f)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                source.pitch = Mathf.Lerp(farPitch, nearPitch, level);
                source.PlayOneShot(beep, volume);
                timer = Mathf.Lerp(maxInterval, minInterval, level);
                flash = 1f;
            }
        }
        else timer = 0f;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 6f);

        UpdateLamp(cam);
    }

    // VR用: 視界の右下に小さなランプ
    void UpdateLamp(Camera cam)
    {
        bool want = showVrLamp && XRSettings.isDeviceActive;
        if (!want) { if (lamp != null) lamp.SetActive(false); return; }

        if (lamp == null || lamp.transform.parent != cam.transform)
        {
            if (lamp != null) Destroy(lamp);
            lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lamp.name = "FairySensorLamp";
            Destroy(lamp.GetComponent<Collider>());
            lamp.transform.SetParent(cam.transform, false);
            lamp.transform.localPosition = new Vector3(0.16f, -0.13f, 0.35f);
            lamp.transform.localScale = Vector3.one * 0.025f;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            lampMat = new Material(sh);
            Renderer r = lamp.GetComponent<Renderer>();
            r.sharedMaterial = lampMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        lamp.SetActive(true);
        Color c = Color.Lerp(color, Color.white, flash * 0.5f);
        if (lampMat.HasProperty("_BaseColor")) lampMat.SetColor("_BaseColor", c);
        if (lampMat.HasProperty("_Color")) lampMat.SetColor("_Color", c);
    }

    // PC用: 画面左下のメーター
    void OnGUI()
    {
        if (!showScreenGauge || spawner == null || XRSettings.isDeviceActive) return;

        // すぐそばのときは、画面のふちが赤く光る
        if (level > 0.75f)
        {
            float a = (level - 0.75f) / 0.25f * (0.25f + 0.25f * flash);
            GUI.color = new Color(1f, 0.1f, 0.05f, a);
            float t = 14f;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - t, Screen.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 0, t, Screen.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(Screen.width - t, 0, t, Screen.height), Texture2D.whiteTexture);
        }

        Rect panel = new Rect(16, Screen.height - 110, 270, 94);
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);

        // ランプ
        GUI.color = Color.Lerp(color, Color.white, flash * 0.6f);
        GUI.DrawTexture(new Rect(panel.x + 12, panel.y + 18, 58, 58), circle);

        // 文字
        GUI.color = Color.white;
        GUIStyle title = new GUIStyle(GUI.skin.label) { fontSize = 16 };
        title.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
        GUI.Label(new Rect(panel.x + 82, panel.y + 6, 180, 24), "妖精センサー", title);
        GUIStyle state = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        state.normal.textColor = color;
        string text = level <= 0f ? "反応なし" : level < 0.4f ? "かすかに反応" : level < 0.75f ? "近い!" : "すぐそば!!";
        GUI.Label(new Rect(panel.x + 82, panel.y + 28, 185, 32), text, state);

        // 5段階のバー
        for (int i = 0; i < 5; i++)
        {
            bool on = level > i / 5f + 0.001f;
            GUI.color = on ? color : new Color(1f, 1f, 1f, 0.15f);
            GUI.DrawTexture(new Rect(panel.x + 84 + i * 34, panel.y + 66, 28, 14), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;
    }

    static AudioClip MakeBeep(float freq, float length)
    {
        int rate = 44100;
        int n = (int)(rate * length);
        float[] data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Min(1f, i / 200f) * (1f - i / (float)n);
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.5f;
        }
        AudioClip clip = AudioClip.Create("fairy_beep", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static Texture2D MakeCircle(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size / 2f - 1f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                float a = Mathf.Clamp01(r - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return tex;
    }

    void OnDestroy()
    {
        if (lamp != null) Destroy(lamp);
    }
}
