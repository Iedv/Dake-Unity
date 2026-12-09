using System;
using System.Text.RegularExpressions;

public enum ExperimentOneCommandKind { None, LocalNetwork, HostDiscovery, PortScan }

/// <summary>Teaching data only; no real network probes are executed.</summary>
public static class ExperimentOneSimulation
{
    public const string LocalAddress = "192.168.1.2";
    public const string TargetAddress = "192.168.1.3";
    public const string Subnet = "192.168.1.0/24";
    public struct Result
    {
        public string Output;
        public ExperimentOneCommandKind Kind;
        public Result(string output, ExperimentOneCommandKind kind = ExperimentOneCommandKind.None)
        { Output = output; Kind = kind; }
    }
    public static Result Execute(string command)
    {
        command = Regex.Replace(command ?? "", @"\s+", " ").Trim();
        string header = "Starting Nmap 7.80 at " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC\n";
        if (command == "ip addr" || command == "ip addr show" || command == "ifconfig")
            return new Result("1: lo: <LOOPBACK,UP,LOWER_UP> mtu 65536\n" +
                "    inet 127.0.0.1/8 scope host lo\n" +
                "2: eth0: <BROADCAST,MULTICAST,UP,LOWER_UP> mtu 1500\n" +
                "    link/ether 00:0c:29:ab:cd:ef\n" +
                "    inet 192.168.1.2/24 brd 192.168.1.255 scope global eth0", ExperimentOneCommandKind.LocalNetwork);
        if (command == "help") return new Result("ip addr                 Show local network\n" +
            "nmap -sn 192.168.1.0/24  Discover hosts\nnmap 192.168.1.3         Scan target ports\nclear                   Clear terminal");
        string[] parts = command.Split(' ');
        if (parts[0] != "nmap") return new Result("Unknown command. Type 'help' for available commands.");
        bool discovery = parts.Length > 1 && parts[1] == "-sn";
        if ((discovery && parts.Length != 3) || (!discovery && parts.Length != 2))
            return new Result("Usage: nmap -sn <subnet> or nmap <IP>");
        string target = parts[discovery ? 2 : 1];
        if (discovery || target.Contains("/"))
        {
            if (!ValidSubnet(target)) return new Result("Error: Invalid IPv4 subnet.");
            if (target != Subnet) return new Result("This simulation supports subnet 192.168.1.0/24 only.");
            if (!discovery) return new Result("Use 'nmap -sn 192.168.1.0/24' for host discovery in this lab.");
            return new Result(header + "Nmap scan report for 192.168.1.2\nHost is up (0.00010s latency).\n" +
                "Nmap scan report for 192.168.1.3\nHost is up (0.00015s latency).\n" +
                "Nmap done: 256 IP addresses (2 hosts up) scanned in 2.00 seconds", ExperimentOneCommandKind.HostDiscovery);
        }
        if (!ValidAddress(target)) return new Result("Error: Invalid IPv4 address.");
        if (target != TargetAddress) return new Result("This simulation supports port scanning of 192.168.1.3 only.");
        return new Result(header + "Nmap scan report for 192.168.1.3\nHost is up (0.00010s latency).\n" +
            "Not shown: 997 closed ports\nPORT     STATE  SERVICE\n22/tcp   open   ssh\n80/tcp   open   http\n443/tcp  open   https\n" +
            "Nmap done: 1 IP address (1 host up) scanned in 0.10 seconds", ExperimentOneCommandKind.PortScan);
    }
    private static bool ValidAddress(string address)
    {
        string[] octets = address.Split('.');
        if (octets.Length != 4) return false;
        foreach (string octet in octets)
            if (!Regex.IsMatch(octet, @"^\d{1,3}$") || !int.TryParse(octet, out int value) || value > 255) return false;
        return true;
    }
    private static bool ValidSubnet(string address)
    {
        string[] parts = address.Split('/');
        return parts.Length == 2 && ValidAddress(parts[0]) && int.TryParse(parts[1], out int prefix) && prefix >= 0 && prefix <= 32;
    }
}
