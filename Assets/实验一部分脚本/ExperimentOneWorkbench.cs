using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation scoped to the existing experiment-one operation panel.</summary>
public sealed class ExperimentOneWorkbench : MonoBehaviour
{
    private ConsoleController terminal;
    private FinishExp1 submission;
    private Font font;
    private Sprite kaliSprite, switchSprite, targetSprite;
    private RectTransform surface, taskPanel, compactPanel, workspace, topology, shell;
    private RectTransform kaliNode, switchNode, targetNode;
    private readonly bool[] completed = new bool[3];
    private readonly Text[] steps = new Text[3];
    private readonly Image[] cards = new Image[3];
    private readonly int[] hints = new int[4];
    private Text progress, compactProgress, localAddress, targetAddress, explanationTitle, explanation, hintCaption;
    private Button[] services;
    private Button submitButton;
    private Image firstLink, secondLink;
    private InputField answer;
    private GameObject feedback;
    private bool initialized, tasksCollapsed, hasSubmitted;
    private bool lastAnswerCorrect;
    private static readonly Color Ink = new Color32(25, 46, 69, 255);
    private static readonly Color Muted = new Color32(94, 113, 133, 255);
    private static readonly Color Accent = new Color32(0, 133, 149, 255);
    private static readonly Color Pale = new Color32(230, 245, 247, 255);
    private static readonly Color Line = new Color32(213, 225, 235, 255);
    private static readonly Color Dark = new Color32(16, 30, 47, 255);
    public int CompletedCount { get { int n = 0; foreach (bool done in completed) if (done) n++; return n; } }
    public bool TasksCollapsed => tasksCollapsed;
    public bool HasSubmitted => hasSubmitted;
    public float WorkspaceWidth => workspace.sizeDelta.x;
    private int Stage => ExperimentOneGuidance.Stage(completed[0], completed[1], completed[2]);

