using System;
using System.Threading;

class Program
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintHelp();
            return;
        }

        VpnMonitorBase? monitor = null;
        string provider = args[0].ToLower();

        if (provider == "--help" || provider == "-h")
        {
            PrintHelp();
            return;
        }
        else if (provider == "--expressvpn")
        {
            monitor = new ExpressVpnMonitor();
        }
        else if (provider == "--mullvadvpn")
        {
            monitor = new MullvadVpnMonitor();
        }
        else
        {
            WaybarJson waybar = new WaybarJson();
            waybar.PrintErr("Invalid VPN provider: " + provider);
            Thread.Sleep(Timeout.Infinite);
            return;
        }

        bool isToggle = args.Length > 1 && args[1].ToLower() == "--toggle";

        if (isToggle)
        {
            monitor.RunToggle();
        }
        else
        {
            monitor.RunMonitoring();
        }
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage: vpnz-waybar --<vpn-service> [--toggle]");
        Console.WriteLine("                   --expressvpn");
        Console.WriteLine("                   --mullvadvpn");
    }
}
