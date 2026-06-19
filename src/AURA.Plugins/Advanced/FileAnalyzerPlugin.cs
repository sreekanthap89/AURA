using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace AURA.Plugins.Advanced;

/// <summary>
/// File analyzer — identifies file types, extracts text, and delegates binary parsing to Python.
/// </summary>
public sealed class FileAnalyzerPlugin
{
    private readonly PythonPlugin _pythonPlugin;

    public FileAnalyzerPlugin(PythonPlugin pythonPlugin)
    {
        _pythonPlugin = pythonPlugin;
    }

    [KernelFunction, Description("Extract text content from documents like PDF, DOCX, CSV, JSON, XML, or plain text")]
    public async Task<string> ExtractTextFromFile(
        [Description("Absolute path to the file to analyze")] string path)
    {
        if (!File.Exists(path))
            return $"Error: File not found: {path}";

        var extension = Path.GetExtension(path).ToLowerInvariant();

        switch (extension)
        {
            case ".txt":
            case ".md":
            case ".json":
            case ".xml":
            case ".csv":
            case ".cs":
            case ".py":
            case ".js":
            case ".html":
            case ".css":
                return await ReadTextFileSafely(path);

            case ".pdf":
                return await ExtractPdfUsingPython(path);

            case ".docx":
                return await ExtractDocxUsingPython(path);

            default:
                // Fallback to naive string extraction (like strings utility)
                return $"Unsupported file type {extension}. To parse it properly, use GenerateAndRunPython to write a custom parser.";
        }
    }

    private static async Task<string> ReadTextFileSafely(string path)
    {
        var info = new FileInfo(path);
        if (info.Length > 2_000_000) // 2MB limit
            return $"File too large ({info.Length / 1024}KB) for direct reading. Please use a script to chunk or process it.";

        return await File.ReadAllTextAsync(path);
    }

    private async Task<string> ExtractPdfUsingPython(string path)
    {
        var script = $$"""
            import sys
            import PyPDF2

            try:
                with open(r'{{path}}', 'rb') as f:
                    reader = PyPDF2.PdfReader(f)
                    text = ''
                    for i in range(min(len(reader.pages), 20)): # limit to 20 pages
                        text += reader.pages[i].extract_text() + '\n'
                    print(text.strip()[:10000]) # cap output length
            except ImportError:
                print('Error: PyPDF2 is not installed. Use InstallPythonPackage("PyPDF2") first.')
            except Exception as e:
                print(f'Error reading PDF: {e}')
            """;

        return await _pythonPlugin.GenerateAndRunPython(script, "extract_pdf");
    }

    private async Task<string> ExtractDocxUsingPython(string path)
    {
        var script = $$"""
            import sys
            import docx

            try:
                doc = docx.Document(r'{{path}}')
                text = '\n'.join([p.text for p in doc.paragraphs])
                print(text.strip()[:10000]) # cap output length
            except ImportError:
                print('Error: python-docx is not installed. Use InstallPythonPackage("python-docx") first.')
            except Exception as e:
                print(f'Error reading DOCX: {e}')
            """;

        return await _pythonPlugin.GenerateAndRunPython(script, "extract_docx");
    }
}
