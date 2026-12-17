using System.Collections.Generic;
using MiniSql;

namespace SqlGame
{
    /// <summary>
    /// 1 ステージ = 穴埋め問題。Template 内の [[答え]] が空欄になる。
    /// 判定は文字列比較ではなく「実際にデータベースで実行した結果」が模範解答と同じかで行う。
    /// </summary>
    public class Stage
    {
        public string Title;
        public string Description;
        public string Template;
        public string Hint;
        public string CheckQuery; // INSERT/UPDATE/DELETE の問題で、実行後のテーブル状態を確かめる SELECT
    }

    public static class StageData
    {
        public static Database CreateDatabase()
        {
            var db = new Database();
            db.AddTable(new Table("customers", "id", "name", "age", "city"))
                .Add(1, "佐藤花子", 28, "東京")
                .Add(2, "鈴木一郎", 35, "大阪")
                .Add(3, "高橋美咲", 22, "東京")
                .Add(4, "田中健太", 41, "名古屋")
                .Add(5, "伊藤陽子", 30, "福岡")
                .Add(6, "渡辺翔太", 19, "大阪")
                .Add(7, "山本恵子", 52, "東京")
                .Add(8, "中村大輔", 33, "札幌");
            db.AddTable(new Table("products", "id", "name", "category", "price"))
                .Add(1, "りんご", "食品", 150)
                .Add(2, "パン", "食品", 250)
                .Add(3, "ノート", "文具", 120)
                .Add(4, "ボールペン", "文具", 100)
                .Add(5, "ヘッドホン", "家電", 4800)
                .Add(6, "電卓", "家電", 1500)
                .Add(7, "チーズ", "食品", 480)
                .Add(8, "マウス", "家電", 2200);
            db.AddTable(new Table("orders", "id", "customer_id", "product_id", "quantity"))
                .Add(1, 1, 1, 3)
                .Add(2, 1, 5, 1)
                .Add(3, 2, 2, 2)
                .Add(4, 3, 3, 5)
                .Add(5, 4, 6, 1)
                .Add(6, 5, 7, 2)
                .Add(7, 7, 8, 1)
                .Add(8, 2, 4, 10)
                .Add(9, 8, 1, 1);
            return db;
        }

