using System;
using System.Diagnostics;
using System.Threading;

public abstract class VpnMonitorBase
{
    protected string executableName;

    protected VpnMonitorBase(string executableName)
    {
        this.executableName = executableName;
    }

    public void RunMonitoring()
    {
        if (!CheckExecutable(executableName))
        {
            PrintErrorAndHalt();
            return;
        }
        HandleMonitoring();
    }

    public void RunToggle()
    {
        if (!CheckExecutable(executableName)) return;
        HandleToggle();
    }

    protected abstract void HandleMonitoring();
    protected abstract void HandleToggle();

    private bool CheckExecutable(string fileName)
    {
        try
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "sh",
                    Arguments = $"-c \"command -v {fileName}\"",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private void PrintErrorAndHalt()
    {
        var output = new WaybarJson();
        output.PrintErr($"Executable '{executableName}' not found on this system");
        Thread.Sleep(Timeout.Infinite);
    }

    protected string RunCommand(string fileName, string arguments)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                UseShellExecute = false
            }
        };
        process.Start();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return output;
    }

    protected Process StartProcess(string fileName, string arguments)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        process.Start();
        return process;
    }
}
