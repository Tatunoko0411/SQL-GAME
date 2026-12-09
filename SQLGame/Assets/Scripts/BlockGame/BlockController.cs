using System.Collections.Generic;
using System.Linq;
using Common;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

namespace BlockGame
{
    /// <summary>
    /// ブロックプログラミングの画面。レイアウトはヒエラルキーの Canvas 上にあり、
    /// ここではブロック・ステージ・ロボットの表示を更新する。
    /// </summary>
    public class BlockController : MonoBehaviour
    {
        static readonly Color CMotion = new Color(0.30f, 0.55f, 1f), CLoop = new Color(1f, 0.62f, 0.18f),
                              CIf = new Color(0.95f, 0.45f, 0.30f), CHat = new Color(1f, 0.82f, 0.25f), CNow = new Color(0.45f, 1f, 0.45f);


        [Header("ヘッダー")]
        public Button backButton, notesButton;
        public TextMeshProUGUI progressText;
        [Header("左パネル")]
        public RectTransform paletteContent;
        public RectTransform levelContent;
        [Header("プログラム")]
        public GameObject programPanel;
        public TextMeshProUGUI blockCountText;
        public Button clearAllButton;
        public RectTransform programContent;
        [Header("ステージ")]
        public GameObject stagePanel;
        public TextMeshProUGUI levelTitle, levelGoal, messageText, conceptText, hintText;
        public RectTransform gridArea;
        public Button startButton, stepButton, resetButton, nextLevelButton, hintButton;
        public Slider speedSlider;
        [Header("考え方ノート")]
        public GameObject notesPanel;
        public RectTransform notesList;
        public TextMeshProUGUI notesTitle, notesBody;
        public Button notesPrev, notesNext, notesClose;

        int levelIndex, noteIndex;
        List<Block> program = new List<Block>();
        List<Block> target;
        World world;
        Runner runner;
        IEnumerator<Block> exec;
        Block current;
        bool running;
        float timer;
        readonly Dictionary<int, int> stars = new Dictionary<int, int>();
        readonly Dictionary<Block, Image> blockImages = new Dictionary<Block, Image>();
        Image[,] cells;
        Image robotImg, goalImg;
        float cellSize;

        Level L => BlockLevels.Levels[levelIndex];

        void Start()
        {
            for (int i = 0; i < BlockLevels.Levels.Count; i++) stars[i] = PlayerPrefs.GetInt("block_clear_" + i, 0);
            backButton.onClick.AddListener(() => SceneManager.LoadScene(MenuController.MenuScene));
            notesButton.onClick.AddListener(() => ShowNotes(!notesPanel.activeSelf));
            notesClose.onClick.AddListener(() => ShowNotes(false));
            notesPrev.onClick.AddListener(() => { noteIndex--; RebuildNotes(); });
            notesNext.onClick.AddListener(() => { noteIndex++; RebuildNotes(); });
            clearAllButton.onClick.AddListener(() => { program.Clear(); target = program; RebuildProgram(); });
            startButton.onClick.AddListener(() => StartRun(true));
            stepButton.onClick.AddListener(() => { if (exec == null) StartRun(false); else Advance(); });
            resetButton.onClick.AddListener(() => { ResetWorld(); Msg("", Color.white); });
            nextLevelButton.onClick.AddListener(() => LoadLevel(levelIndex + 1));
            hintButton.onClick.AddListener(() => hintText.gameObject.SetActive(!hintText.gameObject.activeSelf));
            ShowNotes(false);
            LoadLevel(Mathf.Clamp(PlayerPrefs.GetInt("block_current", 0), 0, BlockLevels.Levels.Count - 1));
        }

        void Update()
        {
            if (!running) return;
            timer += Time.deltaTime;
            if (timer >= 1.05f - speedSlider.value) { timer = 0; Advance(); }
        }

        // ---------------- ステージ ----------------
        void LoadLevel(int i)
        {
            levelIndex = i;
            PlayerPrefs.SetInt("block_current", i);
            program = new List<Block>();
            target = program;
            levelTitle.text = L.Title;
            levelGoal.text = L.Goal;
            conceptText.text = L.Concept;
            hintText.text = "ヒント: " + L.Hint;
            hintText.gameObject.SetActive(false);
            Msg("", Color.white);
            BuildGrid();
            ResetWorld();
            RebuildPalette();
            RebuildLevels();
            RebuildProgram();
        }

