using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace AURA.Plugins.Core;

/// <summary>
/// File system operations — read, write, search, list, copy, move, delete.
/// </summary>
public sealed class FileSystemPlugin
{
    [KernelFunction, Description("Read the text content of a file at the given path")]
    public string ReadFile([Description("Absolute path to the file")] string path)
    {
        if (!File.Exists(path))
            return $"Error: File not found: {path}";

        var info = new FileInfo(path);
        if (info.Length > 1_000_000) // 1MB limit
            return $"Error: File too large ({info.Length / 1024}KB). Use a more specific tool for large files.";

        return File.ReadAllText(path);
    }

    [KernelFunction, Description("Write text content to a file, creating it if it doesn't exist")]
    public string WriteFile(
        [Description("Absolute path to the file")] string path,
        [Description("Text content to write")] string content)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(path, content);
        return $"Successfully wrote {content.Length} characters to {path}";
    }

    [KernelFunction, Description("Append text to an existing file")]
    public string AppendToFile(
        [Description("Absolute path to the file")] string path,
        [Description("Text content to append")] string content)
    {
        File.AppendAllText(path, content);
        return $"Appended {content.Length} characters to {path}";
    }

    [KernelFunction, Description("Search for files matching a pattern in a directory")]
    public string SearchFiles(
        [Description("Directory path to search in")] string directory,
        [Description("Search pattern (e.g., '*.txt', '*.cs', 'report*')")] string pattern,
        [Description("Search subdirectories recursively")] bool recursive = true)
    {
        if (!Directory.Exists(directory))
            return $"Error: Directory not found: {directory}";

        var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.GetFiles(directory, pattern, option)
            .Take(100) // Limit results
            .ToArray();

        if (files.Length == 0)
            return $"No files matching '{pattern}' found in {directory}";

        return $"Found {files.Length} files:\n" + string.Join("\n", files);
    }

    [KernelFunction, Description("List files and subdirectories in a directory")]
    public string ListDirectory([Description("Absolute path to the directory")] string path)
    {
        if (!Directory.Exists(path))
            return $"Error: Directory not found: {path}";

        var entries = new List<string>();

        foreach (var dir in Directory.GetDirectories(path).Take(50))
            entries.Add($"[DIR]  {Path.GetFileName(dir)}/");

        foreach (var file in Directory.GetFiles(path).Take(50))
        {
            var info = new FileInfo(file);
            var size = info.Length < 1024 ? $"{info.Length}B" :
                       info.Length < 1048576 ? $"{info.Length / 1024}KB" :
                       $"{info.Length / 1048576}MB";
            entries.Add($"[FILE] {Path.GetFileName(file)} ({size})");
        }

        return $"Contents of {path}:\n" + string.Join("\n", entries);
    }

    [KernelFunction, Description("Get detailed information about a file")]
    public string GetFileInfo([Description("Absolute path to the file")] string path)
    {
        if (!File.Exists(path))
            return $"Error: File not found: {path}";

        var info = new FileInfo(path);
        return $"""
            File: {info.FullName}
            Size: {info.Length:N0} bytes ({info.Length / 1024.0:N1} KB)
            Created: {info.CreationTime}
            Modified: {info.LastWriteTime}
            Accessed: {info.LastAccessTime}
            ReadOnly: {info.IsReadOnly}
            Extension: {info.Extension}
            """;
    }

    [KernelFunction, Description("Copy a file from source to destination")]
    public string CopyFile(
        [Description("Source file path")] string source,
        [Description("Destination file path")] string destination)
    {
        if (!File.Exists(source))
            return $"Error: Source file not found: {source}";

        var dir = Path.GetDirectoryName(destination);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        File.Copy(source, destination, overwrite: true);
        return $"Copied {source} → {destination}";
    }

    [KernelFunction, Description("Move or rename a file")]
    public string MoveFile(
        [Description("Source file path")] string source,
        [Description("Destination file path")] string destination)
    {
        if (!File.Exists(source))
            return $"Error: Source file not found: {source}";

        File.Move(source, destination, overwrite: true);
        return $"Moved {source} → {destination}";
    }
}
