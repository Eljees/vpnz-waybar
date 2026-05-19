using System;

class Program
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: vpnz-waybar --expressvpn|--mullvadvpn [--toggle]");
            return;
        }

        VpnMonitorBase? monitor = null;
        string provider = args[0].ToLower();

        if (provider == "--expressvpn")
        {
            monitor = new ExpressVpnMonitor();
        }
        else if (provider == "--mullvadvpn")
        {
            monitor = new MullvadVpnMonitor();
        }
        else
        {
            Console.WriteLine($"Unknown VPN provider: {provider}");
            return;
        }

        bool isToggle = args.Length > 1 && args[1].ToLower() == "--toggle";

        if (isToggle)
        {
            monitor.HandleToggle();
        }
        else
        {
            monitor.HandleMonitoring();
        }
    }
}
