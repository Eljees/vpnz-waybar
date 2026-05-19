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

    public override void HandleMonitoring()
    {
        var stateProcess = StartProcess("expressvpnctl", "monitor connectionstate");
        var regionProcess = StartProcess("expressvpnctl", "monitor region");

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

    public override void HandleToggle()
    {
        string output = RunCommand("expressvpnctl", "status");

        if (output.TrimStart().StartsWith("Connected", StringComparison.OrdinalIgnoreCase))
        {
            RunCommand("expressvpnctl", "disconnect");
        }
        else
        {
            RunCommand("expressvpnctl", "connect");
        }
    }

    private void UpdateWaybar()
    {
        string text;
        string cssClass;
        string tooltip = $"State: {currentState}";

        if (currentState == "Connected")
        {
            text = $"<span size='14000'></span> {GetCountryCode(currentRegion)}";

            string displayRegion = string.IsNullOrEmpty(currentRegion) 
                ? currentRegion 
                : char.ToUpper(currentRegion[0]) + currentRegion.Substring(1);
            tooltip += $"\nRegion: {displayRegion}";
            
            cssClass = "good";
        }
        else if (currentState == "Disconnected" || currentState == "Disconnecting")
        {
            text = "Disconnected";
            cssClass = "critical";
        }
        else
        {
            text = "Connecting...";
            cssClass = "warning";
        }

        var output = new
        {
            text = text,
            alt = currentState.ToLower(),
            tooltip = tooltip,
            @class = cssClass
        };

        string escapedTooltip = tooltip.Replace("\n", "\\n").Replace("\"", "\\\"");
        string escapedText = text.Replace("\"", "\\\"");
        string jsonOutput = $"{{\"text\":\"{escapedText}\",\"alt\":\"{currentState.ToLower()}\",\"tooltip\":\"{escapedTooltip}\",\"class\":\"{cssClass}\"}}";

        Console.WriteLine(jsonOutput);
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
