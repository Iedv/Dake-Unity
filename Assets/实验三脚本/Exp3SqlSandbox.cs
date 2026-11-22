using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// A deliberately small SQL interpreter. It only operates on this experiment's in-memory table.
// Parse the complete batch first, then evaluate a copy so errors cannot leave partial mutations.
public sealed class Exp3SqlSandbox
{
    public sealed class Result
    {
        public bool Success;
        public bool DataChanged;
        public string Message;
        public readonly List<(string Employee, string Rating)> Rows = new List<(string, string)>();
        public readonly List<string> NewAchievements = new List<string>();
    }

    private sealed class Row
    {
        public decimal Id;
        public string User, Grade, Code;
        public Row Clone() => (Row)MemberwiseClone();
        public object Get(string column)
        {
            switch (column)
            {
                case "id": return Id;
                case "user": return User;
                case "grade": return Grade;
                default: return Code;
            }
        }
        public void Set(string column, object value)
        {
            if (column == "id") Id = Number(value);
            else if (column == "user") User = value == null ? null : Display(value);
            else if (column == "grade") Grade = value == null ? null : Display(value);
            else Code = value == null ? null : Display(value);
        }
    }

    private sealed class Database
    {
        public bool Exists = true;
        public readonly List<Row> Rows = new List<Row>();
        public Database Clone()
        {
            var copy = new Database { Exists = Exists };
            foreach (Row row in Rows) copy.Rows.Add(row.Clone());
            return copy;
        }
        public void RequireTable()
        {
            if (!Exists) throw new SqlError("表 grades 已被删除，可点击「重置数据」恢复。");
        }
    }

    private sealed class SqlError : Exception
    {
        public SqlError(string message) : base(message) { }
    }

    private Database database;
    private readonly HashSet<string> achievements = new HashSet<string>();
    public int AchievementCount => achievements.Count;
    public int RowCount => database.Rows.Count;
    public bool TableExists => database.Exists;

    public Exp3SqlSandbox() { Reset(); }

    public void Reset()
    {
        database = new Database();
        string[] names = { "员工甲", "员工乙", "员工丙", "员工丁", "员工戊" };
        string[] grades = { "D", "A", "B", "C", "B" };
        string[] codes = { "10q174bw", "b2key", "c3key", "d4key", "e5key" };
        for (int i = 0; i < names.Length; i++)
            database.Rows.Add(new Row { Id = i + 1, User = names[i], Grade = grades[i], Code = codes[i] });
    }

    public static string BuildQuery(string input)
    {
        return "SELECT user, grade FROM grades WHERE code = '" + (input ?? string.Empty) + "'";
    }

    public Result ExecuteInput(string input) => Execute(BuildQuery(input));

    // Validation never evaluates commands or awards achievements. Used by the live preview.
    public static string Validate(string sql)
    {
        try { new Parser(sql).ParseBatch(); return null; }
        catch (SqlError error) { return error.Message; }
    }

    public Result Execute(string sql)
    {
        var result = new Result();
        try
        {
            List<Command> commands = new Parser(sql).ParseBatch();
            Database working = database.Clone();
            var effects = new Effects();
            foreach (Command command in commands) command(working, result, effects);
            // Show the resulting table immediately after a mutation, rather than stale SELECT rows.
            if (result.DataChanged)
            {
                result.Rows.Clear();
                if (working.Exists)
                    foreach (Row row in working.Rows) result.Rows.Add((row.User, row.Grade));
            }
            database = working;
            foreach (string title in effects.Achievements)
                if (achievements.Add(title)) result.NewAchievements.Add(title);
            result.Success = true;
            result.Message = effects.Messages.Count == 0
                ? $"查询完成，返回 {result.Rows.Count} 条记录。"
                : string.Join("；", effects.Messages) + "。当前数据已刷新。";
            if (result.NewAchievements.Count > 0)
                result.Message += " 隐藏成就解锁：「" + string.Join("」「", result.NewAchievements) + "」！";
        }
        catch (Exception error) when (error is SqlError || error is OverflowException)
        {
            result.Rows.Clear();
            result.DataChanged = false;
            result.Message = "SQL 未执行：" + (error is OverflowException ? "数值超出支持范围。" : error.Message);
        }
        return result;
    }

