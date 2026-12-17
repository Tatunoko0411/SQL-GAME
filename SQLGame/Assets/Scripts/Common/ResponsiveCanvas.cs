using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Common
{
    /// <summary>
    /// スマホ・タブレット対応。Canvas に付けて使う。
    /// ・画面の縦横比に合わせて CanvasScaler を調整（横長スマホでは UI を大きく、4:3 タブレットでは横幅に合わせる）
    /// ・ノッチ／パンチホールを避けるため、子の SafeArea を Screen.safeArea に合わせる
    /// ・タッチ操作向けにドラッグ判定のしきい値を DPI に合わせる
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class ResponsiveCanvas : MonoBehaviour
    {
        [Tooltip("デザインの基準サイズ")]
        public Vector2 designSize = new Vector2(1460, 820);
        // 横長スマホ（19.5:9 など）で UI を大きくしすぎない。シーンに保存された古い値に左右されないよう定数にしている。
        // 19.5:9 だと高さ約 720 になる。これより低くすると縦に収まらない画面が出る。
        const float PhoneMinWidth = 1560;
        const float PhoneMinHeight = 720;
        [Tooltip("ノッチ等を避ける領域。中身はすべてこの下に置く")]
        public RectTransform safeArea;

        CanvasScaler scaler;
        Vector2Int lastSize;
        Rect lastSafe;

        void OnEnable()
        {
            scaler = GetComponent<CanvasScaler>();
            lastSize = default;
            Apply();
            if (Application.isPlaying)
            {
                if (Application.isMobilePlatform) Application.targetFrameRate = 60;
                var es = EventSystem.current;
                if (es != null && Screen.dpi > 0) es.pixelDragThreshold = Mathf.Max(5, Mathf.RoundToInt(Screen.dpi * 0.06f));
            }
        }

        void Update()
        {
            if (Screen.width != lastSize.x || Screen.height != lastSize.y || Screen.safeArea != lastSafe) Apply();
        }

        public static bool IsPhone
        {
            get
            {
                if (!Application.isMobilePlatform) return false;
                if (Screen.dpi <= 0) return true;
                float inches = Mathf.Sqrt(Screen.width * Screen.width + Screen.height * Screen.height) / Screen.dpi;
                return inches < 7.5f;
            }
        }

        /// <summary>エディタの Game ビューで横長（2:1 以上）にしたらスマホとして試せるようにする。</summary>
        static bool SimulatingPhone => (float)Screen.width / Screen.height >= 2f;

        /// <summary>
        /// 背景は 16:9 の画像。縦横比を保って埋めると横長画面で上下の枠が切れるので、
        /// 画面いっぱいに引き伸ばして四辺の枠が必ず見えるようにする（シーンの作り直しは不要）。
        /// </summary>
        void FitBackground()
        {
            var bg = transform.Find("Background") as RectTransform;
            if (bg == null) return;
            var fitter = bg.GetComponent<AspectRatioFitter>();
            if (fitter != null) { fitter.enabled = false; }
            bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one;
            bg.offsetMin = bg.offsetMax = Vector2.zero;
        }

        void Apply()
        {
            lastSize = new Vector2Int(Screen.width, Screen.height);
            lastSafe = Screen.safeArea;
            if (scaler == null) return;
            FitBackground();

            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float designAspect = designSize.x / designSize.y;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            if (aspect >= designAspect)
            {
                // 横長: 高さ基準。スマホは横幅に余裕があるぶん UI を大きくする
                float h = designSize.y;
                if (IsPhone || (Application.isEditor && SimulatingPhone)) h = Mathf.Clamp(PhoneMinWidth / aspect, PhoneMinHeight, designSize.y);
                scaler.referenceResolution = new Vector2(designSize.x, h);
                scaler.matchWidthOrHeight = 1;
            }
            else
            {
                // 4:3 タブレットなど: 横幅基準（レイアウトが横にはみ出さない）
                scaler.referenceResolution = designSize;
                scaler.matchWidthOrHeight = 0;
            }

            if (safeArea != null)
            {
                var sa = Screen.safeArea;
                if (Screen.width <= 0 || Screen.height <= 0) return;
                // 背景の木枠（画面に対する割合）に中身がかからないよう、ノッチの避け領域に足して内側へ寄せる
                const float frameX = 0.012f, frameTop = 0.02f, frameBottom = 0.055f;
                float x0 = Mathf.Max(sa.xMin / Screen.width, frameX), x1 = Mathf.Min(sa.xMax / Screen.width, 1f - frameX);
                float y0 = Mathf.Max(sa.yMin / Screen.height, frameBottom), y1 = Mathf.Min(sa.yMax / Screen.height, 1f - frameTop);
                safeArea.anchorMin = new Vector2(x0, y0);
                safeArea.anchorMax = new Vector2(x1, y1);
                safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            }
        }
    }
}