        void ResetWorld()
        {
            world = new World(L);
            exec = null; running = false;
            SetCurrent(null);
            RefreshWorld();
            RefreshButtons();
        }

        void BuildGrid()
        {
            UiKit.Clear(gridArea);
            var w = new World(L);
            ComputeCellSize(w);
            float ox = -cellSize * w.W / 2, oy = cellSize * w.H / 2;
            cells = new Image[w.W, w.H];
            for (int y = 0; y < w.H; y++)
                for (int x = 0; x < w.W; x++)
                {
                    var img = UiKit.Img(gridArea, $"Cell_{x}_{y}", w.IsWall(x, y) ? "wall" : "floor");
                    Place(img, x, y, 0, ox, oy);
                    cells[x, y] = img;
                }
            goalImg = UiKit.Img(gridArea, "Goal", "goal");
            Place(goalImg, w.GX, w.GY, cellSize * 0.08f, ox, oy);
            robotImg = UiKit.Img(gridArea, "Robot", "robot_1");
        }

        Vector2 lastGridSize;

        void ComputeCellSize(World w)
        {
            var r = gridArea.rect.size;
            if (r.x <= 1 || r.y <= 1) r = new Vector2(360, 360); // レイアウト計算前
            lastGridSize = gridArea.rect.size;
            cellSize = Mathf.Floor(Mathf.Min(r.x, r.y, 360) / Mathf.Max(w.W, w.H));
        }

        /// <summary>画面サイズが変わってステージ領域の大きさが変わったら並べ直す。</summary>
        void LateUpdate()
        {
            if (cells == null || gridArea.rect.size == lastGridSize) return;
            ComputeCellSize(world);
            float ox = -cellSize * world.W / 2, oy = cellSize * world.H / 2;
            for (int y = 0; y < world.H; y++)
                for (int x = 0; x < world.W; x++) Place(cells[x, y], x, y, 0, ox, oy);
            Place(goalImg, world.GX, world.GY, cellSize * 0.08f, ox, oy);
            RefreshWorld();
        }

        void Place(Image img, int x, int y, float pad, float ox, float oy)
        {
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(cellSize - pad * 2, cellSize - pad * 2);
            rt.anchoredPosition = new Vector2(ox + x * cellSize + pad, oy - y * cellSize - pad);
            img.raycastTarget = false;
        }

        void RefreshWorld()
        {
            var visited = new HashSet<(int, int)>(world.Visited);
            for (int y = 0; y < world.H; y++)
                for (int x = 0; x < world.W; x++)
                    if (!world.IsWall(x, y)) cells[x, y].color = visited.Contains((x, y)) ? new Color(0.7f, 1f, 0.85f) : Color.white;
            float ox = -cellSize * world.W / 2, oy = cellSize * world.H / 2;
            Place(robotImg, world.X, world.Y, cellSize * 0.08f, ox, oy);
            robotImg.sprite = UiKit.S("robot_" + world.Dir);
            robotImg.color = world.Crashed ? new Color(1f, 0.4f, 0.4f) : Color.white;
        }

        void RefreshButtons()
        {
            bool idle = exec == null;
            startButton.interactable = !running;
            stepButton.interactable = !running;
            clearAllButton.interactable = idle;
            foreach (var b in paletteContent.GetComponentsInChildren<Button>()) b.interactable = idle;
            foreach (var b in programContent.GetComponentsInChildren<Button>()) b.interactable = idle;
            int n = Block.CountAll(program);
            blockCountText.text = L.MaxBlocks > 0 ? $"ブロック {n} / {L.MaxBlocks}" : $"ブロック {n} 個";
            blockCountText.color = L.MaxBlocks > 0 && n > L.MaxBlocks ? UiKit.Bad : UiKit.SectionColor;
            progressText.text = $"クリア {stars.Values.Count(v => v > 0)} / {BlockLevels.Levels.Count}";
        }