    private sealed class Effects
    {
        public readonly List<string> Messages = new List<string>();
        public readonly HashSet<string> Achievements = new HashSet<string>();
    }
    private delegate object Expression(Row row);
    private delegate void Command(Database db, Result result, Effects effects);

    private enum Kind { Word, Identifier, String, Number, Symbol, End }
    private sealed class Token
    {
        public Kind Kind;
        public string Text;
        public int Position;
    }

    private static List<Token> Tokenize(string sql)
    {
        if (sql == null || sql.Length > 8192) throw new SqlError("指令长度应在 8192 字符以内。");
        var tokens = new List<Token>();
        int i = 0;
        while (i < sql.Length)
        {
            if (tokens.Count >= 2048) throw new SqlError("指令过于复杂，请拆分后尝试。");
            char c = sql[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c == '-' && i + 1 < sql.Length && sql[i + 1] == '-')
            {
                while (i < sql.Length && sql[i] != '\n' && sql[i] != '\r') i++;
                continue;
            }
            if (c == '/' && i + 1 < sql.Length && sql[i + 1] == '*')
            {
                int end = sql.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0) throw new SqlError($"第 {i + 1} 字符处的块注释需要补全 */。");
                i = end + 2;
                continue;
            }
            int start = i;
            if (c == '\'' || c == '"')
            {
                char quote = c;
                var value = new StringBuilder();
                bool closed = false;
                i++;
                while (i < sql.Length)
                {
                    c = sql[i++];
                    if (c != quote) { value.Append(c); continue; }
                    if (i < sql.Length && sql[i] == quote) { value.Append(quote); i++; continue; }
                    closed = true;
                    break;
                }
                if (!closed) throw new SqlError($"第 {start + 1} 字符处的引号尚未闭合。");
                tokens.Add(new Token { Kind = quote == '\'' ? Kind.String : Kind.Identifier,
                    Text = value.ToString(), Position = start });
                continue;
            }
            if (char.IsLetter(c) || c == '_')
            {
                while (i < sql.Length && (char.IsLetterOrDigit(sql[i]) || sql[i] == '_')) i++;
                tokens.Add(new Token { Kind = Kind.Word, Text = sql.Substring(start, i - start), Position = start });
                continue;
            }
            if (char.IsDigit(c))
            {
                while (i < sql.Length && char.IsDigit(sql[i])) i++;
                if (i < sql.Length && sql[i] == '.')
                {
                    i++;
                    while (i < sql.Length && char.IsDigit(sql[i])) i++;
                }
                tokens.Add(new Token { Kind = Kind.Number, Text = sql.Substring(start, i - start), Position = start });
                continue;
            }
            string symbol = c.ToString();
            if (i + 1 < sql.Length)
            {
                string pair = sql.Substring(i, 2);
                if (pair == "<=" || pair == ">=" || pair == "<>" || pair == "!=" || pair == "||")
                { symbol = pair; i++; }
            }
            if ("=<>!+-*/%(),;|".IndexOf(c) < 0)
                throw new SqlError($"第 {i + 1} 字符「{c}」不在实验支持的语法内。");
            tokens.Add(new Token { Kind = Kind.Symbol, Text = symbol, Position = start });
            i++;
        }
        tokens.Add(new Token { Kind = Kind.End, Text = "指令末尾", Position = sql.Length });
        return tokens;
    }

    private sealed class Select
    {
        public Expression First, Second, Filter;
        public bool FromTable, Distinct;
        public readonly List<Expression> Orders = new List<Expression>();
        public readonly List<bool> Descending = new List<bool>();
        public int Limit = int.MaxValue;

        public List<(string Employee, string Rating)> Evaluate(Database db)
        {
            if (FromTable) db.RequireTable();
            var source = FromTable ? db.Rows : new List<Row> { new Row() };
            var filtered = new List<Row>();
            foreach (Row row in source)
                if (Filter == null || Truth(Filter(row)) == true) filtered.Add(row);
            // Stable insertion sort keeps ties in their original table order.
            for (int i = 1; i < filtered.Count && Orders.Count > 0; i++)
            {
                Row row = filtered[i];
                int j = i - 1;
                while (j >= 0 && CompareRows(filtered[j], row) > 0)
                { filtered[j + 1] = filtered[j]; j--; }
                filtered[j + 1] = row;
            }
            var rows = new List<(string, string)>();
            foreach (Row row in filtered)
            {
                var pair = (Display(First(row)), Display(Second(row)));
                if (!Distinct || !rows.Contains(pair)) rows.Add(pair);
            }
            if (rows.Count > Limit) rows.RemoveRange(Limit, rows.Count - Limit);
            return rows;
        }
        private int CompareRows(Row a, Row b)
        {
            for (int i = 0; i < Orders.Count; i++)
            {
                int comparison = Compare(Orders[i](a), Orders[i](b));
                if (comparison != 0) return Descending[i] ? -comparison : comparison;
            }
            return 0;
        }
    }

    private sealed class Parser
    {
        private readonly List<Token> tokens;
        private int index, depth, columnReferences;
        private Token Current => tokens[index];
        public Parser(string sql) { tokens = Tokenize(sql); }
        private bool At(string text) => (Current.Kind == Kind.Word || Current.Kind == Kind.Symbol) &&
            string.Equals(Current.Text, text, StringComparison.OrdinalIgnoreCase);
        private bool Take(string text) { if (!At(text)) return false; index++; return true; }
        private void Expect(string text) { if (!Take(text)) Fail("需要 " + text); }
        private void Fail(string message)
        { throw new SqlError($"第 {Current.Position + 1} 字符附近：{message}。"); }

        public List<Command> ParseBatch()
        {
            var commands = new List<Command>();
            while (Current.Kind != Kind.End)
            {
                if (Take(";")) continue;
                if (commands.Count >= 32) Fail("一次最多执行 32 条语句");
                if (At("SELECT")) commands.Add(ParseSelectCommand());
                else if (Take("UPDATE")) commands.Add(ParseUpdate());
                else if (Take("DELETE")) commands.Add(ParseDelete());
                else if (Take("DROP")) commands.Add(ParseDrop());
                else Fail("支持 SELECT、UPDATE、DELETE 和 DROP TABLE");
                if (Current.Kind != Kind.End && !Take(";")) Fail("语句之间需要分号，或存在未支持的语法");
            }
            if (commands.Count == 0) Fail("请输入 SQL 指令");
            return commands;
        }

        private Command ParseSelectCommand()
        {
            var selects = new List<Select> { ParseSelect() };
            var unionAll = new List<bool>();
            while (Take("UNION"))
            {
                unionAll.Add(Take("ALL"));
                selects.Add(ParseSelect());
            }
            if (selects.Count > 1 && selects.Exists(select => select.Orders.Count > 0 || select.Limit != int.MaxValue))
                Fail("当前子集不支持 UNION 与 ORDER BY / LIMIT 混用，请分开尝试");
            return (db, result, effects) =>
            {
                var rows = selects[0].Evaluate(db);
                for (int i = 1; i < selects.Count; i++)
                {
                    rows.AddRange(selects[i].Evaluate(db));
                    if (!unionAll[i - 1])
                    {
                        var unique = new List<(string, string)>();
                        foreach (var row in rows) if (!unique.Contains(row)) unique.Add(row);
                        rows = unique;
                    }
                }
                result.Rows.Clear();
                result.Rows.AddRange(rows);
            };
        }

        private Select ParseSelect()
        {
            Expect("SELECT");
            int initialReferences = columnReferences;
            var select = new Select { Distinct = Take("DISTINCT") };
            // The experiment exposes two result columns; projection width is checked, not guessed.
            select.First = ParseExpression();
            Expect(",");
            select.Second = ParseExpression();
            if (Take("FROM")) { Table(); select.FromTable = true; }
            if (Take("WHERE")) select.Filter = ParseExpression();
            if (Take("ORDER"))
            {
                Expect("BY");
                do
                {
                    // SQL's ORDER BY 1 / 2 refers to the projected columns.
                    Expression order;
                    if (Current.Kind == Kind.Number && (Current.Text == "1" || Current.Text == "2") &&
                        (tokens[index + 1].Text == "," || tokens[index + 1].Kind == Kind.End ||
                         IsOrderTerminator(tokens[index + 1].Text)))
                    { order = Current.Text == "1" ? select.First : select.Second; index++; }
                    else order = ParseExpression();
                    select.Orders.Add(order);
                    bool descending = Take("DESC");
                    if (!descending) Take("ASC");
                    select.Descending.Add(descending);
                } while (Take(","));
            }
            if (Take("LIMIT"))
            {
                int limit;
                if (Current.Kind != Kind.Number || !int.TryParse(Current.Text, out limit) || limit < 0)
                    Fail("LIMIT 需要非负整数");
                select.Limit = int.Parse(Current.Text, CultureInfo.InvariantCulture);
                index++;
            }
            if (!select.FromTable && columnReferences != initialReferences)
                Fail("引用字段时需要 FROM grades");
            return select;
        }
        private static bool IsOrderTerminator(string value)
        {
            return value == ";" || string.Equals(value, "DESC", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "ASC", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "LIMIT", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "UNION", StringComparison.OrdinalIgnoreCase);
        }
        private void Table()
        {
            if ((Current.Kind != Kind.Word && Current.Kind != Kind.Identifier) ||
                !string.Equals(Current.Text, "grades", StringComparison.OrdinalIgnoreCase)) Fail("实验只提供 grades 表");
            index++;
        }
        private string Column()
        {
            string name = Current.Text.ToLowerInvariant();
            if ((Current.Kind != Kind.Word && Current.Kind != Kind.Identifier) ||
                (name != "id" && name != "user" && name != "grade" && name != "code"))
                Fail("字段应为 id、user、grade 或 code");
            index++;
            columnReferences++;
            return name;
        }

        private Command ParseUpdate()
        {
            Table(); Expect("SET");
            var assignments = new Dictionary<string, Expression>();
            do
            {
                string column = Column(); Expect("=");
                if (assignments.ContainsKey(column)) Fail("同一字段不能重复赋值");
                assignments.Add(column, ParseExpression());
            } while (Take(","));
            Expression filter = Take("WHERE") ? ParseExpression() : null;
            return (db, result, effects) =>
            {
                db.RequireTable();
                int changed = 0;
                foreach (Row row in db.Rows)
                {
                    if (filter != null && Truth(filter(row)) != true) continue;
                    Row original = row.Clone();
                    foreach (var assignment in assignments) row.Set(assignment.Key, assignment.Value(original));
                    if (row.User != original.User || row.Grade != original.Grade || row.Code != original.Code || row.Id != original.Id)
                        changed++;
                }
                effects.Messages.Add($"UPDATE 修改了 {changed} 条记录");
                if (changed > 0) { result.DataChanged = true; effects.Achievements.Add("绩效改写者"); }
            };
        }
        private Command ParseDelete()
        {
            Expect("FROM"); Table();
            Expression filter = Take("WHERE") ? ParseExpression() : null;
            return (db, result, effects) =>
            {
                db.RequireTable();
                int deleted = db.Rows.RemoveAll(row => filter == null || Truth(filter(row)) == true);
                effects.Messages.Add($"DELETE 删除了 {deleted} 条记录");
                if (deleted > 0) { result.DataChanged = true; effects.Achievements.Add("消失的记录"); }
            };
        }
        private Command ParseDrop()
        {
            Expect("TABLE"); Table();
            return (db, result, effects) =>
            {
                db.RequireTable();
                db.Exists = false;
                db.Rows.Clear();
                result.DataChanged = true;
                effects.Messages.Add("DROP TABLE 删除了 grades 表，可重置恢复");
                effects.Achievements.Add("从删表到重来");
            };
        }

        private Expression ParseExpression()
        {
            if (++depth > 64) Fail("表达式嵌套不能超过 64 层");
            Expression expression = ParseOr();
            depth--;
            return expression;
        }
        private Expression ParseOr()
        {
            Expression left = ParseAnd();
            while (Take("OR"))
            {
                Expression a = left, b = ParseAnd();
                left = row => Or(Truth(a(row)), Truth(b(row)));
            }
            return left;
        }
        private Expression ParseAnd()
        {
            Expression left = ParseNot();
            while (Take("AND"))
            {
                Expression a = left, b = ParseNot();
                left = row => And(Truth(a(row)), Truth(b(row)));
            }
            return left;
        }
        private Expression ParseNot()
        {
            if (!Take("NOT")) return ParseComparison();
            if (++depth > 64) Fail("表达式嵌套不能超过 64 层");
            Expression value = ParseNot();
            depth--;
            return row => Negate(Truth(value(row)));
        }
        private Expression ParseComparison()
        {
            Expression left = ParseSum();
            if (Take("IS"))
            {
                bool negate = Take("NOT"); Expect("NULL");
                return row => negate ? left(row) != null : left(row) == null;
            }
            bool not = Take("NOT");
            if (Take("LIKE"))
            {
                Expression pattern = ParseSum();
                return row => MaybeNot(Like(left(row), pattern(row)), not);
            }
            if (Take("IN"))
            {
                Expect("(");
                var items = new List<Expression> { ParseExpression() };
                while (Take(",")) items.Add(ParseExpression());
                Expect(")");
                return row =>
                {
                    object value = left(row);
                    bool? found = false;
                    foreach (Expression item in items) found = Or(found, Equal(value, item(row)));
                    return MaybeNot(found, not);
                };
            }
            if (not) Fail("NOT 后需要 LIKE 或 IN");
            if (Current.Kind != Kind.Symbol) return left;
            string operation = Current.Text;
            if (operation != "=" && operation != "!=" && operation != "<>" && operation != "<" &&
                operation != ">" && operation != "<=" && operation != ">=") return left;
            index++;
            Expression right = ParseSum();
            return row =>
            {
                object a = left(row), b = right(row);
                if (a == null || b == null) return null;
                int compare = Compare(a, b);
                switch (operation)
                {
                    case "=": return compare == 0;
                    case "!=": case "<>": return compare != 0;
                    case "<": return compare < 0;
                    case ">": return compare > 0;
                    case "<=": return compare <= 0;
                    default: return compare >= 0;
                }
            };
        }
        private Expression ParseSum()
        {
            Expression left = ParseProduct();
            while (At("+") || At("-") || At("||"))
            {
                string operation = Current.Text; index++;
                Expression a = left, b = ParseProduct();
                left = row => Calculate(a(row), b(row), operation);
            }
            return left;
        }
        private Expression ParseProduct()
        {
            Expression left = ParseUnary();
            while (At("*") || At("/") || At("%"))
            {
                string operation = Current.Text; index++;
                Expression a = left, b = ParseUnary();
                left = row => Calculate(a(row), b(row), operation);
            }
            return left;
        }
        private Expression ParseUnary()
        {
            if (!At("+") && !At("-")) return ParsePrimary();
            bool negative = Take("-");
            if (!negative) Expect("+");
            if (++depth > 64) Fail("表达式嵌套不能超过 64 层");
            Expression value = ParseUnary();
            depth--;
            return row => value(row) == null ? null : (object)(Number(value(row)) * (negative ? -1m : 1m));
        }
        private Expression ParsePrimary()
        {
            if (Take("(")) { Expression inner = ParseExpression(); Expect(")"); return inner; }
            if (Take("NULL")) return row => null;
            if (Take("TRUE")) return row => true;
            if (Take("FALSE")) return row => false;
            if (Current.Kind == Kind.String)
            { string text = Current.Text; index++; return row => text; }
            if (Current.Kind == Kind.Number)
            {
                decimal number;
                if (!decimal.TryParse(Current.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out number))
                    Fail("数字超出支持范围");
                index++;
                return row => number;
            }
            if (Current.Kind == Kind.Word && tokens[index + 1].Text == "(")
            {
                string function = Current.Text.ToUpperInvariant(); index += 2;
                if (function != "LOWER" && function != "UPPER" && function != "LENGTH" && function != "ABS")
                    Fail("支持的函数为 LOWER、UPPER、LENGTH、ABS");
                Expression argument = ParseExpression(); Expect(")");
                return row =>
                {
                    object value = argument(row);
                    if (value == null) return null;
                    if (function == "LOWER") return Display(value).ToLowerInvariant();
                    if (function == "UPPER") return Display(value).ToUpperInvariant();
                    if (function == "LENGTH") return (decimal)new StringInfo(Display(value)).LengthInTextElements;
                    return Math.Abs(Number(value));
                };
            }
            string column = Column();
            return row => row.Get(column);
        }
    }

    private static string Display(object value) => value == null ? "NULL" : Convert.ToString(value, CultureInfo.InvariantCulture);
    private static decimal Number(object value)
    {
        decimal number;
        if (value is bool) return (bool)value ? 1m : 0m;
        if (value != null && decimal.TryParse(Display(value), NumberStyles.Number,
            CultureInfo.InvariantCulture, out number)) return number;
        throw new SqlError("算术运算需要数字。");
    }
    private static bool? Truth(object value)
    {
        if (value == null) return null;
        if (value is bool) return (bool)value;
        decimal number;
        return decimal.TryParse(Display(value), NumberStyles.Number, CultureInfo.InvariantCulture, out number) && number != 0m;
    }
    private static bool? Negate(bool? value) => value.HasValue ? (bool?)!value.Value : null;
    private static bool? MaybeNot(bool? value, bool negate) => negate ? Negate(value) : value;
    private static bool? Or(bool? a, bool? b) => a == true || b == true ? true : a == null || b == null ? (bool?)null : false;
    private static bool? And(bool? a, bool? b) => a == false || b == false ? false : a == null || b == null ? (bool?)null : true;
    private static bool? Equal(object a, object b) => a == null || b == null ? (bool?)null : Compare(a, b) == 0;
    private static int Compare(object a, object b)
    {
        if (a == null || b == null) return a == b ? 0 : a == null ? -1 : 1;
        decimal x, y;
        if ((a is decimal || b is decimal || a is bool || b is bool) &&
            decimal.TryParse(Display(a is bool ? ((bool)a ? 1m : 0m) : a), NumberStyles.Number, CultureInfo.InvariantCulture, out x) &&
            decimal.TryParse(Display(b is bool ? ((bool)b ? 1m : 0m) : b), NumberStyles.Number, CultureInfo.InvariantCulture, out y))
            return x.CompareTo(y);
        return string.Compare(Display(a), Display(b), StringComparison.Ordinal);
    }
    private static object Calculate(object a, object b, string operation)
    {
        if (a == null || b == null) return null;
        if (operation == "||") return Display(a) + Display(b);
        decimal x = Number(a), y = Number(b);
        switch (operation)
        {
            case "+": return x + y;
            case "-": return x - y;
            case "*": return x * y;
            case "/": return y == 0m ? null : (object)(x / y);
            default: return y == 0m ? null : (object)(x % y);
        }
    }
    private static bool? Like(object value, object pattern)
    {
        if (value == null || pattern == null) return null;
        string text = Display(value), match = Display(pattern);
        var previous = new bool[text.Length + 1];
        previous[0] = true;
        foreach (char c in match)
        {
            var current = new bool[text.Length + 1];
            current[0] = c == '%' && previous[0];
            for (int i = 1; i <= text.Length; i++)
                current[i] = c == '%' ? previous[i] || current[i - 1]
                    : previous[i - 1] && (c == '_' || char.ToUpperInvariant(c) == char.ToUpperInvariant(text[i - 1]));
            previous = current;
        }
        return previous[text.Length];
    }
}
