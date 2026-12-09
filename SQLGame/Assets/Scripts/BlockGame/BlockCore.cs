using System.Collections.Generic;
using System.Linq;

namespace BlockGame
{
    public enum BlockType { Move, TurnLeft, TurnRight, Repeat, UntilGoal, IfWall }

    public class Block
    {
        public BlockType Type;
        public int Count = 3;
        public List<Block> Body = new List<Block>();
        public List<Block> Else = new List<Block>();

        public Block(BlockType t) { Type = t; }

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
        public string[] Map;     // '#'=壁 '.'=道 'S'=スタート 'G'=ゴール
        public int StartDir;     // 0=上 1=右 2=下 3=左
        public BlockType[] Allowed;
        public int MaxBlocks;    // 0 = 制限なし
        public int Best;         // 最少ブロック数（評価3の基準）
        public string Hint;
    }

    public class World
    {
        static readonly int[] DX = { 0, 1, 0, -1 }, DY = { -1, 0, 1, 0 };
        public readonly int W, H;
        readonly bool[,] wall;
        public int X, Y, Dir, GX, GY, Steps;
        public bool Crashed;
        public readonly List<(int x, int y)> Visited = new List<(int, int)>();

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
                }
            Dir = l.StartDir;
            Visited.Add((X, Y));
        }

        public bool IsWall(int x, int y) => x < 0 || y < 0 || x >= W || y >= H || wall[x, y];
        public bool WallAhead => IsWall(X + DX[Dir], Y + DY[Dir]);
        public bool AtGoal => X == GX && Y == GY;

        public void Move()
        {
            if (WallAhead) { Crashed = true; return; }
            X += DX[Dir]; Y += DY[Dir];
            Visited.Add((X, Y));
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

        bool Finished => w.AtGoal || w.Crashed || Error != null;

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
                    case BlockType.Repeat:
                        for (int i = 0; i < b.Count && !Finished; i++)
                            foreach (var x in Exec(b.Body)) yield return x;
                        break;
                    case BlockType.UntilGoal:
                        while (!Finished)
                        {
                            if (++loops > MaxLoops) { Error = "くりかえしが終わりません（無限ループ）"; yield break; }
                            int before = w.Steps;
                            foreach (var x in Exec(b.Body)) yield return x;
                            if (!Finished && w.Steps == before) { Error = "くりかえしの中でロボットが何も動いていません（無限ループ）"; yield break; }
                        }
                        break;
                    case BlockType.IfWall:
                        foreach (var x in Exec(w.WallAhead ? b.Body : b.Else)) yield return x;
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
        };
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
"状況によってやることを変えることを「条件分岐」といいます。\n\n  もし 雨 なら 傘を持つ\n  でなければ 帽子をかぶる\n\nロボットなら「もし 前が壁 なら 曲がる、でなければ 進む」。\n条件分岐とループを組み合わせると、道の形が変わっても動けるプログラムが作れます。" },
            new Note { Title = "デバッグ", Body =
"プログラムの間違い（バグ）を見つけて直すことを「デバッグ」といいます。\nプロのプログラマーも、時間の多くをデバッグに使っています。失敗は普通のことです！\n\nデバッグのコツ:\n 1. 「1 ステップ」ボタンで 1 つずつ動かして観察する\n 2. どのブロックで思っていた動きと違ったかを見つける\n 3. なぜそうなったかを考えて、1 か所ずつ直す" },
            new Note { Title = "SQL とのつながり", Body =
"SQL も「コンピュータへの命令」ですが、書き方が少し違います。\n\n・ブロックプログラミング … 「どうやって」動くかを手順で書く（手続き型）\n・SQL … 「何が欲しいか」を書くと、やり方はデータベースが考えてくれる（宣言型）\n\nでも考え方は共通しています。\n ・WHERE は条件分岐に似ている（条件に合う行だけ選ぶ）\n ・SELECT はすべての行に対してくりかえし処理をしているようなもの\n両方を学ぶと、プログラムの考え方がもっとよくわかります。" },
        };
    }
}
