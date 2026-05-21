using System;
using System.Collections.Generic;
using System.Threading;

public class ExpressVpnMonitor : VpnMonitorBase
{
    private string currentState = "Disconnected";
    private string currentRegion = "";
    private readonly object stateLock = new object();

    private readonly Dictionary<string, string> CountryCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        {"poland", "PL"}, {"germany", "DE"}, {"usa", "US"}, {"uk", "UK"},
        {"france", "FR"}, {"netherlands", "NL"}, {"sweden", "SE"},
        {"switzerland", "CH"}, {"japan", "JP"}, {"singapore", "SG"},
        {"canada", "CA"}, {"australia", "AU"}, {"spain", "ES"},
        {"italy", "IT"}, {"smart", "SMART"}
    };

    public ExpressVpnMonitor() : base("expressvpnctl") { }

    protected override void HandleMonitoring()
    {
        var stateProcess = StartProcess(executableName, "monitor connectionstate");
        var regionProcess = StartProcess(executableName, "monitor region");

        stateProcess.OutputDataReceived += (sender, args) => 
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                lock (stateLock)
                {
                    currentState = args.Data.Trim();
                    UpdateWaybar();
                }
            }
        };

        regionProcess.OutputDataReceived += (sender, args) => 
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                lock (stateLock)
                {
                    currentRegion = args.Data.Trim();
                    UpdateWaybar();
                }
            }
        };

        stateProcess.BeginOutputReadLine();
        regionProcess.BeginOutputReadLine();

        Thread.Sleep(Timeout.Infinite);
    }

    protected override void HandleToggle()
    {
        string output = RunCommand(executableName, "status");

        if (output.TrimStart().StartsWith("Connected", StringComparison.OrdinalIgnoreCase))
        {
            RunCommand(executableName, "disconnect");
        }
        else
        {
            RunCommand(executableName, "connect");
        }
    }

    private void UpdateWaybar()
    {
        var output = new WaybarJson();
        output.Alt = currentState.ToLower();
        output.Tooltip = $"State: {currentState}";

        if (currentState == "Connected")
        {
            output.Text = $"<span size='14000'></span> {GetCountryCode(currentRegion)}";

            string displayRegion = string.IsNullOrEmpty(currentRegion) 
                ? currentRegion 
                : char.ToUpper(currentRegion[0]) + currentRegion.Substring(1);
            
            output.Tooltip += $"\nRegion: {displayRegion}";
            output.CssClass = WaybarJson.WaybarCssClass.Connected;
        }
        else if (currentState == "Disconnected")
        {
            output.Text = "Disconnected";
            output.CssClass = WaybarJson.WaybarCssClass.Disconnected;
        }
        else if (currentState == "Disconnecting")
        {
            output.Text = "Disconnecting...";
            output.CssClass = WaybarJson.WaybarCssClass.Disconnecting;
        }
        else if (currentState == "Error")
        {
            output.Text = "err";
            output.CssClass = WaybarJson.WaybarCssClass.Error;
        }
        else
        {
            output.Text = "Connecting...";
            output.CssClass = WaybarJson.WaybarCssClass.Connecting;
        }

        output.Print();
    }

    private string GetCountryCode(string region)
    {
        if (string.IsNullOrWhiteSpace(region)) return "???";

        if (CountryCodes.TryGetValue(region, out string? code))
        {
            return code ?? "???";
        }

        return region.Length >= 2 ? region.Substring(0, 2).ToUpper() : region.ToUpper();
    }
}
