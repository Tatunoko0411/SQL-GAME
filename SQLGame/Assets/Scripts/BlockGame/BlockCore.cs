using System.Collections.Generic;
using System.Linq;

namespace BlockGame
{
    public enum BlockType { Move, TurnLeft, TurnRight, Repeat, UntilGoal, IfWall, Pick, Milk }

    /// <summary>「もし◯◯なら」「◯◯までくりかえす」で選べる条件。</summary>
    public enum Cond { WallAhead, WallRight, WallLeft, PathAhead, PathRight, PathLeft, AtGoal, Sansai, CowAhead }

    public class Block
    {
        public BlockType Type;
        public int Count = 3;
        public Cond Cond;
        public List<Block> Body = new List<Block>();
        public List<Block> Else = new List<Block>();

        public Block(BlockType t)
        {
            Type = t;
            Cond = t == BlockType.UntilGoal ? Cond.AtGoal : Cond.WallAhead;
        }

        public static readonly int CondCount = System.Enum.GetValues(typeof(Cond)).Length;

        public static string CondLabel(Cond c)
        {
            switch (c)
            {
                case Cond.WallAhead: return "前が壁";
                case Cond.WallRight: return "右が壁";
                case Cond.WallLeft: return "左が壁";
                case Cond.PathAhead: return "前が道";
                case Cond.PathRight: return "右が道";
                case Cond.PathLeft: return "左が道";
                case Cond.AtGoal: return "ゴール";
                case Cond.Sansai: return "足元に山菜";
                case Cond.CowAhead: return "前が牛";
            }
            return c.ToString();
        }

        public bool IsContainer => Type == BlockType.Repeat || Type == BlockType.UntilGoal || Type == BlockType.IfWall;

        public static string Label(BlockType t)
        {
            switch (t)
            {
                case BlockType.Move: return "前に進む";
                case BlockType.TurnLeft: return "左を向く";
                case BlockType.TurnRight: return "右を向く";
                case BlockType.Repeat: return "くりかえす (回数)";
                case BlockType.UntilGoal: return "ゴールまでくりかえす";
                case BlockType.IfWall: return "もし 前が壁 なら";
                case BlockType.Pick: return "山菜をとる";
                case BlockType.Milk: return "乳をしぼる";
            }
            return t.ToString();
        }

        public static int CountAll(List<Block> list) => list.Sum(b => 1 + CountAll(b.Body) + CountAll(b.Else));
    }

    public class Level
    {
        public string Title;
        public string Goal;      // このステージでやること
        public string Concept;   // 学ぶ考え方
        public string[] Map;     // '#'=壁 '.'=道 'S'=スタート 'G'=ゴール 'v'=山菜 'c'=牛
        public int StartDir;     // 0=上 1=右 2=下 3=左
        public BlockType[] Allowed;
        public int MaxBlocks;    // 0 = 制限なし
        public int Best;         // 最少ブロック数（評価3の基準）
        public string Hint;
        public int MilkPerCow = 3; // 牛 1 頭からしぼる回数
    }

    public class World
    {
        static readonly int[] DX = { 0, 1, 0, -1 }, DY = { -1, 0, 1, 0 };
        public readonly int W, H;
        readonly bool[,] wall;
        public int X, Y, Dir, GX, GY, Steps;
        public bool Crashed;
        public readonly List<(int x, int y)> Visited = new List<(int, int)>();
        /// <summary>まだとっていない山菜の場所。</summary>
        public readonly HashSet<(int x, int y)> Sansai = new HashSet<(int, int)>();
        /// <summary>牛の場所と、しぼった回数。</summary>
        public readonly Dictionary<(int x, int y), int> Cows = new Dictionary<(int, int), int>();
        public readonly int MilkPerCow;
        public int Picked;
        /// <summary>失敗したときの理由（壁にぶつかった以外）。</summary>
        public string Fail;

