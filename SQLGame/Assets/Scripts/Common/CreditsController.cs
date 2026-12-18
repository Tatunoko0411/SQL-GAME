using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Common
{
    /// <summary>
    /// クレジット（スタッフロール）画面。下から上へ文字が流れ、終わるとメニューに戻る。
    /// 内容はインスペクターの「Credits Text」を書き換えるだけで変更できる。
    ///   「## 文字」… 大きい見出し（ゲームタイトルなど）
    ///   「# 文字」 … 役職などの見出し
    ///   空行       … すき間
    ///   それ以外   … 名前などの通常の行
    /// 画面を押している間は早送り。
    /// </summary>
    public class CreditsController : MonoBehaviour
    {
        [TextArea(10, 40)]
        public string creditsText =
@"## ブロプロ
～山菜ソースのガレット、春風とともに～



# 企画
（名前）

# プログラム
（名前）
（名前）

# グラフィック
（名前）

# サウンド
（名前）

# BGM
（配布元・作曲者）

# フォント
Chalk-S-JP

# スペシャルサンクス
（名前）



## Thank you for playing!";

        [Tooltip("流れる速さ（1 秒あたりのピクセル）")] public float speed = 70f;
        [Tooltip("画面を押している間の倍率")] public float fastForward = 5f;
        [Tooltip("流れ終わってからメニューに戻るまでの秒数")] public float endWait = 2.5f;

        public RectTransform viewport, content;
        public Button backButton;

        bool held, leaving;
        float endY;

        void Start()
        {
            backButton.onClick.AddListener(Back);
            Build();
        }

        void Build()
        {
            UiKit.Clear(content);
            foreach (var raw in creditsText.Replace("\r", "").Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0) UiKit.Node("Space", content).Size(h: 28);
                else if (line.StartsWith("##")) Line(line.Substring(2).Trim(), 52, UiKit.TitleColor, FontStyle.Bold, 16);
                else if (line.StartsWith("#")) Line(line.Substring(1).Trim(), 26, new Color(1f, 0.85f, 0.4f), FontStyle.Bold, 48);
                else Line(line, 34, UiKit.TextColor, FontStyle.Normal, 0);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            // 中身の上端を画面の下端に置いてスタート
            content.anchoredPosition = new Vector2(0, -viewport.rect.height);
            endY = content.rect.height;
        }

        void Line(string text, int size, Color color, FontStyle style, float spaceAbove)
        {
            if (spaceAbove > 0) UiKit.Node("Space", content).Size(h: spaceAbove);
            var t = UiKit.Label(content, "Line", text, size, color, TextAnchor.MiddleCenter, style);
            t.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        void Update()
        {
            if (leaving) return;
            var p = content.anchoredPosition;
            p.y += speed * (held ? fastForward : 1f) * Time.deltaTime;
            content.anchoredPosition = p;
            if (p.y >= endY) StartCoroutine(BackAfter(endWait));
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        IEnumerator BackAfter(float sec)
        {
            leaving = true;
            yield return new WaitForSeconds(sec);
            Back();
        }

        void Back() => SceneManager.LoadScene(MenuController.MenuScene);

        public void SetHeld(bool on) => held = on;

        // ================= レイアウト生成（エディタメニューから呼ぶ） =================
        public static CreditsController BuildLayout()
        {
            var canvas = UiKit.CreateCanvas();
            var ctl = new GameObject("CreditsController").AddComponent<CreditsController>();

            // 流れる領域（押すと早送りになるよう、透明な画像でタッチを受ける）
            var vpImg = UiKit.Img(canvas, "Viewport", null, new Color(0, 0, 0, 0));
            ctl.viewport = ((RectTransform)vpImg.transform).Fill();
            vpImg.gameObject.AddComponent<RectMask2D>();
            var relay = vpImg.gameObject.AddComponent<CreditsPointerRelay>();
            relay.target = ctl;

            var content = UiKit.Node("Content", ctl.viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var v = content.VLayout(UiKit.Gap, 0);
            v.childAlignment = TextAnchor.UpperCenter;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ctl.content = content;

            ctl.backButton = UiKit.Button(canvas, "BackButton", "もどる");
            ((RectTransform)ctl.backButton.transform).Anchor(0, 1, 0, 1, UiKit.Margin, -(UiKit.HeaderTop + UiKit.BtnH), -(UiKit.Margin + UiKit.NavW), UiKit.HeaderTop);

            var hint = UiKit.Label(canvas, "Hint", "がめんを おしている あいだは はやおくり", 16, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight);
            ((RectTransform)hint.transform).Anchor(1, 0, 1, 0, -(UiKit.Margin + 780), UiKit.Margin, UiKit.Margin + 220, -(UiKit.Margin + UiKit.LabelH));
            return ctl;
        }
    }
}
