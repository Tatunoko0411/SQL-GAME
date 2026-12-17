using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SqlGame.EditorTools
{
    /// <summary>
    /// メニュー「SQLGame/レイアウトを作成（全シーン）」で、Menu / Main / Scratch の 3 シーンに
    /// Canvas・パネル・ボタンなどの UI をヒエラルキー上に生成して保存する。
    /// 生成後はヒエラルキーで位置・色・文字などを自由に編集できます（オブジェクトの参照は自動で設定済み）。
    /// </summary>
    public static class SceneSetup
    {
        const string Menu = "Assets/Scenes/Menu.unity", Sql = "Assets/Scenes/Main.unity", Block = "Assets/Scenes/Scratch.unity", Credits = "Assets/Scenes/Credits.unity";
        const string CreditsBgm = "Assets/audio/120. 下校の時間.mp3";

        [MenuItem("SQLGame/レイアウトを作成（全シーン）")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAllNoPrompt();
            EditorSceneManager.OpenScene(Menu);
        }

        /// <summary>ゲーム画面（SQL・ブロック）だけ作り直す。メニューやクレジットの手編集は上書きしない。</summary>
        [MenuItem("SQLGame/レイアウトを作成（ゲーム画面のみ）")]
        public static void BuildGameScenesNoPrompt()
        {
            AssetDatabase.Refresh();
            Create(Sql, () => SqlController.BuildLayout());
            Create(Block, () => BlockGame.BlockController.BuildLayout());
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneSetup] game scenes built");
        }

        /// <summary>バッチモード用（-executeMethod SqlGame.EditorTools.SceneSetup.BuildAllNoPrompt）。</summary>
        public static void BuildAllNoPrompt()
        {
            AssetDatabase.Refresh();
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            Create(Menu, () => Common.MenuController.BuildLayout());
            Create(Sql, () => SqlController.BuildLayout());
            Create(Block, () => BlockGame.BlockController.BuildLayout());
            CreateCredits();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Menu, true),
                new EditorBuildSettingsScene(Sql, true),
                new EditorBuildSettingsScene(Block, true),
                new EditorBuildSettingsScene(Credits, true),
            };
            ApplyMobileSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneSetup] 4 scenes built");
        }

        /// <summary>
        /// クレジットシーンだけを作り、ビルド設定に追加し、既存の Menu シーンにクレジットボタンを足す。
        /// Menu シーンの他の編集内容（タイトル・BGM など）はそのまま残る。
        /// </summary>
        [MenuItem("SQLGame/クレジットを追加（メニューは上書きしない）")]
        public static void AddCredits()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AddCreditsNoPrompt();
            EditorSceneManager.OpenScene(Credits);
        }

        /// <summary>バッチモード用（-executeMethod SqlGame.EditorTools.SceneSetup.AddCreditsNoPrompt）。</summary>
        public static void AddCreditsNoPrompt()
        {
            AssetDatabase.Refresh();
            CreateCredits();

            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == Credits)) list.Add(new EditorBuildSettingsScene(Credits, true));
            EditorBuildSettings.scenes = list.ToArray();

            var menu = EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
            var ctl = Object.FindAnyObjectByType<Common.MenuController>();
            if (ctl == null) { Debug.LogError("[SceneSetup] Menu シーンに MenuController がありません"); return; }
            if (ctl.creditButton == null)
            {
                var safe = ctl.quitButton != null ? ctl.quitButton.transform.parent : Object.FindAnyObjectByType<Canvas>().transform;
                Common.MenuController.AddCreditButton(ctl, safe);
                EditorUtility.SetDirty(ctl);
                EditorSceneManager.MarkSceneDirty(menu);
                EditorSceneManager.SaveScene(menu);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneSetup] credits added");
        }

        static void CreateCredits()
        {
            Create(Credits, () =>
            {
                Common.CreditsController.BuildLayout();
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(CreditsBgm);
                var bgm = new GameObject("BGM").AddComponent<AudioSource>();
                bgm.clip = clip; bgm.loop = true; bgm.playOnAwake = true;
                bgm.gameObject.AddComponent<AudioListener>();
                if (clip == null) Debug.LogWarning("[SceneSetup] BGM が見つかりません: " + CreditsBgm);
            });
        }

        /// <summary>スマホ向け: 横画面（左右どちら向きでも可）に固定。</summary>
        [MenuItem("SQLGame/スマホ設定を適用（横画面固定）")]
        public static void ApplyMobileSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.productName = "プログラミング学習ゲーム";
        }

        static void Create(string path, System.Action build)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.17f);
            build();
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
