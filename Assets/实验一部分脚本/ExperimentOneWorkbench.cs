using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation scoped to the existing experiment-one operation panel.</summary>
public sealed class ExperimentOneWorkbench : MonoBehaviour
{
    private ConsoleController terminal;
    private FinishExp1 submission;
    private Font font;
    private RectTransform surface;
    private readonly bool[] completed = new bool[3];
    private readonly Text[] steps = new Text[3];
    private readonly Image[] cards = new Image[3];
    private Text progress, localAddress, targetAddress, networkStatus, explanationTitle, explanation;
    private Button[] services;
    private Image firstLink, secondLink;
    private InputField answer;
    private GameObject feedback;
    private bool initialized;
    private static readonly Color Ink = new Color32(25, 46, 69, 255);
    private static readonly Color Muted = new Color32(94, 113, 133, 255);
    private static readonly Color Accent = new Color32(0, 133, 149, 255);
    private static readonly Color Pale = new Color32(230, 245, 247, 255);
    private static readonly Color Line = new Color32(213, 225, 235, 255);
    private static readonly Color Dark = new Color32(16, 30, 47, 255);
    public int CompletedCount { get { int n = 0; foreach (bool done in completed) if (done) n++; return n; } }

    public void Initialize(ConsoleController console, FinishExp1 finish, Font uiFont)
    {
        if (initialized) return;
        terminal = console; submission = finish;
        font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build(); initialized = true;
        terminal.CommandSucceeded += OnCommandSucceeded;
        ResetExperiment(); FitSurface();
    }
    private void OnEnable()
    {
        if (!initialized) return;
        terminal.CommandSucceeded -= OnCommandSucceeded;
        terminal.CommandSucceeded += OnCommandSucceeded;
        FitSurface();
    }
    private void OnDisable() { if (terminal != null) terminal.CommandSucceeded -= OnCommandSucceeded; }
    private void OnRectTransformDimensionsChange() { FitSurface(); }
    private void FitSurface()
    {
        if (surface == null) return;
        Rect area = ((RectTransform)transform).rect;
        surface.localScale = Vector3.one * Mathf.Max(0.01f, Mathf.Min(area.width / 1440f, area.height / 800f));
    }

