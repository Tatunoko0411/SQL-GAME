using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Common;
using MiniSql;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

namespace SqlGame
{
    /// <summary>
    /// SQL クエストの画面。レイアウトはヒエラルキー上の Canvas にあり（エディタメニューで生成）、
    /// ここでは問題・表・結果など中身の入れ替えだけを行う。
    /// </summary>
    public class SqlController : MonoBehaviour
    {
        [Header("ヘッダー")]
        public Button backButton;
        public TextMeshProUGUI progressText;
        public Button tabStage, tabBook, tabFree, settingsButton;

        [Header("左パネル")]
        public TextMeshProUGUI listTitle;
        public GameObject listScroll;
        public RectTransform listContent;
        public TextMeshProUGUI dbTitle;
        public Button dbResetButton;
        public RectTransform tableTabs;
        public TextMeshProUGUI columnsText;
        public RectTransform dbContent;

        [Header("ステージパネル")]
        public GameObject stagePanel;
        public TextMeshProUGUI stageTitle, stageDesc;
        public RectTransform codeBox;
        public Button runButton, hintButton, bookButton, answerButton, clearButton, prevButton, nextButton;
        public TextMeshProUGUI hintText, messageText, sqlText;

        [Header("教科書パネル")]
        public GameObject bookPanel;
        public RectTransform bookContent;

        [Header("フリーSQLパネル")]
        public GameObject freePanel;
        public TMP_InputField freeInput;
        public Button freeRunButton;
        public TextMeshProUGUI freeMessage;

        [Header("結果パネル")]
        public GameObject resultPanel;
        public TextMeshProUGUI resultTitle;
        public RectTransform resultContent;

        const float ListRowH = 68; // 一覧の行（長い名前は 2 行になる）

        enum Mode { Stage, Book, Free }
        Mode mode = Mode.Stage;
        int stageIndex, chapterIndex;
        Database viewDb, freeDb, bookDb;
        string viewTable = "customers";
        readonly List<(string text, string answer, TMP_InputField field)> parts = new List<(string, string, TMP_InputField)>();
        readonly HashSet<int> cleared = new HashSet<int>();

        void Start()
        {
            for (int i = 0; i < StageData.Stages.Count; i++)
                if (PlayerPrefs.GetInt("sqlgame_clear_" + i, 0) == 1) cleared.Add(i);
            freeDb = StageData.CreateDatabase();
            bookDb = StageData.CreateDatabase();

            backButton.onClick.AddListener(() => SceneManager.LoadScene(MenuController.MenuScene));
            if (settingsButton == null) settingsButton = SettingsPanel.AddHeaderButton(backButton.transform.parent);
            settingsButton.onClick.AddListener(SettingsPanel.Open);
            tabStage.onClick.AddListener(() => SetMode(Mode.Stage));
            tabBook.onClick.AddListener(() => OpenBook(chapterIndex));
            tabFree.onClick.AddListener(() => SetMode(Mode.Free));
            dbResetButton.onClick.AddListener(() => { freeDb = StageData.CreateDatabase(); FreeMsg("データベースを もとに もどしたよ", Color.white); RebuildDb(); });
            runButton.MarkDecide(); freeRunButton.MarkDecide();
            runButton.onClick.AddListener(RunStage);
            hintButton.onClick.AddListener(() => hintText.gameObject.SetActive(!hintText.gameObject.activeSelf));
            bookButton.onClick.AddListener(() => OpenBook(Textbook.ChapterForStage(stageIndex)));
            answerButton.onClick.AddListener(() =>
            {
                foreach (var p in parts) if (p.field != null) p.field.text = p.answer;
                Msg("こたえを いれたよ。「実行」を おして みてみよう。", new Color(0.8f, 0.8f, 1f));
            });
            clearButton.onClick.AddListener(() => LoadStage(stageIndex));
            prevButton.onClick.AddListener(() => LoadStage(stageIndex - 1));
            nextButton.onClick.AddListener(() => LoadStage(stageIndex + 1));
            freeRunButton.onClick.AddListener(RunFree);
            freeInput.text = "SELECT * FROM customers WHERE age < 30;";

            LoadStage(Mathf.Clamp(PlayerPrefs.GetInt("sqlgame_current", 0), 0, StageData.Stages.Count - 1));
        }

