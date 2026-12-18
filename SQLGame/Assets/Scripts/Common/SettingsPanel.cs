using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Common
{
    /// <summary>
    /// 設定画面（全体音量・BGM・SE）。どのシーンでも、画面の上に重ねるオーバーレイとして実行時に作る。
    /// 開くボタンは各コントローラーの Start で用意する（シーンに無ければ AddMenuButton / AddHeaderButton で実行時に足す）。
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        static SettingsPanel current;

        public static void Open()
        {
            if (current != null) return;
            current = Build();
        }

        public void Close()
        {
            SoundSettings.Save();
            Destroy(gameObject);
        }

        void OnDestroy() { if (current == this) current = null; }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        // ================= 開くボタン =================

        /// <summary>メニュー画面の左下（クレジットボタンの右隣）に「設定」ボタンを置く。</summary>
        public static Button AddMenuButton(Transform safeArea)
        {
            var b = UiKit.Button(safeArea, "SettingsButton", "せってい");
            float x = UiKit.Margin + UiKit.NavW + UiKit.Gap;
            ((RectTransform)b.transform).Anchor(0, 0, 0, 0, x, UiKit.Margin, -(x + UiKit.BtnW), -(UiKit.Margin + UiKit.BtnH));
            return b;
        }

        /// <summary>ゲーム画面のヘッダーの右端に「設定」ボタンを置く。</summary>
        public static Button AddHeaderButton(Transform header)
        {
            return UiKit.Button(header, "SettingsButton", "せってい").Size(UiKit.BtnW, UiKit.BtnH);
        }

        // ================= 画面の生成 =================

        static SettingsPanel Build()
        {
            var go = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1460, 820);
            sc.matchWidthOrHeight = 1f;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var panel = go.AddComponent<SettingsPanel>();

            // 後ろの画面を暗くして、クリックを通さない
            var dim = UiKit.Img(go.transform, "Dim", null, new Color(0, 0, 0, 0.6f));
            ((RectTransform)dim.transform).Fill();

            var box = UiKit.Img(go.transform, "Window", "panel");
            var rt = (RectTransform)box.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(760, 480);
            box.VLayout(14, 28);

            UiKit.Label(box.transform, "Title", "せってい", 32, UiKit.TitleColor, TextAnchor.MiddleCenter, FontStyle.Bold).Size(h: 52);

            Row(box.transform, "Master", "ぜんぶの おと", SoundSettings.Master, v => SoundSettings.Master = v, false);
            Row(box.transform, "Bgm", "BGM", SoundSettings.Bgm, v => SoundSettings.Bgm = v, false);
            Row(box.transform, "Se", "こうかおん（SE）", SoundSettings.Se, v => SoundSettings.Se = v, true);

            UiKit.Node("Space", box.transform).Size(flexH: 1);
            var foot = UiKit.Node("Footer", box.transform); foot.HLayout(UiKit.Gap); foot.Size(h: UiKit.BtnH);
            foot.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            var close = UiKit.Button(foot, "CloseButton", "とじる", onClick: panel.Close).Size(UiKit.NavW, UiKit.BtnH);
            close.MarkDecide();

            return panel;
        }

        /// <summary>「名前　スライダー　100%」の 1 行。previewSe なら指を離したときに SE を試し鳴らしする。</summary>
        static void Row(Transform parent, string name, string label, float value, System.Action<float> set, bool previewSe)
        {
            var row = UiKit.Node(name + "Row", parent); row.HLayout(16); row.Size(h: UiKit.BtnH);
            UiKit.Label(row, "Label", label, 22, UiKit.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold).Size(280, UiKit.BtnH);
            var slider = UiKit.Slider(row, "Slider", 0, 1, value).Size(-1, UiKit.BtnH, 1);
            var pct = UiKit.Label(row, "Value", Percent(value), 22, Color.white, TextAnchor.MiddleRight).Size(100, UiKit.BtnH);
            slider.onValueChanged.AddListener(v => { set(v); pct.text = Percent(v); });
            if (previewSe) slider.gameObject.AddComponent<SePreview>();
        }

        static string Percent(float v) => Mathf.RoundToInt(v * 100) + "%";
    }

    /// <summary>SE のスライダーから指を離したときに、今の音量でクリック音を鳴らす。</summary>
    public class SePreview : MonoBehaviour, IPointerUpHandler
    {
        public void OnPointerUp(PointerEventData e) => Se.Click();
    }
}