    private void Build()
    {
        RectTransform root = (RectTransform)transform;
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        gameObject.AddComponent<Image>().color = new Color32(239, 244, 249, 255);
        surface = Box("Workbench", root, 0, 0, 1440, 800);
        surface.anchorMin = surface.anchorMax = surface.pivot = new Vector2(0.5f, 0.5f);
        surface.anchoredPosition = Vector2.zero;
        Label(surface, "LAB 01   /   网络安全基础", 24, 17, 650, 25, 15, Accent);
        Label(surface, "主机发现与端口扫描", 24, 45, 800, 42, 30, Ink, true);
        Label(surface, "模拟实验 · 设备与扫描结果均为教学数据", 920, 49, 496, 28, 17, Muted, false, TextAnchor.MiddleRight);
        RectTransform left = Panel(surface, "Tasks", 24, 108, 232, 668, Color.white);
        RectTransform center = Box("Workspace", surface, 272, 108, 760, 668);
        RectTransform right = Panel(surface, "Learning", 1048, 108, 368, 668, Color.white);
        Label(left, "实验任务", 20, 20, 192, 33, 23, Ink, true);
        progress = Label(left, "", 20, 60, 192, 27, 17, Accent);
        string[] titles = { "确认本机网络", "发现在线主机", "扫描目标端口" };
        string[] details = { "查看地址和所属网段", "找到局域网中的目标", "识别开放端口及服务" };
        for (int i = 0; i < 3; i++)
        {
            RectTransform card = Panel(left, "Step" + i, 16, 106 + i * 118, 200, 104, Pale);
            cards[i] = card.GetComponent<Image>();
            steps[i] = Label(card, "", 12, 12, 176, 24, 16, Accent, true);
            Label(card, titles[i], 12, 39, 176, 26, 20, Ink, true);
            Label(card, details[i], 12, 72, 176, 22, 15, Muted);
        }
        Label(left, "操作目标", 20, 483, 192, 26, 18, Ink, true);
        Label(left, "根据终端结果，找出目标主机提供 HTTPS 服务的端口。", 20, 520, 192, 85, 18, Muted);
        ButtonAt(left, "重新开始", 20, 610, 192, 38, ResetExperiment, Pale, Accent);
        BuildTopology(center); BuildTerminal(center);
        Label(right, "结果与原理", 20, 20, 328, 33, 23, Ink, true);
        explanationTitle = Label(right, "", 20, 72, 328, 54, 21, Accent, true);
        explanation = Label(right, "", 20, 136, 328, 231, 19, Ink);
        Label(right, "点击术语查看说明", 20, 380, 328, 24, 15, Muted);
        ButtonAt(right, "/24", 20, 418, 100, 37, () => Explain("/24 · 网络前缀", "IPv4 地址共 32 位。/24 表示前 24 位为网络部分，后 8 位为主机部分。\n\n192.168.1.2/24 所在网段是 192.168.1.0/24，共包含 256 个地址；通常可分配给主机的地址有 254 个。"), Pale, Accent);
        ButtonAt(right, "Host is up", 130, 418, 118, 37, () => Explain("Host is up · 主机在线", "扫描收到了目标的响应，因此将它标记为在线。\n\n主机发现回答“哪些主机可以被发现”，不能据此知道它们开放了哪些端口。"), Pale, Accent);
        ButtonAt(right, "open", 258, 418, 90, 37, () => Explain("open · 端口开放", "open 表示目标的该端口有程序接受连接。\n\n端口开放本身不代表存在漏洞。SERVICE 列通常根据端口号给出服务名称，实际服务仍需进一步确认。"), Pale, Accent);
        Panel(right, "Divider", 20, 478, 328, 1, Line);
        Label(right, "目标主机的 HTTPS 端口是多少？", 20, 494, 328, 45, 19, Ink, true);
        answer = InputAt(right, "Answer", 20, 548, 174, 42, "输入端口号", false);
        answer.contentType = InputField.ContentType.IntegerNumber; answer.characterLimit = 5;
        Button submit = ButtonAt(right, "提交答案", 206, 548, 142, 42, null, Accent, Color.white);
        RectTransform feedbackRect = Panel(right, "Feedback", 20, 603, 328, 51, Pale);
        feedback = feedbackRect.gameObject;
        Text feedbackText = Label(feedbackRect, "", 10, 5, 308, 41, 16, Ink);
        submission.BindForm(answer, submit, feedback, feedbackText);
    }

    private void BuildTopology(RectTransform parent)
    {
        RectTransform topology = Panel(parent, "Topology", 0, 0, 760, 226, Color.white);
        Label(topology, "实验网络", 20, 15, 300, 27, 20, Ink, true);
        networkStatus = Label(topology, "", 20, 183, 720, 29, 16, Muted);
        firstLink = Panel(topology, "LocalLink", 178, 100, 117, 3, Line).GetComponent<Image>();
        secondLink = Panel(topology, "TargetLink", 465, 100, 117, 3, Line).GetComponent<Image>();
        RectTransform local = Panel(topology, "Kali", 20, 59, 158, 109, Pale);
        Label(local, ">_  Kali Linux", 12, 13, 134, 30, 20, Ink, true);
        Label(local, "扫描主机", 12, 47, 134, 22, 15, Muted);
        localAddress = Label(local, "", 12, 76, 140, 23, 16, Accent);
        RectTransform router = Panel(topology, "Switch", 295, 75, 170, 74, new Color32(232, 239, 247, 255));
        Label(router, "交换机 / Switch", 8, 9, 154, 27, 18, Ink, true, TextAnchor.MiddleCenter);
        Label(router, "同一局域网", 8, 42, 154, 22, 15, Muted, false, TextAnchor.MiddleCenter);
        RectTransform target = Panel(topology, "Target", 582, 59, 158, 109, new Color32(240, 243, 247, 255));
        Label(target, "目标主机", 12, 13, 134, 30, 20, Ink, true);
        Label(target, "设备信息", 12, 47, 134, 22, 15, Muted);
        targetAddress = Label(target, "", 12, 76, 140, 23, 16, Accent);
    }

