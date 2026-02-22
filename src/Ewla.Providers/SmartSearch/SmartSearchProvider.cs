using System.Text.RegularExpressions;
using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;

namespace Ewla.Providers.SmartSearch;

public partial class SmartSearchProvider : IActionProvider
{
    private const int MaxQueryLength = 200;

    [GeneratedRegex(@"[|~]")]
    private static partial Regex OcrArtifacts();

    [GeneratedRegex(@"^\s*>\s*", RegexOptions.Multiline)]
    private static partial Regex LeadingChevrons();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    public Task<ResponseModel> GenerateResponseAsync(TextClassification classification, OcrResult ocrResult)
    {
        var query = RewriteQuery(ocrResult.Text, classification);
        var searchUrl = $"https://www.google.com/search?q={Uri.EscapeDataString(query)}";

        var response = new ResponseModel(
            "Smart Search",
            query,
            [
                new ActionButton("Copy", ActionKind.Copy, query),
                new ActionButton("Search", ActionKind.OpenUrl, searchUrl),
            ]);

        return Task.FromResult(response);
    }

    private static string RewriteQuery(string text, TextClassification classification)
    {
        var query = text;

        query = OcrArtifacts().Replace(query, "");
        query = LeadingChevrons().Replace(query, "");
        query = Whitespace().Replace(query, " ").Trim();

        var hasMsvcSignal = classification.Signals.Any(
            s => s.StartsWith("msvc", StringComparison.OrdinalIgnoreCase));
        if (hasMsvcSignal)
        {
            query = $"MSVC {query}";
        }

        if (query.Length > MaxQueryLength)
        {
            query = query[..MaxQueryLength] + "...";
        }

        return query;
    }
}
