using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Common
{
    /// <summary>
    /// 効果音（SE）の再生。Resources/Audio のクリップを、シーンをまたいで残る AudioSource で鳴らす。
    /// シーン読み込み時に全ボタンへクリック音を付ける（実行時に UiKit.Button で作るボタンにも付く）。
    /// スタート・実行・ステージ選択などの決定系ボタンは、各コントローラーで Se.MarkDecide して決定音にする。
    /// </summary>
    public static class Se
    {
        public const float ClickVolume = 0.6f;
        public const float DecideVolume = 0.6f;
        public const float CorrectVolume = 0.8f;

        static AudioSource decideSrc, correctSrc;
        static AudioClip clickClip, decideClip, correctClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var b in root.GetComponentsInChildren<Button>(true))
                    Attach(b);
        }

        /// <summary>ボタンを押したときにクリック音が鳴るようにする（重複して付けない）。</summary>
        public static ButtonSe Attach(Button b)
        {
            if (!Application.isPlaying || b == null) return null;
            var se = b.GetComponent<ButtonSe>();
            return se != null ? se : b.gameObject.AddComponent<ButtonSe>();
        }

        /// <summary>スタート・実行などの決定系ボタンにする（クリック音の代わりに決定音を鳴らす）。</summary>
        public static Button MarkDecide(this Button b)
        {
            var se = Attach(b);
            if (se != null) se.decide = true;
            return b;
        }

        static void Ensure()
        {
            if (decideSrc != null) return;
            var go = new GameObject("SE");
            Object.DontDestroyOnLoad(go);
            decideSrc = go.AddComponent<AudioSource>();
            correctSrc = go.AddComponent<AudioSource>();
            decideSrc.playOnAwake = correctSrc.playOnAwake = false;
            clickClip = Resources.Load<AudioClip>("Audio/se_click");
            decideClip = Resources.Load<AudioClip>("Audio/se_decide");
            correctClip = Resources.Load<AudioClip>("Audio/se_correct");
            if (clickClip == null || decideClip == null || correctClip == null) Debug.LogWarning("[Se] Resources/Audio に SE が見つかりません");
        }

        public static void Click()
        {
            Ensure();
            if (clickClip != null) decideSrc.PlayOneShot(clickClip, ClickVolume * SoundSettings.Se);
        }

        public static void Decide()
        {
            Ensure();
            if (decideClip != null) decideSrc.PlayOneShot(decideClip, DecideVolume * SoundSettings.Se);
        }

        /// <summary>正解音。同時に鳴ったボタン音は止めて、正解音だけを聞かせる。</summary>
        public static void Correct()
        {
            Ensure();
            decideSrc.Stop();
            if (correctClip != null) correctSrc.PlayOneShot(correctClip, CorrectVolume * SoundSettings.Se);
        }
    }

    /// <summary>Button のクリックで SE を鳴らす（decide なら決定音、それ以外はクリック音）。</summary>
    public class ButtonSe : MonoBehaviour
    {
        public bool decide;
        void Awake() => GetComponent<Button>().onClick.AddListener(() => { if (decide) Se.Decide(); else Se.Click(); });
    }
}
