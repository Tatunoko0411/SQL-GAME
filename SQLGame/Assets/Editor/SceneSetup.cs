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
        const string Menu = "Assets/Scenes/Menu.unity", Sql = "Assets/Scenes/Main.unity", Block = "Assets/Scenes/Scratch.unity";

        [MenuItem("SQLGame/レイアウトを作成（全シーン）")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAllNoPrompt();
            EditorSceneManager.OpenScene(Menu);
        }

        /// <summary>バッチモード用（-executeMethod SqlGame.EditorTools.SceneSetup.BuildAllNoPrompt）。</summary>
        public static void BuildAllNoPrompt()
        {
            AssetDatabase.Refresh();
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            Create(Menu, () => Common.MenuController.BuildLayout());
            Create(Sql, () => SqlController.BuildLayout());
            Create(Block, () => BlockGame.BlockController.BuildLayout());
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(Menu, true),
                new EditorBuildSettingsScene(Sql, true),
                new EditorBuildSettingsScene(Block, true),
            };
            ApplyMobileSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[SceneSetup] 3 scenes built");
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
