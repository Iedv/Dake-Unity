using UnityEngine;

using UnityEngine.UI;


using System;



public class SnortDetectionConsoleController : MonoBehaviour

{

    // 绑定UI组件

    public InputField consoleInputField;       // 控制台输入框

    public Text consolePathText;               // 控制台路径提示符

    public Text consoleOutputText;             // 控制台输出文本

    public ScrollRect consoleScrollRect;       // 控制台滚动视图

    public RectTransform consoleContent;       // 控制台 Content 的 RectTransform

    public Button consoleMinimizeButton;       // 控制台缩小按钮

    public Button consoleCloseButton;          // 控制台关闭按钮

    public GameObject consolePanel;            // 控制台面板的GameObject



    public InputField ruleInputField;          // 规则输入框

    public GameObject rulePanel;              // 规则输入框面板的GameObject



    public Button nmapAttackButton;           // Nmap攻击按钮

    public Button openConsoleButton;          // 打开控制台按钮

    public Button openRulePanelButton;        // 打开规则输入框按钮






    // 预定义的规则模板（隐藏 protocol、msg 和 flags）

    private string[] ruleTemplates = new string[]

    {

        "alert [protocol] $EXTERNAL_NET any -> $HOME_NET any (msg:\"[msg]\"; flags:[flags]; detection_filter:track by_src, count 5, seconds 10; sid:1000002; rev:1;)",

        "alert [protocol] $EXTERNAL_NET any -> $HOME_NET any (msg:\"[msg]\"; flags:[flags]; detection_filter:track by_src, count 5, seconds 10; sid:1000003; rev:1;)",

        "alert [protocol] $EXTERNAL_NET any -> $HOME_NET any (msg:\"[msg]\"; flags:[flags]; detection_filter:track by_src, count 5, seconds 10; sid:1000004; rev:1;)",

        "alert [protocol] $EXTERNAL_NET any -> $HOME_NET any (msg:\"[msg]\"; flags:[flags]; detection_filter:track by_src, count 5, seconds 10; sid:1000005; rev:1;)",

        "alert [protocol] $EXTERNAL_NET any -> $HOME_NET any (msg:\"[msg]\"; detection_filter:track by_src, count 10, seconds 30; sid:1000006; rev:1;)",

        "alert [protocol] $EXTERNAL_NET any -> $HOME_NET any (msg:\"[msg]\"; content:\"|00 00 00 00|\"; depth:4; offset:8; detection_filter:track by_src, count 3, seconds 10; sid:1000007; rev:1;)"

    };



    private GameObject actionBar;
    private Button toolbarDetectButton;

    void Start()
    {
        consolePathText.text = "检测日志";
        consoleInputField.interactable = false;
        consoleInputField.text = "请使用设备菜单发起检测";
        consoleOutputText.supportRichText = false;
        consoleMinimizeButton.onClick.AddListener(() => consolePanel.SetActive(false));
        consoleCloseButton.onClick.AddListener(() => consolePanel.SetActive(false));
        nmapAttackButton.onClick.AddListener(OnNmapAttackButtonClick);
        openConsoleButton.onClick.AddListener(ShowConsole);
        openRulePanelButton.onClick.AddListener(ShowRules);
        ruleInputField.text = string.Join(Environment.NewLine, ruleTemplates);
        ruleInputField.lineType = InputField.LineType.MultiLineNewline;
        ruleInputField.characterLimit = 16000;
        ruleInputField.textComponent.supportRichText = false;
        CreateActionBar();
        consolePanel.SetActive(false);
        rulePanel.SetActive(false);
    }

    public void ShowRules()
    {
        if (actionBar != null) actionBar.SetActive(Exp2Session.Started);
        consolePanel.SetActive(false);
        rulePanel.SetActive(true);
    }

    public void ShowConsole()
    {
        if (actionBar != null) actionBar.SetActive(Exp2Session.Started);
        rulePanel.SetActive(false);
        consolePanel.SetActive(true);
        UpdateConsoleContentSize();
    }

