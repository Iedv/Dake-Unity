using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

// 面向本实验的简化 Snort 规则解析器，只校验实验需要的结构与匹配条件。
public static class Exp4RuleParser
{
    public sealed class ContentCondition
    {
        public string Value;
        public bool NoCase;
    }

    public sealed class Rule
    {
        public string Message;
        public int Sid;
        public int Revision;
        public readonly List<ContentCondition> Contents = new List<ContentCondition>();
        public readonly List<Regex> Patterns = new List<Regex>();

        public bool Matches(string attack)
        {
            if (string.IsNullOrEmpty(attack)) return false;
            foreach (ContentCondition content in Contents)
            {
                if (content.Value.Length == 0) return false;
                StringComparison comparison = content.NoCase
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;
                if (attack.IndexOf(content.Value, comparison) < 0) return false;
            }
            foreach (Regex pattern in Patterns)
            {
                try
                {
                    if (!pattern.IsMatch(attack)) return false;
                }
                catch (RegexMatchTimeoutException)
                {
                    return false;
                }
            }
            return Contents.Count > 0 || Patterns.Count > 0;
        }
    }

    private sealed class Option
    {
        public string Key;
        public string Value;
    }

    public static bool TryParse(string text, out Rule rule, out string error)
    {
        rule = null;
        error = null;
        text = (text ?? string.Empty).Trim();
        if (text.Length == 0) return Fail("规则不能为空。", out error);
        if (text.Length > 8192) return Fail("规则长度不能超过 8192 个字符。", out error);
        if (Regex.IsMatch(text, @"\[(msg|content)\]"))
            return Fail("请替换模板中的 [msg] 和 [content] 占位符。", out error);

        string optionText;
        if (!SplitHeader(text, out optionText, out error)) return false;

        List<Option> options;
        if (!SplitOptions(optionText, out options, out error)) return false;

        var parsed = new Rule();
        bool hasMessage = false;
        bool hasSid = false;
        bool hasRevision = false;
        foreach (Option option in options)
        {
            string key = option.Key;
            string value = option.Value;
            if (key == "msg")
            {
                string message;
                if (hasMessage) return Fail("msg 选项重复。", out error);
                if (!TryQuoted(value, out message) || string.IsNullOrWhiteSpace(message))
                    return Fail("msg 必须使用双引号并包含非空说明。", out error);
                parsed.Message = message;
                hasMessage = true;
            }
            else if (key == "content")
            {
                string content;
                if (!TryQuoted(value, out content) || string.IsNullOrWhiteSpace(content))
                    return Fail("content 必须使用双引号并包含非空内容。", out error);
                parsed.Contents.Add(new ContentCondition { Value = content });
            }
            else if (key == "nocase")
            {
                if (parsed.Contents.Count == 0)
                    return Fail("nocase 需要紧跟在 content 之后。", out error);
                parsed.Contents[parsed.Contents.Count - 1].NoCase = true;
            }
            else if (key == "pcre")
            {
                string pcre;
                Regex pattern;
                if (!TryQuoted(value, out pcre)) return Fail("pcre 必须使用双引号。", out error);
                if (!TryParsePcre(pcre, out pattern, out error)) return false;
                parsed.Patterns.Add(pattern);
            }
            else if (key == "sid")
            {
                int sid;
                if (hasSid || !TryPositiveInteger(value, out sid))
                    return Fail("sid 必须是唯一的正整数。", out error);
                parsed.Sid = sid;
                hasSid = true;
            }
            else if (key == "rev")
            {
                int revision;
                if (hasRevision || !TryPositiveInteger(value, out revision))
                    return Fail("rev 必须是正整数。", out error);
                parsed.Revision = revision;
                hasRevision = true;
            }
            else if (key == "depth" || key == "offset" || key == "distance" || key == "within")
            {
                int number;
                if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number)
                    || number < 0 || (key == "depth" && number == 0) || (key == "within" && number == 0))
                    return Fail(key + " 需要填写有效整数。", out error);
            }
            else if (key == "flow" || key == "classtype" || key == "reference"
                || key == "priority" || key == "metadata" || key == "detection_filter"
                || key == "fast_pattern")
            {
                if (key != "fast_pattern" && string.IsNullOrWhiteSpace(value))
                    return Fail(key + " 不能为空。", out error);
            }
            else
            {
                return Fail("本实验暂不支持选项：" + key, out error);
            }
        }

        if (!hasMessage) return Fail("缺少 msg。", out error);
        if (!hasSid) return Fail("缺少 sid。", out error);
        if (!hasRevision) return Fail("缺少 rev。", out error);
        if (parsed.Contents.Count == 0 && parsed.Patterns.Count == 0)
            return Fail("至少需要一条 content 或 pcre 检测条件。", out error);

        rule = parsed;
        return true;
    }

    private static bool SplitHeader(string text, out string optionText, out string error)
    {
        optionText = null;
        error = null;
        int open = text.IndexOf('(');
        int close = text.LastIndexOf(')');
        if (open < 0 || close <= open || text.Substring(close + 1).Trim().Length != 0)
            return Fail("规则必须使用 alert ... (选项) 的完整格式。", out error);

        string header = text.Substring(0, open).Trim();
        string[] parts = header.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 7 || parts[0] != "alert" || parts[4] != "->")
            return Fail("规则头应为：alert 协议 源地址 源端口 -> 目的地址 目的端口。", out error);

        string protocol = parts[1].ToLowerInvariant();
        if (protocol != "tcp" && protocol != "udp" && protocol != "icmp" && protocol != "ip")
            return Fail("协议仅支持 tcp、udp、icmp 或 ip。", out error);

        optionText = text.Substring(open + 1, close - open - 1);
        return true;
    }

    private static bool SplitOptions(string text, out List<Option> options, out string error)
    {
        options = new List<Option>();
        error = null;
        var part = new StringBuilder();
        bool quoted = false;
        bool escaped = false;
        foreach (char c in text)
        {
            if (escaped)
            {
                part.Append(c);
                escaped = false;
                continue;
            }
            if (quoted && c == '\\')
            {
                part.Append(c);
                escaped = true;
                continue;
            }
            if (c == '"') quoted = !quoted;
            if (c == ';' && !quoted)
            {
                string raw = part.ToString().Trim();
                if (raw.Length == 0) return Fail("存在空选项。", out error);
                Option option;
                if (!ParseOption(raw, out option, out error)) return false;
                options.Add(option);
                part.Length = 0;
            }
            else part.Append(c);
        }
        if (quoted || escaped) return Fail("字符串缺少结束双引号。", out error);
        if (part.ToString().Trim().Length != 0) return Fail("每个选项必须以分号结尾。", out error);
        return true;
    }

    private static bool ParseOption(string raw, out Option option, out string error)
    {
        option = null;
        error = null;
        int colon = -1;
        bool quoted = false;
        bool escaped = false;
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (escaped)
            {
                escaped = false;
                continue;
            }
            if (quoted && c == '\\')
            {
                escaped = true;
                continue;
            }
            if (c == '"')
            {
                quoted = !quoted;
                continue;
            }
            if (c == ':' && !quoted)
            {
                colon = i;
                break;
            }
        }
        if (quoted || escaped) return Fail("字符串缺少结束双引号。", out error);

        string key;
        string value;
        if (colon < 0)
        {
            key = raw.Trim();
            value = string.Empty;
        }
        else
        {
            key = raw.Substring(0, colon).Trim();
            value = raw.Substring(colon + 1).Trim();
        }
        if (key.Length == 0) return Fail("选项缺少名称。", out error);
        option = new Option { Key = key.ToLowerInvariant(), Value = value };
        return true;
    }

    private static bool TryQuoted(string value, out string decoded)
    {
        decoded = null;
        if (value.Length < 2 || value[0] != '"' || value[value.Length - 1] != '"') return false;
        var result = new StringBuilder();
        for (int i = 1; i < value.Length - 1; i++)
        {
            char c = value[i];
            if (c == '"') return false;
            if (c == '\\')
            {
                if (++i >= value.Length - 1) return false;
                char next = value[i];
                if (next == '"' || next == '\\') result.Append(next);
                else
                {
                    result.Append(c);
                    result.Append(next);
                }
            }
            else result.Append(c);
        }
        decoded = result.ToString();
        return true;
    }

    private static bool TryParsePcre(string value, out Regex pattern, out string error)
    {
        pattern = null;
        error = null;
        if (value.Length < 3 || value[0] != '/')
            return Fail("pcre 必须使用 /表达式/标志 的格式。", out error);
        int end = value.LastIndexOf('/');
        if (end <= 0) return Fail("pcre 必须使用 /表达式/标志 的格式。", out error);

        string expression = value.Substring(1, end - 1);
        string flags = value.Substring(end + 1);
        if (expression.Length == 0) return Fail("pcre 表达式不能为空。", out error);
        if (expression.Length > 1024) return Fail("pcre 表达式过长。", out error);

        RegexOptions options = RegexOptions.None;
        foreach (char flag in flags)
        {
            if (flag == 'i') options |= RegexOptions.IgnoreCase;
            else if (flag == 'm') options |= RegexOptions.Multiline;
            else if (flag == 's') options |= RegexOptions.Singleline;
            else if (flag == 'x') options |= RegexOptions.IgnorePatternWhitespace;
            else return Fail("不支持的 pcre 标志：" + flag, out error);
        }

        try
        {
            pattern = new Regex(expression, options, TimeSpan.FromMilliseconds(100));
        }
        catch (ArgumentException)
        {
            return Fail("pcre 表达式格式错误。", out error);
        }
        return true;
    }

    private static bool TryPositiveInteger(string value, out int result)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)
            && result > 0;
    }

    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }
}
