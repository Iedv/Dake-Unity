/// <summary>Before submission, guide observation without disclosing the service/port answer.</summary>
public static class ExperimentOneGuidance
{
    public static int Stage(bool local, bool discovery, bool scan)
    {
        return !local ? 0 : !discovery ? 1 : !scan ? 2 : 3;
    }

    public static string Title(int stage)
    {
        switch (stage)
        {
            case 0: return "本机处于哪个网络？";
            case 1: return "局域网中还有谁？";
            case 2: return "目标提供哪些服务？";
            default: return "从结果中寻找依据";
        }
    }

    public static string Observation(int stage)
    {
        switch (stage)
        {
            case 0: return "查看本机网络接口，找到用于局域网通信的 IPv4 地址和网络前缀。\n\n思考：回环地址和网卡地址有什么区别？\n\n先尝试操作，需要时再展开提示。";
            case 1: return "根据刚才读取的网络前缀，发现同一网段中的在线主机。\n\n思考：排除本机后，哪台设备可以作为目标？主机在线能否说明它开放了哪些端口？";
            case 2: return "对已发现的目标进行端口扫描。\n\n观察结果中的 PORT、STATE 和 SERVICE 三列：它们分别描述了什么？\n\n留意主机发现与端口扫描的区别。";
            default: return "结合终端的扫描结果，判断目标主机用于 HTTPS 的端口。\n\n从 SERVICE 列寻找所需服务，再读取同一行的 PORT。\n\n请先作出判断并提交，随后查看解析。";
        }
    }

    public static string Hint(int stage, int level)
    {
        if (stage == 0)
            return level == 1 ? "需要查看本机网卡信息。可以先输入 help，找到显示本地网络的命令。" :
                level == 2 ? "使用 ip 命令的地址查看功能。输出中寻找 eth0 和 inet，注意不要把回环地址当作局域网地址。" :
                "输入 ip addr 并执行。自行读取 eth0 下的 inet 字段及其后的网络前缀。";
        if (stage == 1)
            return level == 1 ? "先做主机发现，暂时不需要扫描端口。范围应根据本机所在网段确定。" :
                level == 2 ? "命令格式为 nmap -sn <网段>。-sn 表示只发现主机；根据上一步结果填写网段。" :
                "输入 nmap -sn 192.168.1.0/24。将结果与本机地址比较，找出另一台在线设备。";
        if (stage == 2)
            return level == 1 ? "把主机发现结果中的另一台设备作为目标。接下来需要的是端口信息。" :
                level == 2 ? "命令格式为 nmap <目标IP>。使用刚才发现的目标地址，不带 -sn。" :
                "输入 nmap 192.168.1.3。完成后比较 PORT、STATE 和 SERVICE 三列。";
        return level == 1 ? "PORT 是端口号及协议，STATE 是端口状态，SERVICE 是服务名称。" :
            level == 2 ? "在 SERVICE 列定位 https，沿着同一行找到 PORT。不要把 http 与 https 混淆。" :
            "读取 https 所在行左侧的端口数字，提交时不需要填写 /tcp。答案应由你从扫描结果中得出。";
    }

    public static string Review(bool correct)
    {
        return (correct ? "你的判断正确。" : "本次判断有误，可以对照结果再试。") +
            "\n\n扫描结果中，https 所在行的 PORT 是 443/tcp，因此本题填写 443。\n\nIP 定位主机，端口定位服务入口。服务名称按常见端口映射展示；开放端口本身不等于存在漏洞。";
    }
}
