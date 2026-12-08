using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;

public class SqlDetection : MonoBehaviour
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
    public GameObject rulePanel;               // 规则输入框面板的GameObject

    public InputField attackInputField;        // 攻击语句输入框
    public Button startAttackButton;           // 开始攻击按钮
    public Button openConsoleButton;           // 打开控制台按钮
    public Button openRulePanelButton;         // 打开规则输入框按钮

    private string currentPath = "root@snort:~# "; // 当前路径

    // 预定义的规则模板（隐藏 msg 和 content）
    private string ruleTemplate = "alert tcp $EXTERNAL_NET any -> $HTTP_SERVERS $HTTP_PORTS (msg:\"[msg]\"; flow:to_server,established; content:\"[content]\"; nocase; sid:1000001; rev:1;)";

    void Start()
    {
        Exp4Session.EnsureUser(GlobalState.CurrentUsername);

        // 初始化控制台路径提示符
        consolePathText.text = currentPath;

        // 避免规则内容被当作富文本解析
        consoleOutputText.supportRichText = false;
        ruleInputField.textComponent.supportRichText = false;

        // 监听控制台输入框的回车事件
        consoleInputField.onEndEdit.AddListener(OnConsoleInputEndEdit);

        // 监听控制台缩小按钮点击事件
        consoleMinimizeButton.onClick.AddListener(OnConsoleMinimizeButtonClick);

        // 监听控制台关闭按钮点击事件
        consoleCloseButton.onClick.AddListener(OnConsoleCloseButtonClick);

        // 监听开始攻击按钮点击事件
        startAttackButton.onClick.AddListener(OnStartAttackButtonClick);

        // 监听打开控制台按钮点击事件
        openConsoleButton.onClick.AddListener(OnOpenConsoleButtonClick);

        // 监听打开规则输入框按钮点击事件
        openRulePanelButton.onClick.AddListener(OnOpenRulePanelButtonClick);

        // 初始化规则输入框内容
        InitializeRuleInputField();

        // 默认隐藏控制台和规则输入框面板
        consolePanel.SetActive(false);
        rulePanel.SetActive(false);
    }

    void OnConsoleInputEndEdit(string input)
    {
        // 检测是否按下回车键
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            // 显示输入的命令（带路径提示符）
            AppendOutput(currentPath + input);

            // 执行命令并显示结果
            AppendOutput(ExecuteCommand(input));

            // 清空输入框
            consoleInputField.text = "";

            // 让输入框重新聚焦
            consoleInputField.ActivateInputField();
        }
    }

    string ExecuteCommand(string command)
    {
        // 不管输入什么命令，都提示“不可用”
        return "Command not available in this experiment.";
    }

    void UpdateConsoleContentSize()
    {
        // 获取输出文本的 Preferred Height
        float preferredHeight = consoleOutputText.preferredHeight;

        // 设置 Content 的高度
        consoleContent.sizeDelta = new Vector2(consoleContent.sizeDelta.x, preferredHeight);

        // 强制更新 Canvas
        Canvas.ForceUpdateCanvases();
    }

    void ScrollConsoleToBottom()
    {
        // 将滚动条滚动到底部
        consoleScrollRect.verticalNormalizedPosition = 0f;
    }

    void AppendOutput(string message)
    {
        consoleOutputText.text += message + "\n";
        if (consoleOutputText.text.Length > 24000)
        {
            int cut = consoleOutputText.text.IndexOf('\n', consoleOutputText.text.Length - 20000);
            if (cut < 0) cut = consoleOutputText.text.Length - 20000;
            consoleOutputText.text = consoleOutputText.text.Substring(cut + 1);
        }
        UpdateConsoleContentSize();
        ScrollConsoleToBottom();
    }

    void OnConsoleMinimizeButtonClick()
    {
        // 隐藏控制台面板
        consolePanel.SetActive(false);
    }

    void OnConsoleCloseButtonClick()
    {
        // 清空命令行内容
        consoleOutputText.text = "";
        consoleInputField.text = "";

        // 隐藏控制台面板
        consolePanel.SetActive(false);
    }

    void OnStartAttackButtonClick()
    {
        Exp4Session.EnsureUser(GlobalState.CurrentUsername);

        // 未开始实验或正在保存时不允许检测
        string blocked = Exp4Session.DetectionBlockReason();
        if (blocked != null)
        {
            AppendOutput(blocked);
            return;
        }

        // 获取学生填写的规则
        string studentRule = ruleInputField.text;

        // 获取学生构造的攻击语句
        string attackStatement = attackInputField.text.Trim();

        if (attackStatement.Length == 0)
        {
            AppendOutput("请先填写攻击语句。");
            return;
        }

        // 严格解析规则，并检查占位符、引号、sid/rev、content/pcre 等
        Exp4RuleParser.Rule rule;
        string error;
        if (!Exp4RuleParser.TryParse(studentRule, out rule, out error))
        {
            AppendOutput("规则错误：" + error);
            return;
        }

        // 所有 content/pcre 条件必须同时命中
        if (!rule.Matches(attackStatement))
        {
            AppendOutput("规则格式正确，但没有匹配当前攻击语句。请检查 content 或 pcre 关键词。");
            return;
        }

        // 获取当前时间
        string currentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        // 生成报警信息
        string alertMessage = $"[**] [1:{rule.Sid}:{rule.Revision}] {rule.Message} [**]\n" +
                             $"[Classification: SQL Injection Attempt] [Priority: 1]\n" +
                             $"{currentTime} [Snort Alert]\n" +
                             $"Protocol: TCP | Attack Statement: {attackStatement}\n" +
                             $"Source IP: 192.168.1.10 | Destination IP: 192.168.1.2";
        AppendOutput(alertMessage);

        if (Exp4Session.Completed)
        {
            AppendOutput("本实验已完成，本次仅查看模拟结果。");
            return;
        }
        if (Exp4Session.DetectionSaved)
        {
            AppendOutput("检测记录已保存，可以提交答案。");
            return;
        }

        // 只保存一次检测记录
        startAttackButton.interactable = false;
        AppendOutput("正在保存检测记录…");
        StartCoroutine(Exp4Api.Post("record-step-time", null, Exp4Session.DetectionStep, response =>
        {
            startAttackButton.interactable = true;
            if (response.Succeeded)
            {
                Exp4Session.ConfirmDetection();
                AppendOutput("检测记录已保存，可以提交答案。");
            }
            else
            {
                AppendOutput("检测成功，但记录未确认保存：" + response.message + " 再次点击开始攻击可重试。");
            }
        }));
    }

    public void ShowConsole()
    {
        OnOpenConsoleButtonClick();
    }

    public void ShowRules()
    {
        OnOpenRulePanelButtonClick();
    }

    void OnOpenConsoleButtonClick()
    {
        // 如果规则面板处于激活状态，则先隐藏规则面板
        if (rulePanel.activeSelf)
        {
            rulePanel.SetActive(false);
        }

        // 显示控制台面板
        consolePanel.SetActive(true);
    }

    void OnOpenRulePanelButtonClick()
    {
        // 如果控制台面板处于激活状态，则先隐藏控制台面板
        if (consolePanel.activeSelf)
        {
            consolePanel.SetActive(false);
        }

        // 显示规则输入框面板
        rulePanel.SetActive(true);
    }

    void InitializeRuleInputField()
    {
        // 将规则模板加载到规则输入框中
        ruleInputField.text = ruleTemplate;

        // 启用多行输入和回车换行
        ruleInputField.lineType = InputField.LineType.MultiLineNewline;
        ruleInputField.characterLimit = 8192;
        attackInputField.characterLimit = 2048;
    }
}
