using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Common
{
    /// <summary>
    /// uGUI のオブジェクトを作るヘルパー。エディタのレイアウト生成と、実行時の動的な行（表・ブロック等）の両方で使う。
    /// </summary>
    public static class UiKit
    {
        // ---- 共通の寸法（全画面でこの値にそろえる） ----
        public const float Margin = 16;   // 画面の端との間隔
        public const float Gap = 8;       // 要素どうしの間隔
        public const int Pad = 16;        // パネル内側の余白
        public const float BtnH = 52;     // ボタン・入力欄・一覧の行の高さ
        public const float BtnW = 160;    // 通常ボタンの幅
        public const float NavW = 170;    // ヘッダーのボタンの幅
        public const float SmallH = 40;   // 小さいボタンの高さ
        public const float SmallW = 80;   // 小さいボタンの幅
        public const float LabelH = 36;   // 見出しの高さ
        public const float SideW = 400;   // 左パネルの幅
        public const int MinFont = 25;    // これより小さい文字は作らない（スマホで読めるように）
        public const float HeaderTop = 12;
        public const float ContentTop = HeaderTop + BtnH + 12; // パネルの上端

        /// <summary>全画面共通のヘッダー行。</summary>
        public static RectTransform Header(Transform canvas)
        {
            var h = Node("Header", canvas).Anchor(0, 1, 1, 1, Margin, -(HeaderTop + BtnH), Margin, HeaderTop);
            h.HLayout(Gap);
            return h;
        }

        /// <summary>左パネル（幅 SideW）。</summary>
        public static RectTransform LeftColumn(Transform canvas)
        {
            var l = Node("LeftPanel", canvas).Anchor(0, 0, 0, 1, Margin, Margin, -(Margin + SideW), ContentTop);
            l.VLayout(Gap);
            return l;
        }

        public static readonly Color TextColor = new Color(0.92f, 0.95f, 1f);
        public static readonly Color TitleColor = new Color(0.55f, 0.88f, 1f);
        public static readonly Color SectionColor = new Color(0.6f, 0.8f, 1f);
        public static readonly Color CodeColor = new Color(1f, 0.88f, 0.55f);
        public static readonly Color Good = new Color(0.45f, 1f, 0.55f), Bad = new Color(1f, 0.5f, 0.45f), Warn = new Color(1f, 0.8f, 0.3f), Info = new Color(0.65f, 0.9f, 1f);

        static TMP_FontAsset font;
        /// <summary>TextMeshPro のフォント。Chalk-S-JP（足りない文字は OS の日本語フォントで補う）。</summary>
        public static TMP_FontAsset Font
        {
            get
            {
                if (font != null) return font;
                font = Resources.Load<TMP_FontAsset>("Fonts/Chalk-S-JP SDF");
                if (font == null) font = TMP_Settings.defaultFontAsset;
                JapaneseFont.EnsureFallback(font);
                return font;
            }
        }

        public static TextAlignmentOptions Align(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                default: return TextAlignmentOptions.BottomRight;
            }
        }

        static FontStyles Style(FontStyle s) => s switch
        {
            FontStyle.Bold => FontStyles.Bold,
            FontStyle.Italic => FontStyles.Italic,
            FontStyle.BoldAndItalic => FontStyles.Bold | FontStyles.Italic,
            _ => FontStyles.Normal,
        };

        public static Sprite S(string name) => Resources.Load<Sprite>("Art/" + name);

        // ---------- 基本 ----------
        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Anchor(this RectTransform rt, float xMin, float yMin, float xMax, float yMax, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = new Vector2(xMin, yMin); rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static RectTransform Fill(this RectTransform rt, float pad = 0) => rt.Anchor(0, 0, 1, 1, pad, pad, pad, pad);

        public static Image Img(Transform parent, string name, string sprite, Color? color = null)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            if (sprite != null) img.sprite = S(sprite);
            img.type = img.sprite != null && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color ?? Color.white;
            return img;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, int size = 18, Color? color = null,
                                 TextAnchor align = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font; t.text = text; t.fontSize = Mathf.Max(size, MinFont); t.color = color ?? TextColor;
            t.alignment = Align(align); t.fontStyle = Style(style);
            t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static TextMeshProUGUI Title(Transform parent, string name, string text, int size = 26) => Label(parent, name, text, size, TitleColor, TextAnchor.MiddleLeft, FontStyle.Bold);
        /// <summary>横幅が足りないときに文字を自動で縮めるタイトル（ヘッダー用）。</summary>
        public static TextMeshProUGUI ShrinkTitle(Transform parent, string name, string text)
        {
            var t = Title(parent, name, text);
            t.enableAutoSizing = true; t.fontSizeMin = MinFont; t.fontSizeMax = 30;
            t.overflowMode = TextOverflowModes.Truncate;
            t.Size(-1, BtnH, 1);
            t.GetComponent<LayoutElement>().minWidth = 0;
            return t;
        }

        public static TextMeshProUGUI Section(Transform parent, string name, string text) => Label(parent, name, text, 18, SectionColor, TextAnchor.MiddleLeft, FontStyle.Bold).Size(h: LabelH);

        public static Button Button(Transform parent, string name, string label, string sprite = "btn", int size = 18, UnityAction onClick = null)
        {
            var img = Img(parent, name, sprite);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (sprite == "btn")
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { highlightedSprite = S("btn_hover"), pressedSprite = S("btn_active"), selectedSprite = S("btn"), disabledSprite = S("btn") };
            }
            var cb = b.colors; cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f); b.colors = cb;
            var t = Label(img.transform, "Text", label, size, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            ((RectTransform)t.transform).Fill(4);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            if (onClick != null) b.onClick.AddListener(onClick);
            Se.Attach(b);
            return b;
        }

        public static void SetLabel(this Button b, string text) => b.GetComponentInChildren<TextMeshProUGUI>().text = text;
        public static void SetSprite(this Button b, string sprite) { var i = (Image)b.targetGraphic; i.sprite = S(sprite); }

        public static TMP_InputField Input(Transform parent, string name, string text = "", int size = 22, bool multiline = false)
        {
            var img = Img(parent, name, "field");
            var area = Node("Text Area", img.transform).Fill(8);
            area.gameObject.AddComponent<RectMask2D>();
            var f = img.gameObject.AddComponent<TMP_InputField>();
            var ss = f.spriteState; f.transition = Selectable.Transition.SpriteSwap;
            f.spriteState = new SpriteState { highlightedSprite = S("field_focus"), pressedSprite = S("field_focus"), selectedSprite = S("field_focus") };
            var t = Label(area, "Text", "", size, new Color(0.5f, 1f, 0.65f), multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleCenter, FontStyle.Bold);
            t.richText = false;
            if (!multiline) t.textWrappingMode = TextWrappingModes.NoWrap;
            ((RectTransform)t.transform).Fill();
            f.textViewport = area;
            f.textComponent = t;
            f.fontAsset = Font;
            f.pointSize = Mathf.Max(size, MinFont);
            f.richText = false;
            f.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            f.caretColor = Color.white;
            f.customCaretColor = true;
            f.text = text;
            return f;
        }

        // ---------- レイアウト ----------
        public static VerticalLayoutGroup VLayout(this Component c, float spacing = 6, int pad = 0, bool expandW = true)
        {
            var g = c.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing; g.padding = new RectOffset(pad, pad, pad, pad);
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = expandW; g.childForceExpandHeight = false;
            return g;
        }

        public static HorizontalLayoutGroup HLayout(this Component c, float spacing = 6, int pad = 0)
        {
            var g = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing; g.padding = new RectOffset(pad, pad, pad, pad);
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = false; g.childForceExpandHeight = false;
            g.childAlignment = TextAnchor.MiddleLeft;
            return g;
        }

        public static T Size<T>(this T c, float w = -1, float h = -1, float flexW = -1, float flexH = -1) where T : Component
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0) { le.minWidth = w; le.preferredWidth = w; }
            if (h >= 0) { le.minHeight = h; le.preferredHeight = h; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return c;
        }

        public static RectTransform Spacer(Transform parent) => Node("Spacer", parent).Size(flexW: 1);

        /// <summary>パネル画像つきの縦スクロール。戻り値は中身を入れる Content。</summary>
        public static RectTransform Scroll(Transform parent, string name, string sprite = "panel", bool horizontal = true)
        {
            var bg = Img(parent, name, sprite);
            var sr = bg.gameObject.AddComponent<ScrollRect>();
            var vp = Node("Viewport", bg.transform).Fill(12);
            vp.gameObject.AddComponent<RectMask2D>();
            var content = Node("Content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var v = content.VLayout(Gap, 4);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            if (horizontal)
            {
                content.anchorMax = new Vector2(0, 1);
                fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                v.childForceExpandWidth = false;
            }
            sr.viewport = vp; sr.content = content;
            sr.horizontal = horizontal; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30;
            return content;
        }

        public static Slider Slider(Transform parent, string name, float min, float max, float value)
        {
            var root = Node(name, parent);
            var bg = Img(root, "Background", "cell"); ((RectTransform)bg.transform).Anchor(0, 0.35f, 1, 0.65f);
            var fillArea = Node("Fill Area", root).Anchor(0, 0.35f, 1, 0.65f, 6, 0, 6, 0);
            var fill = Img(fillArea, "Fill", "btn_on"); ((RectTransform)fill.transform).Fill();
            var handleArea = Node("Handle Slide Area", root).Anchor(0, 0, 1, 1, 10, 0, 10, 0);
            var handle = Img(handleArea, "Handle", "btn"); ((RectTransform)handle.transform).sizeDelta = new Vector2(22, 0);
            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = (RectTransform)fill.transform; s.handleRect = (RectTransform)handle.transform; s.targetGraphic = handle;
            s.minValue = min; s.maxValue = max; s.value = value;
            return s;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c);
                c.transform.SetParent(null);
            }
        }

        /// <summary>Canvas・背景・EventSystem を作る。</summary>
        public static RectTransform CreateCanvas(string name = "Canvas")
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1460, 820);
            sc.matchWidthOrHeight = 1f;
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var bg = Img(go.transform, "Background", "bg");
            bg.preserveAspect = false; bg.raycastTarget = false;
            ((RectTransform)bg.transform).Fill();
            bg.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            bg.GetComponent<AspectRatioFitter>().aspectRatio = 16f / 9f;
            // ノッチを避ける領域。画面の中身はすべてこの下に作る
            var safe = Node("SafeArea", go.transform).Fill();
            go.AddComponent<ResponsiveCanvas>().safeArea = safe;
            return safe;
        }

        /// <summary>表（列名 + 行）を作る。列幅は文字の幅から自動計算。</summary>
        public static void Grid(Transform parent, System.Collections.Generic.IList<string> cols, System.Collections.Generic.IList<object[]> rows, System.Func<object, string> fmt)
        {
            var widths = new float[cols.Count];
            var texts = new System.Collections.Generic.List<(TextMeshProUGUI t, int c)>();
            Row(parent, "Header", cols.Count, c => cols[c], "head", texts);
            for (int r = 0; r < rows.Count; r++) { var row = rows[r]; Row(parent, "Row" + r, cols.Count, c => fmt(row[c]), "cell", texts); }
            foreach (var (t, c) in texts) widths[c] = Mathf.Max(widths[c], t.preferredWidth + 24, 64);
            foreach (var (t, c) in texts) t.transform.parent.Size(widths[c], 44);
            if (rows.Count == 0) Label(parent, "Empty", "（0 ぎょう）", 16).Size(h: LabelH);
        }

        static void Row(Transform parent, string name, int n, System.Func<int, string> text, string sprite, System.Collections.Generic.List<(TextMeshProUGUI, int)> texts)
        {
            var row = Node(name, parent);
            row.HLayout(2);
            for (int c = 0; c < n; c++)
            {
                var cell = Img(row, "Cell", sprite);
                var t = Label(cell.transform, "Text", text(c), MinFont, Color.white, TextAnchor.MiddleLeft, sprite == "head" ? FontStyle.Bold : FontStyle.Normal);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                ((RectTransform)t.transform).Fill(8);
                texts.Add((t, c));
            }
        }
    }
}
