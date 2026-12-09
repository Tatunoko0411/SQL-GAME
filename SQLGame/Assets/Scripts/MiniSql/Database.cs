using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MiniSql
{
    public class SqlException : Exception
    {
        public SqlException(string msg) : base(msg) { }
    }

    public class Table
    {
        public string Name;
        public List<string> Columns = new List<string>();
        public List<object[]> Rows = new List<object[]>();

        public Table(string name, params string[] columns)
        {
            Name = name;
            Columns.AddRange(columns);
        }

        public Table Add(params object[] values)
        {
            if (values.Length != Columns.Count) throw new ArgumentException("column count mismatch in " + Name);
            Rows.Add(values.Select(Normalize).ToArray());
            return this;
        }

        public int IndexOf(string col)
        {
            for (int i = 0; i < Columns.Count; i++)
                if (string.Equals(Columns[i], col, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        public Table Clone()
        {
            var t = new Table(Name, Columns.ToArray());
            foreach (var r in Rows) t.Rows.Add((object[])r.Clone());
            return t;
        }

        static object Normalize(object v)
        {
            if (v is int i) return (long)i;
            if (v is float f) return (double)f;
            return v;
        }
    }

    public class Database
    {
        public readonly Dictionary<string, Table> Tables = new Dictionary<string, Table>(StringComparer.OrdinalIgnoreCase);
        public readonly List<string> Order = new List<string>();

        public Table AddTable(Table t)
        {
            Tables[t.Name] = t;
            if (!Order.Contains(t.Name)) Order.Add(t.Name);
            return t;
        }

        public Table Get(string name)
        {
            if (!Tables.TryGetValue(name, out var t)) throw new SqlException($"テーブル「{name}」は存在しません");
            return t;
        }

        public Database Clone()
        {
            var d = new Database();
            foreach (var n in Order) d.AddTable(Tables[n].Clone());
            return d;
        }
    }

    public class ResultSet
    {
        public List<string> Columns = new List<string>();
        public List<object[]> Rows = new List<object[]>();
        public string Message;
        public bool Ordered;

        public static string Format(object v)
        {
            if (v == null) return "NULL";
            if (v is double d) return d.ToString("0.##", CultureInfo.InvariantCulture);
            if (v is bool b) return b ? "1" : "0";
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        /// <summary>値の集合として一致するか（ORDER BY 指定時は順序も比較）。列名は比較しない。</summary>
        public bool SameData(ResultSet other, bool checkOrder)
        {
            if (Columns.Count != other.Columns.Count || Rows.Count != other.Rows.Count) return false;
            var a = Rows.Select(RowKey).ToList();
            var b = other.Rows.Select(RowKey).ToList();
            if (!checkOrder) { a.Sort(StringComparer.Ordinal); b.Sort(StringComparer.Ordinal); }
            return a.SequenceEqual(b);
        }

        static string RowKey(object[] r) => string.Join("\u0001", r.Select(Format));
    }
}
