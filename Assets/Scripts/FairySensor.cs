using UnityEngine;

// 妖精センサー。まだ見つかっていない一番近い妖精との距離で、ピッ、ピッ、と鳴る。
// 近いほど、間隔が短く、音が高くなる。
// 使い方: カメラ(プレイヤー)に付け、Spawner に MimicFairySpawner をドラッグする。
//         カメラに AudioListener(最初から付いています)が必要。
[RequireComponent(typeof(AudioSource))]
public class FairySensor : MonoBehaviour
{
    public MimicFairySpawner spawner;

    [Header("音が鳴り始める距離(m)")]
    public float maxDistance = 8f;

    [Header("ピッの間隔(秒): 近いとき / 遠いとき")]
    public float minInterval = 0.15f;
    public float maxInterval = 1.5f;

    [Header("音の高さ: 近いとき / 遠いとき")]
    public float nearPitch = 2.0f;
    public float farPitch = 0.8f;

    [Range(0f, 1f)] public float volume = 0.6f;

    AudioSource source;
    AudioClip beep;
    float timer;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D の音
        beep = MakeBeep(880f, 0.08f);
    }

    void Update()
    {
        if (spawner == null) return;

        // まだ正体が見つかっていない、一番近い妖精を探す
        float nearest = float.MaxValue;
        foreach (MimicFairy f in spawner.Fairies)
        {
            if (f == null || f.state != FairyState.Disguised) continue;
            float d = Vector3.Distance(transform.position, f.transform.position);
            if (d < nearest) nearest = d;
        }
        if (nearest > maxDistance) return;

        float k = Mathf.Clamp01(nearest / maxDistance);   // 0=すぐ近く、1=遠い
        float interval = Mathf.Lerp(minInterval, maxInterval, k);
        source.pitch = Mathf.Lerp(nearPitch, farPitch, k);

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            source.PlayOneShot(beep, volume);
            timer = interval;
            // ここに、コントローラーの振動(VR)を足せます
        }
    }

    // 音のファイルが無くても鳴るように、ピッという音を、その場で作る
    static AudioClip MakeBeep(float freq, float length)
    {
        int rate = 44100;
        int n = (int)(rate * length);
        float[] data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float envelope = 1f - (i / (float)n);
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * envelope * 0.5f;
        }
        AudioClip clip = AudioClip.Create("beep", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
