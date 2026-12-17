using System.Collections.Generic;

namespace SqlGame
{
    /// <summary>教科書の 1 章。Examples は「試す」ボタンで実際にデータベースで実行できる。</summary>
    public class Chapter
    {
        public string Title;
        public string Body;
        public string Syntax;
        public List<(string sql, string note)> Examples = new List<(string, string)>();
        public string Point;          // 覚えておきたいポイント・よくある間違い
        public int[] Stages;          // 対応するステージ番号（0始まり）
    }

    public static class Textbook
    {
        public static readonly List<Chapter> Chapters = new List<Chapter>
        {
            new Chapter {
                Title = "第0章 データベースと SQL",
                Body =
"データベースは、たくさんの データを「ひょう」の かたちで きれいに しまっておく はこだよ。\n" +
"ひょうは Excel の シートみたいな ものだよ。たてに ならんだ ところを「れつ」、よこに ならんだ 1つぶんを「ぎょう」と いうよ。\n\n" +
"SQL は、データベースに「これを みせてね」「これを ふやしてね」と おねがいする ことばだよ。\n" +
"このゲームには 3つの ひょうが あるよ。\n" +
"・customers（おきゃくさん）: id, name(なまえ), age(ねんれい), city(まち)\n" +
"・products（しなもの）: id, name(しなものの なまえ), category(しゅるい), price(ねだん)\n" +
"・orders（ちゅうもん）: id, customer_id(だれが), product_id(なにを), quantity(いくつ)",
                Syntax = "SQL の 4つの きほんの めいれい\nSELECT … とりだす / INSERT … ふやす\nUPDATE … かきかえる / DELETE … けす",
                Point = "SELECT などの ことばは、おおきい もじでも ちいさい もじでも だいじょうぶだよ。\nさいごの ; は なくても いいよ。\nもじは '東京' のように ' ' (シングルクォート) で かこむよ。",
                Stages = new int[0] },

            new Chapter {
                Title = "第1章 SELECT：データを とりだす",
                Body = "SELECT は、ひょうから データを とりだす めいれいだよ。\nSELECT の あとに「どの れつを」、FROM の あとに「どの ひょうから」を かくよ。\nぜんぶの れつが ほしい ときは * （ほしじるし）を つかうよ。",
                Syntax = "SELECT れつ1, れつ2 FROM ひょう;\nSELECT * FROM ひょう;",
                Examples = {
                    ("SELECT * FROM customers;", "おきゃくさんの ひょうを ぜんぶ みる"),
                    ("SELECT name, age FROM customers;", "なまえと ねんれいだけ みる"),
                    ("SELECT name, price * 2 AS double_price FROM products;", "けいさんも できるよ。AS で れつに なまえを つけられるよ") },
                Point = "れつの なまえは てん（,）で わけるよ。さいごの れつの うしろには てんを つけないよ。",
                Stages = new[] { 0, 1 } },

            new Chapter {
                Title = "第2章 WHERE：じょうけんで えらぶ",
                Body = "WHERE を つかうと、じょうけんに あう ぎょうだけ とりだせるよ。\nじょうけんには、くらべる しるしを つかうよ。",
                Syntax = "SELECT れつ FROM ひょう WHERE じょうけん;\n\n=  おなじ      <>  ちがう\n>  より おおきい   <  より ちいさい（みまん）\n>= いじょう         <= いか",
                Examples = {
                    ("SELECT * FROM customers WHERE city = '東京';", "とうきょうに すんでいる ひと"),
                    ("SELECT name, age FROM customers WHERE age >= 30;", "30さい いじょう"),
                    ("SELECT name, price FROM products WHERE price < 200;", "200えん より やすい しなもの") },
                Point = "「いじょう・いか」は = が つくよ（>=, <=）。「より おおきい・みまん」には つかないよ（>, <）。\nもじは かならず ' ' で かこもう。すうじは かこまないよ。",
                Stages = new[] { 2, 3 } },

            new Chapter {
                Title = "第3章 AND / OR / IN / BETWEEN：じょうけんを あわせる",
                Body = "じょうけんを いくつか あわせるときは AND（かつ）と OR（または）を つかうよ。\n「この なかの どれか」は IN、「この はんい」は BETWEEN で みじかく かけるよ。",
                Syntax = "じょうけん1 AND じょうけん2   … りょうほう あてはまる\nじょうけん1 OR じょうけん2    … どちらか あてはまる\nれつ IN (あたい1, あたい2) … どれかに あう\nれつ BETWEEN A AND B … A いじょう B いか",
                Examples = {
                    ("SELECT * FROM products WHERE category = '食品' AND price < 300;", "食品で、300えん より やすい"),
                    ("SELECT name, city FROM customers WHERE city = '大阪' OR city = '福岡';", "おおさか または ふくおか"),
                    ("SELECT name, city FROM customers WHERE city IN ('大阪', '福岡');", "うえと おなじ けっかを IN で"),
                    ("SELECT name, age FROM customers WHERE age BETWEEN 20 AND 30;", "20〜30さい") },
                Point = "AND と OR を まぜる ときは ( ) で かこんで、じゅんばんを はっきりさせよう。\nれい: WHERE (city = '東京' OR city = '大阪') AND age < 30",
                Stages = new[] { 4, 5 } },

            new Chapter {
                Title = "第4章 ORDER BY / LIMIT：ならべかえと かず",
                Body = "ORDER BY で けっかを ならべかえられるよ。ASC は ちいさい じゅん（かかなくても いいよ）、DESC は おおきい じゅんだよ。\nLIMIT で、はじめから いくつだけ とるか きめられるよ。「1ばんから 3ばんまで」みたいな ときに べんりだよ。",
                Syntax = "SELECT れつ FROM ひょう ORDER BY れつ [ASC | DESC] LIMIT かず;",
                Examples = {
                    ("SELECT name, price FROM products ORDER BY price;", "やすい じゅん"),
                    ("SELECT name, price FROM products ORDER BY price DESC;", "たかい じゅん"),
                    ("SELECT name, price FROM products ORDER BY price DESC LIMIT 3;", "たかい じゅんで 3つ"),
                    ("SELECT name, city, age FROM customers ORDER BY city, age DESC;", "まちの じゅん、おなじ まちなら ねんれいの たかい じゅん") },
                Point = "かく じゅんばんは きまっているよ: SELECT、FROM、WHERE、GROUP BY、HAVING、ORDER BY、LIMIT の じゅんだよ。",
                Stages = new[] { 6, 7 } },

            new Chapter {
                Title = "第5章 LIKE：だいたいで さがす",
                Body = "LIKE を つかうと「〜で はじまる」「〜が はいっている」のように、だいたいで さがせるよ。\nとくべつな しるし（ワイルドカード）を つかうよ。",
                Syntax = "れつ LIKE 'かたち'\n\n%  … なんでも いくつでも（0こでも いいよ）\n_  … ちょうど 1もじ",
                Examples = {
                    ("SELECT name FROM customers WHERE name LIKE '%子';", "「子」で おわる"),
                    ("SELECT name FROM customers WHERE name LIKE '佐%';", "「佐」で はじまる"),
                    ("SELECT name FROM products WHERE name LIKE '%ン%';", "「ン」が はいっている"),
                    ("SELECT name FROM products WHERE name LIKE '__';", "ちょうど 2もじ") },
                Point = "'%子' は「子で おわる」、'子%' は「子で はじまる」、'%子%' は「子が はいっている」だよ。",
                Stages = new[] { 8 } },

            new Chapter {
                Title = "第6章 DISTINCT：おなじ ものを まとめる",
                Body = "DISTINCT を SELECT の すぐ あとに かくと、おなじ ぎょうが 1つに まとまるよ。",
                Syntax = "SELECT DISTINCT れつ FROM ひょう;",
                Examples = {
                    ("SELECT city FROM customers;", "おなじ ものが いくつも でる"),
                    ("SELECT DISTINCT city FROM customers;", "おなじ ものは 1つだけ"),
                    ("SELECT DISTINCT category FROM products;", "しなものの しゅるいの いちらん") },
                Point = "DISTINCT は SELECT の すぐ うしろに かくよ。れつの なまえの うしろじゃ ないよ。",
                Stages = new[] { 9 } },

            new Chapter {
                Title = "第7章 かぞえる・たす：COUNT / SUM / AVG / MAX / MIN",
                Body = "これらの ことばは、たくさんの ぎょうを まとめて 1つの あたいに するよ。",
                Syntax = "COUNT(*)  … ぎょうの かず\nSUM(れつ)   … ごうけい\nAVG(れつ)   … へいきん\nMAX(れつ)   … いちばん おおきい\nMIN(れつ)   … いちばん ちいさい",
                Examples = {
                    ("SELECT COUNT(*) FROM customers;", "おきゃくさんの 人数"),
                    ("SELECT SUM(quantity) FROM orders;", "ちゅうもんされた かずの ごうけい"),
                    ("SELECT AVG(price) FROM products;", "ねだんの へいきん"),
                    ("SELECT MAX(price), MIN(price) FROM products;", "いちばん たかい ねだんと いちばん やすい ねだん"),
                    ("SELECT COUNT(*) FROM customers WHERE city = '東京';", "WHERE と いっしょに: とうきょうの 人数") },
                Point = "WHERE の なかでは、かぞえる ことばは つかえないよ（だい8しょうの HAVING を つかうよ）。",
                Stages = new[] { 10, 11 } },

            new Chapter {
                Title = "第8章 GROUP BY / HAVING：なかまごとに かぞえる",
                Body = "GROUP BY を つかうと、おなじ あたいの ぎょうを なかまに まとめて、なかまごとに かぞえられるよ。\n「まちごとの 人数」「しゅるいごとの へいきんの ねだん」などが わかるよ。\nかぞえた あとの けっかに じょうけんを つけたい ときは、WHERE じゃなくて HAVING を つかうよ。",
                Syntax = "SELECT れつ, かぞえることば FROM ひょう\nGROUP BY れつ\nHAVING かぞえた あとの じょうけん;",
                Examples = {
                    ("SELECT city, COUNT(*) FROM customers GROUP BY city;", "まちごとの 人数"),
                    ("SELECT category, AVG(price) FROM products GROUP BY category;", "しゅるいごとの へいきんの ねだん"),
                    ("SELECT category, AVG(price) FROM products GROUP BY category HAVING AVG(price) > 1000;", "へいきんが 1000えんより たかい しゅるいだけ"),
                    ("SELECT city, COUNT(*) FROM customers GROUP BY city HAVING COUNT(*) >= 2;", "2人 いじょう いる まち") },
                Point = "WHERE … なかまに する「まえ」に ぎょうを えらぶよ\nHAVING … なかまに した「あと」の けっかを えらぶよ",
                Stages = new[] { 12, 13 } },

            new Chapter {
                Title = "第9章 JOIN：ひょうを つなぐ",
                Body = "orders の ひょうには customer_id（おきゃくさんの ばんごう）しか なくて、なまえは わからないよ。\nJOIN を つかうと、customers の id と むすびつけて、なまえも いっしょに みせられるよ。\nおなじ れつの なまえが ふたつの ひょうに ある ときは「ひょうの なまえ.れつの なまえ」と かくよ。\nひょうに みじかい あだ名（エイリアス）を つけると、らくに かけるよ。",
                Syntax = "SELECT れつ FROM ひょうA\nJOIN ひょうB ON ひょうA.れつ = ひょうB.れつ;\n\nLEFT JOIN … あいてが みつからない ぎょうも のこす",
                Examples = {
                    ("SELECT customers.name, orders.quantity FROM orders JOIN customers ON orders.customer_id = customers.id;", "だれが いくつ ちゅうもんしたか"),
                    ("SELECT c.name, p.name, o.quantity FROM orders o JOIN customers c ON o.customer_id = c.id JOIN products p ON o.product_id = p.id;", "あだ名を つかって 3つの ひょうを つなぐ"),
                    ("SELECT c.name, o.id FROM customers c LEFT JOIN orders o ON o.customer_id = c.id;", "LEFT JOIN: ちゅうもんして いない ひとも みせる（NULL）") },
                Point = "ON には「どの れつと どの れつが おなじ ものか」を かくよ。\nれい: orders.customer_id は customers.id の ことだよ。",
                Stages = new[] { 14, 15 } },

            new Chapter {
                Title = "第10章 JOIN と かぞえるの あわせわざ",
                Body = "JOIN で つないだ あとに GROUP BY を すると、「ひとごとの ごうけいの かず」のような ことが わかるよ。\nAS で つけた あだ名は ORDER BY でも つかえるよ。",
                Syntax = "SELECT c.name, SUM(o.quantity) AS total\nFROM orders o JOIN customers c ON o.customer_id = c.id\nGROUP BY c.name ORDER BY total DESC;",
                Examples = {
                    ("SELECT c.name, SUM(o.quantity) AS total FROM orders o JOIN customers c ON o.customer_id = c.id GROUP BY c.name ORDER BY total DESC;", "ひとごとの ちゅうもんの かずの ランキング"),
                    ("SELECT p.category, SUM(o.quantity * p.price) AS sales FROM orders o JOIN products p ON o.product_id = p.id GROUP BY p.category;", "しゅるいごとの うりあげ") },
                Point = "SQL を くみたてる コツ: まず FROM / JOIN で ざいりょうを そろえて、WHERE で えらんで、GROUP BY で まとめて、さいごに SELECT で みせる れつを きめよう。",
                Stages = new[] { 16 } },

            new Chapter {
                Title = "第11章 INSERT / UPDATE / DELETE：データを かえる",
                Body = "データを ふやす・かえる・けす めいれいだよ。\nこのゲームでは もんだいごとに データベースが もとに もどるから、あんしんして ためせるよ。\n（フリーSQL モードでは かえた ものが のこるよ。「リセット」で もとに もどせるよ）",
                Syntax = "INSERT INTO ひょう (れつ1, れつ2) VALUES (あたい1, あたい2);\nUPDATE ひょう SET れつ = あたい WHERE じょうけん;\nDELETE FROM ひょう WHERE じょうけん;",
                Examples = {
                    ("INSERT INTO customers (id, name, age, city) VALUES (9, '新井翔', 24, '京都');", "おきゃくさんを ふやす（けっかは メッセージだけ）"),
                    ("UPDATE products SET price = price + 100 WHERE category = '文具';", "文具を 100えん ねあげ"),
                    ("DELETE FROM orders WHERE quantity = 1;", "かずが 1の ちゅうもんを けす") },
                Point = "UPDATE と DELETE で WHERE を わすれると、ぜんぶの ぎょうが かわる・きえちゃうよ！\nほんとうの しごとでは、さきに おなじ WHERE で SELECT して たしかめてから やろうね。",
                Stages = new[] { 17, 18, 19 } },
        };

        public static int ChapterForStage(int stage)
        {
            for (int i = 0; i < Chapters.Count; i++)
                if (System.Array.IndexOf(Chapters[i].Stages, stage) >= 0) return i;
            return 0;
        }
    }
}