        public World(Level l)
        {
            H = l.Map.Length; W = l.Map[0].Length;
            wall = new bool[W, H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    char c = l.Map[y][x];
                    wall[x, y] = c == '#';
                    if (c == 'S') { X = x; Y = y; }
                    if (c == 'G') { GX = x; GY = y; }
                    if (c == 'v') Sansai.Add((x, y));
                    if (c == 'c') Cows[(x, y)] = 0;
                }
            Dir = l.StartDir;
            MilkPerCow = l.MilkPerCow;
            Visited.Add((X, Y));
        }

        /// <summary>通れないマス（壁・牛・マップの外）。</summary>
        public bool IsWall(int x, int y) => x < 0 || y < 0 || x >= W || y >= H || wall[x, y] || Cows.ContainsKey((x, y));
        public bool IsCow(int x, int y) => Cows.ContainsKey((x, y));
        (int x, int y) Ahead => (X + DX[Dir], Y + DY[Dir]);
        public bool WallAhead => WallAt(0);
        /// <summary>rel: 0=前 1=右 3=左 から見た隣のマスが壁か。</summary>
        public bool WallAt(int rel) { int d = (Dir + rel) % 4; return IsWall(X + DX[d], Y + DY[d]); }

        public bool Check(Cond c)
        {
            switch (c)
            {
                case Cond.WallAhead: return WallAt(0);
                case Cond.WallRight: return WallAt(1);
                case Cond.WallLeft: return WallAt(3);
                case Cond.PathAhead: return !WallAt(0);
                case Cond.PathRight: return !WallAt(1);
                case Cond.PathLeft: return !WallAt(3);
                case Cond.AtGoal: return AtGoal;
                case Cond.Sansai: return Sansai.Contains((X, Y));
                case Cond.CowAhead: return Cows.ContainsKey(Ahead);
            }
            return false;
        }
        public bool AtGoal => X == GX && Y == GY;
        public bool HasTasks => Sansai.Count > 0 || Cows.Count > 0;
        public bool TasksDone => Sansai.Count == 0 && Cows.Values.All(n => n >= MilkPerCow);
        /// <summary>ゴールに着いて、山菜とりや乳しぼりも全部終わった。</summary>
        public bool Cleared => AtGoal && TasksDone;
        public bool Failed => Crashed || Fail != null;
        public int Milked => Cows.Values.Sum();

        public void Move()
        {
            if (Cows.ContainsKey(Ahead)) { Crashed = true; Fail = "牛にぶつかりました。牛のいるマスには入れません。"; return; }
            if (WallAhead) { Crashed = true; return; }
            X += DX[Dir]; Y += DY[Dir];
            Visited.Add((X, Y));
        }

        public void Pick()
        {
            if (!Sansai.Remove((X, Y))) { Fail = "ここには山菜がありません。山菜のあるマスの上でとろう。"; return; }
            Picked++;
        }

        public void Milk()
        {
            var a = Ahead;
            if (!Cows.TryGetValue(a, out int n)) { Fail = "前に牛がいません。牛のほうを向いてからしぼろう。"; return; }
            if (n >= MilkPerCow) { Fail = $"この牛はもう乳が出ません（1 頭 {MilkPerCow} 回まで）。しぼりすぎです。"; return; }
            Cows[a] = n + 1;
        }
    }

    /// <summary>プログラムを 1 動作ずつ実行する。yield される Block は今実行したブロック。</summary>
    public class Runner
    {
        const int MaxActions = 300, MaxLoops = 2000;
        readonly World w;
        int loops;
        public string Error;

        public Runner(World world) { w = world; }

        bool Finished => w.Cleared || w.Failed || Error != null;

        public IEnumerable<Block> Run(List<Block> program) => Exec(program);

