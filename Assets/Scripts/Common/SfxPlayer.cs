// 효과음: SfxPlayer.Play("이름")로 틂. 씬 바뀌면 버튼 클릭 소리도 붙임

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 효과음 재생기 (씬에 안 붙여도 됨, 처음 부를 때 저절로 만들어짐)
// 소리 파일: Resources/Sounds/이름_번호.mp3  →  "이름"으로 부르면 번호 중 하나를 랜덤으로 재생
//   예) SfxPlayer.Play("Sword")  →  Sword_1, Sword_2 중 하나
// 씬이 열릴 때마다 모든 버튼에 클릭음(Click)을 붙임
public class SfxPlayer : MonoBehaviour
{
    public static float sfxVolume = 1f; // 전체 효과음 크기 (테스트 창 '연출' 탭에서 조절)

    // 파일마다 녹음 크기가 달라서, 시작할 때 소리마다 크기를 재서 맞춤 (큰 소리는 줄여서 작은 쪽에 맞춤)
    Dictionary<AudioClip, float> clipGains = new Dictionary<AudioClip, float>();

    static SfxPlayer instance;

    // 소리 종류별 크기 (테스트 창 '연출' 탭에서 조절, 없으면 1)
    public static Dictionary<string, float> groupVolumes = new Dictionary<string, float>();

    public static float GroupVolume(string group)
    {
        float value;

        if (groupVolumes.TryGetValue(group, out value))
        {
            return value;
        }

        return 1f;
    }

    public static List<string> GroupNames() // 있는 소리 종류 이름들 (Click, Gun ...)
    {
        if (instance == null)
        {
            Make();
        }

        List<string> names = new List<string>(instance.groups.Keys);
        names.Sort();
        return names;
    }

    Dictionary<string, List<AudioClip>> groups = new Dictionary<string, List<AudioClip>>();
    List<AudioSource> sources = new List<AudioSource>();

    // 소리 재생. maxTime > 0 이면 그 시간 뒤에 살짝 줄이면서 끔 (긴 소리 자르기)
    public static void Play(string group, float maxTime = 0f, float groupVolume = 1f)
    {
        if (instance == null)
        {
            Make();
        }

        if (!instance.groups.TryGetValue(group, out List<AudioClip> clips) || clips.Count == 0)
        {
            return; // 그 이름 소리가 없으면 조용히 넘어감
        }

        AudioClip clip = clips[Random.Range(0, clips.Count)];
        AudioSource source = instance.FreeSource();
        source.clip = clip;
        float gain;

        if (!instance.clipGains.TryGetValue(clip, out gain)) // 못 잰 소리는 그대로
        {
            gain = 1f;
        }
        source.volume = sfxVolume * groupVolume * gain * GroupVolume(group);
        source.Play();

        if (maxTime > 0f && clip.length > maxTime)
        {
            instance.StartCoroutine(instance.CutAfter(source, clip, maxTime));
        }
    }

    public static bool Has(string group)
    {
        if (instance == null)
        {
            Make();
        }

        return instance.groups.ContainsKey(group);
    }

    static void Make()
    {

        GameObject root = new GameObject("SfxPlayer");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<SfxPlayer>();
        instance.LoadClips();
    }

    void LoadClips()
    {
        AudioClip[] clips = Resources.LoadAll<AudioClip>("Sounds");

        foreach (AudioClip clip in clips)
        {
            // "Sword_2" → "Sword"
            string group = clip.name;
            int underBar = group.LastIndexOf('_');

            if (underBar > 0)
            {
                group = group.Substring(0, underBar);
            }

            if (!groups.ContainsKey(group))
            {
                groups[group] = new List<AudioClip>();
            }

            groups[group].Add(clip);
        }

        MeasureLoudness(clips);
    }

    // 소리마다 "제일 큰 순간"의 크기를 재고, 작은 편(아래에서 1/4쯤) 소리에 맞춰 나머지를 줄임
    void MeasureLoudness(AudioClip[] clips)
    {
        Dictionary<AudioClip, float> loudness = new Dictionary<AudioClip, float>();
        List<float> values = new List<float>();

        foreach (AudioClip clip in clips)
        {
            float loud = Loudness(clip);

            if (loud > 0.0001f)
            {
                loudness[clip] = loud;
                values.Add(loud);
            }
        }

        if (values.Count == 0)
        {
            return;
        }

        values.Sort();
        float target = values[values.Count / 4]; // 작은 편 소리 크기

        foreach (AudioClip clip in clips)
        {
            float gain = 1f;

            if (loudness.ContainsKey(clip))
            {
                gain = Mathf.Clamp(target / loudness[clip], 0.05f, 1f); // 키우는 건 못 해서 1이 최대
            }

            clipGains[clip] = gain;
        }
    }

    // 0.05초씩 잘라서 크기(RMS)를 재고 제일 큰 구간 값 (짧은 효과음은 제일 센 순간이 체감 크기)
    float Loudness(AudioClip clip)
    {
        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            clip.LoadAudioData();
        }

        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            return 0f;
        }

        float[] samples = new float[clip.samples * clip.channels];

        if (!clip.GetData(samples, 0))
        {
            return 0f;
        }

        int window = Mathf.Max(1, (int)(clip.frequency * 0.05f) * clip.channels);
        float best = 0f;

        for (int start = 0; start < samples.Length; start += window)
        {
            int end = Mathf.Min(samples.Length, start + window);
            float sum = 0f;

            for (int i = start; i < end; i++)
            {
                sum += samples[i] * samples[i];
            }

            float rms = Mathf.Sqrt(sum / (end - start));

            if (rms > best)
            {
                best = rms;
            }
        }

        return best;
    }

    AudioSource FreeSource() // 쉬고 있는 스피커, 없으면 하나 더 만듦
    {
        foreach (AudioSource source in sources)
        {
            if (!source.isPlaying)
            {
                return source;
            }
        }

        AudioSource newSource = gameObject.AddComponent<AudioSource>();
        newSource.playOnAwake = false;
        sources.Add(newSource);
        return newSource;
    }

    IEnumerator CutAfter(AudioSource source, AudioClip clip, float maxTime)
    {
        yield return new WaitForSecondsRealtime(maxTime);

        float startVolume = source.volume;
        float time = 0f;

        while (time < 0.15f) // 0.15초 동안 줄이기
        {
            if (source.clip != clip) // 그 사이 다른 소리로 바뀌었으면 손 안 댐
            {
                yield break;
            }

            time += Time.unscaledDeltaTime;
            source.volume = startVolume * (1f - time / 0.15f);
            yield return null;
        }

        if (source.clip == clip)
        {
            source.Stop();
        }
    }

    // ===== 버튼 클릭음 자동 =====

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AddClickSounds(); // 처음 열린 씬
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AddClickSounds();
    }

    static void AddClickSounds()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Button button in buttons)
        {
            button.onClick.AddListener(PlayClick);
        }
    }

    static void PlayClick()
    {
        Play("Click");
    }
}
