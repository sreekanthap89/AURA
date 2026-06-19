using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Text.RegularExpressions;
using Microsoft.SemanticKernel;

namespace AURA.Plugins.Core;

/// <summary>
/// Web search and URL fetching for live data grounding.
/// Uses DuckDuckGo HTML scraping (no API key needed) as default.
/// </summary>
public sealed class WebSearchPlugin
{
    private static readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(15),
        DefaultRequestHeaders =
        {
            { "User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36" }
        }
    };

    [KernelFunction, Description("Search the web for information. Returns top results with snippets. Use this when you need current/live data.")]
    public async Task<string> SearchWeb(
        [Description("The search query")] string query)
    {
        try
        {
            // Use DuckDuckGo HTML Lite (no API key required)
            var encoded = Uri.EscapeDataString(query);
            var url = $"https://html.duckduckgo.com/html/?q={encoded}";

            var html = await _httpClient.GetStringAsync(url);

            // Parse results from DuckDuckGo HTML
            var results = ParseDuckDuckGoResults(html);

            if (results.Count == 0)
                return $"No results found for: {query}";

            var output = $"Web search results for: \"{query}\"\n\n";
            for (int i = 0; i < Math.Min(results.Count, 5); i++)
            {
                output += $"{i + 1}. {results[i].Title}\n   {results[i].Snippet}\n   URL: {results[i].Url}\n\n";
            }

            return output;
        }
        catch (Exception ex)
        {
            return $"Web search failed: {ex.Message}";
        }
    }

    [KernelFunction, Description("Fetch and extract text content from a web URL")]
    public async Task<string> FetchWebPage(
        [Description("The URL to fetch content from")] string url)
    {
        try
        {
            var html = await _httpClient.GetStringAsync(url);

            // Strip HTML tags and get text
            var text = StripHtml(html);

            if (text.Length > 5000)
                text = text[..5000] + "\n... (content truncated)";

            return $"Content from {url}:\n\n{text}";
        }
        catch (Exception ex)
        {
            return $"Failed to fetch URL: {ex.Message}";
        }
    }

    [KernelFunction, Description("Open a URL in the user's default web browser")]
    public string OpenUrlInBrowser([Description("The URL to open")] string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            return $"Opened {url} in default browser";
        }
        catch (Exception ex)
        {
            return $"Failed to open URL: {ex.Message}";
        }
    }

    private static List<SearchResult> ParseDuckDuckGoResults(string html)
    {
        var results = new List<SearchResult>();

        // Match result blocks from DuckDuckGo HTML Lite
        var titlePattern = new Regex(@"<a[^>]+class=""result__a""[^>]*>(.*?)</a>", RegexOptions.Singleline);
        var snippetPattern = new Regex(@"<a[^>]+class=""result__snippet""[^>]*>(.*?)</a>", RegexOptions.Singleline);
        var urlPattern = new Regex(@"<a[^>]+class=""result__url""[^>]*>(.*?)</a>", RegexOptions.Singleline);

        var titles = titlePattern.Matches(html);
        var snippets = snippetPattern.Matches(html);
        var urls = urlPattern.Matches(html);

        for (int i = 0; i < Math.Min(titles.Count, 5); i++)
        {
            results.Add(new SearchResult
            {
                Title = StripHtml(titles[i].Groups[1].Value).Trim(),
                Snippet = i < snippets.Count ? StripHtml(snippets[i].Groups[1].Value).Trim() : "",
                Url = i < urls.Count ? StripHtml(urls[i].Groups[1].Value).Trim() : "",
            });
        }

        return results;
    }

    private static string StripHtml(string html)
    {
        // Remove script and style blocks
        html = Regex.Replace(html, @"<(script|style)[^>]*>.*?</\1>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        // Remove HTML tags
        html = Regex.Replace(html, @"<[^>]+>", " ");
        // Decode common entities
        html = html.Replace("&amp;", "&").Replace("&lt;", "<").Replace("&gt;", ">")
                    .Replace("&quot;", "\"").Replace("&#39;", "'").Replace("&nbsp;", " ");
        // Collapse whitespace
        html = Regex.Replace(html, @"\s+", " ");
        return html.Trim();
    }

    private sealed class SearchResult
    {
        public string Title { get; set; } = "";
        public string Snippet { get; set; } = "";
        public string Url { get; set; } = "";
    }
}
