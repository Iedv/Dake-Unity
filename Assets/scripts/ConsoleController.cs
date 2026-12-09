using UnityEngine;
using UnityEngine.UI;
using System.Text.RegularExpressions;
using System;
using UnityEngine.Networking;
using System.Collections;

public class ConsoleController : MonoBehaviour
{
    // 绑定UI组件
    public InputField inputField;       // 输入框
    public Text pathText;               // 路径提示符
    public Text outputText;             // 输出文本
    public ScrollRect scrollRect;       // 滚动视图
    public RectTransform content;       // Content 的 RectTransform
    public Button minimizeButton;       // 缩小按钮
    public Button closeButton;          // 关闭按钮
    public GameObject commandPanel;     // 控制台面板的GameObject

    private string currentPath = "root@kali:~# "; // 当前路径

    void Start()
    {
        // 初始化路径提示符
        pathText.text = currentPath;

        // 监听输入框的回车事件
        inputField.onEndEdit.AddListener(OnInputEndEdit);

        // 监听缩小按钮点击事件
        minimizeButton.onClick.AddListener(OnMinimizeButtonClick);

        // 监听关闭按钮点击事件
        closeButton.onClick.AddListener(OnCloseButtonClick);

        // 让输入框聚焦
        inputField.ActivateInputField();
    }

