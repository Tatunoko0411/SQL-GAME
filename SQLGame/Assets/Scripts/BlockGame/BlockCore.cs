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
                case Cond.WallAhead: return "まえが かべ";
                case Cond.WallRight: return "みぎが かべ";
                case Cond.WallLeft: return "ひだりが かべ";
                case Cond.PathAhead: return "まえが みち";
                case Cond.PathRight: return "みぎが みち";
                case Cond.PathLeft: return "ひだりが みち";
                case Cond.AtGoal: return "ゴール";
                case Cond.Sansai: return "あしもとに さんさい";
                case Cond.CowAhead: return "まえが うし";
            }
            return c.ToString();
        }

        public bool IsContainer => Type == BlockType.Repeat || Type == BlockType.UntilGoal || Type == BlockType.IfWall;

        public static string Label(BlockType t)
        {
            switch (t)
            {
                case BlockType.Move: return "まえに すすむ";
                case BlockType.TurnLeft: return "ひだりを むく";
                case BlockType.TurnRight: return "みぎを むく";
                case BlockType.Repeat: return "くりかえす (なんかい)";
                case BlockType.UntilGoal: return "ゴールまで くりかえす";
                case BlockType.IfWall: return "もし まえが かべ なら";
                case BlockType.Pick: return "さんさいを とる";
                case BlockType.Milk: return "ちちを しぼる";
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
            if (Cows.ContainsKey(Ahead)) { Crashed = true; Fail = "うしに ぶつかったよ。うしの いる ところには はいれないよ。"; return; }
            if (WallAhead) { Crashed = true; return; }
            X += DX[Dir]; Y += DY[Dir];
            Visited.Add((X, Y));
        }

        public void Pick()
        {
            if (!Sansai.Remove((X, Y))) { Fail = "ここには さんさいが ないよ。さんさいの ある ところで とろうね。"; return; }
            Picked++;
        }

        public void Milk()
        {
            var a = Ahead;
            if (!Cows.TryGetValue(a, out int n)) { Fail = "まえに うしが いないよ。うしの ほうを むいてから しぼろうね。"; return; }
            if (n >= MilkPerCow) { Fail = $"この うしは もう ちちが でないよ（1 とう {MilkPerCow} かいまで）。しぼりすぎだよ。"; return; }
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
                            if (++loops > MaxLoops) { Error = "くりかえしが おわらないよ（ずっと まわっているよ）"; yield break; }
                            int before = w.Steps;
                            foreach (var x in Exec(b.Body)) yield return x;
                            if (!Finished && w.Steps == before) { Error = "くりかえしの なかで ロボットが うごいていないよ（ずっと まわっているよ）"; yield break; }
                        }
                        break;
                    case BlockType.IfWall:
                        foreach (var x in Exec(w.Check(b.Cond) ? b.Body : b.Else)) yield return x;
                        break;
                }
                if (w.Steps > MaxActions) { Error = "うごきが おおすぎるよ（ずっと まわっているかも？）"; yield break; }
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
                Title = "1. はじめの いっぽ", Goal = "ロボットを ゴールまで うごかそう。",
                Concept = "じゅんばん：プログラムは うえから じゅんばんに ひとつずつ うごくよ。",
                Map = new[] { "S..G" }, StartDir = 1,
                Allowed = new[] { BlockType.Move }, Best = 3,
                Hint = "「まえに すすむ」を 3つ ならべよう。" },
            new Level {
                Title = "2. むきを かえる", Goal = "かどを まがって ゴールへ いこう。",
                Concept = "じゅんばん：めいれいの「じゅんばん」が たいせつだよ。じゅんばんを かえると けっかも かわるよ。",
                Map = new[] { "..G", "...", "S.." }, StartDir = 1,
                Allowed = Basic, Best = 5,
                Hint = "みぎに 2 マス すすんでから、ひだりを むいて 2 マス すすもう。" },
            new Level {
                Title = "3. かいだんを のぼる", Goal = "かいだんを のぼって ゴールへ いこう。",
                Concept = "じゅんばん：ながい プログラムも、ちいさな うごきの あつまりだよ。おなじ うごきが なんども でてくるのに きづいたかな？",
                Map = new[] { "###G", "##..", "#..#", "S.##" }, StartDir = 1,
                Allowed = Basic, Best = 11,
                Hint = "すすむ、ひだり、すすむ、みぎ、を くりかえすよ。" },
            new Level {
                Title = "4. くりかえし", Goal = "ながい みちを、ブロック 2こで すすもう。",
                Concept = "くりかえし：おなじ めいれいを なんども かくかわりに「くりかえす」を つかうと みじかく かけるよ。",
                Map = new[] { "S.......G" }, StartDir = 1,
                Allowed = new[] { BlockType.Move, BlockType.Repeat }, MaxBlocks = 2, Best = 2,
                Hint = "「くりかえす」の なかに「まえに すすむ」を いれて、かいすうを 8に しよう。" },
            new Level {
                Title = "5. かいだんを くりかえしで", Goal = "ステージ 3の かいだんを、ブロック 5こ いないで いこう。",
                Concept = "くりかえし：おなじ かたちを みつけるのが コツだよ。「すすむ・ひだり・すすむ・みぎ」が 1セットだよ。",
                Map = new[] { "###G", "##..", "#..#", "S.##" }, StartDir = 1,
                Allowed = Loop, MaxBlocks = 5, Best = 5,
                Hint = "くりかえす 3かい { すすむ, ひだりを むく, すすむ, みぎを むく }" },
            new Level {
                Title = "6. くりかえしの なかの くりかえし", Goal = "しかくい みちを ぐるっと まわろう（4こ いない）。",
                Concept = "くりかえしの なかに くりかえしを いれられるよ。「4マス すすんで みぎ」を 4かい やるよ。",
                Map = new[] { ".....", ".###.", ".###.", ".###.", "SG..." }, StartDir = 0,
                Allowed = Loop, MaxBlocks = 4, Best = 4,
                Hint = "くりかえす 4かい { くりかえす 4かい { すすむ }, みぎを むく }" },
            new Level {
                Title = "7. もしも かべが あったら", Goal = "かべに ぶつかりそうなら まがる、を つかって ゴールへ（4こ いない）。",
                Concept = "もしも：「もし〜なら A、ちがうなら B」で、ようすに あわせて やることを かえられるよ。",
                Map = new[] { "S....", "####.", "G...." }, StartDir = 1,
                Allowed = All, MaxBlocks = 4, Best = 4,
                Hint = "ゴールまで くりかえす { もし まえが かべ なら みぎを むく ちがうなら すすむ }" },
            new Level {
                Title = "8. うずまき", Goal = "おなじ プログラムで、うずまきの みちも すすめるかな？",
                Concept = "もしも ＋ くりかえし：「もしも」を つかうと、みちの かたちが かわっても おなじ プログラムで うごけるよ。すごいね！",
                Map = new[] { "S....", "####.", "..G#.", ".###.", "....." }, StartDir = 1,
                Allowed = All, MaxBlocks = 4, Best = 4,
                Hint = "ステージ 7と おなじ かんがえかたで だいじょうぶ。" },
            new Level {
                Title = "9. ひだりまわりの うずまき", Goal = "こんどは ひだりまわり。どこを かえれば いいかな？",
                Concept = "まちがいなおし：うまくいかない ときは「どこで」「なんで」しっぱいしたか よく みて なおそうね。「1 ステップ」が べんりだよ！",
                Map = new[] { "....S", ".####", ".#G..", ".###.", "....." }, StartDir = 3,
                Allowed = All, MaxBlocks = 4, Best = 4,
                Hint = "「みぎを むく」を「ひだりを むく」に かえるだけだよ。" },
            new Level {
                Title = "10. おおきな かいだん", Goal = "おおきな かいだんを 5こ いないで のぼろう。",
                Concept = "まとめ：じゅんばん・くりかえし・もしも の 3つで、いろんな プログラムが つくれるよ。",
                Map = new[] { "######G", "#####..", "####..#", "###..##", "##..###", "#..####", "S.#####" }, StartDir = 1,
                Allowed = All, MaxBlocks = 5, Best = 5,
                Hint = "なんかいか わからなくても「ゴールまで くりかえす」が つかえるよ。" },
            new Level {
                Title = "11. さんさいとり", Goal = "さんさいを ぜんぶ とってから ゴールへ（5こ いない）。",
                Concept = "あたらしい めいれい：「さんさいを とる」は、さんさいの ある ところで つかうよ。おなじ かたちを みつけてみよう。",
                Map = new[] { "Sv.v.vG" }, StartDir = 1,
                Allowed = PickLoop, MaxBlocks = 5, Best = 4,
                Hint = "くりかえす 3かい { すすむ, さんさいを とる, すすむ }" },
            new Level {
                Title = "12. さんさいは どこ？", Goal = "さんさいが ばらばらだよ。ぜんぶ とって ゴールへ（4こ いない）。",
                Concept = "もしも：「もし あしもとに さんさい なら とる」で、さんさいが ある ところだけ とれるよ。「もし」の じょうけんを おすと かえられるよ。",
                Map = new[] { "S.vv.v.vG" }, StartDir = 1,
                Allowed = PickAll, MaxBlocks = 4, Best = 4,
                Hint = "ゴールまで くりかえす { すすむ, もし あしもとに さんさい なら さんさいを とる }" },
            new Level {
                Title = "13. ちちしぼり", Goal = "うしの ちちを 3かい しぼってから ゴールへ（8こ いない）。",
                Concept = "くりかえし：「ちちを しぼる」は うしの ほうを むいて つかうよ。3かい しぼるなら「くりかえす 3かい」だよ。しぼりすぎに きをつけてね！",
                Map = new[] { "##c##", "S...G" }, StartDir = 1,
                Allowed = MilkLoop, MaxBlocks = 8, Best = 8,
                Hint = "すすむ, すすむ, ひだりを むく, くりかえす 3かい { ちちを しぼる }, みぎを むく, すすむ, すすむ" },
            new Level {
                Title = "14. うしごやを まわろう", Goal = "3とうの うしを 3かいずつ しぼろう（7こ いない）。",
                Concept = "くりかえしの なかの くりかえし：「1とうぶんの おしごと」を くりかえしに して、それを うしの かずだけ くりかえすよ。",
                Map = new[] { "#c#c#c#", "S.....G" }, StartDir = 1,
                Allowed = MilkLoop, MaxBlocks = 7, Best = 7,
                Hint = "くりかえす 3かい { すすむ, ひだりを むく, くりかえす 3かい { ちちを しぼる }, みぎを むく, すすむ }" },
            new Level {
                Title = "15. ぼくじょうの いちにち", Goal = "さんさいを とって、うしの ちちも しぼって ゴールへ（9こ いない）。",
                Concept = "まとめ：「もしも」を 2つ つかうと、さんさいや うしが どこに いても うごける プログラムに なるよ。",
                Map = new[] { "#c#c##c#", "Sv.vv.vG" }, StartDir = 1,
                Allowed = Farm, MaxBlocks = 9, Best = 9,
                Hint = "ゴールまで くりかえす { すすむ, ひだりを むく, もし まえが うし なら くりかえす 3かい { ちちを しぼる }, みぎを むく, もし あしもとに さんさい なら さんさいを とる }" },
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
            Title = "じゆうに つくる",
            Goal = "マップを おして かべや ゴールを おいて、すきな プログラムを つくろう。",
            Concept = "ぜんぶの ブロックが つかえるよ。かずの きまりも ないよ。じぶんで ステージを つくって、ともだちに もんだいを だしてみよう！",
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
            new Note { Title = "プログラムって なに？", Body =
"プログラムは、コンピュータに「こうしてね」と つたえる めいれいの ならびだよ。\nコンピュータは、かいてある とおりにしか うごかないよ。\nだから「なにを」「どの じゅんばんで」やるのか、はっきり かいて あげようね。\n\nこのゲームでは、ブロックを ならべて、ロボットに おしえて あげるよ。" },
            new Note { Title = "じゅんばん", Body =
"めいれいを うえから じゅんばんに ひとつずつ やる ことを「じゅんばん」と いうよ。\n\nたとえば あさの したく:\n  1. おきる  2. かおを あらう  3. きがえる  4. あさごはんを たべる\n\nじゅんばんが かわると、けっかも かわるよ（きがえてから かおを あらうと ふくが ぬれちゃうね）。\nプログラムも おなじで、じゅんばんが とっても だいじだよ。" },
            new Note { Title = "くりかえし", Body =
"おなじ ことを なんども やる ことを「くりかえし」と いうよ。\n\n・なんかいか きまっている：くりかえす ○かい\n・おわる ところが きまっている：ゴールまで くりかえす\n\nくりかえしを つかうと、プログラムが みじかく なって、よみやすく なるよ。\n「おなじ かたちが でてきたら、くりかえしに できないかな？」と かんがえて みよう。\n\nきをつけて: おわらない くりかえしに ならないようにね。" },
            new Note { Title = "もしも", Body =
"ようすに あわせて やる ことを かえる ことを「もしも」と いうよ。\n\n  もし あめ なら かさを もつ\n  ちがうなら ぼうしを かぶる\n\nロボットなら「もし まえが かべ なら まがる、ちがうなら すすむ」だよ。\nブロックの「まえが かべ」の ところを おすと、みぎが かべ・ひだりが みち・ゴール などに かえられるよ。\n「もしも」と「くりかえし」を いっしょに つかうと、みちの かたちが かわっても うごく プログラムが つくれるよ。" },
            new Note { Title = "まちがいなおし（デバッグ）", Body =
"プログラムの まちがい（バグ）を みつけて なおす ことを「デバッグ」と いうよ。\nプログラムを つくる おとなも、まちがいなおしに たくさん じかんを つかうよ。しっぱいしても だいじょうぶ！\n\nコツ:\n 1. 「1 ステップ」ボタンで ひとつずつ うごかして みる\n 2. どの ブロックで おもった うごきと ちがったか さがす\n 3. なんでかな？と かんがえて、ひとつずつ なおす" },
            new Note { Title = "ぼくじょうの おしごと", Body =
"ステージ 11からは、ロボットが ぼくじょうで はたらくよ。\n\n・さんさいを とる … さんさいの ある ところで つかうよ\n・ちちを しぼる … うしの ほうを むいて つかうよ（1とう 3かいまで）\n\nうしの いる ところには はいれないよ。「まえが うし」「あしもとに さんさい」を「もし」に つかうと、\nさんさいや うしが どこに いても うごく プログラムが つくれるよ。\n\n「なんかい しぼるかな？」「どこで とるかな？」と かんがえて みてね。" },
            new Note { Title = "SQL と おなじところ", Body =
"SQL も コンピュータに「こうしてね」と つたえる ものだよ。でも、かきかたが ちょっと ちがうよ。\n\n・ブロック … 「どうやって うごくか」を じゅんばんに かくよ\n・SQL … 「なにが ほしいか」を かくと、やりかたは データベースが かんがえて くれるよ\n\nでも、にている ところも あるよ。\n ・WHERE は「もしも」に にているよ（あう ものだけ えらぶよ）\n ・SELECT は ぜんぶの ぎょうに くりかえしを しているようなものだよ\nりょうほう まなぶと、プログラムの かんがえかたが もっと わかるよ。" },
        };
    }
}
