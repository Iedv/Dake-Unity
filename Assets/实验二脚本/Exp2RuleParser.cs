using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

// A deliberately limited teaching simulator, not a complete Snort engine.
public static class Exp2RuleParser
{
    public const string SourceIp = "192.168.1.100";
    public const string DestinationIp = "192.168.1.2";

    public sealed class Rule
    {
        public string Protocol;
        public string Message;
        public string Flags;
        public int Sid;
        public int Revision;
        public int Count;
        public int Seconds;
        public bool HasContent;

        public bool MatchesSimulation()
        {
            // Six SYN packets, one second apart, from a single source.
            // Only the basic flags in the supplied templates are supported.
            return Protocol == "tcp" && Flags == "S" && !HasContent
                && Math.Min(6, Seconds) > Count;
        }
    }

    public static bool TryParse(string text, out Rule rule, out string error)
    {
        rule = null;
        error = null;
        text = (text ?? "").Trim();
        if (text.Length == 0 || text.Length > 4096)
            return Fail("规则为空或超过 4096 个字符。", out error);
        if (Regex.IsMatch(text, @"\[(protocol|msg|flags)\]"))
            return Fail("请填写 [protocol]、[msg] 和 [flags] 占位符。", out error);

        var header = Regex.Match(text,
            @"^alert\s+(tcp|udp|icmp)\s+\$EXTERNAL_NET\s+any\s+->\s+\$HOME_NET\s+any\s*\((.*)\)\s*$");
        if (!header.Success)
            return Fail("规则头格式错误；本实验请保留模板的地址、端口和方向，协议填写 tcp、udp 或 icmp。", out error);

        List<string> options;
        if (!SplitOptions(header.Groups[2].Value, out options, out error)) return false;
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var option in options)
        {
            int colon = option.IndexOf(':');
            if (colon <= 0) return Fail("选项应使用 名称:值; 的格式。", out error);
            string key = option.Substring(0, colon).Trim();
            string value = option.Substring(colon + 1).Trim();
            if (key != "msg" && key != "flags" && key != "sid" && key != "rev"
                && key != "detection_filter" && key != "content" && key != "depth" && key != "offset")
                return Fail("本实验暂不支持选项：" + key, out error);
            if (values.ContainsKey(key)) return Fail("选项重复：" + key, out error);
            values.Add(key, value);
        }

        string rawMessage;
        string message;
        if (!values.TryGetValue("msg", out rawMessage) || !TryQuoted(rawMessage, out message)
            || string.IsNullOrWhiteSpace(message))
            return Fail("msg 必须包含完整的双引号和非空报警说明。", out error);
        int sid, revision;
        if (!PositiveInteger(values, "sid", out sid) || !PositiveInteger(values, "rev", out revision))
            return Fail("sid 和 rev 必须是正整数。", out error);

        string filter;
        if (!values.TryGetValue("detection_filter", out filter))
            return Fail("缺少 detection_filter。", out error);
        var rate = Regex.Match(filter, @"^track\s+by_src\s*,\s*count\s+(\d+)\s*,\s*seconds\s+(\d+)$");
        int count = 0, seconds = 0;
        if (!rate.Success || !int.TryParse(rate.Groups[1].Value, out count) || count <= 0
            || !int.TryParse(rate.Groups[2].Value, out seconds) || seconds <= 0)
            return Fail("detection_filter 应为 track by_src, count 正整数, seconds 正整数。", out error);

        string flags;
        values.TryGetValue("flags", out flags);
        string protocol = header.Groups[1].Value;
        if (flags != null && (protocol != "tcp" || !Regex.IsMatch(flags, @"^(0|[FSRPAUCE]+)$")))
            return Fail("flags 仅用于 tcp；本实验支持 S、F、0、FPU 等基本标志组合。", out error);
        if (protocol == "tcp" && flags == null && !values.ContainsKey("content"))
            return Fail("TCP 模板需要填写 flags 或 content 条件。", out error);
        if (flags != null && flags != "0" && new HashSet<char>(flags).Count != flags.Length)
            return Fail("flags 中不能重复填写同一标志。", out error);

        string content;
        string decodedContent;
        if (values.TryGetValue("content", out content)
            && (!TryQuoted(content, out decodedContent) || string.IsNullOrWhiteSpace(decodedContent)))
            return Fail("content 必须包含完整的双引号和非空内容。", out error);
        foreach (string key in new[] { "depth", "offset" })
        {
            string value;
            int number;
            if (values.TryGetValue(key, out value)
                && (!values.ContainsKey("content") || !int.TryParse(value, out number) || number < 0
                    || (key == "depth" && number == 0)))
                return Fail(key + " 需要与 content 一起使用，并填写有效整数。", out error);
        }

        rule = new Rule { Protocol = protocol, Message = message, Flags = flags,
            Sid = sid, Revision = revision, Count = count, Seconds = seconds,
            HasContent = values.ContainsKey("content") };
        return true;
    }

    private static bool SplitOptions(string text, out List<string> options, out string error)
    {
        options = new List<string>();
        error = null;
        var part = new StringBuilder();
        bool quoted = false, escaped = false;
        foreach (char c in text)
        {
            if (escaped) { part.Append(c); escaped = false; continue; }
            if (quoted && c == '\\') { part.Append(c); escaped = true; continue; }
            if (c == '"') quoted = !quoted;
            if (c == ';' && !quoted)
            {
                if (part.ToString().Trim().Length == 0) return Fail("存在空选项。", out error);
                options.Add(part.ToString().Trim());
                part.Length = 0;
            }
            else part.Append(c);
        }
        if (quoted || escaped) return Fail("字符串缺少结束双引号。", out error);
        if (part.ToString().Trim().Length != 0) return Fail("每个选项必须以分号结尾。", out error);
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
                c = value[i];
                if (c != '"' && c != '\\') return false;
            }
            result.Append(c);
        }
        decoded = result.ToString();
        return true;
    }

    private static bool PositiveInteger(Dictionary<string, string> values, string key, out int result)
    {
        result = 0;
        string value;
        return values.TryGetValue(key, out value) && int.TryParse(value, out result) && result > 0;
    }

    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }
}