        void Msg(string m, Color c)
        {
            messageText.text = m; messageText.color = c;
            nextLevelButton.gameObject.SetActive(m.StartsWith("クリア") && levelIndex < BlockLevels.Levels.Count - 1);
        }

        // ---------------- 実行 ----------------
        void StartRun(bool auto)
        {
            if (program.Count == 0) { Msg("ブロックを置いてからスタートしてください。", UiKit.Warn); return; }
            ResetWorld();
            runner = new Runner(world);
            exec = runner.Run(program).GetEnumerator();
            running = auto; timer = 0;
            Msg(auto ? "実行中" : "1 ステップずつ実行中", UiKit.Info);
            RefreshButtons();
            if (!auto) Advance();
        }

        void Advance()
        {
            if (exec == null) return;
            if (exec.MoveNext())
            {
                SetCurrent(exec.Current);
                RefreshWorld();
                if (world.Crashed || world.AtGoal) Finish();
            }
            else Finish();
        }

        void SetCurrent(Block b)
        {
            if (current != null && blockImages.TryGetValue(current, out var old)) old.color = ColorOf(current.Type);
            current = b;
            if (current != null && blockImages.TryGetValue(current, out var img)) img.color = CNow;
        }

        void Finish()
        {
            running = false; exec = null;
            RefreshButtons();
            if (world.AtGoal)
            {
                int n = Block.CountAll(program);
                if (L.MaxBlocks > 0 && n > L.MaxBlocks) { Msg($"ゴールしましたが、ブロックが {n} 個です。{L.MaxBlocks} 個以内にしてください。", UiKit.Warn); return; }
                int s = n <= L.Best ? 3 : n <= L.Best + 2 ? 2 : 1;
                if (s > stars[levelIndex]) { stars[levelIndex] = s; PlayerPrefs.SetInt("block_clear_" + levelIndex, s); PlayerPrefs.Save(); RebuildLevels(); }
                string more = s < 3 ? $"（ブロック {n} 個。{L.Best} 個でもできるよ）" : "（最少のブロック数です）";
                Msg($"クリア　評価 {s} / 3　{more}", UiKit.Good);
                RefreshButtons();
            }
            else if (world.Crashed) Msg("壁にぶつかりました。どのブロックで止まったか確認しましょう。", UiKit.Bad);
            else if (runner?.Error != null) Msg(runner.Error, UiKit.Bad);
            else Msg("プログラムは終わりましたが、ゴールに着いていません。", new Color(1f, 0.7f, 0.4f));
        }

        // ---------------- パレット・ステージ一覧 ----------------
        void RebuildPalette()
        {
            UiKit.Clear(paletteContent);
            foreach (BlockType t in System.Enum.GetValues(typeof(BlockType)))
            {
                if (!L.Allowed.Contains(t)) continue;
                var tt = t;
                var b = UiKit.Button(paletteContent, "Palette_" + t, Block.Label(t), "block", 18, () => { (target ?? program).Add(new Block(tt)); RebuildProgram(); }).Size(h: UiKit.BtnH);
                b.targetGraphic.color = ColorOf(t);
                b.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
                ((RectTransform)b.transform.GetChild(0)).Fill(12);
            }
        }

        void RebuildLevels()
        {
            UiKit.Clear(levelContent);
            for (int i = 0; i < BlockLevels.Levels.Count; i++)
            {
                int idx = i, s = stars[i];
                var b = UiKit.Button(levelContent, "Level" + (i + 1),
                    BlockLevels.Levels[i].Title + (s > 0 ? $"　評価 {s}/3" : ""),
                    i == levelIndex ? "btn_on" : "btn", 16, () => { ShowNotes(false); LoadLevel(idx); }).Size(h: UiKit.BtnH);
                b.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
                ((RectTransform)b.transform.GetChild(0)).Fill(10);
            }
        }