        IEnumerable<Block> Exec(List<Block> list)
        {
            foreach (var b in list)
            {
                if (Finished) yield break;
                switch (b.Type)
                {
                    case BlockType.Move: w.Move(); w.Steps++; yield return b; break;
                    case BlockType.TurnLeft: w.Dir = (w.Dir + 3) % 4; w.Steps++; yield return b; break;
                    case BlockType.TurnRight: w.Dir = (w.Dir + 1) % 4; w.Steps++; yield return b; break;
                    case BlockType.Pick: w.Pick(); w.Steps++; yield return b; break;
                    case BlockType.Milk: w.Milk(); w.Steps++; yield return b; break;
                    case BlockType.Repeat:
                        for (int i = 0; i < b.Count && !Finished; i++)
                            foreach (var x in Exec(b.Body)) yield return x;
                        break;
                    case BlockType.UntilGoal:
                        while (!Finished && !w.Check(b.Cond))
                        {
                            if (++loops > MaxLoops) { Error = "くりかえしが終わりません（無限ループ）"; yield break; }
                            int before = w.Steps;
                            foreach (var x in Exec(b.Body)) yield return x;
                            if (!Finished && w.Steps == before) { Error = "くりかえしの中でロボットが何も動いていません（無限ループ）"; yield break; }
                        }
                        break;
                    case BlockType.IfWall:
                        foreach (var x in Exec(w.Check(b.Cond) ? b.Body : b.Else)) yield return x;
                        break;
                }
                if (w.Steps > MaxActions) { Error = "動きが多すぎます（無限ループかも？）"; yield break; }
            }
        }
    }

    public static class BlockLevels
    {
        static readonly BlockType[] Basic = { BlockType.Move, BlockType.TurnLeft, BlockType.TurnRight };
        static readonly BlockType[] Loop = { BlockType.Move, BlockType.TurnLeft, BlockType.TurnRight, BlockType.Repeat };
        static readonly BlockType[] All = { BlockType.Move, BlockType.TurnLeft, BlockType.TurnRight, BlockType.Repeat, BlockType.UntilGoal, BlockType.IfWall };
        static readonly BlockType[] PickLoop = { BlockType.Move, BlockType.TurnLeft, BlockType.TurnRight, BlockType.Repeat, BlockType.Pick };
        static readonly BlockType[] PickAll = { BlockType.Move, BlockType.TurnLeft, BlockType.TurnRight, BlockType.Repeat, BlockType.UntilGoal, BlockType.IfWall, BlockType.Pick };
        static readonly BlockType[] MilkLoop = { BlockType.Move, BlockType.TurnLeft, BlockType.TurnRight, BlockType.Repeat, BlockType.Milk };
        static readonly BlockType[] Farm = { BlockType.Move, BlockType.TurnLeft, BlockType.TurnRight, BlockType.Repeat, BlockType.UntilGoal, BlockType.IfWall, BlockType.Pick, BlockType.Milk };

