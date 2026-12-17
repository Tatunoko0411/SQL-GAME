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
                              CIf = new Color(0.95f, 0.45f, 0.30f), CHat = new Color(1f, 0.82f, 0.25f), CNow = new Color(0.45f, 1f, 0.45f),
                              CFarm = new Color(0.35f, 0.72f, 0.35f);


        [Header("ヘッダー")]
        public Button backButton, notesButton, settingsButton;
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
        public Button zoomButton;
        bool stageZoomed;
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
        readonly Dictionary<(int x, int y), Image> sansaiImgs = new Dictionary<(int, int), Image>();
        readonly Dictionary<(int x, int y), (Image img, TextMeshProUGUI count)> cowImgs = new Dictionary<(int, int), (Image, TextMeshProUGUI)>();
        float cellSize;
        const float StageSplit = 0.62f;

        // じゆうにつくるモード（ステージ一覧の最後）
        enum Tool { Floor, Wall, Start, Goal, Sansai, Cow }
        static readonly string[] ToolLabels = { "みち", "かべ", "スタート", "ゴール", "さんさい", "うし" };
        static readonly char[] ToolChars = { '.', '#', 'S', 'G', 'v', 'c' };
        Tool tool = Tool.Wall;
        Level freeLevel;
        RectTransform editorBar;

        bool Free => levelIndex == BlockLevels.Levels.Count;
        Level L => Free ? freeLevel : BlockLevels.Levels[levelIndex];

        void Start()
        {
            for (int i = 0; i < BlockLevels.Levels.Count; i++) stars[i] = PlayerPrefs.GetInt("block_clear_" + i, 0);
            backButton.onClick.AddListener(() => SceneManager.LoadScene(MenuController.MenuScene));
            notesButton.onClick.AddListener(() => ShowNotes(!notesPanel.activeSelf));
            if (settingsButton == null) settingsButton = SettingsPanel.AddHeaderButton(backButton.transform.parent);
            settingsButton.onClick.AddListener(SettingsPanel.Open);
            notesClose.onClick.AddListener(() => ShowNotes(false));
            notesPrev.onClick.AddListener(() => { noteIndex--; RebuildNotes(); });
            notesNext.onClick.AddListener(() => { noteIndex++; RebuildNotes(); });
            clearAllButton.onClick.AddListener(() => { program.Clear(); target = program; RebuildProgram(); });
            startButton.MarkDecide(); nextLevelButton.MarkDecide();
            startButton.onClick.AddListener(() => StartRun(true));
            stepButton.onClick.AddListener(() => { if (exec == null) StartRun(false); else Advance(); });
            resetButton.onClick.AddListener(() => { ResetWorld(); Msg("", Color.white); });
            if (zoomButton != null) zoomButton.onClick.AddListener(ToggleStageZoom);
            nextLevelButton.onClick.AddListener(() => LoadLevel(levelIndex + 1));
            hintButton.onClick.AddListener(() => hintText.gameObject.SetActive(!hintText.gameObject.activeSelf));
            freeLevel = FreeStage.Load();
            ShowNotes(false);
            LoadLevel(Mathf.Clamp(PlayerPrefs.GetInt("block_current", 0), 0, BlockLevels.Levels.Count));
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
            program = Free ? FreeStage.LoadProgram() : new List<Block>();
            target = program;
            levelTitle.text = L.Title;
            levelGoal.text = L.Goal;
            conceptText.text = L.Concept;
            hintText.text = "ヒント: " + L.Hint;
            hintText.gameObject.SetActive(false);
            hintButton.gameObject.SetActive(!Free);
            Msg("", Color.white);
            RebuildEditorBar();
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
                    var img = UiKit.Img(gridArea, $"Cell_{x}_{y}", L.Map[y][x] == '#' ? "wall" : "floor");
                    Place(img, x, y, 0, ox, oy);
                    cells[x, y] = img;
                    if (Free)
                    {
                        int cx = x, cy = y;
                        img.raycastTarget = true;
                        img.gameObject.AddComponent<Button>().onClick.AddListener(() => EditCell(cx, cy));
                    }
                }
            goalImg = UiKit.Img(gridArea, "Goal", "goal");
            Place(goalImg, w.GX, w.GY, cellSize * 0.08f, ox, oy);
            sansaiImgs.Clear(); cowImgs.Clear();
            foreach (var p in w.Sansai) sansaiImgs[p] = UiKit.Img(gridArea, $"Sansai_{p.x}_{p.y}", "sansai");
            foreach (var p in w.Cows.Keys)
            {
                var img = UiKit.Img(gridArea, $"Cow_{p.x}_{p.y}", "cow");
                var count = UiKit.Label(img.transform, "Count", "", 16, Color.white, TextAnchor.LowerRight, FontStyle.Bold);
                ((RectTransform)count.transform).Fill();
                count.outlineWidth = 0.25f; count.outlineColor = new Color32(28, 44, 110, 255);
                count.raycastTarget = false;
                cowImgs[p] = (img, count);
            }
            PlaceItems(ox, oy);
            robotImg = UiKit.Img(gridArea, "Robot", "robot_1");
        }

        /// <summary>山菜と牛の絵をマスの上に並べる。</summary>
        void PlaceItems(float ox, float oy)
        {
            foreach (var kv in sansaiImgs) Place(kv.Value, kv.Key.x, kv.Key.y, cellSize * 0.1f, ox, oy);
            foreach (var kv in cowImgs)
            {
                Place(kv.Value.img, kv.Key.x, kv.Key.y, cellSize * 0.04f, ox, oy);
                kv.Value.count.fontSize = Mathf.Max(11, cellSize * 0.26f);
            }
        }

        Vector2 lastGridSize;

        /// <summary>ステージを大きく見る／元にもどす。大きくするときはプログラム欄の上までステージ欄を広げる。</summary>
        void ToggleStageZoom()
        {
            stageZoomed = !stageZoomed;
            var rt = (RectTransform)stagePanel.transform;
            if (stageZoomed)
            {
                rt.anchorMin = new Vector2(0, rt.anchorMin.y);
                rt.offsetMin = new Vector2(UiKit.Margin + UiKit.SideW + UiKit.Gap * 2, rt.offsetMin.y);
            }
            else
            {
                rt.anchorMin = new Vector2(StageSplit, rt.anchorMin.y);
                rt.offsetMin = new Vector2(UiKit.Gap, rt.offsetMin.y);
            }
            var label = zoomButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (label != null) label.text = stageZoomed ? "もどす" : "おおきく";
        }

        void ComputeCellSize(World w)
        {
            var r = gridArea.rect.size;
            if (r.x <= 1 || r.y <= 1) r = new Vector2(360, 360); // レイアウト計算前
            lastGridSize = gridArea.rect.size;
            // 横と縦を別々に見て、空いている広さに合わせてできるだけ大きくする
            cellSize = Mathf.Floor(Mathf.Min(r.x / w.W, r.y / w.H, 160));
        }

        /// <summary>画面サイズが変わってステージ領域の大きさが変わったら並べ直す。</summary>
        void LateUpdate()
        {
            if (cells == null || gridArea.rect.size == lastGridSize) return;
            ComputeCellSize(world);
            float ox = -cellSize * world.W / 2, oy = cellSize * world.H / 2;
            for (int y = 0; y < world.H; y++)
                for (int x = 0; x < world.W; x++) { Place(cells[x, y], x, y, 0, ox, oy); cells[x, y].raycastTarget = Free; }
            Place(goalImg, world.GX, world.GY, cellSize * 0.08f, ox, oy);
            PlaceItems(ox, oy);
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
            foreach (var kv in sansaiImgs) kv.Value.gameObject.SetActive(world.Sansai.Contains(kv.Key));
            foreach (var kv in cowImgs)
            {
                int n = world.Cows[kv.Key];
                kv.Value.count.text = $"{n}/{world.MilkPerCow}";
                kv.Value.count.color = n >= world.MilkPerCow ? UiKit.Good : Color.white;
            }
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
            if (editorBar != null) foreach (var b in editorBar.GetComponentsInChildren<Button>()) b.interactable = idle;
            if (Free && cells != null) foreach (var c in cells) { var cb = c.GetComponent<Button>(); if (cb != null) cb.interactable = idle; }
            int n = Block.CountAll(program);
            blockCountText.text = L.MaxBlocks > 0 ? $"ブロック {n} / {L.MaxBlocks}" : $"ブロック {n} こ";
            blockCountText.color = L.MaxBlocks > 0 && n > L.MaxBlocks ? UiKit.Bad : UiKit.SectionColor;
            progressText.text = $"クリア {stars.Values.Count(v => v > 0)} / {BlockLevels.Levels.Count}";
        }

        void Msg(string m, Color c)
        {
            messageText.text = m; messageText.color = c;
            nextLevelButton.gameObject.SetActive(!Free && m.StartsWith("クリア") && levelIndex < BlockLevels.Levels.Count - 1);
        }

        // ---------------- 実行 ----------------
        void StartRun(bool auto)
        {
            if (program.Count == 0) { Msg("ブロックを ならべてから スタートを おしてね。", UiKit.Warn); return; }
            ResetWorld();
            runner = new Runner(world);
            exec = runner.Run(program).GetEnumerator();
            running = auto; timer = 0;
            Msg(auto ? "うごいているよ" : "1ステップずつ うごいているよ", UiKit.Info);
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
                if (world.Failed || world.Cleared) Finish();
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
            if (world.Cleared && Free)
            {
                Se.Correct();
                Msg($"ゴール！（ブロック {Block.CountAll(program)} こ、{world.Steps} かい うごいたよ）", UiKit.Good);
            }
            else if (world.Cleared)
            {
                int n = Block.CountAll(program);
                if (L.MaxBlocks > 0 && n > L.MaxBlocks) { Msg($"ゴールしたよ！でも ブロックが {n} こ だよ。{L.MaxBlocks} こ いないに してみよう。", UiKit.Warn); return; }
                int s = n <= L.Best ? 3 : n <= L.Best + 2 ? 2 : 1;
                if (s > stars[levelIndex]) { stars[levelIndex] = s; PlayerPrefs.SetInt("block_clear_" + levelIndex, s); PlayerPrefs.Save(); RebuildLevels(); }
                string more = s < 3 ? $"（ブロック {n} こ。{L.Best} こでも できるよ）" : "（いちばん すくない ブロックの かずだよ）";
                Se.Correct();
                Msg($"クリア　ほし {s} / 3　{more}", UiKit.Good);
                RefreshButtons();
            }
            else if (world.Fail != null) Msg(world.Fail, UiKit.Bad);
            else if (world.Crashed) Msg("かべに ぶつかったよ。どの ブロックで とまったか みてみよう。", UiKit.Bad);
            else if (runner?.Error != null) Msg(runner.Error, UiKit.Bad);
            else if (world.AtGoal) Msg(TasksLeft(), new Color(1f, 0.7f, 0.4f));
            else Msg("プログラムは おわったけど、まだ ゴールに ついていないよ。", new Color(1f, 0.7f, 0.4f));
        }

        /// <summary>ゴールに着いたのに仕事が残っているときのメッセージ。</summary>
        string TasksLeft()
        {
            var left = new List<string>();
            if (world.Sansai.Count > 0) left.Add($"さんさいが あと {world.Sansai.Count} こ");
            int cows = world.Cows.Values.Count(n => n < world.MilkPerCow);
            if (cows > 0) left.Add($"しぼりおわって いない うしが {cows} とう");
            return "ゴールに ついたけど、" + string.Join("、", left) + " のこっているよ。";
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
                    BlockLevels.Levels[i].Title + (s > 0 ? $"　ほし {s}/3" : ""),
                    i == levelIndex ? "btn_on" : "btn", 16, () => { ShowNotes(false); LoadLevel(idx); }).MarkDecide().Size(h: UiKit.BtnH);
                b.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
                ((RectTransform)b.transform.GetChild(0)).Fill(10);
            }
            int fi = BlockLevels.Levels.Count;
            var fb = UiKit.Button(levelContent, "FreeMode", "じゆうに つくる", Free ? "btn_on" : "btn_run", 16,
                                  () => { ShowNotes(false); LoadLevel(fi); }).MarkDecide().Size(h: UiKit.BtnH);
            fb.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
            ((RectTransform)fb.transform.GetChild(0)).Fill(10);
        }

        // ---------------- じゆうにつくる：マップ編集 ----------------
        void RebuildEditorBar()
        {
            if (editorBar == null)
            {
                editorBar = UiKit.Node("FreeEditor", gridArea.parent);
                editorBar.VLayout(4);
                editorBar.SetSiblingIndex(gridArea.GetSiblingIndex());
            }
            editorBar.gameObject.SetActive(Free);
            if (!Free) return;
            UiKit.Clear(editorBar);

            var r1 = UiKit.Node("Tools", editorBar); r1.HLayout(4); r1.Size(h: UiKit.SmallH);
            UiKit.Label(r1, "Label", "おく:", 15).Size(40);
            var r1b = UiKit.Node("Tools2", editorBar); r1b.HLayout(4); r1b.Size(h: UiKit.SmallH);
            UiKit.Node("Indent", r1b).Size(40);
            for (int i = 0; i < ToolLabels.Length; i++)
            {
                var t = (Tool)i;
                UiKit.Button(i < 4 ? r1 : r1b, "Tool_" + t, ToolLabels[i], tool == t ? "btn_on" : "btn", 14,
                             () => { tool = t; RebuildEditorBar(); RefreshButtons(); }).Size(-1, UiKit.SmallH, 1);
            }
            UiKit.Button(r1b, "TurnStart", "むき↻", "btn", 14, () =>
            {
                freeLevel.StartDir = (freeLevel.StartDir + 1) % 4;
                ApplyFreeMap(freeLevel.Map);
            }).Size(-1, UiKit.SmallH, 1);

            int w = freeLevel.Map[0].Length, h = freeLevel.Map.Length;
            var r2 = UiKit.Node("Size", editorBar); r2.HLayout(4); r2.Size(h: UiKit.SmallH);
            SizeControl(r2, "よこ", w, d => ResizeFree(w + d, h));
            SizeControl(r2, "たて", h, d => ResizeFree(w, h + d));
            UiKit.Spacer(r2);
            UiKit.Button(r2, "ClearMap", "まっさら", "btn", 14, () => ApplyFreeMap(FreeStage.Blank(w, h))).Size(90, UiKit.SmallH);
        }

        void SizeControl(Transform row, string label, int value, System.Action<int> change)
        {
            UiKit.Label(row, "Label", label, 15).Size(36);
            UiKit.Button(row, "Minus", "-", "btn", 16, () => change(-1)).Size(UiKit.SmallH, UiKit.SmallH).GetComponent<Button>().interactable = value > FreeStage.MinSize;
            UiKit.Label(row, "Value", value.ToString(), 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold).Size(28);
            UiKit.Button(row, "Plus", "+", "btn", 16, () => change(1)).Size(UiKit.SmallH, UiKit.SmallH).GetComponent<Button>().interactable = value < FreeStage.MaxSize;
        }

        void EditCell(int x, int y)
        {
            if (exec != null) return;
            var g = freeLevel.Map.Select(r => r.ToCharArray()).ToArray();
            char c = g[y][x];
            char put = ToolChars[(int)tool];
            if (c == put) return;
            // スタートとゴールは 1 つだけ。消してしまわないように、上書きは「移動」でだけできる
            if ((c == 'S' || c == 'G') && put != 'S' && put != 'G') { Msg("スタートと ゴールは けせないよ。ほかの ところに おくと うごかせるよ。", UiKit.Warn); return; }
            if (c == 'S' && put == 'G' || c == 'G' && put == 'S') { Msg("スタートと ゴールは おなじ ところには おけないよ。", UiKit.Warn); return; }
            if (put == 'S' || put == 'G')
                foreach (var row in g) for (int i = 0; i < row.Length; i++) if (row[i] == put) row[i] = '.';
            g[y][x] = put;
            ApplyFreeMap(g.Select(r => new string(r)).ToArray());
        }

        void ResizeFree(int w, int h)
        {
            w = Mathf.Clamp(w, FreeStage.MinSize, FreeStage.MaxSize);
            h = Mathf.Clamp(h, FreeStage.MinSize, FreeStage.MaxSize);
            var old = freeLevel.Map;
            var g = new char[h][];
            for (int y = 0; y < h; y++)
            {
                g[y] = new char[w];
                for (int x = 0; x < w; x++) g[y][x] = y < old.Length && x < old[0].Length ? old[y][x] : '.';
            }
            // 小さくして切れてしまったスタート・ゴールは、空いている角に置き直す
            bool Has(char c) => g.Any(r => r.Contains(c));
            void PutCorner(char c)
            {
                foreach (var (x, y) in new[] { (0, 0), (w - 1, h - 1), (w - 1, 0), (0, h - 1) })
                    if (g[y][x] != 'S' && g[y][x] != 'G') { g[y][x] = c; return; }
            }
            if (!Has('S')) PutCorner('S');
            if (!Has('G')) PutCorner('G');
            ApplyFreeMap(g.Select(r => new string(r)).ToArray());
        }

        void ApplyFreeMap(string[] map)
        {
            freeLevel.Map = map;
            FreeStage.Save(freeLevel);
            Msg("", Color.white);
            RebuildEditorBar();
            BuildGrid();
            ResetWorld();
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
            if (Free) FreeStage.SaveProgram(program);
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
                    Cap(depth, "ちがうなら", ColorOf(b.Type), 34);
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
                Bold(img.transform, "かい");
            }
            else if (b.Type == BlockType.IfWall)
            {
                Bold(img.transform, "もし");
                CondButton(img.transform, b);
                Bold(img.transform, "なら");
            }
            else if (b.Type == BlockType.UntilGoal)
            {
                CondButton(img.transform, b);
                Bold(img.transform, "まで くりかえす");
            }
            else Bold(img.transform, Block.Label(b.Type));

            UiKit.Button(row, "Up", "うえへ", "btn", 14, () => { if (i > 0) { (list[i - 1], list[i]) = (list[i], list[i - 1]); RebuildProgram(); } }).Size(UiKit.SmallW, UiKit.SmallH);
            UiKit.Button(row, "Down", "したへ", "btn", 14, () => { if (i < list.Count - 1) { (list[i + 1], list[i]) = (list[i], list[i + 1]); RebuildProgram(); } }).Size(UiKit.SmallW, UiKit.SmallH);
            UiKit.Button(row, "Delete", "けす", "btn", 14, () => { list.RemoveAt(i); target = program; RebuildProgram(); }).Size(UiKit.SmallW, UiKit.SmallH);
        }

        /// <summary>押すと条件の一覧（プルダウン）が開き、選んだ条件に切り替わるボタン。</summary>
        void CondButton(Transform parent, Block b)
        {
            Button btn = null;
            btn = UiKit.Button(parent, "Cond", Block.CondLabel(b.Cond) + " ▼", "btn", 16, () => OpenCondMenu(btn.GetComponent<RectTransform>(), b));
            btn.Size(116, UiKit.SmallH - 4);
        }

        void OpenCondMenu(RectTransform anchor, Block b)
        {
            var canvas = anchor.GetComponentInParent<Canvas>().rootCanvas;
            var root = (RectTransform)canvas.transform;

            // 画面全体を覆う透明ブロッカー（外側クリックで閉じる）
            var blocker = UiKit.Node("CondMenu", root);
            blocker.Fill();
            var bi = blocker.gameObject.AddComponent<Image>();
            bi.color = new Color(0, 0, 0, 0.01f);
            blocker.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(blocker.gameObject));

            const float itemH = 34f, w = 150f;
            var list = UiKit.Node("List", blocker);
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(0, 1);
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners); // 0:左下
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,
                RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, corners[0]),
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out local);
            Vector2 topLeft = local + new Vector2(root.rect.width * root.pivot.x, -root.rect.height * (1 - root.pivot.y));
            float h = itemH * Block.CondCount;
            topLeft.y = Mathf.Max(topLeft.y, h - root.rect.height); // 画面下にはみ出さないよう調整
            list.anchoredPosition = topLeft;
            list.sizeDelta = new Vector2(w, h);
            list.VLayout(0);

            for (int i = 0; i < Block.CondCount; i++)
            {
                var c = (Cond)i;
                UiKit.Button(list, "Opt", Block.CondLabel(c), c == b.Cond ? "btn_on" : "btn", 16, () =>
                {
                    Destroy(blocker.gameObject);
                    b.Cond = c;
                    RebuildProgram();
                }).Size(w, itemH);
            }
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
            UiKit.Button(row, "Slot", on ? "ここに ついか（えらんでいるよ）" : "ここに ついか", on ? "btn_on" : "btn", 14,
                         () => { target = list; RebuildProgram(); }).Size(200, UiKit.SmallH);
        }

        static Color ColorOf(BlockType t) =>
            t == BlockType.Repeat || t == BlockType.UntilGoal ? CLoop : t == BlockType.IfWall ? CIf :
            t == BlockType.Pick || t == BlockType.Milk ? CFarm : CMotion;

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
            notesTitle.text = "かんがえかたノート: " + Notes.Chapters[noteIndex].Title;
            notesBody.text = Notes.Chapters[noteIndex].Body;
            notesPrev.interactable = noteIndex > 0;
            notesNext.interactable = noteIndex < Notes.Chapters.Count - 1;
        }

        // ================= レイアウト生成（エディタメニューから呼ぶ） =================
        public static BlockController BuildLayout()
        {
            var canvas = UiKit.CreateCanvas();
            var ctl = new GameObject("BlockController").AddComponent<BlockController>();

            const float split = StageSplit;     // プログラムとステージの境目
            float colX = UiKit.Margin + UiKit.SideW + UiKit.Gap * 2, top = UiKit.ContentTop, m = UiKit.Margin, g = UiKit.Gap;

            var header = UiKit.Header(canvas);
            ctl.backButton = UiKit.Button(header, "BackButton", "メニューへ").Size(UiKit.NavW, UiKit.BtnH);
            UiKit.ShrinkTitle(header, "Title", "ブロックで プログラミング");
            ctl.progressText = UiKit.Label(header, "ProgressText", "クリア 0 / 10", 18, null, TextAnchor.MiddleRight).Size(UiKit.NavW);
            ctl.notesButton = UiKit.Button(header, "NotesButton", "かんがえかたノート").Size(UiKit.NavW, UiKit.BtnH);
            ctl.settingsButton = SettingsPanel.AddHeaderButton(header);

            // 左: パレットとステージ一覧
            var left = UiKit.LeftColumn(canvas);
            UiKit.Section(left, "PaletteTitle", "ブロック");
            // 画面が低いスマホでも はみ出さないよう、ブロック一覧はスクロールにする
            ctl.paletteContent = UiKit.Scroll(left, "Palette", "panel", false);
            ctl.paletteContent.parent.parent.Size(flexH: 3);
            UiKit.Label(left, "PaletteHelp", "おした ブロックは、えらんでいる「ここに ついか」の ところに はいるよ。", 15);
            UiKit.Section(left, "LevelTitle", "ステージ");
            ctl.levelContent = UiKit.Scroll(left, "LevelScroll", "panel", false);
            var lv = ctl.levelContent.parent.parent.Size(flexH: 1);
            lv.GetComponent<LayoutElement>().minHeight = 90;

            // 中央: プログラム
            var center = UiKit.Node("ProgramPanel", canvas).Anchor(0, 0, split, 1, colX, m, g, top);
            center.VLayout(g);
            ctl.programPanel = center.gameObject;
            var ph = UiKit.Node("ProgramHeader", center); ph.HLayout(g); ph.Size(h: UiKit.LabelH);
            UiKit.Section(ph, "Title", "プログラム");
            UiKit.Spacer(ph);
            ctl.blockCountText = UiKit.Section(ph, "BlockCount", "ブロック 0 個");
            ctl.clearAllButton = UiKit.Button(ph, "ClearAllButton", "ぜんぶ けす", "btn", 15).Size(UiKit.BtnW, UiKit.LabelH);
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
            ctl.levelTitle = UiKit.Title(sp.transform, "LevelTitle", "ステージの なまえ", 24).Size(h: 32);
            ctl.levelGoal = UiKit.Label(sp.transform, "LevelGoal", "やること").Size(h: 26);
            ctl.gridArea = UiKit.Node("GridArea", sp.transform);
            // ステージの大きさは空いている高さに合わせて自動で変わる（スマホ対応）
            var gle = ctl.gridArea.gameObject.AddComponent<LayoutElement>();
            gle.minHeight = 100; gle.preferredHeight = 360; gle.flexibleHeight = 1;
            var bt = UiKit.Node("Buttons", sp.transform); bt.HLayout(g); bt.Size(h: UiKit.BtnH);
            ctl.startButton = UiKit.Button(bt, "StartButton", "スタート", "btn_run").Size(-1, UiKit.BtnH, 1);
            ctl.stepButton = UiKit.Button(bt, "StepButton", "1ステップ").Size(-1, UiKit.BtnH, 1);
            ctl.resetButton = UiKit.Button(bt, "ResetButton", "リセット").Size(-1, UiKit.BtnH, 1);
            ctl.zoomButton = UiKit.Button(bt, "ZoomButton", "おおきく").Size(-1, UiKit.BtnH, 1);
            var spd = UiKit.Node("Speed", sp.transform); spd.HLayout(g); spd.Size(h: UiKit.LabelH);
            UiKit.Label(spd, "Label", "はやさ", 16).Size(48);
            ctl.speedSlider = UiKit.Slider(spd, "SpeedSlider", 0.1f, 1f, 0.65f).Size(-1, 24, 1);
            ctl.messageText = UiKit.Label(sp.transform, "MessageText", "", 18, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            ctl.messageText.gameObject.AddComponent<LayoutElement>().minHeight = 24;
            ctl.nextLevelButton = UiKit.Button(sp.transform, "NextLevelButton", "つぎの ステージへ", "btn_run").Size(h: UiKit.BtnH);
            ctl.conceptText = UiKit.Label(sp.transform, "ConceptText", "まなぶ こと", 16, new Color(1f, 0.88f, 0.55f));
            ctl.conceptText.gameObject.AddComponent<LayoutElement>().minHeight = 42;
            ctl.hintButton = UiKit.Button(sp.transform, "HintButton", "ヒントを みる", "btn", 16).Size(h: UiKit.SmallH);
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
            ctl.notesTitle = UiKit.Title(nb.transform, "NotesTitle", "かんがえかたノート", 24);
            ctl.notesBody = UiKit.Label(nb.transform, "NotesText", "ほんぶん", 19);
            UiKit.Node("Space", nb.transform).Size(flexH: 1);
            var nav = UiKit.Node("Nav", nb.transform); nav.HLayout(g); nav.Size(h: UiKit.BtnH);
            ctl.notesPrev = UiKit.Button(nav, "PrevButton", "まえへ").Size(UiKit.BtnW, UiKit.BtnH);
            ctl.notesNext = UiKit.Button(nav, "NextButton", "つぎへ").Size(UiKit.BtnW, UiKit.BtnH);
            UiKit.Spacer(nav);
            ctl.notesClose = UiKit.Button(nav, "CloseButton", "ステージに もどる", "btn_run").Size(UiKit.NavW + 30, UiKit.BtnH);
            ctl.notesPanel.SetActive(false);
            return ctl;
        }
    }
}