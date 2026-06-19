using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace AURA.Plugins.Core;

/// <summary>
/// Clipboard read/write operations.
/// </summary>
public sealed class ClipboardPlugin
{
    [KernelFunction, Description("Get the current text from the system clipboard")]
    public string GetClipboardText()
    {
        string? text = null;
        var thread = new Thread(() =>
        {
            try
            {
                if (System.Windows.Clipboard.ContainsText())
                    text = System.Windows.Clipboard.GetText();
            }
            catch { }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join(3000);

        return text ?? "(clipboard is empty or does not contain text)";
    }

    [KernelFunction, Description("Copy text to the system clipboard")]
    public string SetClipboardText([Description("Text to copy to clipboard")] string text)
    {
        var thread = new Thread(() =>
        {
            try
            {
                System.Windows.Clipboard.SetText(text);
            }
            catch { }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join(3000);

        return $"Copied {text.Length} characters to clipboard";
    }
}