        public static readonly List<Level> Levels = new List<Level>
        {
            new Level {
                Title = "1. はじめの一歩", Goal = "ロボットをゴールまで動かそう。",
                Concept = "順次：プログラムは上から順番に 1 つずつ実行されます。",
                Map = new[] { "S..G" }, StartDir = 1,
                Allowed = new[] { BlockType.Move }, Best = 3,
                Hint = "「前に進む」を 3 つ並べよう。" },
            new Level {
                Title = "2. 向きを変える", Goal = "曲がり角を曲がってゴールへ。",
                Concept = "順次：命令の「順番」が大切。順番を入れ替えると結果が変わります。",
                Map = new[] { "..G", "...", "S.." }, StartDir = 1,
                Allowed = Basic, Best = 5,
                Hint = "右に 2 マス進んでから、左を向いて 2 マス。" },
            new Level {
                Title = "3. 階段をのぼる", Goal = "階段をのぼってゴールへ。",
                Concept = "順次：長いプログラムも、小さな動きの組み合わせ。同じ動きが何度も出てくることに気づいたかな？",
                Map = new[] { "###G", "##..", "#..#", "S.##" }, StartDir = 1,
                Allowed = Basic, Best = 11,
                Hint = "進む、左、進む、右のくりかえし。" },
            new Level {
                Title = "4. くりかえし", Goal = "長い道を、ブロック 2 個で進もう。",
                Concept = "反復（ループ）：同じ命令を何度も書く代わりに「くりかえす」を使うと短く書けます。",
                Map = new[] { "S.......G" }, StartDir = 1,
                Allowed = new[] { BlockType.Move, BlockType.Repeat }, MaxBlocks = 2, Best = 2,
                Hint = "「くりかえす」の中に「前に進む」を入れて、回数を 8 にしよう。" },
            new Level {
                Title = "5. 階段をループで", Goal = "ステージ 3 の階段を、ブロック 5 個以内で。",
                Concept = "反復：くりかえすパターンを見つけるのがプログラミングのコツ。「進む・左・進む・右」が 1 セット。",
                Map = new[] { "###G", "##..", "#..#", "S.##" }, StartDir = 1,
                Allowed = Loop, MaxBlocks = 5, Best = 5,
                Hint = "くりかえす 3 回 { 進む, 左を向く, 進む, 右を向く }" },
            new Level {
                Title = "6. ループの中のループ", Goal = "四角い道をぐるっと回ろう（4 個以内）。",
                Concept = "入れ子のループ：ループの中にループを入れられます。「4 マス進んで右」を 4 回。",
                Map = new[] { ".....", ".###.", ".###.", ".###.", "SG..." }, StartDir = 0,
                Allowed = Loop, MaxBlocks = 4, Best = 4,
                Hint = "くりかえす 4 回 { くりかえす 4 回 { 進む }, 右を向く }" },
            new Level {
                Title = "7. もしも壁があったら", Goal = "壁にぶつかったら曲がる、を使ってゴールへ（4 個以内）。",
                Concept = "条件分岐：「もし〜なら A、でなければ B」で、状況によってやることを変えられます。",
                Map = new[] { "S....", "####.", "G...." }, StartDir = 1,
                Allowed = All, MaxBlocks = 4, Best = 4,
                Hint = "ゴールまでくりかえす { もし前が壁なら 右を向く でなければ 進む }" },
            new Level {
                Title = "8. うずまき", Goal = "同じプログラムで、うずまきの道も進めるかな？",
                Concept = "条件分岐 + ループ：条件分岐を使うと、道の形が変わっても同じプログラムで動けます。これが「汎用的な」プログラムです。",
                Map = new[] { "S....", "####.", "..G#.", ".###.", "....." }, StartDir = 1,
                Allowed = All, MaxBlocks = 4, Best = 4,
                Hint = "ステージ 7 と同じ考え方で OK。" },
            new Level {
                Title = "9. 左まわりのうずまき", Goal = "今度は左まわり。どこを変えればいい？",
                Concept = "デバッグ：うまくいかないときは「どこで」「なぜ」失敗したかを観察して直します。ステップ実行が便利！",
                Map = new[] { "....S", ".####", ".#G..", ".###.", "....." }, StartDir = 3,
                Allowed = All, MaxBlocks = 4, Best = 4,
                Hint = "「右を向く」を「左を向く」に変えるだけ。" },
            new Level {
                Title = "10. 大きな階段", Goal = "大きな階段を 5 個以内でのぼろう。",
                Concept = "まとめ：順次・反復・条件分岐の 3 つで、どんなプログラムも作れると言われています。",
                Map = new[] { "######G", "#####..", "####..#", "###..##", "##..###", "#..####", "S.#####" }, StartDir = 1,
                Allowed = All, MaxBlocks = 5, Best = 5,
                Hint = "回数がわからなくても「ゴールまでくりかえす」が使える。" },
            new Level {
                Title = "11. 山菜とり", Goal = "山菜を全部とってからゴールへ（5 個以内）。",
                Concept = "新しい命令：「山菜をとる」は、山菜のあるマスの上で使います。動く命令と組み合わせて、パターンを見つけよう。",
                Map = new[] { "Sv.v.vG" }, StartDir = 1,
                Allowed = PickLoop, MaxBlocks = 5, Best = 4,
                Hint = "くりかえす 3 回 { 進む, 山菜をとる, 進む }" },
            new Level {
                Title = "12. 山菜はどこ？", Goal = "山菜がバラバラ。全部とってゴールへ（4 個以内）。",
                Concept = "条件分岐：「もし 足元に山菜 なら とる」で、山菜がある所だけとれます。「もし」の条件を押して切り替えよう。",
                Map = new[] { "S.vv.v.vG" }, StartDir = 1,
                Allowed = PickAll, MaxBlocks = 4, Best = 4,
                Hint = "ゴールまでくりかえす { 進む, もし 足元に山菜 なら 山菜をとる }" },
            new Level {
                Title = "13. 乳しぼり", Goal = "牛の乳を 3 回しぼってからゴールへ（8 個以内）。",
                Concept = "反復：「乳をしぼる」は牛のほうを向いて使います。3 回しぼるなら「くりかえす 3 回」。しぼりすぎに注意！",
                Map = new[] { "##c##", "S...G" }, StartDir = 1,
                Allowed = MilkLoop, MaxBlocks = 8, Best = 8,
                Hint = "進む, 進む, 左を向く, くりかえす 3 回 { 乳をしぼる }, 右を向く, 進む, 進む" },
            new Level {
                Title = "14. 牛舎めぐり", Goal = "3 頭の牛を 3 回ずつしぼろう（7 個以内）。",
                Concept = "入れ子のループ：「1 頭ぶんの仕事」をループにして、それをさらに牛の数だけくりかえします。",
                Map = new[] { "#c#c#c#", "S.....G" }, StartDir = 1,
                Allowed = MilkLoop, MaxBlocks = 7, Best = 7,
                Hint = "くりかえす 3 回 { 進む, 左を向く, くりかえす 3 回 { 乳をしぼる }, 右を向く, 進む }" },
            new Level {
                Title = "15. 牧場のいちにち", Goal = "山菜をとって、牛の乳もしぼってゴールへ（9 個以内）。",
                Concept = "まとめ：条件分岐を 2 つ使うと、山菜や牛がどこにいても対応できるプログラムになります。",
                Map = new[] { "#c#c##c#", "Sv.vv.vG" }, StartDir = 1,
                Allowed = Farm, MaxBlocks = 9, Best = 9,
                Hint = "ゴールまでくりかえす { 進む, 左を向く, もし 前が牛 なら くりかえす 3 回 { 乳をしぼる }, 右を向く, もし 足元に山菜 なら 山菜をとる }" },
        };
    }

