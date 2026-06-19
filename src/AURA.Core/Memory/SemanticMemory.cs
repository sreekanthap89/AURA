using Microsoft.SemanticKernel.Memory;
using Serilog;

namespace AURA.Core.Memory;

/// <summary>
/// Provides vector memory capabilities (RAG) using ISemanticTextMemory.
/// </summary>
public sealed class SemanticMemory
{
    private readonly ISemanticTextMemory _memory;

    public SemanticMemory(ISemanticTextMemory memory)
    {
        _memory = memory;
    }

    public async Task SaveInformationAsync(string collection, string text, string id, string? description = null)
    {
        try
        {
            await _memory.SaveInformationAsync(collection, text, id, description);
            Log.Debug("Saved to memory [{Collection}]: {Id}", collection, id);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to save information to SemanticMemory");
        }
    }

    public async Task<List<string>> SearchAsync(string collection, string query, int limit = 3, double minRelevanceScore = 0.7)
    {
        var results = new List<string>();
        try
        {
            var searchResults = _memory.SearchAsync(collection, query, limit, minRelevanceScore);
            await foreach (var result in searchResults)
            {
                results.Add(result.Metadata.Text);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to search SemanticMemory");
        }
        return results;
    }
}
