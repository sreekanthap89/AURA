using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace AURA.Plugins.Advanced;

/// <summary>
/// Code and file generation — create any type of file from descriptions.
/// </summary>
public sealed class CodeGeneratorPlugin
{
    [KernelFunction, Description("Create a new file with the given content at the specified path. Creates parent directories if needed.")]
    public string CreateFile(
        [Description("Absolute path for the new file")] string path,
        [Description("File content to write")] string content,
        [Description("Programming language or file type (e.g., 'python', 'csharp', 'json', 'html')")] string language = "text")
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(path, content);
            return $"Created {language} file: {path} ({content.Length} chars)";
        }
        catch (Exception ex)
        {
            return $"Error creating file: {ex.Message}";
        }
    }

    [KernelFunction, Description("Generate code from a description and return it (without saving). The user can review before saving.")]
    public string GenerateCode(
        [Description("Description of the code to generate")] string description,
        [Description("Programming language (e.g., 'python', 'csharp', 'javascript')")] string language = "python")
    {
        // The LLM itself generates the code — this function is a placeholder
        // that signals to the LLM it should produce code in its response
        return $"[Code generation requested: {language}] Please generate the code for: {description}";
    }
}
