using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 효과음 재생기 (씬에 안 붙여도 됨, 처음 부를 때 저절로 만들어짐)
// 소리 파일: Resources/Sounds/이름_번호.mp3  →  "이름"으로 부르면 번호 중 하나를 랜덤으로 재생
//   예) GameSound.Play("Sword")  →  Sword_1, Sword_2 중 하나
// 씬이 열릴 때마다 모든 버튼에 클릭음(Click)을 붙임
public class GameSound : MonoBehaviour
{
    public static float volume = 0.7f; // 전체 효과음 크기

    static GameSound instance;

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
        source.volume = volume * groupVolume;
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
        GameObject root = new GameObject("GameSound");
        DontDestroyOnLoad(root);
        instance = root.AddComponent<GameSound>();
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