    /// <summary>「じゆうにつくる」モードのマップとプログラムを保存・読み込みする。</summary>
    public static class FreeStage
    {
        const string MapKey = "block_free_map", DirKey = "block_free_dir", ProgKey = "block_free_prog";
        public const int MinSize = 3, MaxSize = 10;
        public static readonly BlockType[] AllBlocks =
            { BlockType.Move, BlockType.TurnLeft, BlockType.TurnRight, BlockType.Repeat, BlockType.UntilGoal, BlockType.IfWall, BlockType.Pick, BlockType.Milk };

        static readonly string[] DefaultMap = { "S......", ".......", ".......", ".......", ".......", ".......", "......G" };

        public static Level NewLevel(string[] map, int dir) => new Level
        {
            Title = "じゆうにつくる",
            Goal = "マップを押して壁やゴールを置き、自由にプログラムを作ろう。",
            Concept = "全部のブロックが使えて、数の制限もありません。自分でステージを作って、友だちに問題を出してみよう！",
            Map = map, StartDir = dir, Allowed = AllBlocks, MaxBlocks = 0, Best = 0, Hint = "",
        };

        public static Level Load()
        {
            var raw = UnityEngine.PlayerPrefs.GetString(MapKey, "");
            var map = raw.Split('/');
            if (!Valid(map)) map = (string[])DefaultMap.Clone();
            return NewLevel(map, UnityEngine.PlayerPrefs.GetInt(DirKey, 1) & 3);
        }

        public static void Save(Level l)
        {
            UnityEngine.PlayerPrefs.SetString(MapKey, string.Join("/", l.Map));
            UnityEngine.PlayerPrefs.SetInt(DirKey, l.StartDir);
            UnityEngine.PlayerPrefs.Save();
        }