        // ---------------- プログラム表示 ----------------
        void RebuildProgram()
        {
            UiKit.Clear(programContent);
            blockImages.Clear();
            var hat = UiKit.Img(programContent, "Hat", "block", CHat).Size(240, UiKit.BtnH - 4);
            var ht = UiKit.Label(hat.transform, "Text", "スタートしたとき", 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            ((RectTransform)ht.transform).Fill(12);
            DrawList(program, 0);
            Slot(program, 0);
            RefreshButtons();
        }

        void DrawList(List<Block> list, int depth)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var b = list[i];
                Row(list, i, depth);
                if (!b.IsContainer) continue;
                DrawList(b.Body, depth + 1);
                Slot(b.Body, depth + 1);
                if (b.Type == BlockType.IfWall)
                {
                    Cap(depth, "でなければ", ColorOf(b.Type), 34);
                    DrawList(b.Else, depth + 1);
                    Slot(b.Else, depth + 1);
                }
                Cap(depth, "", ColorOf(b.Type), 14);
            }
        }

        RectTransform Line(int depth, float h)
        {
            var row = UiKit.Node("Line", programContent);
            row.HLayout(4).padding = new RectOffset(depth * 30, 0, 0, 0);
            row.Size(h: h);
            return row;
        }

        void Row(List<Block> list, int i, int depth)
        {
            var b = list[i];
            var row = Line(depth, 42);
            var img = UiKit.Img(row, "Block_" + b.Type, "block", ColorOf(b.Type));
            img.HLayout(4).padding = new RectOffset(12, 12, 4, 4);
            img.Size(h: UiKit.BtnH - 4);
            blockImages[b] = img;
            if (b.Type == BlockType.Repeat)
            {
                Bold(img.transform, "くりかえす");
                UiKit.Button(img.transform, "Minus", "-", "btn", 16, () => { b.Count = Mathf.Max(1, b.Count - 1); RebuildProgram(); }).Size(UiKit.SmallH, UiKit.SmallH - 4);
                Bold(img.transform, b.Count.ToString()).Size(34).alignment = TextAlignmentOptions.Center;
                UiKit.Button(img.transform, "Plus", "+", "btn", 16, () => { b.Count = Mathf.Min(20, b.Count + 1); RebuildProgram(); }).Size(UiKit.SmallH, UiKit.SmallH - 4);
                Bold(img.transform, "回");
            }
            else Bold(img.transform, b.Type == BlockType.IfWall ? "もし 前が壁 なら" : Block.Label(b.Type));

            UiKit.Button(row, "Up", "上へ", "btn", 14, () => { if (i > 0) { (list[i - 1], list[i]) = (list[i], list[i - 1]); RebuildProgram(); } }).Size(UiKit.SmallW, UiKit.SmallH);
            UiKit.Button(row, "Down", "下へ", "btn", 14, () => { if (i < list.Count - 1) { (list[i + 1], list[i]) = (list[i], list[i + 1]); RebuildProgram(); } }).Size(UiKit.SmallW, UiKit.SmallH);
            UiKit.Button(row, "Delete", "削除", "btn", 14, () => { list.RemoveAt(i); target = program; RebuildProgram(); }).Size(UiKit.SmallW, UiKit.SmallH);
        }

