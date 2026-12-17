using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace MiniSql
{
    // ===================== Tokenizer =====================
    enum TK { Ident, Number, String, Symbol, End }

    class Token
    {
        public TK Kind; public string Text;
        public Token(TK k, string t) { Kind = k; Text = t; }
        public override string ToString() => Kind == TK.End ? "文末" : Text;
    }

    static class Lexer
    {
        public static List<Token> Tokenize(string s)
        {
            var list = new List<Token>();
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (c == '-' && i + 1 < s.Length && s[i + 1] == '-') { while (i < s.Length && s[i] != '\n') i++; continue; }
                if (char.IsLetter(c) || c == '_')
                {
                    int st = i;
                    while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_')) i++;
                    list.Add(new Token(TK.Ident, s.Substring(st, i - st)));
                }
                else if (char.IsDigit(c))
                {
                    int st = i;
                    while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                    list.Add(new Token(TK.Number, s.Substring(st, i - st)));
                }
                else if (c == '\'')
                {
                    i++;
                    var sb = new StringBuilder();
                    while (true)
                    {
                        if (i >= s.Length) throw new SqlException("もじの さいごの ' が たりないよ");
                        if (s[i] == '\'')
                        {
                            if (i + 1 < s.Length && s[i + 1] == '\'') { sb.Append('\''); i += 2; continue; }
                            i++; break;
                        }
                        sb.Append(s[i++]);
                    }
                    list.Add(new Token(TK.String, sb.ToString()));
                }
                else
                {
                    string two = i + 1 < s.Length ? s.Substring(i, 2) : "";
                    if (two == "<=" || two == ">=" || two == "<>" || two == "!=" || two == "||")
                    {
                        list.Add(new Token(TK.Symbol, two)); i += 2;
                    }
                    else if (",()*=<>.;+-/%".IndexOf(c) >= 0)
                    {
                        list.Add(new Token(TK.Symbol, c.ToString())); i++;
                    }
                    else throw new SqlException($"つかえない もじが あるよ: '{c}'");
                }
            }
            list.Add(new Token(TK.End, ""));
            return list;
        }
    }

    // ===================== AST =====================
    abstract class Expr { }
    class Lit : Expr { public object V; public override string ToString() => V is string s ? "'" + s + "'" : ResultSet.Format(V); }
    class ColRef : Expr { public string Table, Name; public override string ToString() => Table == null ? Name : Table + "." + Name; }
    class Bin : Expr { public string Op; public Expr L, R; public override string ToString() => $"{L} {Op} {R}"; }
    class Un : Expr { public string Op; public Expr E; public override string ToString() => Op == "-" ? "-" + E : $"NOT {E}"; }
    class IsNullE : Expr { public Expr E; public bool Not; public override string ToString() => $"{E} IS {(Not ? "NOT " : "")}NULL"; }
    class LikeE : Expr { public Expr E, Pat; public bool Not; public override string ToString() => $"{E} {(Not ? "NOT " : "")}LIKE {Pat}"; }
    class InE : Expr { public Expr E; public List<Expr> List; public bool Not; public override string ToString() => $"{E} {(Not ? "NOT " : "")}IN ({string.Join(", ", List)})"; }
    class BetweenE : Expr { public Expr E, Lo, Hi; public bool Not; public override string ToString() => $"{E} BETWEEN {Lo} AND {Hi}"; }
    class FuncE : Expr
    {
        public string Name; public List<Expr> Args = new List<Expr>(); public bool Star, Distinct;
        public override string ToString() => $"{Name}({(Distinct ? "DISTINCT " : "")}{(Star ? "*" : string.Join(", ", Args))})";
        public bool IsAggregate => Name == "COUNT" || Name == "SUM" || Name == "AVG" || Name == "MIN" || Name == "MAX";
    }

    abstract class Stmt { }
    class SelItem { public Expr E; public string Alias; public bool Star; public string StarTable; }
    class JoinClause { public string Table, Alias; public Expr On; public bool Left; }
    class SelectStmt : Stmt
    {
        public bool Distinct; public List<SelItem> Items = new List<SelItem>();
        public string From, FromAlias; public List<JoinClause> Joins = new List<JoinClause>();
        public Expr Where, Having; public List<Expr> GroupBy = new List<Expr>();
        public List<(Expr e, bool desc)> OrderBy = new List<(Expr, bool)>(); public int? Limit;
    }
    class InsertStmt : Stmt { public string Table; public List<string> Cols; public List<List<Expr>> Rows = new List<List<Expr>>(); }
    class UpdateStmt : Stmt { public string Table; public List<(string col, Expr e)> Sets = new List<(string, Expr)>(); public Expr Where; }
    class DeleteStmt : Stmt { public string Table; public Expr Where; }

    // ===================== Parser =====================
    class Parser
    {
        readonly List<Token> t; int p;
        static readonly HashSet<string> Reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "SELECT","FROM","WHERE","GROUP","BY","ORDER","LIMIT","HAVING","JOIN","INNER","LEFT","OUTER","ON","AS","AND","OR","NOT",
          "INSERT","INTO","VALUES","UPDATE","SET","DELETE","DISTINCT","ASC","DESC","LIKE","IN","IS","NULL","BETWEEN" };

        public Parser(string sql) { t = Lexer.Tokenize(sql); }

        Token Peek(int o = 0) => t[Math.Min(p + o, t.Count - 1)];
        Token Next() => t[p++];
        bool IsKw(string k, int o = 0) => Peek(o).Kind == TK.Ident && string.Equals(Peek(o).Text, k, StringComparison.OrdinalIgnoreCase);
        bool IsSym(string s, int o = 0) => Peek(o).Kind == TK.Symbol && Peek(o).Text == s;
        bool AcceptKw(string k) { if (IsKw(k)) { p++; return true; } return false; }
        bool AcceptSym(string s) { if (IsSym(s)) { p++; return true; } return false; }
        void ExpectKw(string k) { if (!AcceptKw(k)) throw new SqlException($"「{k}」が ほしい ところに「{Peek()}」が あるよ"); }
        void ExpectSym(string s) { if (!AcceptSym(s)) throw new SqlException($"「{s}」が ほしい ところに「{Peek()}」が あるよ"); }
        string Ident(string what)
        {
            var k = Peek();
            if (k.Kind != TK.Ident || Reserved.Contains(k.Text)) throw new SqlException($"{what}が ほしい ところに「{k}」が あるよ");
            p++; return k.Text;
        }

        public Stmt ParseStatement()
        {
            Stmt s;
            if (IsKw("SELECT")) s = ParseSelect();
            else if (IsKw("INSERT")) s = ParseInsert();
            else if (IsKw("UPDATE")) s = ParseUpdate();
            else if (IsKw("DELETE")) s = ParseDelete();
            else throw new SqlException($"SQL は SELECT か INSERT か UPDATE か DELETE から はじめてね（さいしょは「{Peek()}」になっているよ）");
            AcceptSym(";");
            if (Peek().Kind != TK.End) throw new SqlException($"「{Peek()}」の ちかくが ちがうみたい");
            return s;
        }

        SelectStmt ParseSelect()
        {
            ExpectKw("SELECT");
            var s = new SelectStmt { Distinct = AcceptKw("DISTINCT") };
            do
            {
                if (AcceptSym("*")) s.Items.Add(new SelItem { Star = true });
                else if (Peek().Kind == TK.Ident && IsSym(".", 1) && IsSym("*", 2))
                { var tb = Next().Text; p += 2; s.Items.Add(new SelItem { Star = true, StarTable = tb }); }
                else
                {
                    var it = new SelItem { E = ParseExpr() };
                    if (AcceptKw("AS")) it.Alias = Ident("あだ名");
                    else if (Peek().Kind == TK.Ident && !Reserved.Contains(Peek().Text)) it.Alias = Next().Text;
                    s.Items.Add(it);
                }
            } while (AcceptSym(","));

            ExpectKw("FROM");
            s.From = Ident("ひょうの なまえ");
            s.FromAlias = TableAlias();
            while (true)
            {
                bool left = false;
                if (AcceptKw("LEFT")) { left = true; AcceptKw("OUTER"); ExpectKw("JOIN"); }
                else if (AcceptKw("INNER")) ExpectKw("JOIN");
                else if (!AcceptKw("JOIN")) break;
                var j = new JoinClause { Left = left, Table = Ident("ひょうの なまえ") };
                j.Alias = TableAlias();
                ExpectKw("ON");
                j.On = ParseExpr();
                s.Joins.Add(j);
            }
            if (AcceptKw("WHERE")) s.Where = ParseExpr();
            if (AcceptKw("GROUP")) { ExpectKw("BY"); do s.GroupBy.Add(ParseExpr()); while (AcceptSym(",")); }
            if (AcceptKw("HAVING")) s.Having = ParseExpr();
            if (AcceptKw("ORDER"))
            {
                ExpectKw("BY");
                do
                {
                    var e = ParseExpr(); bool desc = false;
                    if (AcceptKw("DESC")) desc = true; else AcceptKw("ASC");
                    s.OrderBy.Add((e, desc));
                } while (AcceptSym(","));
            }
            if (AcceptKw("LIMIT"))
            {
                if (Peek().Kind != TK.Number) throw new SqlException("LIMIT の あとには すうじを かいてね");
                s.Limit = int.Parse(Next().Text, CultureInfo.InvariantCulture);
            }
            return s;
        }

        string TableAlias()
        {
            if (AcceptKw("AS")) return Ident("あだ名");
            if (Peek().Kind == TK.Ident && !Reserved.Contains(Peek().Text)) return Next().Text;
            return null;
        }

        InsertStmt ParseInsert()
        {
            ExpectKw("INSERT"); ExpectKw("INTO");
            var s = new InsertStmt { Table = Ident("ひょうの なまえ") };
            if (AcceptSym("("))
            {
                s.Cols = new List<string>();
                do s.Cols.Add(Ident("れつの なまえ")); while (AcceptSym(","));
                ExpectSym(")");
            }
            ExpectKw("VALUES");
            do
            {
                ExpectSym("(");
                var row = new List<Expr>();
                do row.Add(ParseExpr()); while (AcceptSym(","));
                ExpectSym(")");
                s.Rows.Add(row);
            } while (AcceptSym(","));
            return s;
        }

        UpdateStmt ParseUpdate()
        {
            ExpectKw("UPDATE");
            var s = new UpdateStmt { Table = Ident("ひょうの なまえ") };
            ExpectKw("SET");
            do { var c = Ident("れつの なまえ"); ExpectSym("="); s.Sets.Add((c, ParseExpr())); } while (AcceptSym(","));
            if (AcceptKw("WHERE")) s.Where = ParseExpr();
            return s;
        }

        DeleteStmt ParseDelete()
        {
            ExpectKw("DELETE"); ExpectKw("FROM");
            var s = new DeleteStmt { Table = Ident("ひょうの なまえ") };
            if (AcceptKw("WHERE")) s.Where = ParseExpr();
            return s;
        }

        // ---- expressions ----
        Expr ParseExpr() => ParseOr();

        Expr ParseOr()
        {
            var l = ParseAnd();
            while (AcceptKw("OR")) l = new Bin { Op = "OR", L = l, R = ParseAnd() };
            return l;
        }

        Expr ParseAnd()
        {
            var l = ParseNot();
            while (AcceptKw("AND")) l = new Bin { Op = "AND", L = l, R = ParseNot() };
            return l;
        }

        Expr ParseNot() => AcceptKw("NOT") ? new Un { Op = "NOT", E = ParseNot() } : ParseCmp();

        Expr ParseCmp()
        {
            var l = ParseAdd();
            var k = Peek();
            if (k.Kind == TK.Symbol && (k.Text == "=" || k.Text == "<>" || k.Text == "!=" || k.Text == "<" || k.Text == ">" || k.Text == "<=" || k.Text == ">="))
            {
                p++; return new Bin { Op = k.Text == "!=" ? "<>" : k.Text, L = l, R = ParseAdd() };
            }
            if (AcceptKw("IS")) { bool n = AcceptKw("NOT"); ExpectKw("NULL"); return new IsNullE { E = l, Not = n }; }
            bool not = false;
            if (IsKw("NOT") && (IsKw("LIKE", 1) || IsKw("IN", 1) || IsKw("BETWEEN", 1))) { p++; not = true; }
            if (AcceptKw("LIKE")) return new LikeE { E = l, Pat = ParseAdd(), Not = not };
            if (AcceptKw("BETWEEN")) { var lo = ParseAdd(); ExpectKw("AND"); return new BetweenE { E = l, Lo = lo, Hi = ParseAdd(), Not = not }; }
            if (AcceptKw("IN"))
            {
                ExpectSym("(");
                var list = new List<Expr>();
                do list.Add(ParseExpr()); while (AcceptSym(","));
                ExpectSym(")");
                return new InE { E = l, List = list, Not = not };
            }
            return l;
        }

        Expr ParseAdd()
        {
            var l = ParseMul();
            while (IsSym("+") || IsSym("-") || IsSym("||")) { var op = Next().Text; l = new Bin { Op = op, L = l, R = ParseMul() }; }
            return l;
        }

        Expr ParseMul()
        {
            var l = ParseUnary();
            while (IsSym("*") || IsSym("/") || IsSym("%")) { var op = Next().Text; l = new Bin { Op = op, L = l, R = ParseUnary() }; }
            return l;
        }

        Expr ParseUnary() => AcceptSym("-") ? new Un { Op = "-", E = ParseUnary() } : ParsePrimary();

        Expr ParsePrimary()
        {
            var k = Peek();
            if (k.Kind == TK.Number)
            {
                p++;
                if (k.Text.Contains(".")) return new Lit { V = double.Parse(k.Text, CultureInfo.InvariantCulture) };
                return new Lit { V = long.Parse(k.Text, CultureInfo.InvariantCulture) };
            }
            if (k.Kind == TK.String) { p++; return new Lit { V = k.Text }; }
            if (AcceptKw("NULL")) return new Lit { V = null };
            if (AcceptSym("(")) { var e = ParseExpr(); ExpectSym(")"); return e; }
            if (k.Kind == TK.Ident && !Reserved.Contains(k.Text))
            {
                p++;
                if (AcceptSym("("))
                {
                    var f = new FuncE { Name = k.Text.ToUpperInvariant() };
                    if (AcceptSym("*")) f.Star = true;
                    else if (!IsSym(")"))
                    {
                        f.Distinct = AcceptKw("DISTINCT");
                        do f.Args.Add(ParseExpr()); while (AcceptSym(","));
                    }
                    ExpectSym(")");
                    return f;
                }
                if (AcceptSym(".")) return new ColRef { Table = k.Text, Name = Ident("れつの なまえ") };
                return new ColRef { Name = k.Text };
            }
            throw new SqlException($"「{k}」の ちかくが ちがうみたい");
        }
    }

    // ===================== Executor =====================
    class Ctx
    {
        public List<(string table, string col)> Cols;
        public object[] Row;
        public List<object[]> Group; // 集計用
    }

    public static class SqlEngine
    {
        public static ResultSet Execute(Database db, string sql)
        {
            if (string.IsNullOrWhiteSpace(sql)) throw new SqlException("SQL が からっぽだよ");
            var stmt = new Parser(sql).ParseStatement();
            switch (stmt)
            {
                case SelectStmt s: return ExecSelect(db, s);
                case InsertStmt s: return ExecInsert(db, s);
                case UpdateStmt s: return ExecUpdate(db, s);
                case DeleteStmt s: return ExecDelete(db, s);
            }
            throw new SqlException("この SQL は まだ つかえないよ");
        }

        // ---------- SELECT ----------
        static ResultSet ExecSelect(Database db, SelectStmt s)
        {
            var baseT = db.Get(s.From);
            string ba = s.FromAlias ?? baseT.Name;
            var cols = baseT.Columns.Select(c => (ba, c)).ToList();
            var rows = baseT.Rows.Select(r => (object[])r.Clone()).ToList();

            foreach (var j in s.Joins)
            {
                var jt = db.Get(j.Table);
                string ja = j.Alias ?? jt.Name;
                var newCols = cols.Concat(jt.Columns.Select(c => (ja, c))).ToList();
                var newRows = new List<object[]>();
                foreach (var r in rows)
                {
                    bool matched = false;
                    foreach (var r2 in jt.Rows)
                    {
                        var comb = r.Concat(r2).ToArray();
                        if (Truthy(Eval(j.On, new Ctx { Cols = newCols, Row = comb }))) { newRows.Add(comb); matched = true; }
                    }
                    if (!matched && j.Left) newRows.Add(r.Concat(new object[jt.Columns.Count]).ToArray());
                }
                cols = newCols; rows = newRows;
            }

            if (s.Where != null)
            {
                if (ContainsAgg(s.Where)) throw new SqlException("WHERE では かぞえることばは つかえないよ（HAVING を つかおうね）");
                rows = rows.Where(r => Truthy(Eval(s.Where, new Ctx { Cols = cols, Row = r }))).ToList();
            }

            // 出力列
            var outItems = new List<(Expr e, string name)>();
            foreach (var it in s.Items)
            {
                if (it.Star)
                {
                    bool any = false;
                    foreach (var c in cols)
                        if (it.StarTable == null || string.Equals(c.Item1, it.StarTable, StringComparison.OrdinalIgnoreCase))
                        { outItems.Add((new ColRef { Table = c.Item1, Name = c.Item2 }, c.Item2)); any = true; }
                    if (!any) throw new SqlException($"ひょう「{it.StarTable}」は FROM に ないよ");
                }
                else outItems.Add((it.E, it.Alias ?? (it.E is ColRef cr ? cr.Name : it.E.ToString())));
            }

            bool grouping = s.GroupBy.Count > 0 || s.Having != null || outItems.Any(o => ContainsAgg(o.e));
            var ctxs = new List<Ctx>();
            if (grouping)
            {
                var groups = new List<List<object[]>>();
                var index = new Dictionary<string, List<object[]>>();
                foreach (var r in rows)
                {
                    var c = new Ctx { Cols = cols, Row = r };
                    string key = string.Join("\u0001", s.GroupBy.Select(g => KeyOf(Eval(g, c))));
                    if (!index.TryGetValue(key, out var g2)) { g2 = new List<object[]>(); index[key] = g2; groups.Add(g2); }
                    g2.Add(r);
                }
                if (groups.Count == 0 && s.GroupBy.Count == 0) groups.Add(new List<object[]>());
                foreach (var g in groups)
                {
                    var c = new Ctx { Cols = cols, Row = g.Count > 0 ? g[0] : new object[cols.Count], Group = g };
                    if (s.Having == null || Truthy(Eval(s.Having, c))) ctxs.Add(c);
                }
            }
            else ctxs = rows.Select(r => new Ctx { Cols = cols, Row = r }).ToList();

            var result = new ResultSet { Columns = outItems.Select(o => o.name).ToList() };
            var pairs = ctxs.Select(c => (row: outItems.Select(o => Eval(o.e, c)).ToArray(), ctx: c)).ToList();

            if (s.Distinct)
            {
                var seen = new HashSet<string>();
                pairs = pairs.Where(pp => seen.Add(string.Join("\u0001", pp.row.Select(KeyOf)))).ToList();
            }

            if (s.OrderBy.Count > 0)
            {
                result.Ordered = true;
                Func<(object[] row, Ctx ctx), int, object> key = (pp, i) =>
                {
                    var e = s.OrderBy[i].e;
                    if (e is Lit l && l.V is long n && n >= 1 && n <= pp.row.Length) return pp.row[n - 1];
                    if (e is ColRef cr && cr.Table == null)
                    {
                        int idx = s.Items.FindIndex(it => it.Alias != null && string.Equals(it.Alias, cr.Name, StringComparison.OrdinalIgnoreCase));
                        if (idx >= 0) return pp.row[idx];
                    }
                    return Eval(e, pp.ctx);
                };
                pairs = StableSort(pairs, (a, b) =>
                {
                    for (int i = 0; i < s.OrderBy.Count; i++)
                    {
                        int c = CompareForSort(key(a, i), key(b, i));
                        if (c != 0) return s.OrderBy[i].desc ? -c : c;
                    }
                    return 0;
                });
            }

            if (s.Limit.HasValue) pairs = pairs.Take(s.Limit.Value).ToList();
            result.Rows = pairs.Select(pp => pp.row).ToList();
            result.Message = $"{result.Rows.Count} ぎょう みつかったよ";
            return result;
        }

        static List<T> StableSort<T>(List<T> list, Comparison<T> cmp)
        {
            return list.Select((x, i) => (x, i)).OrderBy(z => z, Comparer<(T x, int i)>.Create((a, b) =>
            {
                int c = cmp(a.x, b.x);
                return c != 0 ? c : a.i.CompareTo(b.i);
            })).Select(z => z.x).ToList();
        }

        // ---------- INSERT / UPDATE / DELETE ----------
        static ResultSet ExecInsert(Database db, InsertStmt s)
        {
            var t = db.Get(s.Table);
            var idx = s.Cols == null ? Enumerable.Range(0, t.Columns.Count).ToList()
                : s.Cols.Select(c => { int i = t.IndexOf(c); if (i < 0) throw new SqlException($"れつ「{c}」は ひょう「{t.Name}」に ないよ"); return i; }).ToList();
            var empty = new Ctx { Cols = new List<(string, string)>(), Row = new object[0] };
            foreach (var r in s.Rows)
            {
                if (r.Count != idx.Count) throw new SqlException($"れつの かず({idx.Count})と あたいの かず({r.Count})が ちがうよ");
                var row = new object[t.Columns.Count];
                for (int i = 0; i < idx.Count; i++) row[idx[i]] = Eval(r[i], empty);
                t.Rows.Add(row);
            }
            return new ResultSet { Message = $"{s.Rows.Count} ぎょうを ふやしたよ" };
        }

        static ResultSet ExecUpdate(Database db, UpdateStmt s)
        {
            var t = db.Get(s.Table);
            var cols = t.Columns.Select(c => (t.Name, c)).ToList();
            var sets = s.Sets.Select(x => { int i = t.IndexOf(x.col); if (i < 0) throw new SqlException($"れつ「{x.col}」は ひょう「{t.Name}」に ないよ"); return (i, x.e); }).ToList();
            int n = 0;
            for (int r = 0; r < t.Rows.Count; r++)
            {
                var ctx = new Ctx { Cols = cols, Row = t.Rows[r] };
                if (s.Where != null && !Truthy(Eval(s.Where, ctx))) continue;
                var nr = (object[])t.Rows[r].Clone();
                foreach (var (i, e) in sets) nr[i] = Eval(e, ctx);
                t.Rows[r] = nr; n++;
            }
            return new ResultSet { Message = $"{n} ぎょうを かえたよ" };
        }

        static ResultSet ExecDelete(Database db, DeleteStmt s)
        {
            var t = db.Get(s.Table);
            var cols = t.Columns.Select(c => (t.Name, c)).ToList();
            int n = t.Rows.RemoveAll(r => s.Where == null || Truthy(Eval(s.Where, new Ctx { Cols = cols, Row = r })));
            return new ResultSet { Message = $"{n} ぎょうを けしたよ" };
        }

        // ---------- expression evaluation ----------
        static bool ContainsAgg(Expr e)
        {
            switch (e)
            {
                case FuncE f: return f.IsAggregate || f.Args.Any(ContainsAgg);
                case Bin b: return ContainsAgg(b.L) || ContainsAgg(b.R);
                case Un u: return ContainsAgg(u.E);
                case IsNullE n: return ContainsAgg(n.E);
                case LikeE l: return ContainsAgg(l.E);
                case InE i: return ContainsAgg(i.E);
                case BetweenE be: return ContainsAgg(be.E);
            }
            return false;
        }

        static object Eval(Expr e, Ctx c)
        {
            switch (e)
            {
                case Lit l: return l.V;
                case ColRef cr: return Lookup(cr, c);
                case Un u:
                    {
                        var v = Eval(u.E, c);
                        if (u.Op == "NOT") return v == null ? null : (object)!Truthy(v);
                        if (v == null) return null;
                        return v is long lv ? (object)(-lv) : -ToNum(v);
                    }
                case IsNullE n: return (Eval(n.E, c) == null) != n.Not;
                case LikeE lk:
                    {
                        var v = Eval(lk.E, c); var pt = Eval(lk.Pat, c);
                        if (v == null || pt == null) return null;
                        return Like(ResultSet.Format(v), ResultSet.Format(pt)) != lk.Not;
                    }
                case InE ie:
                    {
                        var v = Eval(ie.E, c);
                        if (v == null) return null;
                        bool found = ie.List.Any(x => { var w = Eval(x, c); return w != null && Cmp(v, w) == 0; });
                        return found != ie.Not;
                    }
                case BetweenE be:
                    {
                        var v = Eval(be.E, c); var lo = Eval(be.Lo, c); var hi = Eval(be.Hi, c);
                        if (v == null || lo == null || hi == null) return null;
                        return (Cmp(v, lo) >= 0 && Cmp(v, hi) <= 0) != be.Not;
                    }
                case Bin b: return EvalBin(b, c);
                case FuncE f: return EvalFunc(f, c);
            }
            throw new SqlException("この しきは けいさん できないよ");
        }

        static object Lookup(ColRef cr, Ctx c)
        {
            int found = -1;
            for (int i = 0; i < c.Cols.Count; i++)
            {
                if (!string.Equals(c.Cols[i].col, cr.Name, StringComparison.OrdinalIgnoreCase)) continue;
                if (cr.Table != null && !string.Equals(c.Cols[i].table, cr.Table, StringComparison.OrdinalIgnoreCase)) continue;
                if (found >= 0) throw new SqlException($"れつ「{cr.Name}」が いくつかの ひょうに あるよ。「ひょうの なまえ.{cr.Name}」と かいてね");
                found = i;
            }
            if (found < 0) throw new SqlException($"れつ「{cr}」は ないよ");
            return c.Row[found];
        }

        static object EvalBin(Bin b, Ctx c)
        {
            if (b.Op == "AND")
            {
                var l = Eval(b.L, c); if (l != null && !Truthy(l)) return false;
                var r = Eval(b.R, c); if (r != null && !Truthy(r)) return false;
                return l == null || r == null ? null : (object)true;
            }
            if (b.Op == "OR")
            {
                var l = Eval(b.L, c); if (l != null && Truthy(l)) return true;
                var r = Eval(b.R, c); if (r != null && Truthy(r)) return true;
                return l == null || r == null ? null : (object)false;
            }
            var a = Eval(b.L, c); var z = Eval(b.R, c);
            if (a == null || z == null) return null;
            switch (b.Op)
            {
                case "=": return Cmp(a, z) == 0;
                case "<>": return Cmp(a, z) != 0;
                case "<": return Cmp(a, z) < 0;
                case ">": return Cmp(a, z) > 0;
                case "<=": return Cmp(a, z) <= 0;
                case ">=": return Cmp(a, z) >= 0;
                case "||": return ResultSet.Format(a) + ResultSet.Format(z);
            }
            if (a is long x && z is long y)
            {
                switch (b.Op)
                {
                    case "+": return x + y;
                    case "-": return x - y;
                    case "*": return x * y;
                    case "/": if (y == 0) return null; return x / y;
                    case "%": if (y == 0) return null; return x % y;
                }
            }
            double dx = ToNum(a), dy = ToNum(z);
            switch (b.Op)
            {
                case "+": return dx + dy;
                case "-": return dx - dy;
                case "*": return dx * dy;
                case "/": return dy == 0 ? null : (object)(dx / dy);
                case "%": return dy == 0 ? null : (object)(dx % dy);
            }
            throw new SqlException("つかえない しるしだよ: " + b.Op);
        }

        static object EvalFunc(FuncE f, Ctx c)
        {
            if (f.IsAggregate)
            {
                var rows = c.Group ?? new List<object[]> { c.Row };
                if (f.Name == "COUNT" && f.Star) return (long)rows.Count;
                if (f.Args.Count != 1) throw new SqlException($"{f.Name} には ( ) の なかに 1つ ひつようだよ");
                var vals = rows.Select(r => Eval(f.Args[0], new Ctx { Cols = c.Cols, Row = r })).Where(v => v != null).ToList();
                if (f.Distinct) { var seen = new HashSet<string>(); vals = vals.Where(v => seen.Add(KeyOf(v))).ToList(); }
                switch (f.Name)
                {
                    case "COUNT": return (long)vals.Count;
                    case "SUM":
                        if (vals.Count == 0) return null;
                        if (vals.All(v => v is long)) return vals.Sum(v => (long)v);
                        return vals.Sum(ToNum);
                    case "AVG": return vals.Count == 0 ? null : (object)vals.Average(ToNum);
                    case "MIN": return vals.Count == 0 ? null : vals.Aggregate((m, v) => Cmp(v, m) < 0 ? v : m);
                    case "MAX": return vals.Count == 0 ? null : vals.Aggregate((m, v) => Cmp(v, m) > 0 ? v : m);
                }
            }
            var args = f.Args.Select(a => Eval(a, c)).ToList();
            switch (f.Name)
            {
                case "UPPER": return args[0] == null ? null : ResultSet.Format(args[0]).ToUpperInvariant();
                case "LOWER": return args[0] == null ? null : ResultSet.Format(args[0]).ToLowerInvariant();
                case "LENGTH": return args[0] == null ? null : (object)(long)ResultSet.Format(args[0]).Length;
                case "ROUND":
                    {
                        if (args[0] == null) return null;
                        int d = args.Count > 1 ? (int)ToNum(args[1]) : 0;
                        return Math.Round(ToNum(args[0]), d, MidpointRounding.AwayFromZero);
                    }
                case "ABS": return args[0] == null ? null : args[0] is long l ? (object)Math.Abs(l) : Math.Abs(ToNum(args[0]));
            }
            throw new SqlException($"ことば「{f.Name}」は つかえないよ");
        }

        // ---------- helpers ----------
        static bool Truthy(object v)
        {
            if (v == null) return false;
            if (v is bool b) return b;
            if (v is long l) return l != 0;
            if (v is double d) return d != 0;
            return true;
        }

        static bool IsNum(object v) => v is long || v is double || v is bool;

        static double ToNum(object v)
        {
            if (v is long l) return l;
            if (v is double d) return d;
            if (v is bool b) return b ? 1 : 0;
            if (double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out var r)) return r;
            throw new SqlException($"「{v}」は すうじじゃ ないよ");
        }

        static int Cmp(object a, object b)
        {
            if (IsNum(a) && IsNum(b)) return ToNum(a).CompareTo(ToNum(b));
            return string.CompareOrdinal(ResultSet.Format(a), ResultSet.Format(b));
        }

        static int CompareForSort(object a, object b)
        {
            if (a == null) return b == null ? 0 : -1;
            if (b == null) return 1;
            return Cmp(a, b);
        }

        static string KeyOf(object v) => v == null ? "\0N" : (IsNum(v) ? "n" + ToNum(v).ToString("R", CultureInfo.InvariantCulture) : "s" + v);

        static bool Like(string s, string pat)
        {
            // % = 0文字以上, _ = 1文字（大文字小文字は区別しない）
            s = s.ToLowerInvariant(); pat = pat.ToLowerInvariant();
            var dp = new bool[pat.Length + 1, s.Length + 1];
            dp[0, 0] = true;
            for (int i = 1; i <= pat.Length; i++)
            {
                char pc = pat[i - 1];
                for (int j = 0; j <= s.Length; j++)
                {
                    if (pc == '%') dp[i, j] = dp[i - 1, j] || (j > 0 && dp[i, j - 1]);
                    else if (j > 0 && (pc == '_' || pc == s[j - 1])) dp[i, j] = dp[i - 1, j - 1];
                }
            }
            return dp[pat.Length, s.Length];
        }
    }
}
