using System.Diagnostics;
using System.Text;
using Serilog;

namespace AURA.Core.Services;

public class ScriptResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = "";
    public string Error { get; set; } = "";
    public long DurationMs { get; set; }
}

public class PythonInfo
{
    public bool IsAvailable { get; set; }
    public string Version { get; set; } = "";
    public string ExecutablePath { get; set; } = "";
}

/// <summary>
/// Engine for generating, caching, and executing Python scripts.
/// </summary>
public sealed class PythonRuntime
{
    private readonly string _pythonPath;

    public PythonRuntime(string pythonPath = "python")
    {
        _pythonPath = pythonPath;
    }

    public async Task<ScriptResult> ExecuteScriptAsync(string scriptPath, string[] args, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var sbOut = new StringBuilder();
        var sbErr = new StringBuilder();

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _pythonPath,
                Arguments = $"-u \"{scriptPath}\" " + string.Join(" ", args),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(scriptPath)
            };

            using var process = new Process { StartInfo = startInfo };
            
            process.OutputDataReceived += (s, e) => { if (e.Data != null) sbOut.AppendLine(e.Data); };
            process.ErrorDataReceived += (s, e) => { if (e.Data != null) sbErr.AppendLine(e.Data); };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync(ct);

            return new ScriptResult
            {
                Success = process.ExitCode == 0,
                Output = sbOut.ToString(),
                Error = sbErr.ToString(),
                DurationMs = sw.ElapsedMilliseconds
            };
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to execute Python script {Path}", scriptPath);
            return new ScriptResult
            {
                Success = false,
                Error = ex.Message,
                DurationMs = sw.ElapsedMilliseconds
            };
        }
    }

    public async Task<ScriptResult> ExecuteCodeAsync(string pythonCode, string workingDirectory, CancellationToken ct = default)
    {
        var tempFile = Path.Combine(workingDirectory, $"temp_{Guid.NewGuid():N}.py");
        try
        {
            Directory.CreateDirectory(workingDirectory);
            await File.WriteAllTextAsync(tempFile, pythonCode, ct);
            return await ExecuteScriptAsync(tempFile, [], ct);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                try { File.Delete(tempFile); } catch { /* ignore */ }
            }
        }
    }

    public async Task<bool> InstallPackageAsync(string packageName)
    {
        Log.Information("Installing Python package: {Package}", packageName);
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _pythonPath,
                Arguments = $"-m pip install {packageName}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process == null) return false;
            
            await process.WaitForExitAsync();
            return process.ExitCode == 0;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to install Python package {Package}", packageName);
            return false;
        }
    }

    public async Task<PythonInfo> DetectPythonAsync()
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _pythonPath,
                Arguments = "--version",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process == null) return new PythonInfo { IsAvailable = false };
            
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            return new PythonInfo
            {
                IsAvailable = process.ExitCode == 0,
                Version = output.Trim(),
                ExecutablePath = _pythonPath
            };
        }
        catch
        {
            return new PythonInfo { IsAvailable = false };
        }
    }
}