    void OnInputEndEdit(string input)
    {
        // 检测是否按下回车键
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            // 显示输入的命令（带路径提示符）
            outputText.text += currentPath + input + "\n";

            // 执行命令并显示结果
            string result = ExecuteCommand(input);
            outputText.text += result + "\n";

            // 清空输入框
            inputField.text = "";

            // 让输入框重新聚焦
            inputField.ActivateInputField();

            // 更新 Content 大小
            UpdateContentSize();

            // 滚动到底部
            ScrollToBottom();
        }
    }

    string ExecuteCommand(string command)
    {
        // 去除多余的空格
        command = Regex.Replace(command, @"\s+", " ").Trim();

        // 分割命令和参数
        string[] parts = command.Split(' ');
        string cmd = parts[0];
        string[] args = parts.Length > 1 ? parts[1..] : new string[0];

        // 获取当前时间
        string currentTime = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        // 命令解析与执行
        switch (cmd)
        {
            case "ifconfig":
            case "ip":
                if (args.Length > 0 && (args[0] == "addr" || args[0] == "addr show"))
                {
                    StartCoroutine(SendStepTime("模拟端口扫描攻击","ip addr"));
                    return "1: lo: <LOOPBACK,UP,LOWER_UP> mtu 65536 qdisc noqueue state UNKNOWN group default qlen 1000\n" +
                           "    link/loopback 00:00:00:00:00:00 brd 00:00:00:00:00:00\n" +
                           "    inet 127.0.0.1/8 scope host lo\n" +
                           "       valid_lft forever preferred_lft forever\n" +
                           "2: eth0: <BROADCAST,MULTICAST,UP,LOWER_UP> mtu 1500 qdisc fq_codel state UP group default qlen 1000\n" +
                           "    link/ether 00:0c:29:ab:cd:ef brd ff:ff:ff:ff:ff:ff\n" +
                           "    inet 192.168.1.2/24 brd 192.168.1.255 scope global dynamic eth0\n" +
                           "       valid_lft 86388sec preferred_lft 86388sec";
                }
                return "Usage: ip addr or ip addr show";

            case "nmap":
                if (args.Length == 0)
                {
                    return "Usage: nmap -sn <IP range> or nmap <IP>";
                }
                else if (args[0] == "-sn")
                {
                    if (args.Length < 2)
                    {
                        return "Error: IP range not specified.";
                    }
                    string ipRange = args[1];
                    if (IsValidIPRange(ipRange))
                    {
                        StartCoroutine(SendStepTime("模拟端口扫描攻击", "namp -sn <ip range>"));
                        return $"Starting Nmap 7.80 ( https://nmap.org ) at {currentTime} UTC\n" +
                               "Nmap scan report for 192.168.1.2\n" +
                               "Host is up (0.00010s latency).\n" +
                               "Nmap scan report for 192.168.1.3\n" +
                               "Host is up (0.00015s latency).\n" +
                               "Nmap done: 256 IP addresses (2 hosts up) scanned in 2.00 seconds";
                    }
                    else
                    {
                        return "Error: Invalid IP range.";
                    }
                }
                else
                {
                    string ip = args[0];
                    if (IsValidIPRange(ip))
                    {
                        return $"Starting Nmap 7.80 ( https://nmap.org ) at {currentTime} UTC\n" +
                               "Warning: Scanning the entire subnet can be slow. Use 'nmap -sn' for a faster host discovery.\n" +
                               "Nmap scan report for 192.168.1.0/24\n" +
                               "Host is up (0.00010s latency).\n" +
                               "Nmap done: 256 IP addresses (2 hosts up) scanned in 10.00 seconds";
                    }
                    else if (IsValidIP(ip))
                    {
                        if (ip == "192.168.1.3")
                        {
                            StartCoroutine(SendStepTime("模拟端口扫描攻击", "nmap ip"));
                            return $"Starting Nmap 7.80 ( https://nmap.org ) at {currentTime} UTC\n" +
                                   "Nmap scan report for 192.168.1.3\n" +
                                   "Host is up (0.00010s latency).\n" +
                                   "Not shown: 995 closed ports\n" +
                                   "PORT    STATE SERVICE\n" +
                                   "22/tcp  open  ssh\n" +
                                   "80/tcp  open  http\n" +
                                   "443/tcp open  https\n" +
                                   "Nmap done: 1 IP address (1 host up) scanned in 0.10 seconds";
                        }
                        else
                        {
                            return $"Starting Nmap 7.80 ( https://nmap.org ) at {currentTime} UTC\n" +
                                   "Nmap scan report for " + ip + "\n" +
                                   "Note: Host seems down. If it is really up, but blocking our ping probes, try -Pn\n" +
                                   "Nmap done: 1 IP address (0 hosts up) scanned in 0.10 seconds";
                        }
                    }
                    else
                    {
                        return "Error: Invalid IP address or range.";
                    }
                }

            case "help":
                return "Available commands: ifconfig, ip addr, nmap, help";

            default:
                return "Unknown command: " + cmd;
        }
    }

    bool IsValidIP(string ip)
    {
        // 简单的IP地址验证
        return Regex.IsMatch(ip, @"^\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}$");
    }

    bool IsValidIPRange(string ipRange)
    {
        // 简单的IP范围验证
        return Regex.IsMatch(ipRange, @"^\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}/\d{1,2}$");
    }

    void UpdateContentSize()
    {
        // 获取输出文本的 Preferred Height
        float preferredHeight = outputText.preferredHeight;

        // 设置 Content 的高度
        content.sizeDelta = new Vector2(content.sizeDelta.x, preferredHeight);

        // 强制更新 Canvas
        Canvas.ForceUpdateCanvases();
    }

    void ScrollToBottom()
    {
        // 将滚动条滚动到底部
        scrollRect.verticalNormalizedPosition = 0f;
    }

    void OnMinimizeButtonClick()
    {
        // 隐藏控制台面板
        commandPanel.SetActive(false);
    }

    void OnCloseButtonClick()
    {
        // 清空命令行内容
        outputText.text = "";
        inputField.text = "";

        // 隐藏控制台面板
        commandPanel.SetActive(false);
    }

    private IEnumerator SendStepTime(string experimentId, string stepName)
    {
        // 构造JSON数据
        string jsonData = "{\"username\":\"" + GlobalState.CurrentUsername + "\",\"experimentId\":\"" + experimentId + "\",\"stepName\":\"" + stepName + "\"}";
        Debug.Log("Sending JSON: " + jsonData);

        // 创建UnityWebRequest对象
        //using (UnityWebRequest request = new UnityWebRequest("http://10.191.1.74:8081/api/record-step-time", "POST"))
        using (UnityWebRequest request = new UnityWebRequest("/api/record-step-time", "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // 发送请求并等待响应
            yield return request.SendWebRequest();

            // 处理响应
            if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError("Error: " + request.error);
            }
            else
            {
                Debug.Log("Response: " + request.downloadHandler.text);
                var response = JsonUtility.FromJson<Response>(request.downloadHandler.text);
                Debug.Log("Status: " + response.status + ", Message: " + response.message);
            }
        }
    }

    [System.Serializable]
    private class Response
    {
        public string status;
        public string message;
    }
}