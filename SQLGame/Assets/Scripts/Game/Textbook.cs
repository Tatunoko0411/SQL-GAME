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
"データベースは、データを「表（テーブル）」の形で整理してしまっておく入れ物です。\n" +
"テーブルは Excel のシートのようなもので、縦の並びを「列（カラム）」、横の 1 件分を「行（レコード）」と呼びます。\n\n" +
"SQL は、データベースに「これを見せて」「これを追加して」とお願いするための言葉です。\n" +
"このゲームには 3 つのテーブルがあります。\n" +
"・customers（顧客）: id, name(名前), age(年齢), city(都市)\n" +
"・products（商品）: id, name(商品名), category(カテゴリ), price(価格)\n" +
"・orders（注文）: id, customer_id(誰が), product_id(何を), quantity(個数)",
                Syntax = "SQL の 4 つの基本命令\nSELECT … 取り出す / INSERT … 追加する\nUPDATE … 書き換える / DELETE … 削除する",
                Point = "SQL のキーワード（SELECT など）は大文字でも小文字でも動きます。\n文の最後の ; は省略しても OK です。\n文字列は '東京' のようにシングルクォートで囲みます。",
                Stages = new int[0] },

            new Chapter {
                Title = "第1章 SELECT：データを取り出す",
                Body = "SELECT は、テーブルからデータを取り出す命令です。\nSELECT の後ろに「どの列を」、FROM の後ろに「どのテーブルから」を書きます。\n全部の列が欲しいときは * （アスタリスク）を使います。",
                Syntax = "SELECT 列名1, 列名2 FROM テーブル名;\nSELECT * FROM テーブル名;",
                Examples = {
                    ("SELECT * FROM customers;", "顧客テーブルを全部表示"),
                    ("SELECT name, age FROM customers;", "名前と年齢だけ表示"),
                    ("SELECT name, price * 2 AS double_price FROM products;", "計算もできる。AS で列に名前を付けられる") },
                Point = "列名はカンマ , で区切ります。最後の列の後ろにはカンマを付けません。",
                Stages = new[] { 0, 1 } },

            new Chapter {
                Title = "第2章 WHERE：条件で絞り込む",
                Body = "WHERE を使うと、条件に合う行だけを取り出せます。\n条件には比較演算子を使います。",
                Syntax = "SELECT 列 FROM テーブル WHERE 条件;\n\n=  等しい      <>  等しくない\n>  より大きい   <  より小さい（未満）\n>= 以上         <= 以下",
                Examples = {
                    ("SELECT * FROM customers WHERE city = '東京';", "東京に住む人"),
                    ("SELECT name, age FROM customers WHERE age >= 30;", "30 歳以上"),
                    ("SELECT name, price FROM products WHERE price < 200;", "200 円未満の商品") },
                Point = "「以上・以下」は = を含む（>=, <=）、「より大きい・未満」は含まない（>, <）。\n文字列は必ず ' ' で囲む。数値は囲まない。",
                Stages = new[] { 2, 3 } },

            new Chapter {
                Title = "第3章 AND / OR / IN / BETWEEN：条件を組み合わせる",
                Body = "複数の条件を組み合わせるには AND（かつ）と OR（または）を使います。\n「この中のどれか」は IN、「この範囲」は BETWEEN で短く書けます。",
                Syntax = "条件1 AND 条件2   … 両方を満たす\n条件1 OR 条件2    … どちらかを満たす\n列 IN (値1, 値2) … どれかに一致\n列 BETWEEN A AND B … A 以上 B 以下",
                Examples = {
                    ("SELECT * FROM products WHERE category = '食品' AND price < 300;", "食品 かつ 300 円未満"),
                    ("SELECT name, city FROM customers WHERE city = '大阪' OR city = '福岡';", "大阪 または 福岡"),
                    ("SELECT name, city FROM customers WHERE city IN ('大阪', '福岡');", "上と同じ結果を IN で"),
                    ("SELECT name, age FROM customers WHERE age BETWEEN 20 AND 30;", "20〜30 歳") },
                Point = "AND と OR を混ぜるときは ( ) で囲んで順番をはっきりさせよう。\n例: WHERE (city = '東京' OR city = '大阪') AND age < 30",
                Stages = new[] { 4, 5 } },

            new Chapter {
                Title = "第4章 ORDER BY / LIMIT：並べ替えと件数",
                Body = "ORDER BY で結果を並べ替えられます。ASC は小さい順（省略可）、DESC は大きい順です。\nLIMIT で先頭から何件だけ取るかを指定できます。「ランキング上位 3 件」などに便利です。",
                Syntax = "SELECT 列 FROM テーブル ORDER BY 列 [ASC | DESC] LIMIT 件数;",
                Examples = {
                    ("SELECT name, price FROM products ORDER BY price;", "安い順"),
                    ("SELECT name, price FROM products ORDER BY price DESC;", "高い順"),
                    ("SELECT name, price FROM products ORDER BY price DESC LIMIT 3;", "高い順トップ 3"),
                    ("SELECT name, city, age FROM customers ORDER BY city, age DESC;", "都市順、同じ都市なら年齢の高い順") },
                Point = "書く順番は決まっています: SELECT、FROM、WHERE、GROUP BY、HAVING、ORDER BY、LIMIT の順",
                Stages = new[] { 6, 7 } },

            new Chapter {
                Title = "第5章 LIKE：あいまい検索",
                Body = "LIKE を使うと「〜で始まる」「〜を含む」のようなあいまいな条件で探せます。\n特別な記号（ワイルドカード）を使います。",
                Syntax = "列 LIKE 'パターン'\n\n%  … 0 文字以上の何でも\n_  … ちょうど 1 文字",
                Examples = {
                    ("SELECT name FROM customers WHERE name LIKE '%子';", "「子」で終わる"),
                    ("SELECT name FROM customers WHERE name LIKE '佐%';", "「佐」で始まる"),
                    ("SELECT name FROM products WHERE name LIKE '%ン%';", "「ン」を含む"),
                    ("SELECT name FROM products WHERE name LIKE '__';", "ちょうど 2 文字") },
                Point = "'%子' は「子で終わる」、'子%' は「子で始まる」、'%子%' は「子を含む」。",
                Stages = new[] { 8 } },

            new Chapter {
                Title = "第6章 DISTINCT：重複をなくす",
                Body = "DISTINCT を SELECT の直後に書くと、同じ内容の行が 1 つにまとめられます。",
                Syntax = "SELECT DISTINCT 列 FROM テーブル;",
                Examples = {
                    ("SELECT city FROM customers;", "重複あり"),
                    ("SELECT DISTINCT city FROM customers;", "重複なし"),
                    ("SELECT DISTINCT category FROM products;", "商品カテゴリの一覧") },
                Point = "DISTINCT は SELECT のすぐ後ろ。列名の後ろではありません。",
                Stages = new[] { 9 } },

            new Chapter {
                Title = "第7章 集計関数：COUNT / SUM / AVG / MAX / MIN",
                Body = "集計関数は、たくさんの行をまとめて 1 つの値にします。",
                Syntax = "COUNT(*)  … 行の数\nSUM(列)   … 合計\nAVG(列)   … 平均\nMAX(列)   … 最大値\nMIN(列)   … 最小値",
                Examples = {
                    ("SELECT COUNT(*) FROM customers;", "顧客の人数"),
                    ("SELECT SUM(quantity) FROM orders;", "注文された個数の合計"),
                    ("SELECT AVG(price) FROM products;", "平均価格"),
                    ("SELECT MAX(price), MIN(price) FROM products;", "最高値と最安値"),
                    ("SELECT COUNT(*) FROM customers WHERE city = '東京';", "WHERE と組み合わせ: 東京の人数") },
                Point = "WHERE の中では集計関数は使えません（第8章の HAVING を使います）。",
                Stages = new[] { 10, 11 } },

            new Chapter {
                Title = "第8章 GROUP BY / HAVING：グループごとに集計",
                Body = "GROUP BY を使うと、同じ値を持つ行をグループにまとめ、グループごとに集計できます。\n「都市ごとの人数」「カテゴリごとの平均価格」などが求められます。\n集計した結果に条件をつけたいときは WHERE ではなく HAVING を使います。",
                Syntax = "SELECT 列, 集計関数 FROM テーブル\nGROUP BY 列\nHAVING 集計の条件;",
                Examples = {
                    ("SELECT city, COUNT(*) FROM customers GROUP BY city;", "都市ごとの人数"),
                    ("SELECT category, AVG(price) FROM products GROUP BY category;", "カテゴリごとの平均価格"),
                    ("SELECT category, AVG(price) FROM products GROUP BY category HAVING AVG(price) > 1000;", "平均が 1000 円を超えるカテゴリだけ"),
                    ("SELECT city, COUNT(*) FROM customers GROUP BY city HAVING COUNT(*) >= 2;", "2 人以上いる都市") },
                Point = "WHERE … グループにする「前」の行を絞る\nHAVING … グループにした「後」の集計結果を絞る",
                Stages = new[] { 12, 13 } },

            new Chapter {
                Title = "第9章 JOIN：テーブルをつなげる",
                Body = "orders テーブルには customer_id（顧客の番号）しかなく、名前はわかりません。\nJOIN を使うと、customers テーブルの id と結びつけて名前を一緒に表示できます。\n列名が両方のテーブルにある場合は「テーブル名.列名」と書きます。\nテーブルに短い別名（エイリアス）を付けると楽に書けます。",
                Syntax = "SELECT 列 FROM テーブルA\nJOIN テーブルB ON テーブルA.列 = テーブルB.列;\n\nLEFT JOIN … 相手が見つからない行も残す",
                Examples = {
                    ("SELECT customers.name, orders.quantity FROM orders JOIN customers ON orders.customer_id = customers.id;", "誰が何個注文したか"),
                    ("SELECT c.name, p.name, o.quantity FROM orders o JOIN customers c ON o.customer_id = c.id JOIN products p ON o.product_id = p.id;", "別名を使って 3 テーブル結合"),
                    ("SELECT c.name, o.id FROM customers c LEFT JOIN orders o ON o.customer_id = c.id;", "LEFT JOIN: 注文していない人も表示（NULL）") },
                Point = "ON には「どの列とどの列が同じものを指すか」を書く。\n例: orders.customer_id は customers.id のこと。",
                Stages = new[] { 14, 15 } },

            new Chapter {
                Title = "第10章 JOIN と集計の組み合わせ",
                Body = "JOIN でつなげた後に GROUP BY すると、「顧客ごとの合計購入数」のような分析ができます。\nAS で付けた別名は ORDER BY で使えます。",
                Syntax = "SELECT c.name, SUM(o.quantity) AS total\nFROM orders o JOIN customers c ON o.customer_id = c.id\nGROUP BY c.name ORDER BY total DESC;",
                Examples = {
                    ("SELECT c.name, SUM(o.quantity) AS total FROM orders o JOIN customers c ON o.customer_id = c.id GROUP BY c.name ORDER BY total DESC;", "顧客ごとの購入数ランキング"),
                    ("SELECT p.category, SUM(o.quantity * p.price) AS sales FROM orders o JOIN products p ON o.product_id = p.id GROUP BY p.category;", "カテゴリごとの売上金額") },
                Point = "SQL を組み立てるコツ: まず FROM / JOIN で材料をそろえ、WHERE で絞り、GROUP BY でまとめ、最後に SELECT で見せる列を決める。",
                Stages = new[] { 16 } },

            new Chapter {
                Title = "第11章 INSERT / UPDATE / DELETE：データを変更する",
                Body = "データを追加・変更・削除する命令です。\nこのゲームでは問題ごとにデータベースが元に戻るので、安心して試せます。\n（フリーSQL モードでは変更が残ります。「リセット」で元に戻せます）",
                Syntax = "INSERT INTO テーブル (列1, 列2) VALUES (値1, 値2);\nUPDATE テーブル SET 列 = 値 WHERE 条件;\nDELETE FROM テーブル WHERE 条件;",
                Examples = {
                    ("INSERT INTO customers (id, name, age, city) VALUES (9, '新井翔', 24, '京都');", "顧客を追加（結果は実行メッセージのみ）"),
                    ("UPDATE products SET price = price + 100 WHERE category = '文具';", "文具を 100 円値上げ"),
                    ("DELETE FROM orders WHERE quantity = 1;", "数量 1 の注文を削除") },
                Point = "UPDATE と DELETE で WHERE を忘れると、全部の行が変わる・消える！\n実際の仕事では、先に同じ WHERE で SELECT して対象を確認してから実行しよう。",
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