        static TextMeshProUGUI Bold(Transform parent, string text)
        {
            var t = UiKit.Label(parent, "Text", text, 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        void Cap(int depth, string text, Color c, float h)
        {
            var row = Line(depth, h);
            var img = UiKit.Img(row, "Cap", "block", c).Size(text == "" ? 120 : 160, h);
            if (text != "") ((RectTransform)Bold(img.transform, text).transform).Fill(12);
        }

        void Slot(List<Block> list, int depth)
        {
            var row = Line(depth, 32);
            row.GetComponent<HorizontalLayoutGroup>().padding.left = depth * 30 + 8;
            bool on = target == list;
            UiKit.Button(row, "Slot", on ? "ここに追加（選択中）" : "ここに追加", on ? "btn_on" : "btn", 14,
                         () => { target = list; RebuildProgram(); }).Size(200, UiKit.SmallH);
        }

        static Color ColorOf(BlockType t) =>
            t == BlockType.Repeat || t == BlockType.UntilGoal ? CLoop : t == BlockType.IfWall ? CIf : CMotion;

        // ---------------- 考え方ノート ----------------
        void ShowNotes(bool on)
        {
            notesPanel.SetActive(on);
            programPanel.SetActive(!on);
            stagePanel.SetActive(!on);
            notesButton.SetSprite(on ? "btn_on" : "btn");
            if (on) RebuildNotes();
        }

        void RebuildNotes()
        {
            UiKit.Clear(notesList);
            for (int i = 0; i < Notes.Chapters.Count; i++)
            {
                int idx = i;
                var b = UiKit.Button(notesList, "Note" + i, Notes.Chapters[i].Title, i == noteIndex ? "btn_on" : "btn", 17, () => { noteIndex = idx; RebuildNotes(); }).Size(h: UiKit.BtnH);
                b.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
            }
            notesTitle.text = "考え方ノート: " + Notes.Chapters[noteIndex].Title;
            notesBody.text = Notes.Chapters[noteIndex].Body;
            notesPrev.interactable = noteIndex > 0;
            notesNext.interactable = noteIndex < Notes.Chapters.Count - 1;
        }

        // ================= レイアウト生成（エディタメニューから呼ぶ） =================
        public static BlockController BuildLayout()
        {
            var canvas = UiKit.CreateCanvas();
            var ctl = new GameObject("BlockController").AddComponent<BlockController>();

            const float split = 0.62f;     // プログラムとステージの境目
            float colX = UiKit.Margin + UiKit.SideW + UiKit.Gap * 2, top = UiKit.ContentTop, m = UiKit.Margin, g = UiKit.Gap;

            var header = UiKit.Header(canvas);
            ctl.backButton = UiKit.Button(header, "BackButton", "メニューへ").Size(UiKit.NavW, UiKit.BtnH);
            UiKit.ShrinkTitle(header, "Title", "ブロックでプログラミング");
            ctl.progressText = UiKit.Label(header, "ProgressText", "クリア 0 / 10", 18, null, TextAnchor.MiddleRight).Size(UiKit.NavW);
            ctl.notesButton = UiKit.Button(header, "NotesButton", "考え方ノート").Size(UiKit.NavW, UiKit.BtnH);

            // 左: パレットとステージ一覧
            var left = UiKit.LeftColumn(canvas);
            UiKit.Section(left, "PaletteTitle", "ブロック");
            var pal = UiKit.Img(left, "Palette", "panel"); pal.VLayout(g, UiKit.Pad);
            ctl.paletteContent = UiKit.Node("PaletteContent", pal.transform);
            ctl.paletteContent.VLayout(g);
            UiKit.Label(pal.transform, "PaletteHelp", "押したブロックは、選択中の「ここに追加」の位置に入ります。", 15);
            UiKit.Section(left, "LevelTitle", "ステージ");
            ctl.levelContent = UiKit.Scroll(left, "LevelScroll", "panel", false);
            ctl.levelContent.parent.parent.Size(flexH: 1);

            // 中央: プログラム
            var center = UiKit.Node("ProgramPanel", canvas).Anchor(0, 0, split, 1, colX, m, g, top);
            center.VLayout(g);
            ctl.programPanel = center.gameObject;
            var ph = UiKit.Node("ProgramHeader", center); ph.HLayout(g); ph.Size(h: UiKit.LabelH);
            UiKit.Section(ph, "Title", "プログラム");
            UiKit.Spacer(ph);
            ctl.blockCountText = UiKit.Section(ph, "BlockCount", "ブロック 0 個");
            ctl.clearAllButton = UiKit.Button(ph, "ClearAllButton", "全部消す", "btn", 15).Size(UiKit.BtnW, UiKit.LabelH);
            ctl.programContent = UiKit.Scroll(center, "ProgramScroll");
            ctl.programContent.GetComponent<VerticalLayoutGroup>().spacing = 4;
            ctl.programContent.parent.parent.Size(flexH: 1);

            // 右: ステージ表示（見出しの高さを左・中央とそろえる）
            var right = UiKit.Node("StageColumn", canvas).Anchor(split, 0, 1, 1, g, m, m, top);
            right.VLayout(g);
            UiKit.Section(right, "StageTitle", "ステージ");
            var sp = UiKit.Img(right, "StagePanel", "panel").Size(flexH: 1);
            sp.VLayout(g, UiKit.Pad);
            ctl.stagePanel = right.gameObject;
            ctl.levelTitle = UiKit.Title(sp.transform, "LevelTitle", "ステージ名", 24).Size(h: 32);
            ctl.levelGoal = UiKit.Label(sp.transform, "LevelGoal", "やること").Size(h: 26);
            ctl.gridArea = UiKit.Node("GridArea", sp.transform);
            // ステージの大きさは空いている高さに合わせて自動で変わる（スマホ対応）
            var gle = ctl.gridArea.gameObject.AddComponent<LayoutElement>();
            gle.minHeight = 100; gle.preferredHeight = 360; gle.flexibleHeight = 1;
            var bt = UiKit.Node("Buttons", sp.transform); bt.HLayout(g); bt.Size(h: UiKit.BtnH);
            ctl.startButton = UiKit.Button(bt, "StartButton", "スタート", "btn_run").Size(-1, UiKit.BtnH, 1);
            ctl.stepButton = UiKit.Button(bt, "StepButton", "1 ステップ").Size(-1, UiKit.BtnH, 1);
            ctl.resetButton = UiKit.Button(bt, "ResetButton", "リセット").Size(-1, UiKit.BtnH, 1);
            var spd = UiKit.Node("Speed", sp.transform); spd.HLayout(g); spd.Size(h: UiKit.LabelH);
            UiKit.Label(spd, "Label", "速さ", 16).Size(48);
            ctl.speedSlider = UiKit.Slider(spd, "SpeedSlider", 0.1f, 1f, 0.65f).Size(-1, 24, 1);
            ctl.messageText = UiKit.Label(sp.transform, "MessageText", "", 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            ctl.messageText.gameObject.AddComponent<LayoutElement>().minHeight = 24;
            ctl.nextLevelButton = UiKit.Button(sp.transform, "NextLevelButton", "次のステージへ", "btn_run").Size(h: UiKit.BtnH);
            ctl.conceptText = UiKit.Label(sp.transform, "ConceptText", "学ぶ考え方", 16, new Color(1f, 0.88f, 0.55f));
            ctl.conceptText.gameObject.AddComponent<LayoutElement>().minHeight = 42;
            ctl.hintButton = UiKit.Button(sp.transform, "HintButton", "ヒントを見る", "btn", 16).Size(h: UiKit.SmallH);
            ctl.hintText = UiKit.Label(sp.transform, "HintText", "ヒント", 16, UiKit.Info);

            // 考え方ノート（最初は非表示）。左パネルの右側全体を使う
            var np = UiKit.Node("NotesPanel", canvas).Anchor(0, 0, 1, 1, colX, m, m, top);
            np.HLayout(g * 2).childForceExpandHeight = true;
            ctl.notesPanel = np.gameObject;
            var nl = UiKit.Img(np, "NotesList", "panel").Size(240, flexH: 1);
            nl.VLayout(g, UiKit.Pad);
            ctl.notesList = (RectTransform)nl.transform;
            var nb = UiKit.Img(np, "NotesBody", "panel").Size(flexW: 1, flexH: 1);
            nb.VLayout(g * 2, UiKit.Pad + 4);
            ctl.notesTitle = UiKit.Title(nb.transform, "NotesTitle", "考え方ノート", 24);
            ctl.notesBody = UiKit.Label(nb.transform, "NotesText", "本文", 19);
            UiKit.Node("Space", nb.transform).Size(flexH: 1);
            var nav = UiKit.Node("Nav", nb.transform); nav.HLayout(g); nav.Size(h: UiKit.BtnH);
            ctl.notesPrev = UiKit.Button(nav, "PrevButton", "前へ").Size(UiKit.BtnW, UiKit.BtnH);
            ctl.notesNext = UiKit.Button(nav, "NextButton", "次へ").Size(UiKit.BtnW, UiKit.BtnH);
            UiKit.Spacer(nav);
            ctl.notesClose = UiKit.Button(nav, "CloseButton", "ステージに戻る", "btn_run").Size(UiKit.NavW + 30, UiKit.BtnH);
            ctl.notesPanel.SetActive(false);
            return ctl;
        }
    }
}