        void Update()
        {
            if (mode == Mode.Stage && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) RunStage();
        }

        // ---------------- モード ----------------
        void SetMode(Mode m)
        {
            mode = m;
            stagePanel.SetActive(m == Mode.Stage);
            bookPanel.SetActive(m == Mode.Book);
            freePanel.SetActive(m == Mode.Free);
            tabStage.SetSprite(m == Mode.Stage ? "btn_on" : "btn");
            tabBook.SetSprite(m == Mode.Book ? "btn_on" : "btn");
            tabFree.SetSprite(m == Mode.Free ? "btn_on" : "btn");
            listTitle.gameObject.SetActive(m != Mode.Free);
            listScroll.SetActive(m != Mode.Free);
            dbResetButton.gameObject.SetActive(m == Mode.Free);
            dbTitle.text = "データベース";
            if (m == Mode.Stage) LoadStage(stageIndex);
            ShowResult(null, null);
            RebuildList();
            RebuildDb();
        }

        Database CurrentDb => mode == Mode.Stage ? viewDb : mode == Mode.Book ? bookDb : freeDb;

        void RebuildList()
        {
            UiKit.Clear(listContent);
            progressText.text = $"クリア {cleared.Count} / {StageData.Stages.Count}";
            if (mode == Mode.Stage)
            {
                listTitle.text = "ステージの いちらん";
                for (int i = 0; i < StageData.Stages.Count; i++)
                {
                    int idx = i;
                    var b = UiKit.Button(listContent, "Stage" + (i + 1), StageData.Stages[i].Title + (cleared.Contains(i) ? "  クリア" : ""),
                                         i == stageIndex ? "btn_on" : "btn", 17, () => LoadStage(idx)).MarkDecide().Size(h: UiKit.BtnH);
                    var t = b.GetComponentInChildren<TextMeshProUGUI>(); t.alignment = TextAlignmentOptions.Left;
                    t.textWrappingMode = TextWrappingModes.Normal; b.Size(h: ListRowH);
                    if (cleared.Contains(i)) t.color = new Color(1f, 0.95f, 0.3f);
                }
            }
            else if (mode == Mode.Book)
            {
                listTitle.text = "もくじ";
                for (int i = 0; i < Textbook.Chapters.Count; i++)
                {
                    int idx = i;
                    var b = UiKit.Button(listContent, "Chapter" + i, Textbook.Chapters[i].Title, i == chapterIndex ? "btn_on" : "btn", 17, () => OpenBook(idx)).Size(h: UiKit.BtnH);
                    var t = b.GetComponentInChildren<TextMeshProUGUI>(); t.alignment = TextAlignmentOptions.Left;
                    t.textWrappingMode = TextWrappingModes.Normal; b.Size(h: ListRowH);
                }
            }
        }

        void RebuildDb()
        {
            var db = CurrentDb;
            if (!db.Tables.ContainsKey(viewTable)) viewTable = db.Order[0];
            UiKit.Clear(tableTabs);
            foreach (var n in db.Order)
            {
                string name = n;
                UiKit.Button(tableTabs, "Tab_" + n, n, n == viewTable ? "btn_on" : "btn", UiKit.MinFont, () => { viewTable = name; RebuildDb(); }).Size(-1, UiKit.SmallH + 4, 1).GetComponentInChildren<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.NoWrap;
            }
            var t = db.Get(viewTable);
            columnsText.text = "れつ: " + string.Join(", ", t.Columns);
            UiKit.Clear(dbContent);
            UiKit.Grid(dbContent, t.Columns, t.Rows, ResultSet.Format);
        }