        public static readonly List<Stage> Stages = new List<Stage>
        {
            new Stage {
                Title = "1. はじめての SELECT",
                Description = "customers の「ぜんぶ」を みせてね。\nぜんぶは しるし 1もじで かけるよ。",
                Template = "SELECT [[*]] FROM [[customers]];",
                Hint = "ぜんぶ ＝ ほしじるし（*）だよ。テーブルの なまえは ひだりを みてね。" },
            new Stage {
                Title = "2. れつを えらぶ",
                Description = "customers から「なまえ(name)」と「ねんれい(age)」の 2つだけ みせてね。",
                Template = "SELECT [[name]], [[age]] FROM customers;",
                Hint = "れつの なまえは、てん（,）で わけて ならべるよ。" },
            new Stage {
                Title = "3. WHERE で えらぶ",
                Description = "とうきょうに すんでいる ひとだけ みせてね。",
                Template = "SELECT * FROM customers\n[[WHERE]] city = '[[東京]]';",
                Hint = "じょうけんを かく ことばは W から はじまるよ。" },
            new Stage {
                Title = "4. くらべる しるし",
                Description = "30さい いじょうの ひとの なまえを みせてね。",
                Template = "SELECT name FROM customers\nWHERE age [[>=]] 30;",
                Hint = "「いじょう」は 2もじの しるしだよ。" },
            new Stage {
                Title = "5. AND で ふたつ あわせる",
                Description = "しゅるいが「食品」で、ねだんが 300えん より やすい しなものを みせてね。",
                Template = "SELECT * FROM products\nWHERE category = '食品'\n[[AND]] price [[<]] 300;",
                Hint = "「かつ」＝ AND だよ。「みまん」には ＝ は つかわないよ。" },
            new Stage {
                Title = "6. OR と IN",
                Description = "おおさか か ふくおかに すんでいる ひとを みせてね。\n（IN でも OR でも せいかいだよ）",
                Template = "SELECT name, city FROM customers\nWHERE city [[IN]] ('大阪', '福岡');",
                Hint = "「どれかに あてはまる」は IN (...) だよ。" },
            new Stage {
                Title = "7. ならべかえ ORDER BY",
                Description = "しなものを ねだんの「たかい じゅん」に ならべて、なまえと ねだんを みせてね。",
                Template = "SELECT name, price FROM products\n[[ORDER BY]] price [[DESC]];",
                Hint = "たかい じゅん ＝ DESC、ひくい じゅん ＝ ASC だよ。" },
            new Stage {
                Title = "8. かずを きめる LIMIT",
                Description = "ねだんの たかい しなものを うえから 3つ みせてね。",
                Template = "SELECT name, price FROM products\nORDER BY price DESC\n[[LIMIT]] [[3]];",
                Hint = "はじめから いくつか だけ とる ことばは L から はじまるよ。" },
            new Stage {
                Title = "9. だいたいで さがす LIKE",
                Description = "なまえの さいごが「子」の ひとを みせてね。",
                Template = "SELECT name FROM customers\nWHERE name [[LIKE]] '[[%]]子';",
                Hint = "% は「なんでも いくつでも」、_ は「ちょうど 1もじ」だよ。" },
            new Stage {
                Title = "10. DISTINCT で おなじ ものを まとめる",
                Description = "ひとが すんでいる まちを、おなじ ものは 1つに して みせてね。",
                Template = "SELECT [[DISTINCT]] city FROM customers;",
                Hint = "「おなじ ものを まとめる」ことば ＝ D から はじまるよ。" },
            new Stage {
                Title = "11. かぞえる COUNT",
                Description = "ぜんぶで なん人 いるか かぞえてね。",
                Template = "SELECT [[COUNT]](*) FROM customers;",
                Hint = "かぞえる ことば だよ。ほかにも SUM, AVG, MAX, MIN が あるよ。" },
            new Stage {
                Title = "12. ぜんぶ たす SUM / へいきん AVG",
                Description = "ぜんぶの しなものの ねだんの「へいきん」を だしてね。",
                Template = "SELECT [[AVG]]([[price]]) FROM products;",
                Hint = "へいきん ＝ average（アベレージ）だよ。" },
            new Stage {
                Title = "13. なかま わけ GROUP BY",
                Description = "まちごとに ひとの かずを かぞえてね。",
                Template = "SELECT city, COUNT(*) FROM customers\n[[GROUP BY]] [[city]];",
                Hint = "「〜ごとに」は GROUP BY れつの なまえ だよ。" },
            new Stage {
                Title = "14. なかまを えらぶ HAVING",
                Description = "しゅるいごとの ねだんの へいきんを だして、1000えんより たかい しゅるいだけ みせてね。",
                Template = "SELECT category, AVG(price)\nFROM products\nGROUP BY category\n[[HAVING]] AVG(price) > 1000;",
                Hint = "かぞえた あとの じょうけんは WHERE じゃなくて、H から はじまる ことばだよ。" },
            new Stage {
                Title = "15. ひょうを つなぐ JOIN",
                Description = "ちゅうもん(orders)と ひと(customers)を つなげて、「だれが」「いくつ」ちゅうもんしたか みせてね。",
                Template = "SELECT customers.name, orders.quantity\nFROM orders [[JOIN]] customers\n[[ON]] orders.customer_id = customers.[[id]];",
                Hint = "JOIN ひょう ON つなぐ ところ。customer_id は customers の id の ことだよ。" },
            new Stage {
                Title = "16. 3つの ひょうを つなぐ",
                Description = "ひとの なまえと、その ひとが ちゅうもんした しなものの なまえを みせてね。",
                Template = "SELECT c.name, p.name\nFROM orders o\nJOIN customers c ON o.customer_id = c.id\nJOIN [[products]] p ON o.[[product_id]] = p.id;",
                Hint = "ひょうの なまえの うしろの o, c, p は、みじかい あだ名だよ。" },
            new Stage {
                Title = "17. つないで かぞえる",
                Description = "ひとごとの ちゅうもんした かずの ごうけいを、おおい じゅんに みせてね。",
                Template = "SELECT c.name, [[SUM]](o.quantity) AS total\nFROM orders o JOIN customers c ON o.customer_id = c.id\nGROUP BY c.name\nORDER BY [[total]] DESC;",
                Hint = "AS で つけた あだ名は ORDER BY でも つかえるよ。" },
            new Stage {
                Title = "18. データを ふやす INSERT",
                Description = "あたらしい ひと「新井翔 / 24さい / 京都 / id=9」を くわえてね。",
                Template = "[[INSERT]] INTO customers (id, name, age, city)\n[[VALUES]] (9, '新井翔', 24, '京都');",
                Hint = "INSERT INTO ひょう (れつ...) VALUES (あたい...)",
                CheckQuery = "SELECT * FROM customers" },
            new Stage {
                Title = "19. データを かえる UPDATE",
                Description = "電卓 (id=6) の ねだんを 1200えんに かえてね。",
                Template = "[[UPDATE]] products\n[[SET]] price = 1200\nWHERE [[id]] = 6;",
                Hint = "UPDATE ひょう SET れつ = あたい WHERE じょうけん。WHERE を わすれると ぜんぶ かわっちゃうから きをつけてね！",
                CheckQuery = "SELECT * FROM products" },
            new Stage {
                Title = "20. データを けす DELETE",
                Description = "かず(quantity)が 1の ちゅうもんを ぜんぶ けしてね。",
                Template = "[[DELETE]] FROM orders WHERE quantity [[=]] 1;",
                Hint = "DELETE FROM ひょう WHERE じょうけん。",
                CheckQuery = "SELECT * FROM orders" },
        };
    }
}
