using UnityEngine;
using UnityEngine.SceneManagement;

namespace Common
{
    /// <summary>
    /// 音量設定（全体・BGM・SE）。PlayerPrefs に保存し、起動時とシーン読み込み時に反映する。
    /// 全体音量は AudioListener.volume、BGM はシーン内の AudioSource、SE は Se クラスに掛かる。
    /// </summary>
    public static class SoundSettings
    {
        const string KeyMaster = "sound_master", KeyBgm = "sound_bgm", KeySe = "sound_se";
        const float DefaultValue = 0.8f;

        /// <summary>音量が変わったときに呼ばれる。</summary>
        public static event System.Action Changed;

        public static float Master { get => Get(KeyMaster); set => Set(KeyMaster, value); }
        public static float Bgm { get => Get(KeyBgm); set => Set(KeyBgm, value); }
        public static float Se { get => Get(KeySe); set => Set(KeySe, value); }

        static float Get(string key) => PlayerPrefs.GetFloat(key, DefaultValue);

        static void Set(string key, float v)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(v));
            Apply();
            Changed?.Invoke();
        }

        /// <summary>スライダー操作中の書き込みをまとめて保存する（設定画面を閉じるとき）。</summary>
        public static void Save() => PlayerPrefs.Save();

        static void Apply() => AudioListener.volume = Master;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Apply();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // シーンに置かれた AudioSource は BGM とみなす（SE は DontDestroyOnLoad の別オブジェクトで鳴らす）
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Apply();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
                    if (src.GetComponent<BgmVolume>() == null) src.gameObject.AddComponent<BgmVolume>();
        }
    }

    /// <summary>AudioSource の元の音量に BGM 音量を掛けて反映し続ける。</summary>
    [RequireComponent(typeof(AudioSource))]
    public class BgmVolume : MonoBehaviour
    {
        AudioSource src;
        float baseVolume;

        void Awake()
        {
            src = GetComponent<AudioSource>();
            baseVolume = src.volume;
            Refresh();
            SoundSettings.Changed += Refresh;
        }

        void OnDestroy() => SoundSettings.Changed -= Refresh;

        void Refresh() { if (src != null) src.volume = baseVolume * SoundSettings.Bgm; }
    }
}