    private void BuildTerminal(RectTransform parent)
    {
        RectTransform shell = Panel(parent, "Terminal", 0, 242, 760, 426, Dark);
        Panel(shell, "TerminalHeader", 0, 0, 760, 43, new Color32(31, 49, 70, 255));
        Label(shell, ">_  Kali / 模拟终端", 16, 7, 400, 29, 17, Color.white, true);
        ButtonAt(shell, "清屏", 675, 7, 67, 29, () => terminal.SubmitCommand("clear"), new Color32(50, 72, 94, 255), Color.white);
        RectTransform viewport = Panel(shell, "Viewport", 16, 54, 728, 260, Dark);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform body = Box("Content", viewport, 0, 0, 728, 100);
        body.anchorMin = new Vector2(0, 1); body.anchorMax = Vector2.one;
        body.pivot = new Vector2(0, 1); body.sizeDelta = new Vector2(0, 100);
        Text output = Label(body, "", 0, 0, 728, 100, 16, new Color32(220, 233, 245, 255));
        output.verticalOverflow = VerticalWrapMode.Overflow;
        output.rectTransform.anchorMin = Vector2.zero; output.rectTransform.anchorMax = Vector2.one;
        output.rectTransform.offsetMin = output.rectTransform.offsetMax = Vector2.zero;
        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = body; scroll.viewport = viewport; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
        Text prompt = Label(shell, "root@kali:~#", 16, 330, 143, 38, 17, new Color32(101, 222, 199, 255));
        InputField command = InputAt(shell, "Command", 161, 330, 483, 38, "输入命令，按 Enter 执行", true);
        ButtonAt(shell, "执行", 655, 330, 89, 38, () => terminal.SubmitCommand(command.text), Accent, Color.white);
        Label(shell, "Enter 执行 · 滚轮查看历史 · help 查看命令", 16, 388, 728, 23, 15, new Color32(143, 169, 192, 255));
        terminal.BindTerminal(command, prompt, output, scroll, body);
        services = new Button[3];
        string[] ports = { "22 / SSH", "80 / HTTP", "443 / HTTPS" };
        string[] meanings = { "SSH 通常使用 TCP 22 端口，为远程登录和系统管理提供加密连接。", "HTTP 通常使用 TCP 80 端口，用于传输网页内容；HTTP 本身不提供传输加密。", "HTTPS 通常使用 TCP 443 端口，通过 TLS 保护网页通信。" };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            services[i] = ButtonAt(parent, ports[i], 350 + i * 133, 183, 126, 29,
                () => Explain(ports[index], meanings[index] + "\n\nIP 地址定位主机，端口定位主机上的服务入口。\n\n本实验按常见端口映射展示服务名称。开放端口本身不等于存在漏洞。"), Pale, Accent);
        }
    }

    public void ResetExperiment()
    {
        for (int i = 0; i < 3; i++) completed[i] = false;
        answer.text = ""; feedback.SetActive(false);
        terminal.ResetTerminal(); Refresh();
        Explain("先确认自己的网络位置", "在终端输入 ip addr 并执行。\n\n找到 eth0 下的 inet 字段，读取本机 IPv4 地址和网络前缀。\n\n随后发现同一网段的主机，再扫描目标端口。点击术语可以了解含义。");
    }
    private void OnCommandSucceeded(ExperimentOneCommandKind kind)
    {
        int i = (int)kind - 1;
        if (i < 0 || i >= 3) return;
        completed[i] = true; Refresh();
        if (kind == ExperimentOneCommandKind.LocalNetwork)
            Explain("已确认本机地址", "本机：192.168.1.2/24\n所属网段：192.168.1.0/24\n\n127.0.0.1 是回环地址，表示本机。eth0 是本实验使用的模拟网卡。\n\n下一步：输入 nmap -sn 192.168.1.0/24，查找在线主机。");
        else if (kind == ExperimentOneCommandKind.HostDiscovery)
            Explain("发现两台在线主机", "192.168.1.2 是本机。\n192.168.1.3 是目标主机。\n\n-sn 只进行主机发现，不扫描端口。因此目前还不能判断目标提供哪些服务。\n\n下一步：输入 nmap 192.168.1.3。");
        else Explain("已获得目标的端口信息", "目标：192.168.1.3\n22 / SSH，80 / HTTP，443 / HTTPS\n\nopen 表示该端口有程序接受连接。点击拓扑下方的端口标签，了解对应服务。\n\n根据 SERVICE 列，回答下方问题。");
    }
    private void Refresh()
    {
        progress.text = "已完成 " + CompletedCount + " / 3 项操作";
        for (int i = 0; i < 3; i++)
        {
            steps[i].text = "0" + (i + 1) + (completed[i] ? "   已完成" : "   待操作");
            cards[i].color = completed[i] ? Pale : new Color32(244, 247, 250, 255);
        }
        localAddress.text = completed[0] ? ExperimentOneSimulation.LocalAddress + "/24" : "地址尚未读取";
        targetAddress.text = completed[1] || completed[2] ? ExperimentOneSimulation.TargetAddress : "地址尚未发现";
        firstLink.color = completed[0] || completed[1] || completed[2] ? Accent : Line;
        secondLink.color = completed[1] || completed[2] ? Accent : Line;
        networkStatus.text = completed[2] ? "已发现服务入口" : completed[1] ? "同一局域网 · 已发现目标，端口信息尚未知" : "连接关系示意 · 通过命令逐步获取设备信息";
        foreach (Button service in services) service.gameObject.SetActive(completed[2]);
    }
    private void Explain(string title, string body) { explanationTitle.text = title; explanation.text = body; }

    private RectTransform Box(string name, Transform parent, float x, float y, float width, float height)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        return rect;
    }
    private RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        RectTransform rect = Box(name, parent, x, y, w, h);
        rect.gameObject.AddComponent<Image>().color = color; return rect;
    }
    private Text Label(Transform parent, string value, float x, float y, float w, float h, int size, Color color,
        bool bold = false, TextAnchor align = TextAnchor.UpperLeft)
    {
        Text text = Box("Text", parent, x, y, w, h).gameObject.AddComponent<Text>();
        text.font = font; text.text = value; text.fontSize = size; text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.color = color; text.alignment = align; text.raycastTarget = false;
        text.supportRichText = false; text.verticalOverflow = VerticalWrapMode.Truncate; return text;
    }
    private Button ButtonAt(Transform parent, string value, float x, float y, float w, float h,
        UnityEngine.Events.UnityAction click, Color background, Color foreground)
    {
        RectTransform rect = Panel(parent, value, x, y, w, h, background);
        Button button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Image>();
        ColorBlock colors = button.colors; colors.highlightedColor = new Color(0.86f, 0.93f, 0.95f); button.colors = colors;
        Label(rect, value, 4, 0, w - 8, h, 16, foreground, false, TextAnchor.MiddleCenter);
        if (click != null) button.onClick.AddListener(click); return button;
    }
    private InputField InputAt(Transform parent, string name, float x, float y, float w, float h, string placeholder, bool dark)
    {
        RectTransform rect = Panel(parent, name, x, y, w, h, dark ? new Color32(31, 49, 70, 255) : new Color32(238, 244, 248, 255));
        InputField field = rect.gameObject.AddComponent<InputField>();
        Text value = Label(rect, "", 10, 0, w - 20, h, 17, dark ? Color.white : Ink, false, TextAnchor.MiddleLeft);
        Text hint = Label(rect, placeholder, 10, 0, w - 20, h, 16, dark ? new Color32(162, 184, 204, 255) : Muted, false, TextAnchor.MiddleLeft);
        field.textComponent = value; field.placeholder = hint; field.targetGraphic = rect.GetComponent<Image>();
        field.lineType = InputField.LineType.SingleLine; field.characterLimit = 150; return field;
    }
}
