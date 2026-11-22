using System;

public static class Exp3SqlSandboxTests
{
    private static int assertions;
    private static void Assert(bool condition, string name)
    {
        assertions++;
        if (!condition) throw new Exception("FAILED: " + name);
    }
    private static Exp3SqlSandbox.Result Query(Exp3SqlSandbox db, string input, int count)
    {
        var result = db.ExecuteInput(input);
        Assert(result.Success, "valid input: " + input + " / " + result.Message);
        Assert(result.Rows.Count == count, "row count: " + input);
        return result;
    }
    private static void Invalid(Exp3SqlSandbox db, string input)
    {
        var result = db.ExecuteInput(input);
        Assert(!result.Success && result.Rows.Count == 0 && !result.DataChanged, "invalid: " + input);
    }

    public static int Main()
    {
        try { Run(); return 0; }
        catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
    }

    private static void Run()
    {
        var db = new Exp3SqlSandbox();
        Assert(Query(db, "10q174bw", 1).Rows[0] == ("员工甲", "D"), "initial key and Chinese names");
        Query(db, "wrong", 0);
        Query(db, null, 0);
        Query(db, "10Q174BW", 0);
        Query(db, "' or '1'='1", 5);
        Query(db, "' OR 1=1 --", 5);
        Query(db, "' or 1=2 --", 0);
        Query(db, "' or 'a'='b", 0);
        Query(db, "' OR 1=1 AND 0=1 --", 0);
        Query(db, "' OR 1=1 OR 0=1 AND 0=1 --", 5);
        Query(db, "' OR (1=1 OR 0=1) AND 0=1 --", 0);
        Query(db, "' OR NOT (1=2) --", 5);
        Query(db, "' OR id * 2 + 1 >= 9 --", 2);
        Query(db, "' OR -(id + 1) = -3 --", 1);
        Query(db, "' OR 7 % 3 = 1 --", 5);
        Query(db, "' OR grade IN ('A', 'B') --", 3);
        Query(db, "' OR grade NOT IN ('A', 'B') --", 2);
        Query(db, "' OR grade IN (NULL) --", 0);
        Query(db, "' OR grade NOT IN ('A', NULL) --", 0);
        Query(db, "' OR NULL = NULL --", 0);
        Query(db, "' OR NULL IS NULL --", 5);
        Query(db, "' OR NULL IS NOT NULL --", 0);
        Query(db, "' OR 1/0 IS NULL --", 5);
        Query(db, "' OR (NULL AND FALSE) IS NULL --", 0);
        Query(db, "' OR (NULL OR TRUE) = TRUE --", 5);
        Query(db, "' OR LOWER(grade)='b' --", 2);
        Query(db, "' OR UPPER('b')=grade --", 2);
        Query(db, "' OR LENGTH(user)=3 --", 5);
        Query(db, "' OR ABS(id - 3)=1 --", 2);
        Query(db, "' OR user LIKE '员工_' --", 5);
        Query(db, "' OR user LIKE '%丙%' --", 1);
        Query(db, "' OR user NOT LIKE '%丙%' --", 4);
        Query(db, "' OR 'a'||'b'='ab' --", 5);
        Query(db, "' OR \"id\" = 2 --", 1);
        Query(db, "' /* comment containing ' and ; */ OR 1=1 --", 5);
        Query(db, "' -- comment\n OR id=2 --", 1);
        Query(db, "O''Reilly", 0);
        Query(db, "'; -- comment containing ' DROP TABLE grades", 0);
        Query(db, "' UNION SELECT user, grade FROM grades WHERE grade='B' --", 2);
        Query(db, "10q174bw' UNION SELECT user, grade FROM grades WHERE id=1 --", 1);
        Query(db, "10q174bw' UNION ALL SELECT user, grade FROM grades WHERE id=1 --", 2);
        Assert(Query(db, "' UNION SELECT '彩蛋', '你好' --", 1).Rows[0] == ("彩蛋", "你好"), "literal UNION");
        var sorted = Query(db, "' OR TRUE ORDER BY grade DESC, id LIMIT 2 --", 2);
        Assert(sorted.Rows[0].Employee == "员工甲" && sorted.Rows[1].Employee == "员工丁", "ORDER BY values");
        Assert(Query(db, "' OR TRUE ORDER BY 2 ASC, id LIMIT 1 --", 1).Rows[0].Employee == "员工乙", "ORDER BY ordinal");
        Query(db, "' OR TRUE LIMIT 0 --", 0);
        Query(db, "' or '1", 5);
        Query(db, "' or 'a", 0);
        Invalid(db, "' OR 1=1");
        Invalid(db, "' /*");
        Invalid(db, "' OR missing=1 --");
        Invalid(db, "'; SELECT user, grade FROM secrets --");
        Invalid(db, "' UNION SELECT 'one' --");
        Invalid(db, "'; SELECT user, grade --");
        Invalid(db, "' OR COUNT(id)=1 --");
        Invalid(db, "' OR TRUE LIMIT -1 --");
        Invalid(db, "' OR TRUE LIMIT 9999999999999999999999 --");
        Invalid(db, "' UNION SELECT user, grade FROM grades ORDER BY grade --");
        Invalid(db, "' OR " + new string('(', 70) + "1" + new string(')', 70) + " --");
        Invalid(db, "' OR " + new string('-', 150).Replace("-", "- ") + "1 --");

        Assert(Exp3SqlSandbox.Validate("SELECT user, grade FROM grades WHERE id='1'") == null, "ID preview");
        Assert(Exp3SqlSandbox.Validate("SELECT user, grade FROM grades WHERE user LIKE '%甲%'") == null, "pattern preview");
        Assert(Exp3SqlSandbox.Validate("SELECT user, grade FROM grades ORDER BY grade DESC, id LIMIT 5") == null, "order preview");
        Assert(Exp3SqlSandbox.Validate("SELECT user, grade FROM grades ORDER BY id DESC LIMIT 5") == null, "order field");
        Assert(Exp3SqlSandbox.Validate("SELECT user, grade FROM grades ORDER BY 'grade DESC' LIMIT 5") == null, "quoted sort is a constant");
        Assert(Exp3SqlSandbox.Validate("SELECT user, grade FROM grades ORDER BY grade DESC ' LIMIT 5") != null, "invalid order quote");
        Assert(Exp3SqlSandbox.Validate(null) != null && Exp3SqlSandbox.Validate(new string('x', 9000)) != null, "input budgets");

        var noChange = Query(db, "'; UPDATE grades SET grade='D' WHERE id=1; --", 0);
        Assert(!noChange.DataChanged && db.AchievementCount == 0, "no-op UPDATE has no achievement");
        Query(db, "'; DELETE FROM grades WHERE 1=2; --", 0);
        Assert(db.RowCount == 5 && db.AchievementCount == 0, "false DELETE has no achievement");
        var updated = Query(db, "'; UPDATE grades SET grade='S' WHERE user='员工甲'; --", 5);
        Assert(updated.DataChanged && updated.NewAchievements.Count == 1 && db.AchievementCount == 1, "UPDATE achievement");
        Assert(Query(db, "10q174bw", 1).Rows[0].Rating == "S", "UPDATE persists");
        var repeated = Query(db, "'; UPDATE grades SET grade='A' WHERE id=1; --", 5);
        Assert(repeated.NewAchievements.Count == 0, "achievement awarded once");
        var deleted = Query(db, "'; DELETE FROM grades WHERE grade='B'; --", 3);
        Assert(deleted.NewAchievements.Count == 1 && db.RowCount == 3, "DELETE persists and snapshot updates");
        var dropped = Query(db, "'; DROP TABLE grades; --", 0);
        Assert(!db.TableExists && dropped.NewAchievements.Count == 1 && db.AchievementCount == 3, "DROP achievement");
        Invalid(db, "10q174bw");
        db.Reset();
        Assert(db.TableExists && db.RowCount == 5 && db.AchievementCount == 3, "reset restores table and preserves collection");
        Assert(Query(db, "10q174bw", 1).Rows[0].Rating == "D", "reset restores original grade");

        var atomic = new Exp3SqlSandbox();
        Invalid(atomic, "'; UPDATE grades SET grade='S'; UPDATE grades SET id='bad'; --");
        Assert(Query(atomic, "10q174bw", 1).Rows[0].Rating == "D" && atomic.AchievementCount == 0, "runtime rollback and no achievement");
        Invalid(atomic, "'; DELETE FROM grades; SELECT user, grade FROM missing; --");
        Assert(atomic.RowCount == 5, "parse before any execution");
        Invalid(atomic, "'; DROP TABLE grades; SELECT user, grade FROM grades; --");
        Assert(atomic.TableExists && atomic.RowCount == 5, "DROP rollback on later runtime error");
        Query(atomic, "'; UPDATE grades SET user='O''Reilly', grade=NULL WHERE id=1; --", 5);
        Query(atomic, "' OR user='O''Reilly' AND grade IS NULL --", 1);
        Query(atomic, "'; UPDATE grades SET code=grade, grade=code WHERE id=2; --", 5);
        Assert(Query(atomic, "A", 1).Rows[0].Rating == "b2key", "SET evaluates all expressions on the old row");
        Assert(!atomic.Execute("SELECT \"NULL\", 'x'").Success, "quoted identifiers are not NULL keywords");
        Console.WriteLine("PASS: " + assertions + " assertions");
    }
}
