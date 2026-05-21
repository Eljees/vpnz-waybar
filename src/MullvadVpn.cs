using System;
using System.Threading;
using System.Text.RegularExpressions;

public class MullvadVpnMonitor : VpnMonitorBase
{
    private string currentState = "Disconnected";
    private string currentCountry = "";
    private string currentCity = "";
    private string currentHost = "";
    private string currentCountryCode = "";
    private readonly object stateLock = new object();

    private readonly Regex stateRegex = new Regex(@"New tunnel state:\s*([A-Za-z]+)", RegexOptions.Compiled);
    private readonly Regex countryRegex = new Regex(@"country:\s*""([^""]+)""", RegexOptions.Compiled);
    private readonly Regex cityRegex = new Regex(@"city:\s*Some\(""([^""]+)""\)", RegexOptions.Compiled);
    private readonly Regex hostRegex = new Regex(@"hostname:\s*Some\(""([^""]+)""\)", RegexOptions.Compiled);
    private readonly Regex statusRelayRegex = new Regex(@"Relay:\s*([^\s\r\n]+)", RegexOptions.Compiled);
    private readonly Regex statusLocationRegex = new Regex(@"Visible location:\s*(.*?)\.", RegexOptions.Compiled);

    public MullvadVpnMonitor() : base("mullvad") { }

    protected override void HandleMonitoring()
    {
        ForceInitialStatusUpdate();

        var logProcess = StartProcess(executableName, "log listen");

        logProcess.OutputDataReceived += (sender, args) => 
        {
            if (!string.IsNullOrWhiteSpace(args.Data))
            {
                ParseLogLine(args.Data);
            }
        };

        logProcess.BeginOutputReadLine();

        Thread.Sleep(Timeout.Infinite);
    }

    protected override void HandleToggle()
    {
        string output = RunCommand(executableName, "status");

        if (output.TrimStart().StartsWith("Connected", StringComparison.OrdinalIgnoreCase) || 
            output.TrimStart().StartsWith("Connecting", StringComparison.OrdinalIgnoreCase))
        {
            RunCommand(executableName, "disconnect");
        }
        else
        {
            RunCommand(executableName, "connect");
        }
    }

    private void ParseLogLine(string line)
    {
        var stateMatch = stateRegex.Match(line);
        if (stateMatch.Success)
        {
            lock (stateLock)
            {
                currentState = stateMatch.Groups[1].Value;

                if (currentState == "Connected" || currentState == "Connecting")
                {
                    var countryMatch = countryRegex.Match(line);
                    if (countryMatch.Success) currentCountry = countryMatch.Groups[1].Value;

                    var cityMatch = cityRegex.Match(line);
                    if (cityMatch.Success) currentCity = cityMatch.Groups[1].Value;

                    var hostMatch = hostRegex.Match(line);
                    if (hostMatch.Success) 
                    {
                        currentHost = hostMatch.Groups[1].Value;
                        UpdateCountryCodeFromHost();
                    }
                }
                else if (currentState == "Disconnected" || currentState == "Error")
                {
                    ClearLocationData();
                }

                UpdateWaybar();
            }
        }
    }

    private void ForceInitialStatusUpdate()
    {
        string statusOutput = RunCommand(executableName, "status");
        lock (stateLock)
        {
            var lines = statusOutput.Split('\n');
            string firstLine = lines.Length > 0 ? lines[0].Trim() : "Disconnected";

            if (firstLine.StartsWith("Connected", StringComparison.OrdinalIgnoreCase))
            {
                currentState = "Connected";

                var relayMatch = statusRelayRegex.Match(statusOutput);
                if (relayMatch.Success) 
                {
                    currentHost = relayMatch.Groups[1].Value;
                    UpdateCountryCodeFromHost();
                }

                var locMatch = statusLocationRegex.Match(statusOutput);
                if (locMatch.Success) 
                {
                    string locationString = locMatch.Groups[1].Value.Trim();
                    var parts = locationString.Split(',');
                    
                    currentCountry = parts[0].Trim();
                    if (parts.Length > 1) 
                    {
                        currentCity = parts[1].Trim();
                    }
                }
            }
            else if (firstLine.StartsWith("Connecting", StringComparison.OrdinalIgnoreCase))
            {
                currentState = "Connecting";
            }
            else if (firstLine.StartsWith("Error", StringComparison.OrdinalIgnoreCase))
            {
                currentState = "Error";
                ClearLocationData();
            }
            else
            {
                currentState = "Disconnected";
                ClearLocationData();
            }

            UpdateWaybar();
        }
    }

    private void UpdateCountryCodeFromHost()
    {
        if (!string.IsNullOrEmpty(currentHost))
        {
            var parts = currentHost.Split('-');
            if (parts.Length > 0)
            {
                currentCountryCode = parts[0].ToUpper();
                return;
            }
        }
        currentCountryCode = "???";
    }

    private void ClearLocationData()
    {
        currentCountry = "";
        currentCity = "";
        currentHost = "";
        currentCountryCode = "";
    }

    private void UpdateWaybar()
    {
        var output = new WaybarJson();
        output.Alt = currentState.ToLower();
        output.Tooltip = $"State: {currentState}";

        if (currentState == "Connected")
        {
            string displayCode = string.IsNullOrEmpty(currentCountryCode) ? "???" : currentCountryCode;
            output.Text = $"<span size='14000'></span> {displayCode}";

            string locationInfo = "";
            if (!string.IsNullOrEmpty(currentCity)) locationInfo += $"{currentCity}, ";
            locationInfo += currentCountry;

            output.Tooltip += $"\nLocation: {locationInfo}";
            if (!string.IsNullOrEmpty(currentHost)) output.Tooltip += $"\nHost: {currentHost}";
            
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
}
