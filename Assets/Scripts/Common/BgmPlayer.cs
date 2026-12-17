// 배경음: 씬 바뀌면 그 씬 곡 틀고, 전투에선 스테이지 곡 틂

using UnityEngine;
using UnityEngine.SceneManagement;

// 배경음 재생기 (씬에 안 붙여도 게임 시작하면 생김, 씬 넘어가도 안 끊김)
// 음악 파일: Resources/Bgm/씬이름.mp3 (예: Bgm/Title), 전투는 Battle이 Bgm/Stg1~Stg4 로 바꿈
//   씬 이름 파일이 없으면 Bgm/Default, 그것도 없으면 앞 씬 곡 계속
//   다음 씬도 같은 음악이면 끊지 않고 이어서 틂
public class BgmPlayer : MonoBehaviour
{
    public static float bgmVolume = 1f; // 배경음 크기 (설정창에서 조절, 저장됨)
    public static float baseVolume = 0.3f; // 설정 100%일 때 실제 크기 (곡이 효과음보다 커서 줄여 둠)

    static BgmPlayer instance;

    AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        baseVolume = 0.3f;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        bgmVolume = PlayerPrefs.GetFloat("BgmVolume", 1f);

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        PlayFor(SceneManager.GetActiveScene().name);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayFor(scene.name);
    }

    static void PlayFor(string sceneName)
    {
        AudioClip clip = Resources.Load<AudioClip>("Bgm/" + sceneName);

        if (clip == null)
        {
            clip = Resources.Load<AudioClip>("Bgm/Default");
        }

        if (clip == null) // 이 씬 곡이 없으면 앞 씬 곡 계속 (만화 등)
        {
            return;
        }

        PlayBgm(clip);
    }

    public static void PlayBgmByName(string fileName) // Resources/Bgm/fileName (예: 전투에서 Stg1). 파일 없으면 지금 곡 그대로
    {
        AudioClip clip = Resources.Load<AudioClip>("Bgm/" + fileName);

        if (clip != null)
        {
            PlayBgm(clip);
        }
    }

    public static void PlayBgm(AudioClip clip)
    {
        if (instance == null)
        {
            GameObject root = new GameObject("BgmPlayer");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<BgmPlayer>();
            instance.source = root.AddComponent<AudioSource>();
            instance.source.loop = true;
            instance.source.playOnAwake = false;
        }

        AudioSource source = instance.source;

        if (clip == null)
        {
            source.Stop();
            source.clip = null;
            return;
        }

        if (source.clip == clip && source.isPlaying) // 같은 음악이면 이어서
        {
            return;
        }

        source.clip = clip;
        source.Play();
    }

    void Update()
    {
        source.volume = bgmVolume * baseVolume; // 설정창에서 바꾸면 바로
    }
}
