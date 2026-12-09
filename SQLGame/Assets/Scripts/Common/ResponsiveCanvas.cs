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
        [Tooltip("スマホでこの幅まで詰めてよい（小さいほど UI が大きくなる）")]
        public float phoneMinWidth = 1340;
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

        void Apply()
        {
            lastSize = new Vector2Int(Screen.width, Screen.height);
            lastSafe = Screen.safeArea;
            if (scaler == null) return;

            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float designAspect = designSize.x / designSize.y;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            if (aspect >= designAspect)
            {
                // 横長: 高さ基準。スマホは横幅に余裕があるぶん UI を大きくする
                float h = designSize.y;
                if (IsPhone || (Application.isEditor && SimulatingPhone)) h = Mathf.Clamp(phoneMinWidth / aspect, 600, designSize.y);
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
                safeArea.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
                safeArea.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
                safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            }
        }
    }
}
