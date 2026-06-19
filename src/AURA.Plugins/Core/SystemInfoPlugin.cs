using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.SemanticKernel;

namespace AURA.Plugins.Core;

/// <summary>
/// System information — OS, CPU, RAM, disk, battery, network, time.
/// </summary>
public sealed class SystemInfoPlugin
{
    [KernelFunction, Description("Get the current date, time, and timezone")]
    public string GetCurrentTime()
    {
        var now = DateTime.Now;
        var tz = TimeZoneInfo.Local;
        return $"""
            Date: {now:yyyy-MM-dd}
            Time: {now:HH:mm:ss}
            Day: {now:dddd}
            Timezone: {tz.DisplayName}
            UTC Offset: {tz.GetUtcOffset(now)}
            """;
    }

    [KernelFunction, Description("Get system information including OS, CPU, RAM, and disk usage")]
    public string GetSystemInfo()
    {
        var proc = Process.GetCurrentProcess();
        var drives = DriveInfo.GetDrives()
            .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
            .Select(d => $"  {d.Name} {d.AvailableFreeSpace / 1073741824.0:N1}GB free / {d.TotalSize / 1073741824.0:N1}GB total ({d.DriveFormat})")
            .ToArray();

        return $"""
            OS: {RuntimeInformation.OSDescription}
            Architecture: {RuntimeInformation.OSArchitecture}
            Machine: {Environment.MachineName}
            User: {Environment.UserName}
            Processors: {Environment.ProcessorCount}
            .NET Version: {RuntimeInformation.FrameworkDescription}
            System Uptime: {TimeSpan.FromMilliseconds(Environment.TickCount64):d\d\ h\h\ mm\m}
            Drives:
            {string.Join("\n", drives)}
            """;
    }

    [KernelFunction, Description("Get network connection status and IP address")]
    public string GetNetworkStatus()
    {
        var interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up
                     && n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback)
            .Select(n =>
            {
                var ips = n.GetIPProperties().UnicastAddresses
                    .Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    .Select(a => a.Address.ToString());
                return $"  {n.Name}: {string.Join(", ", ips)} ({n.NetworkInterfaceType})";
            })
            .ToArray();

        return interfaces.Length == 0
            ? "Network: Disconnected"
            : $"Network: Connected\n{string.Join("\n", interfaces)}";
    }

    [KernelFunction, Description("Get battery status including charge level and power state")]
    public string GetBatteryStatus()
    {
        // Requires Windows.System.Power — simplified via PowerShell
        return "Use RunPowerShell to check: (Get-WmiObject Win32_Battery).EstimatedChargeRemaining";
    }
}