        public static string[] Blank(int w, int h)
        {
            var rows = new string[h];
            for (int y = 0; y < h; y++) rows[y] = new string('.', w);
            rows[0] = "S" + rows[0].Substring(1);
            rows[h - 1] = rows[h - 1].Substring(0, w - 1) + "G";
            return rows;
        }

        static bool Valid(string[] map)
        {
            if (map.Length < MinSize || map.Length > MaxSize) return false;
            int w = map[0].Length;
            if (w < MinSize || w > MaxSize || map.Any(r => r.Length != w)) return false;
            string all = string.Concat(map);
            return all.Count(c => c == 'S') == 1 && all.Count(c => c == 'G') == 1 && all.All(c => "#.SGvc".IndexOf(c) >= 0);
        }

        // ---- プログラムの保存（M=進む L=左 R=右 T=山菜をとる K=乳をしぼる P3(...)=くりかえす U(...)=ゴールまで I(...|...)=もし） ----
        public static void SaveProgram(List<Block> program)
        {
            UnityEngine.PlayerPrefs.SetString(ProgKey, Encode(program));
            UnityEngine.PlayerPrefs.Save();
        }

        public static List<Block> LoadProgram()
        {
            try { int i = 0; return Decode(UnityEngine.PlayerPrefs.GetString(ProgKey, ""), ref i); }
            catch { return new List<Block>(); }
        }

