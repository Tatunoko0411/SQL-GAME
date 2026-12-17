using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

namespace Common
{
    /// <summary>メニュー画面。レイアウトはヒエラルキーの Canvas 上にある。</summary>
    public class MenuController : MonoBehaviour
    {
        public const string MenuScene = "Menu", SqlScene = "Main", BlockScene = "Scratch", CreditScene = "Credits";

        public Button blockStart, sqlStart, quitButton, creditButton, settingsButton;
        public TextMeshProUGUI blockProgress, sqlProgress;

        void Start()
        {
            int sql = 0, block = 0;
            for (int i = 0; i < 100; i++)
            {
                sql += PlayerPrefs.GetInt("sqlgame_clear_" + i, 0);
                block += PlayerPrefs.GetInt("block_clear_" + i, 0) > 0 ? 1 : 0;
            }
            sqlProgress.text = $"クリア {sql} / {SqlGame.StageData.Stages.Count}";
            blockProgress.text = $"クリア {block} / {BlockGame.BlockLevels.Levels.Count}";
            blockStart.MarkDecide(); sqlStart.MarkDecide();
            if (creditButton != null) creditButton.MarkDecide();
            blockStart.onClick.AddListener(() => SceneManager.LoadScene(BlockScene));
            sqlStart.onClick.AddListener(() => SceneManager.LoadScene(SqlScene));
            if (creditButton != null) creditButton.onClick.AddListener(() => SceneManager.LoadScene(CreditScene));
            if (settingsButton == null) settingsButton = SettingsPanel.AddMenuButton(quitButton.transform.parent);
            settingsButton.onClick.AddListener(SettingsPanel.Open);
            if (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.WebGLPlayer) quitButton.gameObject.SetActive(false);
            quitButton.onClick.AddListener(() =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
        }

        // ================= レイアウト生成（エディタメニューから呼ぶ） =================
        public static MenuController BuildLayout()
        {
            var canvas = UiKit.CreateCanvas();
            var ctl = new GameObject("MenuController").AddComponent<MenuController>();

            var title = UiKit.Label(canvas, "Title", "プログラミングを あそんで まなぼう", 46, UiKit.TitleColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            ((RectTransform)title.transform).Anchor(0, 1, 1, 1, 0, -96, 0, 22);
            title.enableAutoSizing = true; title.fontSizeMin = 24; title.fontSizeMax = 46;
            var sub = UiKit.Label(canvas, "Subtitle", "あそびたい ほうを えらんでね", 22, UiKit.TextColor, TextAnchor.MiddleCenter);
            ((RectTransform)sub.transform).Anchor(0, 1, 1, 1, 0, -130, 0, 96);

            // カードの領域は画面の高さに合わせて伸び縮みする（スマホの横画面でも重ならない）
            var cards = UiKit.Node("Cards", canvas).Anchor(0, 0, 1, 1, 20, 72, 20, 140);
            var h = cards.HLayout(60); h.childAlignment = TextAnchor.MiddleCenter;
            h.childForceExpandHeight = false;

            Card(cards, "BlockCard", "icon_blocks", "ブロックで プログラミング", "はじめは こっち",
                 "ブロックを ならべて\nロボットを うごかそう。\n\nじゅんばん・くりかえし・もしも など\nプログラムの かんがえかたが わかるよ。",
                 out ctl.blockProgress, out ctl.blockStart);
            Card(cards, "SqlCard", "icon_sql", "SQL クエスト", "きょうかしょ つき",
                 "SQL の あなうめ もんだいを といて、\nデータベースを うごかそう。\n\nデータを だす・かぞえる・つなぐ など\nデータベースの つかいかたが わかるよ。",
                 out ctl.sqlProgress, out ctl.sqlStart);

            ctl.quitButton = UiKit.Button(canvas, "QuitButton", "おわる"); // iOS では実行時に非表示
            ((RectTransform)ctl.quitButton.transform).Anchor(1, 0, 1, 0, -(UiKit.Margin + UiKit.NavW), UiKit.Margin, UiKit.Margin, -(UiKit.Margin + UiKit.BtnH));
            AddCreditButton(ctl, canvas);
            ctl.settingsButton = SettingsPanel.AddMenuButton(canvas);
            return ctl;
        }

        /// <summary>左下にクレジットボタンを置く（既存のメニューシーンへの追加にも使う）。</summary>
        public static Button AddCreditButton(MenuController ctl, Transform safeArea)
        {
            ctl.creditButton = UiKit.Button(safeArea, "CreditButton", "クレジット");
            ((RectTransform)ctl.creditButton.transform).Anchor(0, 0, 0, 0, UiKit.Margin, UiKit.Margin, -(UiKit.Margin + UiKit.NavW), -(UiKit.Margin + UiKit.BtnH));
            return ctl.creditButton;
        }

        static void Card(Transform parent, string name, string icon, string title, string tag, string desc, out TextMeshProUGUI progress, out Button start)
        {
            var card = UiKit.Img(parent, name, "panel").Size(440, -1);
            var cle = card.GetComponent<LayoutElement>(); cle.preferredHeight = 400; cle.flexibleHeight = 0; cle.minHeight = 300;
            card.VLayout(4, 18);
            var top = UiKit.Node("Top", card.transform); top.HLayout(); top.Size(h: 26);
            UiKit.Label(top, "Tag", tag, 17, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Spacer(top);
            progress = UiKit.Section(top, "Progress", "クリア 0 / 0");
            var ic = UiKit.Img(card.transform, "Icon", icon).Size(-1, -1, -1, 1);
            var ile = ic.GetComponent<LayoutElement>(); ile.minHeight = 40; ile.preferredHeight = 110; ile.flexibleHeight = 0;
            ic.preserveAspect = true;
            UiKit.Label(card.transform, "Title", title, 30, UiKit.TitleColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Label(card.transform, "Description", desc, 16, UiKit.TextColor, TextAnchor.UpperCenter);
            UiKit.Node("Space", card.transform).Size(flexH: 1);
            start = UiKit.Button(card.transform, "StartButton", "はじめる", "btn_run", 22).Size(h: UiKit.BtnH + 8);
        }
    }
}