        // ---------------- ステージ ----------------
        void LoadStage(int i)
        {
            stageIndex = i;
            PlayerPrefs.SetInt("sqlgame_current", i);
            var st = StageData.Stages[i];
            viewDb = StageData.CreateDatabase();
            viewTable = viewDb.Order.FirstOrDefault(t => st.Template.Contains(t)) ?? "customers";
            stageTitle.text = st.Title;
            stageDesc.text = st.Description;
            hintText.text = "ヒント：" + st.Hint;
            hintText.gameObject.SetActive(false);
            Msg("", Color.white);
            sqlText.text = "";
            prevButton.interactable = i > 0;
            nextButton.interactable = i < StageData.Stages.Count - 1;
            BuildCode(st.Template);
            ShowResult(null, null);
            if (mode == Mode.Stage) { RebuildList(); RebuildDb(); }
        }

        void BuildCode(string tpl)
        {
            UiKit.Clear(codeBox);
            parts.Clear();
            RectTransform line = NewLine();
            int pos = 0;
            while (pos < tpl.Length)
            {
                int s = tpl.IndexOf("[[", pos, StringComparison.Ordinal);
                string text = s < 0 ? tpl.Substring(pos) : tpl.Substring(pos, s - pos);
                var lines = text.Split('\n');
                for (int li = 0; li < lines.Length; li++)
                {
                    if (li > 0) line = NewLine();
                    if (lines[li].Length > 0)
                    {
                        var t = UiKit.Label(line, "Code", lines[li], 22, UiKit.CodeColor);
                        t.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }
                parts.Add((text, null, null));
                if (s < 0) break;
                int e = tpl.IndexOf("]]", s, StringComparison.Ordinal);
                string ans = tpl.Substring(s + 2, e - s - 2);
                var f = UiKit.Input(line, "Blank" + parts.Count(p => p.field != null), "", 22).Size(Mathf.Max(100, ans.Length * 22 + 50), UiKit.BtnH - 4);
                parts.Add((null, ans, f));
                pos = e + 2;
            }
        }

        RectTransform NewLine()
        {
            var l = UiKit.Node("Line", codeBox);
            l.HLayout(4);
            l.Size(h: UiKit.BtnH);
            return l;
        }

        string BuildSql(bool answer)
        {
            var sb = new StringBuilder();
            foreach (var p in parts) sb.Append(p.field == null ? p.text : answer ? p.answer : p.field.text.Trim());
            return sb.ToString();
        }

        void RunStage()
        {
            var st = StageData.Stages[stageIndex];
            if (parts.Any(p => p.field != null && string.IsNullOrWhiteSpace(p.field.text))) { Msg("まだ あいている ところが あるよ。", UiKit.Warn); return; }
            string sql = BuildSql(false);
            sqlText.text = "やった SQL：" + sql.Replace("\n", " ");
            try
            {
                var userDb = StageData.CreateDatabase();
                var userRes = SqlEngine.Execute(userDb, sql);
                var ansDb = StageData.CreateDatabase();
                var ansRes = SqlEngine.Execute(ansDb, BuildSql(true));
                bool ok;
                ResultSet shown;
                if (st.CheckQuery != null)
                {
                    var u = SqlEngine.Execute(userDb, st.CheckQuery);
                    var a = SqlEngine.Execute(ansDb, st.CheckQuery);
                    ok = u.SameData(a, false);
                    u.Message = userRes.Message + "。やった あとの " + st.CheckQuery.Split(' ').Last() + " ひょう";
                    shown = u;
                    viewDb = userDb;
                    viewTable = st.CheckQuery.Split(' ').Last();
                }
                else { ok = userRes.SameData(ansRes, ansRes.Ordered); shown = userRes; }
                ShowResult(shown, null);

                if (ok)
                {
                    cleared.Add(stageIndex);
                    PlayerPrefs.SetInt("sqlgame_clear_" + stageIndex, 1);
                    PlayerPrefs.Save();
                    Se.Correct();
                    Msg(stageIndex == StageData.Stages.Count - 1 ? "せいかい！ぜんぶの ステージを クリアしたよ。すごいね！" : "せいかい！つぎの ステージへ いこう。", UiKit.Good);
                    RebuildList();
                }
                else Msg("SQL は うごいたけど、ほしい けっかと ちがうよ。ひょうを よく みてみよう。", new Color(1f, 0.6f, 0.4f));
                RebuildDb();
            }
            catch (SqlException ex) { ShowResult(null, null); Msg("まちがい：" + ex.Message, UiKit.Bad); }
        }

        void Msg(string m, Color c) { messageText.text = m; messageText.color = c; messageText.gameObject.SetActive(!string.IsNullOrEmpty(m)); }
        void FreeMsg(string m, Color c) { freeMessage.text = m; freeMessage.color = c; }

        void ShowResult(ResultSet r, string error)
        {
            UiKit.Clear(resultContent);
            if (r == null && error == null) { resultPanel.SetActive(false); return; }
            resultPanel.SetActive(true);
            if (error != null) { resultTitle.text = error; resultTitle.color = UiKit.Bad; return; }
            resultTitle.text = "けっか：" + r.Message;
            resultTitle.color = UiKit.SectionColor;
            if (r.Columns.Count > 0) UiKit.Grid(resultContent, r.Columns, r.Rows, ResultSet.Format);
        }

        // ---------------- フリーSQL ----------------
        void RunFree()
        {
            try
            {
                var r = SqlEngine.Execute(freeDb, freeInput.text);
                FreeMsg(r.Message, UiKit.Info);
                ShowResult(r.Columns.Count > 0 ? r : null, null);
                RebuildDb();
            }
            catch (SqlException ex) { ShowResult(null, null); FreeMsg("まちがい：" + ex.Message, UiKit.Bad); }
        }

        // ---------------- 教科書 ----------------
        void OpenBook(int i)
        {
            chapterIndex = i;
            bookDb = StageData.CreateDatabase();
            if (mode != Mode.Book) SetMode(Mode.Book); else { ShowResult(null, null); RebuildList(); RebuildDb(); }
            RebuildBook();
        }

        void RebuildBook()
        {
            var ch = Textbook.Chapters[chapterIndex];
            var c = bookContent;
            UiKit.Clear(c);
            UiKit.Title(c, "Title", ch.Title, 24);
            UiKit.Label(c, "Body", ch.Body);
            UiKit.Section(c, "SyntaxTitle", "かきかた");
            var code = UiKit.Img(c, "Syntax", "code"); code.VLayout(0, 12);
            UiKit.Label(code.transform, "Text", ch.Syntax, 19, UiKit.CodeColor);

            if (ch.Examples.Count > 0)
            {
                UiKit.Section(c, "ExampleTitle", "れい（「ためす」を おすと うごくよ）");
                foreach (var (sql, note) in ch.Examples)
                {
                    var row = UiKit.Img(c, "Example", "code"); row.HLayout(UiKit.Gap, 12);
                    var col = UiKit.Node("Texts", row.transform); col.VLayout(2); col.Size(flexW: 1);
                    UiKit.Label(col, "Note", note, 17);
                    UiKit.Label(col, "Sql", sql, 19, UiKit.CodeColor);
                    string s = sql;
                    UiKit.Button(row.transform, "Try", "ためす", "btn_run", 18, () => RunExample(s)).Size(UiKit.BtnW, UiKit.BtnH);
                    UiKit.Button(row.transform, "Copy", "うつす", "btn", 18, () => { freeInput.text = s; SetMode(Mode.Free); FreeMsg("フリーSQL に うつしたよ。かきかえて やってみてね。", UiKit.Info); }).Size(UiKit.BtnW, UiKit.BtnH);
                }
            }
            UiKit.Section(c, "PointTitle", "ポイント");
            UiKit.Label(c, "Point", ch.Point, 18, new Color(1f, 0.85f, 0.5f));

            var stages = UiKit.Node("Challenges", c); stages.VLayout(UiKit.Gap); // 名前が長いので 1 こずつ たてに ならべる
            foreach (var si in ch.Stages)
            {
                int idx = si;
                UiKit.Button(stages, "Challenge", "もんだいに ちょうせん：" + StageData.Stages[si].Title, "btn", 16, () => { stageIndex = idx; SetMode(Mode.Stage); }).Size(h: UiKit.BtnH);
            }
            var nav = UiKit.Node("Nav", c); nav.HLayout(UiKit.Gap);
            var prev = UiKit.Button(nav, "PrevChapter", "まえの しょう", "btn", 18, () => OpenBook(chapterIndex - 1)).Size(220, UiKit.BtnH);
            UiKit.Spacer(nav);
            var next = UiKit.Button(nav, "NextChapter", "つぎの しょう", "btn", 18, () => OpenBook(chapterIndex + 1)).Size(220, UiKit.BtnH);
            prev.interactable = chapterIndex > 0;
            next.interactable = chapterIndex < Textbook.Chapters.Count - 1;
            c.parent.parent.GetComponent<ScrollRect>().verticalNormalizedPosition = 1;
        }

        void RunExample(string sql)
        {
            bookDb = StageData.CreateDatabase();
            try
            {
                var r = SqlEngine.Execute(bookDb, sql);
                if (r.Columns.Count == 0)
                {
                    var table = bookDb.Order.First(t => sql.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
                    var after = SqlEngine.Execute(bookDb, "SELECT * FROM " + table);
                    after.Message = r.Message + "。やった あとの " + table + " ひょう";
                    viewTable = table;
                    r = after;
                }
                ShowResult(r, null);
            }
            catch (SqlException ex) { ShowResult(null, "まちがい：" + ex.Message); }
            RebuildDb();
        }

        // ================= レイアウト生成（エディタメニューから呼ぶ） =================
        public static SqlController BuildLayout()
        {
            var canvas = UiKit.CreateCanvas();
            var ctl = new GameObject("SqlController").AddComponent<SqlController>();

            var header = UiKit.Header(canvas);
            ctl.backButton = UiKit.Button(header, "BackButton", "メニューへ").Size(UiKit.NavW, UiKit.BtnH);
            UiKit.ShrinkTitle(header, "Title", "SQL クエスト");
            ctl.progressText = UiKit.Label(header, "ProgressText", "クリア 0 / 20", 18, null, TextAnchor.MiddleRight).Size(UiKit.NavW);
            ctl.tabStage = UiKit.Button(header, "TabStage", "ステージ", "btn_on").Size(UiKit.NavW, UiKit.BtnH);
            ctl.tabBook = UiKit.Button(header, "TabBook", "きょうかしょ").Size(UiKit.NavW, UiKit.BtnH);
            ctl.tabFree = UiKit.Button(header, "TabFree", "フリーSQL").Size(UiKit.NavW, UiKit.BtnH);
            ctl.settingsButton = SettingsPanel.AddHeaderButton(header);

            // 左
            var left = UiKit.LeftColumn(canvas);
            ctl.listTitle = UiKit.Section(left, "ListTitle", "ステージの いちらん");
            var list = UiKit.Scroll(left, "ListScroll", "panel", false);
            list.parent.parent.Size(h: 2 * (ListRowH + UiKit.Gap) + 28, flexH: 0);
            ctl.listScroll = list.parent.parent.gameObject;
            ctl.listContent = list;
            var dbHead = UiKit.Node("DbHeader", left); dbHead.HLayout(UiKit.Gap); dbHead.Size(h: UiKit.SmallH);
            ctl.dbTitle = UiKit.Section(dbHead, "DbTitle", "データベース");
            UiKit.Spacer(dbHead);
            ctl.dbResetButton = UiKit.Button(dbHead, "DbResetButton", "リセット", "btn", 16).Size(UiKit.BtnW, UiKit.SmallH);
            ctl.tableTabs = UiKit.Node("TableTabs", left); ctl.tableTabs.HLayout(UiKit.Gap); ctl.tableTabs.Size(h: UiKit.SmallH + 4);
            ctl.columnsText = UiKit.Label(left, "ColumnsText", "列:", 16).Size(h: UiKit.LabelH);
            ctl.dbContent = UiKit.Scroll(left, "DbScroll");
            ctl.dbContent.parent.parent.Size(flexH: 1).GetComponent<LayoutElement>().minHeight = 90;

            // 右
            var right = UiKit.Node("RightPanel", canvas).Anchor(0, 0, 1, 1, UiKit.Margin + UiKit.SideW + UiKit.Gap * 2, UiKit.Margin, UiKit.Margin, UiKit.ContentTop);
            right.VLayout(UiKit.Gap * 2);

            var sp = UiKit.Img(right, "StagePanel", "panel"); sp.VLayout(UiKit.Gap, UiKit.Pad);
            ctl.stagePanel = sp.gameObject;
            ctl.stageTitle = UiKit.Title(sp.transform, "StageTitle", "ステージの なまえ", 24).Size(h: 40);
            ctl.stageDesc = UiKit.Label(sp.transform, "StageDesc", "説明");
            var code = UiKit.Img(sp.transform, "CodeBox", "code"); code.VLayout(UiKit.Gap / 2, 12);
            ctl.codeBox = (RectTransform)code.transform;
            var btns = UiKit.Node("Buttons", sp.transform); btns.HLayout(UiKit.Gap); btns.Size(h: UiKit.BtnH);
            ctl.runButton = UiKit.Button(btns, "RunButton", "やってみる", "btn_run").Size(140, UiKit.BtnH);
            ctl.hintButton = UiKit.Button(btns, "HintButton", "ヒント").Size(100, UiKit.BtnH);
            ctl.bookButton = UiKit.Button(btns, "BookButton", "きょうかしょ").Size(170, UiKit.BtnH);
            ctl.answerButton = UiKit.Button(btns, "AnswerButton", "こたえを みる").Size(190, UiKit.BtnH);
            ctl.clearButton = UiKit.Button(btns, "ClearButton", "やりなおす").Size(140, UiKit.BtnH);
            UiKit.Spacer(btns);
            ctl.prevButton = UiKit.Button(btns, "PrevButton", "まえへ").Size(90, UiKit.BtnH);
            ctl.nextButton = UiKit.Button(btns, "NextButton", "つぎへ").Size(90, UiKit.BtnH);
            ctl.hintText = UiKit.Label(sp.transform, "HintText", "ヒント", 18, new Color(1f, 0.85f, 0.5f));
            ctl.messageText = UiKit.Label(sp.transform, "MessageText", "メッセージ", 20, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            ctl.sqlText = UiKit.Label(sp.transform, "SqlText", "", 16);

            var book = UiKit.Scroll(right, "BookPanel", "panel", false);
            book.parent.parent.Size(flexH: 2);
            book.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(8, 8, 8, 8);
            book.GetComponent<VerticalLayoutGroup>().spacing = 8;
            ctl.bookPanel = book.parent.parent.gameObject;
            ctl.bookContent = book;
            ctl.bookPanel.SetActive(false);

            var fp = UiKit.Img(right, "FreePanel", "panel"); fp.VLayout(UiKit.Gap, UiKit.Pad);
            ctl.freePanel = fp.gameObject;
            UiKit.Title(fp.transform, "Title", "フリーSQL モード", 24);
            UiKit.Label(fp.transform, "Desc", "すきな SQL を かいて やってみよう。つかえる ことば: SELECT / INSERT / UPDATE / DELETE, WHERE, JOIN, LEFT JOIN, GROUP BY, HAVING, ORDER BY, LIMIT, DISTINCT, LIKE, IN, BETWEEN, COUNT/SUM/AVG/MIN/MAX", 16);
            ctl.freeInput = UiKit.Input(fp.transform, "FreeInput", "", 20, true).Size(h: 140);
            var frow = UiKit.Node("Buttons", fp.transform); frow.HLayout(UiKit.Gap); frow.Size(h: UiKit.BtnH);
            ctl.freeRunButton = UiKit.Button(frow, "FreeRunButton", "やってみる", "btn_run").Size(UiKit.BtnW, UiKit.BtnH);
            ctl.freeMessage = UiKit.Label(fp.transform, "FreeMessage", "", 20, UiKit.Info, TextAnchor.MiddleLeft, FontStyle.Bold);
            ctl.freePanel.SetActive(false);

            var rp = UiKit.Node("ResultPanel", right); rp.VLayout(UiKit.Gap); rp.Size(flexH: 1);
            ctl.resultPanel = rp.gameObject;
            ctl.resultTitle = UiKit.Section(rp, "ResultTitle", "けっか");
            ctl.resultContent = UiKit.Scroll(rp, "ResultScroll");
            ctl.resultContent.parent.parent.Size(flexH: 1);
            return ctl;
        }
    }
}