        static string Encode(List<Block> list)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var b in list)
                switch (b.Type)
                {
                    case BlockType.Move: sb.Append('M'); break;
                    case BlockType.TurnLeft: sb.Append('L'); break;
                    case BlockType.TurnRight: sb.Append('R'); break;
                    case BlockType.Pick: sb.Append('T'); break;
                    case BlockType.Milk: sb.Append('K'); break;
                    case BlockType.Repeat: sb.Append('P').Append(b.Count).Append('(').Append(Encode(b.Body)).Append(')'); break;
                    case BlockType.UntilGoal: sb.Append('U').Append((int)b.Cond).Append('(').Append(Encode(b.Body)).Append(')'); break;
                    case BlockType.IfWall: sb.Append('I').Append((int)b.Cond).Append('(').Append(Encode(b.Body)).Append('|').Append(Encode(b.Else)).Append(')'); break;
                }
            return sb.ToString();
        }

        static List<Block> Decode(string s, ref int i)
        {
            var list = new List<Block>();
            while (i < s.Length && s[i] != ')' && s[i] != '|')
            {
                char c = s[i++];
                switch (c)
                {
                    case 'M': list.Add(new Block(BlockType.Move)); break;
                    case 'L': list.Add(new Block(BlockType.TurnLeft)); break;
                    case 'R': list.Add(new Block(BlockType.TurnRight)); break;
                    case 'T': list.Add(new Block(BlockType.Pick)); break;
                    case 'K': list.Add(new Block(BlockType.Milk)); break;
                    case 'P':
                    {
                        int n = 0;
                        while (char.IsDigit(s[i])) n = n * 10 + (s[i++] - '0');
                        i++; // (
                        var b = new Block(BlockType.Repeat) { Count = System.Math.Max(1, System.Math.Min(20, n)) };
                        b.Body = Decode(s, ref i); i++; // )
                        list.Add(b); break;
                    }
                    case 'U':
                    {
                        var b = new Block(BlockType.UntilGoal);
                        ReadCond(s, ref i, b);
                        i++;
                        b.Body = Decode(s, ref i); i++;
                        list.Add(b); break;
                    }
                    case 'I':
                    {
                        var b = new Block(BlockType.IfWall);
                        ReadCond(s, ref i, b);
                        i++;
                        b.Body = Decode(s, ref i); i++; // |
                        b.Else = Decode(s, ref i); i++; // )
                        list.Add(b); break;
                    }
                    default: throw new System.FormatException();
                }
            }
            return list;
        }

        /// <summary>条件番号を読む（古い保存データには無いので、無ければ初期値のまま）。</summary>
        static void ReadCond(string s, ref int i, Block b)
        {
            if (i < s.Length && char.IsDigit(s[i]))
            {
                int c = s[i++] - '0';
                if (c < Block.CondCount) b.Cond = (Cond)c;
            }
        }
    }

    public class Note { public string Title, Body; }

    public static class Notes
    {
        public static readonly List<Note> Chapters = new List<Note>
        {
            new Note { Title = "プログラムとは", Body =
"プログラムは、コンピュータへの「命令の手順書」です。\nコンピュータは、書かれたとおりにしか動きません。気をきかせてはくれません。\nだから「何を」「どの順番で」やるかを、はっきり・正確に書く必要があります。\n\nこのゲームでは、ブロックを組み立ててロボットへの手順書を作ります。" },
            new Note { Title = "順次（じゅんじ）", Body =
"命令を上から順番に 1 つずつ実行することを「順次処理」といいます。\n\n例: 朝のしたく\n  1. 起きる  2. 顔を洗う  3. 着替える  4. 朝ごはんを食べる\n\n順番を変えると結果が変わります（着替えてから顔を洗うと服がぬれるかも）。\nプログラムも同じで、順番がとても大切です。" },
            new Note { Title = "反復（はんぷく）・ループ", Body =
"同じことを何度もくりかえすことを「反復」または「ループ」といいます。\n\n・回数が決まっている：くりかえす N 回\n・終わる条件が決まっている：ゴールまでくりかえす\n\nループを使うと、プログラムが短く、読みやすく、直しやすくなります。\n「同じパターンが出てきたらループにできないか？」と考えるクセをつけよう。\n\n注意: 終わらないループ（無限ループ）に気をつけよう。" },
            new Note { Title = "条件分岐（じょうけんぶんき）", Body =
"状況によってやることを変えることを「条件分岐」といいます。\n\n  もし 雨 なら 傘を持つ\n  でなければ 帽子をかぶる\n\nロボットなら「もし 前が壁 なら 曲がる、でなければ 進む」。\nブロックの「前が壁」の部分を押すと、右が壁・左が道・ゴール などに条件を切り替えられます。\n条件分岐とループを組み合わせると、道の形が変わっても動けるプログラムが作れます。" },
            new Note { Title = "デバッグ", Body =
"プログラムの間違い（バグ）を見つけて直すことを「デバッグ」といいます。\nプロのプログラマーも、時間の多くをデバッグに使っています。失敗は普通のことです！\n\nデバッグのコツ:\n 1. 「1 ステップ」ボタンで 1 つずつ動かして観察する\n 2. どのブロックで思っていた動きと違ったかを見つける\n 3. なぜそうなったかを考えて、1 か所ずつ直す" },
            new Note { Title = "牧場のしごと", Body =
"ステージ 11 からは、ロボットが牧場で働きます。\n\n・山菜をとる … 山菜のあるマスの上で使う\n・乳をしぼる … 牛のほうを向いて使う（1 頭 3 回まで）\n\n牛のいるマスには入れません。「前が牛」「足元に山菜」の条件を「もし」に使うと、\n山菜や牛がどこにあっても動けるプログラムが作れます。\n\n「何回しぼる？」「どこでとる？」と、命令の回数と場所を考えるのがポイントです。" },
            new Note { Title = "SQL とのつながり", Body =
"SQL も「コンピュータへの命令」ですが、書き方が少し違います。\n\n・ブロックプログラミング … 「どうやって」動くかを手順で書く（手続き型）\n・SQL … 「何が欲しいか」を書くと、やり方はデータベースが考えてくれる（宣言型）\n\nでも考え方は共通しています。\n ・WHERE は条件分岐に似ている（条件に合う行だけ選ぶ）\n ・SELECT はすべての行に対してくりかえし処理をしているようなもの\n両方を学ぶと、プログラムの考え方がもっとよくわかります。" },
        };
    }
}
