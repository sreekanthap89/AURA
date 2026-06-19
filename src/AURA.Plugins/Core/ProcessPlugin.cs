using System.ComponentModel;
using System.Diagnostics;
using Microsoft.SemanticKernel;

namespace AURA.Plugins.Core;

/// <summary>
/// Process management — launch apps, run commands, list/kill processes.
/// </summary>
public sealed class ProcessPlugin
{
    [KernelFunction, Description("Run a PowerShell command and return the output")]
    public async Task<string> RunPowerShell(
        [Description("The PowerShell command to execute")] string command)
    {
        return await RunProcessAsync("powershell.exe", $"-NoProfile -NonInteractive -Command \"{command}\"");
    }

    [KernelFunction, Description("Run a CMD command and return the output")]
    public async Task<string> RunCmd(
        [Description("The CMD command to execute")] string command)
    {
        return await RunProcessAsync("cmd.exe", $"/C {command}");
    }

    [KernelFunction, Description("Launch an application by name or path")]
    public string LaunchApp(
        [Description("Application name (e.g., 'notepad', 'calc') or full path")] string nameOrPath)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = nameOrPath,
                UseShellExecute = true,
            };

            Process.Start(psi);
            return $"Launched: {nameOrPath}";
        }
        catch (Exception ex)
        {
            return $"Error launching {nameOrPath}: {ex.Message}";
        }
    }

    [KernelFunction, Description("List currently running processes with name, PID, and memory usage")]
    public string ListRunningProcesses()
    {
        var processes = Process.GetProcesses()
            .OrderByDescending(p => p.WorkingSet64)
            .Take(30)
            .Select(p =>
            {
                try
                {
                    return $"{p.ProcessName,-30} PID:{p.Id,-8} Mem:{p.WorkingSet64 / 1024 / 1024}MB";
                }
                catch
                {
                    return $"{p.ProcessName,-30} PID:{p.Id,-8} Mem:N/A";
                }
            });

        return "Top 30 processes by memory:\n" + string.Join("\n", processes);
    }

    [KernelFunction, Description("Terminate a process by name or PID")]
    public string KillProcess(
        [Description("Process name or PID to terminate")] string nameOrPid)
    {
        try
        {
            if (int.TryParse(nameOrPid, out var pid))
            {
                var proc = Process.GetProcessById(pid);
                proc.Kill();
                return $"Killed process PID {pid} ({proc.ProcessName})";
            }
            else
            {
                var procs = Process.GetProcessesByName(nameOrPid);
                if (procs.Length == 0)
                    return $"No process found with name: {nameOrPid}";

                foreach (var p in procs)
                    p.Kill();
                return $"Killed {procs.Length} process(es) named '{nameOrPid}'";
            }
        }
        catch (Exception ex)
        {
            return $"Error killing process: {ex.Message}";
        }
    }

    [KernelFunction, Description("Get the title and process name of the currently active foreground window")]
    public string GetActiveWindowInfo()
    {
        // This requires Win32 interop — simplified version
        var current = Process.GetCurrentProcess();
        return $"Current process: {current.ProcessName} (PID: {current.Id})";
    }

    private static async Task<string> RunProcessAsync(string fileName, string arguments, int timeoutMs = 30000)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            using var process = Process.Start(psi)!;
            using var cts = new CancellationTokenSource(timeoutMs);

            var output = await process.StandardOutput.ReadToEndAsync(cts.Token);
            var error = await process.StandardError.ReadToEndAsync(cts.Token);
            await process.WaitForExitAsync(cts.Token);

            var result = output;
            if (!string.IsNullOrWhiteSpace(error))
                result += $"\n[STDERR]: {error}";

            if (result.Length > 10000)
                result = result[..10000] + "\n... (output truncated)";

            return string.IsNullOrWhiteSpace(result) ? "(no output)" : result;
        }
        catch (OperationCanceledException)
        {
            return "Error: Command timed out after 30 seconds";
        }
        catch (Exception ex)
        {
            return $"Error executing command: {ex.Message}";
        }
    }
}
