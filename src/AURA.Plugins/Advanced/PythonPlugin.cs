using System.ComponentModel;
using System.Diagnostics;
using Microsoft.SemanticKernel;

namespace AURA.Plugins.Advanced;

/// <summary>
/// Python script generation and execution engine.
/// The "anything is possible" plugin — when built-in tools can't handle a task,
/// AURA writes Python, runs it, and caches it for reuse.
/// </summary>
public sealed class PythonPlugin
{
    private readonly string _pythonPath;
    private readonly string _scriptsDir;
    private readonly int _timeoutSeconds;

    public PythonPlugin(string pythonPath = "python", string scriptsDir = "aura_data/scripts", int timeoutSeconds = 60)
    {
        _pythonPath = pythonPath;
        _scriptsDir = scriptsDir;
        _timeoutSeconds = timeoutSeconds;
        Directory.CreateDirectory(_scriptsDir);
    }

    [KernelFunction, Description("Generate a Python script from a description, save it, and execute it. Use this when no built-in tool can handle the task. Returns the script output.")]
    public async Task<string> GenerateAndRunPython(
        [Description("Python code to execute. Must be a complete, runnable script.")] string pythonCode,
        [Description("A short descriptive name for this script (e.g., 'download_image', 'parse_csv')")] string scriptName = "script")
    {
        try
        {
            // Save script to cache
            var safeName = string.Join("_", scriptName.Split(Path.GetInvalidFileNameChars()));
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var fileName = $"{timestamp}_{safeName}.py";
            var filePath = Path.Combine(_scriptsDir, fileName);

            await File.WriteAllTextAsync(filePath, pythonCode);

            // Execute
            var result = await ExecutePythonAsync(filePath);

            return $"""
                Script saved: {filePath}
                
                --- Output ---
                {result}
                """;
        }
        catch (Exception ex)
        {
            return $"Error executing Python script: {ex.Message}";
        }
    }

    [KernelFunction, Description("Run an existing cached Python script by file name")]
    public async Task<string> RunExistingScript(
        [Description("File name of the script in the cache (e.g., '20240101_download_image.py')")] string scriptName)
    {
        var filePath = Path.Combine(_scriptsDir, scriptName);
        if (!File.Exists(filePath))
        {
            // Try fuzzy match
            var matches = Directory.GetFiles(_scriptsDir, $"*{scriptName}*");
            if (matches.Length == 0)
                return $"Script not found: {scriptName}";
            filePath = matches[0];
        }

        return await ExecutePythonAsync(filePath);
    }

    [KernelFunction, Description("List all cached Python scripts with their descriptions")]
    public string ListCachedScripts()
    {
        if (!Directory.Exists(_scriptsDir))
            return "No scripts directory found.";

        var scripts = Directory.GetFiles(_scriptsDir, "*.py")
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.LastWriteTime)
            .Take(20)
            .Select(f => $"  {f.Name} ({f.Length}B, {f.LastWriteTime:yyyy-MM-dd HH:mm})")
            .ToArray();

        return scripts.Length == 0
            ? "No cached scripts found."
            : $"Cached scripts ({scripts.Length}):\n{string.Join("\n", scripts)}";
    }

    [KernelFunction, Description("Install a Python package using pip")]
    public async Task<string> InstallPythonPackage(
        [Description("Package name to install (e.g., 'requests', 'pandas')")] string package)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _pythonPath,
            Arguments = $"-m pip install {package} --quiet",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };

        using var process = Process.Start(psi)!;
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        return process.ExitCode == 0
            ? $"Successfully installed: {package}"
            : $"Failed to install {package}: {error}";
    }

    private async Task<string> ExecutePythonAsync(string scriptPath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = _pythonPath,
            Arguments = $"-u \"{scriptPath}\"", // -u = unbuffered
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = _scriptsDir,
        };

        using var process = Process.Start(psi)!;
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeoutSeconds));

        try
        {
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
            process.Kill();
            return $"Script timed out after {_timeoutSeconds} seconds";
        }
    }
}