    private void OnNmapAttackButtonClick()
    {
        Exp2Session.EnsureUser(GlobalState.CurrentUsername);
        ShowConsole();
        if (Exp2Session.IsSaving) { AppendOutput("正在保存记录，请稍候再检测。"); return; }
        if (!Exp2Session.Started) { AppendOutput("请先开始实验，保存开始记录后再检测。"); return; }

        var report = new System.Text.StringBuilder();
        report.AppendLine("模拟检测：同一来源连续发送 6 个 TCP SYN 包，间隔 1 秒，无应用层载荷。");
        var seenIds = new System.Collections.Generic.HashSet<int>();
        int matched = 0, valid = 0, errors = 0;
        string[] lines = ruleInputField.text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            Exp2RuleParser.Rule rule;
            string error;
            string label = "第 " + (i + 1) + " 行：";
            if (!Exp2RuleParser.TryParse(line, out rule, out error))
            {
                errors++;
                report.AppendLine(label + "格式错误：" + error);
                continue;
            }
            if (!seenIds.Add(rule.Sid))
            {
                errors++;
                report.AppendLine(label + "SID 重复，请使用唯一的规则编号。");
                continue;
            }
            valid++;
            if (!rule.MatchesSimulation())
            {
                report.AppendLine(label + "规则有效，未匹配本次模拟流量（SID " + rule.Sid + "）。");
                continue;
            }
            matched++;
            report.AppendLine(label + "检测成功");
            report.AppendLine("[**] [1:" + rule.Sid + ":" + rule.Revision + "] " + rule.Message + " [**]");
            report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [模拟 Snort Alert]");
            report.AppendLine("Protocol: TCP | Flags: S");
            report.AppendLine("Source IP: " + Exp2RuleParser.SourceIp + " | Destination IP: " + Exp2RuleParser.DestinationIp);
        }
        report.AppendLine("结果：有效规则 " + valid + " 条，格式错误 " + errors + " 条，命中 " + matched + " 条。");
        if (matched == 0) report.AppendLine("未检测到匹配报警，请检查规则；本次不会记录检测成功。");
        AppendOutput(report.ToString());
        if (matched == 0) return;
        if (Exp2Session.Completed) { AppendOutput("本实验已完成，本次仅查看模拟结果，不会修改完成记录。"); return; }
        if (Exp2Session.DetectionSaved) { AppendOutput("有效检测记录已保存，可以提交答案。"); return; }

        nmapAttackButton.interactable = false;
        toolbarDetectButton.interactable = false;
        AppendOutput("正在保存检测记录…");
        StartCoroutine(Exp2Api.Post("record-step-time", null, Exp2Session.DetectionStep, response =>
        {
            nmapAttackButton.interactable = true;
            toolbarDetectButton.interactable = true;
            if (response.Succeeded)
            {
                Exp2Session.ConfirmDetection();
                AppendOutput("检测记录已保存，可以提交答案。");
            }
            else
                AppendOutput("检测成功，但记录未确认保存：" + response.message + " 再次发起检测可重试保存。");
        }));
    }

    private void AppendOutput(string message)
    {
        consoleOutputText.text += message + "\n";
        if (consoleOutputText.text.Length > 24000)
        {
            int cut = consoleOutputText.text.IndexOf('\n', consoleOutputText.text.Length - 20000);
            consoleOutputText.text = consoleOutputText.text.Substring(cut + 1);
        }
        UpdateConsoleContentSize();
    }

    private void CreateActionBar()
    {
        // Reuse the existing experiment panel and references; no Inspector rewiring is required.
        var ruleRect = (RectTransform)rulePanel.transform;
        ruleRect.offsetMax = new Vector2(ruleRect.offsetMax.x, -110);
        var consoleRect = (RectTransform)consolePanel.transform;
        consoleRect.anchorMin = ruleRect.anchorMin;
        consoleRect.anchorMax = ruleRect.anchorMax;
        consoleRect.offsetMin = ruleRect.offsetMin;
        consoleRect.offsetMax = ruleRect.offsetMax;

        actionBar = new GameObject("Experiment2 Actions", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        actionBar.layer = rulePanel.layer;
        actionBar.transform.SetParent(rulePanel.transform.parent, false);
        var rect = (RectTransform)actionBar.transform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.offsetMin = new Vector2(28, -94);
        rect.offsetMax = new Vector2(-40, -18);
        var layout = actionBar.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        AddActionButton("1 配置规则", ShowRules);
        toolbarDetectButton = AddActionButton("2 发起检测", OnNmapAttackButtonClick);
        AddActionButton("3 查看报警", ShowConsole);
        actionBar.SetActive(false);
    }

    private Button AddActionButton(string caption, UnityEngine.Events.UnityAction action)
    {
        var obj = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.layer = rulePanel.layer;
        obj.transform.SetParent(actionBar.transform, false);
        obj.GetComponent<Image>().color = new Color(0.88f, 0.94f, 0.98f, 1);
        var button = obj.GetComponent<Button>();
        button.targetGraphic = obj.GetComponent<Image>();
        button.onClick.AddListener(action);
        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelObject.layer = rulePanel.layer;
        labelObject.transform.SetParent(obj.transform, false);
        var rect = (RectTransform)labelObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var label = labelObject.GetComponent<Text>();
        label.font = ruleInputField.textComponent.font;
        label.fontSize = 32;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.1f, 0.18f, 0.25f, 1);
        label.raycastTarget = false;
        label.text = caption;
        return button;
    }

    private void UpdateConsoleContentSize()
    {
        Canvas.ForceUpdateCanvases();
        consoleContent.sizeDelta = new Vector2(consoleContent.sizeDelta.x, consoleOutputText.preferredHeight);
        Canvas.ForceUpdateCanvases();
        consoleScrollRect.verticalNormalizedPosition = 0f;
    }
}
