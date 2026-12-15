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
                Description = "customers テーブルの「すべての列」を表示しよう。\n全部の列は記号 1 文字で表せます。",
                Template = "SELECT [[*]] FROM [[customers]];",
                Hint = "全部の列 = アスタリスク。テーブル名は左の一覧を見よう。" },
            new Stage {
                Title = "2. 列をえらぶ",
                Description = "customers から「名前(name)」と「年齢(age)」の 2 列だけを表示しよう。",
                Template = "SELECT [[name]], [[age]] FROM customers;",
                Hint = "列名はカンマで区切って並べます。" },
            new Stage {
                Title = "3. WHERE で絞り込み",
                Description = "東京に住んでいる顧客だけを表示しよう。",
                Template = "SELECT * FROM customers\n[[WHERE]] city = '[[東京]]';",
                Hint = "条件を書くキーワードは W から始まります。" },
            new Stage {
                Title = "4. 比較演算子",
                Description = "30 歳以上の顧客の名前を表示しよう。",
                Template = "SELECT name FROM customers\nWHERE age [[>=]] 30;",
                Hint = "「以上」は 2 文字の記号です。" },
            new Stage {
                Title = "5. AND で条件を重ねる",
                Description = "カテゴリが「食品」で、価格が 300 円未満の商品を表示しよう。",
                Template = "SELECT * FROM products\nWHERE category = '食品'\n[[AND]] price [[<]] 300;",
                Hint = "「かつ」= AND、「未満」は = を含みません。" },
            new Stage {
                Title = "6. OR と IN",
                Description = "大阪 または 福岡 に住む顧客を表示しよう。\n（IN を使っても OR を使っても正解になります）",
                Template = "SELECT name, city FROM customers\nWHERE city [[IN]] ('大阪', '福岡');",
                Hint = "「どれかに含まれる」は IN (...) です。" },
            new Stage {
                Title = "7. 並べ替え ORDER BY",
                Description = "商品を価格の「高い順」に並べて、名前と価格を表示しよう。",
                Template = "SELECT name, price FROM products\n[[ORDER BY]] price [[DESC]];",
                Hint = "降順 = DESC、昇順 = ASC。" },
            new Stage {
                Title = "8. 件数を絞る LIMIT",
                Description = "価格の高い商品トップ 3 を表示しよう。",
                Template = "SELECT name, price FROM products\nORDER BY price DESC\n[[LIMIT]] [[3]];",
                Hint = "先頭から N 件だけ取るキーワードは L から。" },
            new Stage {
                Title = "9. あいまい検索 LIKE",
                Description = "名前が「子」で終わる顧客を表示しよう。",
                Template = "SELECT name FROM customers\nWHERE name [[LIKE]] '[[%]]子';",
                Hint = "% は「0 文字以上の何か」、_ は「ちょうど 1 文字」。" },
            new Stage {
                Title = "10. DISTINCT で重複を消す",
                Description = "顧客が住んでいる都市の一覧を、重複なしで表示しよう。",
                Template = "SELECT [[DISTINCT]] city FROM customers;",
                Hint = "「重複なし」= D から始まるキーワード。" },
            new Stage {
                Title = "11. 集計関数 COUNT",
                Description = "顧客が全部で何人いるか数えよう。",
                Template = "SELECT [[COUNT]](*) FROM customers;",
                Hint = "数える関数。ほかに SUM, AVG, MAX, MIN があります。" },
            new Stage {
                Title = "12. 合計 SUM / 平均 AVG",
                Description = "全商品の価格の「平均」を求めよう。",
                Template = "SELECT [[AVG]]([[price]]) FROM products;",
                Hint = "平均 = average。" },
            new Stage {
                Title = "13. グループ化 GROUP BY",
                Description = "都市ごとに顧客の人数を数えよう。",
                Template = "SELECT city, COUNT(*) FROM customers\n[[GROUP BY]] [[city]];",
                Hint = "「〜ごとに」は GROUP BY 列名。" },
            new Stage {
                Title = "14. グループの絞り込み HAVING",
                Description = "カテゴリごとの平均価格を求め、平均が 1000 円を超えるカテゴリだけ表示しよう。",
                Template = "SELECT category, AVG(price)\nFROM products\nGROUP BY category\n[[HAVING]] AVG(price) > 1000;",
                Hint = "集計結果に対する条件は WHERE ではなく H から始まるキーワード。" },
            new Stage {
                Title = "15. テーブルの結合 JOIN",
                Description = "注文(orders)と顧客(customers)をつなげて、「誰が」「何個」注文したかを表示しよう。",
                Template = "SELECT customers.name, orders.quantity\nFROM orders [[JOIN]] customers\n[[ON]] orders.customer_id = customers.[[id]];",
                Hint = "JOIN テーブル ON 結合条件。customer_id は customers の id を指しています。" },
            new Stage {
                Title = "16. 3 つのテーブルを結合",
                Description = "顧客名と、その人が注文した商品名を表示しよう。",
                Template = "SELECT c.name, p.name\nFROM orders o\nJOIN customers c ON o.customer_id = c.id\nJOIN [[products]] p ON o.[[product_id]] = p.id;",
                Hint = "テーブル名の後ろの o, c, p は別名(エイリアス)です。" },
            new Stage {
                Title = "17. 結合して集計",
                Description = "顧客ごとの注文数量の合計を、合計の多い順に表示しよう。",
                Template = "SELECT c.name, [[SUM]](o.quantity) AS total\nFROM orders o JOIN customers c ON o.customer_id = c.id\nGROUP BY c.name\nORDER BY [[total]] DESC;",
                Hint = "AS で付けた別名は ORDER BY で使えます。" },
            new Stage {
                Title = "18. データを追加 INSERT",
                Description = "新しい顧客「新井翔 / 24歳 / 京都 / id=9」を追加しよう。",
                Template = "[[INSERT]] INTO customers (id, name, age, city)\n[[VALUES]] (9, '新井翔', 24, '京都');",
                Hint = "INSERT INTO テーブル (列...) VALUES (値...)",
                CheckQuery = "SELECT * FROM customers" },
            new Stage {
                Title = "19. データを更新 UPDATE",
                Description = "電卓 (id=6) の価格を 1200 円に変更しよう。",
                Template = "[[UPDATE]] products\n[[SET]] price = 1200\nWHERE [[id]] = 6;",
                Hint = "UPDATE テーブル SET 列 = 値 WHERE 条件。WHERE を忘れると全行が変わるので注意！",
                CheckQuery = "SELECT * FROM products" },
            new Stage {
                Title = "20. データを削除 DELETE",
                Description = "数量(quantity)が 1 の注文をすべて削除しよう。",
                Template = "[[DELETE]] FROM orders WHERE quantity [[=]] 1;",
                Hint = "DELETE FROM テーブル WHERE 条件。",
                CheckQuery = "SELECT * FROM orders" },
        };
    }
}