    public void Initialize(ConsoleController console, FinishExp1 finish, Font uiFont,
        Sprite kali, Sprite networkSwitch, Sprite target)
    {
        if (initialized) return;
        terminal = console; submission = finish;
        kaliSprite = kali; switchSprite = networkSwitch; targetSprite = target;
        font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build(); initialized = true; Subscribe();
        ResetExperiment(); ApplyTaskLayout(); FitSurface();
    }
    private void Subscribe()
    {
        terminal.CommandSucceeded -= OnCommandSucceeded;
        terminal.CommandSucceeded += OnCommandSucceeded;
        submission.AnswerEvaluated -= OnAnswerEvaluated;
        submission.AnswerEvaluated += OnAnswerEvaluated;
    }
    private void OnEnable()
    {
        if (!initialized) return;
        Subscribe(); FitSurface();
    }
    private void OnDisable()
    {
        if (terminal != null) terminal.CommandSucceeded -= OnCommandSucceeded;
        if (submission != null) submission.AnswerEvaluated -= OnAnswerEvaluated;
    }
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
        BuildTasks();
        workspace = Box("Workspace", surface, 272, 108, 760, 668);
        BuildTopology(); BuildTerminal(); BuildLearning();
    }

    private void BuildTasks()
    {
        taskPanel = Panel(surface, "Tasks", 24, 108, 232, 668, Color.white);
        Label(taskPanel, "实验任务", 20, 20, 138, 33, 23, Ink, true);
        ButtonAt(taskPanel, "收起", 166, 20, 50, 33, ToggleTasks, Pale, Accent);
        progress = Label(taskPanel, "", 20, 60, 192, 27, 17, Accent);
        string[] titles = { "查看地址和所属网段", "找到局域网中的目标", "识别开放端口及服务" };
        string[] details = { "确认本机网络", "发现在线主机", "扫描目标端口" };
        for (int i = 0; i < 3; i++)
        {
            RectTransform card = Panel(taskPanel, "Step" + i, 16, 106 + i * 118, 200, 104, Pale);
            cards[i] = card.GetComponent<Image>();
            steps[i] = Label(card, "", 12, 12, 176, 24, 16, Accent, true);
            Label(card, titles[i], 12, 39, 176, 26, 18, Ink, true);
            Label(card, details[i], 12, 72, 176, 22, 15, Muted);
        }
        Label(taskPanel, "操作目标", 20, 483, 192, 26, 18, Ink, true);
        Label(taskPanel, "根据终端结果，找出目标主机提供 HTTPS 服务的端口。", 20, 520, 192, 85, 18, Muted);
        ButtonAt(taskPanel, "重新开始", 20, 610, 192, 38, ResetExperiment, Pale, Accent);
        compactPanel = Panel(surface, "TasksCompact", 24, 108, 64, 668, Color.white);
        ButtonAt(compactPanel, "展开", 8, 20, 48, 33, ToggleTasks, Pale, Accent);
        Label(compactPanel, "任务", 5, 82, 54, 29, 19, Ink, true, TextAnchor.MiddleCenter);
        compactProgress = Label(compactPanel, "", 5, 121, 54, 29, 18, Accent, false, TextAnchor.MiddleCenter);
    }

    public void ToggleTasks()
    {
        tasksCollapsed = !tasksCollapsed;
        ApplyTaskLayout();
    }
    private void ApplyTaskLayout()
    {
        taskPanel.gameObject.SetActive(!tasksCollapsed);
        compactPanel.gameObject.SetActive(tasksCollapsed);
        float width = tasksCollapsed ? 928 : 760;
        workspace.anchoredPosition = new Vector2(tasksCollapsed ? 104 : 272, -108);
        workspace.sizeDelta = new Vector2(width, 668);
        kaliNode.anchoredPosition = new Vector2(20, -49);
        switchNode.anchoredPosition = new Vector2(width / 2 - 79, -49);
        targetNode.anchoredPosition = new Vector2(width - 178, -49);
        SetLine(firstLink.rectTransform, 151, width / 2 - 51);
        SetLine(secondLink.rectTransform, width / 2 + 51, width - 151);
        terminal.RefreshLayout();
    }
    private void SetLine(RectTransform line, float start, float end)
    {
        line.anchoredPosition = new Vector2(start, -92);
        line.sizeDelta = new Vector2(end - start, 2);
    }

    private void BuildTopology()
    {
        topology = Panel(workspace, "Topology", 0, 0, 760, 226, Color.white);
        StretchX(topology, 0, 0);
        Label(topology, "实验网络", 20, 13, 300, 27, 20, Ink, true);
        firstLink = Panel(topology, "LocalLink", 151, 92, 178, 2, Line).GetComponent<Image>();
        secondLink = Panel(topology, "TargetLink", 431, 92, 178, 2, Line).GetComponent<Image>();
        firstLink.raycastTarget = secondLink.raycastTarget = false;
        kaliNode = Device(topology, "Kali", "Kali Linux", kaliSprite);
        switchNode = Device(topology, "Switch", "交换机", switchSprite);
        targetNode = Device(topology, "Target", "目标主机", targetSprite);
        localAddress = Label(kaliNode, "", 0, 111, 158, 24, 16, Accent, false, TextAnchor.MiddleCenter);
        targetAddress = Label(targetNode, "", 0, 111, 158, 24, 16, Accent, false, TextAnchor.MiddleCenter);
        services = new Button[3];
        string[] ports = { "22", "80", "443" };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            services[i] = ButtonAt(targetNode, ports[i], i * 54, 145, 50, 27, () => InspectPort(index), Pale, Accent);
        }
    }
    private RectTransform Device(Transform parent, string name, string caption, Sprite sprite)
    {
        RectTransform node = Box(name, parent, 0, 49, 158, 174);
        Image icon = Box("DeviceIcon", node, 35, 0, 88, 78).gameObject.AddComponent<Image>();
        icon.sprite = sprite; icon.preserveAspect = true; icon.raycastTarget = false;
        Label(node, caption, 0, 84, 158, 26, 19, Ink, false, TextAnchor.MiddleCenter);
        return node;
    }
    private void BuildTerminal()
    {
        shell = Panel(workspace, "Terminal", 0, 242, 760, 426, Dark);
        StretchX(shell, 0, 0);
        RectTransform header = Panel(shell, "TerminalHeader", 0, 0, 760, 43, new Color32(31, 49, 70, 255));
        StretchX(header, 0, 0);
        Label(shell, ">_  Kali / 模拟终端", 16, 7, 400, 29, 17, Color.white, true);
        Button clear = ButtonAt(shell, "清屏", 0, 7, 67, 29, () => terminal.SubmitCommand("clear"), new Color32(50, 72, 94, 255), Color.white);
        AnchorRight((RectTransform)clear.transform, 16);
        RectTransform viewport = Panel(shell, "Viewport", 16, 54, 728, 260, Dark);
        StretchX(viewport, 16, 16);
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
        StretchX((RectTransform)command.transform, 161, 116);
        Button execute = ButtonAt(shell, "执行", 0, 330, 89, 38, () => terminal.SubmitCommand(command.text), Accent, Color.white);
        AnchorRight((RectTransform)execute.transform, 16);
        Text footer = Label(shell, "Enter 执行 · 滚轮查看历史 · help 查看命令", 16, 388, 728, 23, 15, new Color32(143, 169, 192, 255));
        StretchX(footer.rectTransform, 16, 16);
        terminal.BindTerminal(command, prompt, output, scroll, body);
    }
    private void BuildLearning()
    {
        RectTransform right = Panel(surface, "Learning", 1048, 108, 368, 668, Color.white);
        Label(right, "观察与思考", 20, 20, 328, 33, 23, Ink, true);
        explanationTitle = Label(right, "", 20, 66, 328, 48, 21, Accent, true);
        explanation = Label(right, "", 20, 120, 328, 234, 18, Ink);
        Button hint = ButtonAt(right, "提示 1/3", 20, 369, 150, 34, ShowNextHint, Pale, Accent);
        hintCaption = hint.GetComponentInChildren<Text>();
        ButtonAt(right, "返回观察", 182, 369, 166, 34, ShowObservation, Pale, Accent);
        ButtonAt(right, "/24", 20, 418, 100, 37, () => Explain("/24 · 网络前缀", "IPv4 地址共 32 位。/24 表示前 24 位为网络部分，后 8 位为主机部分。\n\n这样的网段包含 256 个地址；通常可分配给主机的地址有 254 个。\n\n把这个含义与终端读取的地址结合起来，判断所在网段。"), Pale, Accent);
        ButtonAt(right, "Host is up", 130, 418, 118, 37, () => Explain("Host is up · 主机在线", "扫描收到了目标的响应，因此将它标记为在线。\n\n主机发现回答“哪些主机可以被发现”，不能据此知道它们开放了哪些端口。"), Pale, Accent);
        ButtonAt(right, "open", 258, 418, 90, 37, () => Explain("open · 端口开放", "open 表示目标的该端口有程序接受连接。\n\n端口开放本身不代表存在漏洞。SERVICE 列通常根据端口号给出服务名称，实际服务仍需进一步确认。"), Pale, Accent);
        Panel(right, "Divider", 20, 478, 328, 1, Line);
        Label(right, "目标主机的 HTTPS 端口是多少？", 20, 494, 328, 45, 19, Ink, true);
        answer = InputAt(right, "Answer", 20, 548, 174, 42, "输入端口号", false);
        answer.contentType = InputField.ContentType.IntegerNumber; answer.characterLimit = 5;
        submitButton = ButtonAt(right, "提交答案", 206, 548, 142, 42, null, Accent, Color.white);
        RectTransform feedbackRect = Panel(right, "Feedback", 20, 603, 328, 51, Pale);
        feedback = feedbackRect.gameObject;
        Text feedbackText = Label(feedbackRect, "", 10, 5, 308, 41, 16, Ink);
        submission.BindForm(answer, submitButton, feedback, feedbackText);
    }

    public void ResetExperiment()
    {
        for (int i = 0; i < 3; i++) completed[i] = false;
        for (int i = 0; i < hints.Length; i++) hints[i] = 0;
        hasSubmitted = lastAnswerCorrect = false;
        answer.text = ""; feedback.SetActive(false);
        terminal.ResetTerminal(); Refresh(); ShowObservation();
    }
    private void OnCommandSucceeded(ExperimentOneCommandKind kind)
    {
        int index = (int)kind - 1;
        if (index < 0 || index >= completed.Length) return;
        completed[index] = true;
        Refresh(); ShowObservation();
    }
    private void OnAnswerEvaluated(bool correct)
    {
        hasSubmitted = true; lastAnswerCorrect = correct;
        Explain("提交后的对照解析", ExperimentOneGuidance.Review(correct));
        UpdateHintCaption();
    }
    private void InspectPort(int index)
    {
        if (!hasSubmitted)
        {
            Explain("如何解读这个端口？", "在终端中找到这个端口所在的行。\n\n观察 STATE 判断端口状态，再阅读 SERVICE，判断它与题目要求的服务是否一致。\n\n先提交你的判断，之后可以点击端口查看服务解析。");
            return;
        }
        string[] titles = { "22 / SSH", "80 / HTTP", "443 / HTTPS" };
        string[] meanings = { "SSH 通常使用 TCP 22 端口，为远程登录和系统管理提供加密连接。", "HTTP 通常使用 TCP 80 端口，用于传输网页内容；HTTP 本身不提供传输加密。", "HTTPS 通常使用 TCP 443 端口，通过 TLS 保护网页通信。" };
        Explain(titles[index], meanings[index] + "\n\nIP 定位主机，端口定位主机上的服务入口。服务名称按常见端口映射展示，仍需进一步确认实际服务。");
    }
    private void ShowObservation()
    {
        Explain(ExperimentOneGuidance.Title(Stage), ExperimentOneGuidance.Observation(Stage));
        UpdateHintCaption();
    }
    private void ShowNextHint()
    {
        if (hasSubmitted)
        {
            Explain("提交后的对照解析", ExperimentOneGuidance.Review(lastAnswerCorrect));
            return;
        }
        int stage = Stage;
        hints[stage] = Mathf.Min(hints[stage] + 1, 3);
        Explain("操作提示 " + hints[stage] + " / 3", ExperimentOneGuidance.Hint(stage, hints[stage]));
        UpdateHintCaption();
    }
    private void UpdateHintCaption()
    {
        hintCaption.text = hasSubmitted ? "查看解析" : hints[Stage] >= 3 ? "重看提示 3/3" : "提示 " + (hints[Stage] + 1) + "/3";
    }
    private void Refresh()
    {
        progress.text = "已完成 " + CompletedCount + " / 3 项操作";
        compactProgress.text = CompletedCount + "/3";
        for (int i = 0; i < 3; i++)
        {
            steps[i].text = "0" + (i + 1) + (completed[i] ? "   已完成" : "   待操作");
            cards[i].color = completed[i] ? Pale : new Color32(244, 247, 250, 255);
        }
        localAddress.text = completed[0] ? ExperimentOneSimulation.LocalAddress + "/24" : "";
        targetAddress.text = completed[1] || completed[2] ? ExperimentOneSimulation.TargetAddress : "";
        firstLink.color = completed[0] || completed[1] || completed[2] ? Accent : Line;
        secondLink.color = completed[1] || completed[2] ? Accent : Line;
        foreach (Button service in services) service.gameObject.SetActive(completed[2]);
        submitButton.interactable = completed[2];
        if (!completed[2])
        {
            submission.feedbackText.text = "先完成目标端口扫描，再提交判断。";
            feedback.SetActive(true);
        }
        else if (!hasSubmitted) feedback.SetActive(false);
    }
    private void Explain(string title, string body) { explanationTitle.text = title; explanation.text = body; }

    private RectTransform Box(string name, Transform parent, float x, float y, float width, float height)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer; rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); return rect;
    }
    private void StretchX(RectTransform rect, float left, float right)
    {
        float y = rect.anchoredPosition.y, h = rect.sizeDelta.y;
        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(left, y); rect.sizeDelta = new Vector2(-left - right, h);
    }
    private void AnchorRight(RectTransform rect, float inset)
    {
        float y = rect.anchoredPosition.y;
        rect.anchorMin = rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-inset, y);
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
        Text caption = Label(rect, value, 4, 0, w - 8, h, 16, foreground, false, TextAnchor.MiddleCenter);
        StretchX(caption.rectTransform, 4, 4);
        if (click != null) button.onClick.AddListener(click); return button;
    }
    private InputField InputAt(Transform parent, string name, float x, float y, float w, float h, string placeholder, bool dark)
    {
        RectTransform rect = Panel(parent, name, x, y, w, h, dark ? new Color32(31, 49, 70, 255) : new Color32(238, 244, 248, 255));
        InputField field = rect.gameObject.AddComponent<InputField>();
        Text value = Label(rect, "", 10, 0, w - 20, h, 17, dark ? Color.white : Ink, false, TextAnchor.MiddleLeft);
        Text hint = Label(rect, placeholder, 10, 0, w - 20, h, 16, dark ? new Color32(162, 184, 204, 255) : Muted, false, TextAnchor.MiddleLeft);
        StretchX(value.rectTransform, 10, 10); StretchX(hint.rectTransform, 10, 10);
        field.textComponent = value; field.placeholder = hint; field.targetGraphic = rect.GetComponent<Image>();
        field.lineType = InputField.LineType.SingleLine; field.characterLimit = 150; return field;
    }
}
