using System.Text.RegularExpressions;

namespace Ewla.Core.Classification;

public class RuleBasedClassifier : IClassifier
{
    private const float ErrorThreshold = 0.6f;

    private static readonly List<ClassifierRule> Rules =
    [
        new(new Regex(@"fatal error (C\d{4}):", RegexOptions.Compiled),
            "msvc-fatal", 0.6f, MetadataKey: "errorCode", MetadataGroupName: "1"),

        new(new Regex(@"(?<!fatal )error (C\d{4}):", RegexOptions.Compiled),
            "msvc-error-code", 0.6f, MetadataKey: "errorCode", MetadataGroupName: "1"),

        new(new Regex(@"warning (C\d{4}):", RegexOptions.Compiled),
            "msvc-warning", 0.3f, MetadataKey: "errorCode", MetadataGroupName: "1"),

        new(new Regex(@"LINK\s*:\s*fatal error (LNK\d{4}):", RegexOptions.Compiled),
            "msvc-linker", 0.6f, MetadataKey: "errorCode", MetadataGroupName: "1"),

        new(new Regex(@"Traceback \(most recent call last\)", RegexOptions.Compiled),
            "python-traceback", 0.6f),

        new(new Regex(@"\w+Exception:", RegexOptions.Compiled),
            "dotnet-exception", 0.6f),

        new(new Regex(@"(?:^|\n)\s*(?:Exception|Error):", RegexOptions.Compiled),
            "generic-error", 0.3f),

        new(new Regex(@"at .+(?:\(\d+\)|:\d+|:line \d+)", RegexOptions.Compiled),
            "stack-frame", 0.3f, MaxMatches: 3),
    ];

    public TextClassification Classify(string text)
    {
        if (string.IsNullOrEmpty(text))
            return new TextClassification(TextKind.Search, 0f, [], new Dictionary<string, string>());

        float confidence = 0f;
        var signals = new List<string>();
        var metadata = new Dictionary<string, string>();

        foreach (var rule in Rules)
        {
            var matches = rule.Pattern.Matches(text);
            if (matches.Count == 0) continue;

            int count = Math.Min(matches.Count, rule.MaxMatches);
            confidence += rule.ConfidenceBoost * count;
            signals.Add(rule.Signal);

            if (rule.MetadataKey is not null && rule.MetadataGroupName is not null
                && !metadata.ContainsKey(rule.MetadataKey))
            {
                var group = matches[0].Groups[rule.MetadataGroupName];
                if (group.Success)
                    metadata[rule.MetadataKey] = group.Value;
            }
        }

        var kind = confidence >= ErrorThreshold ? TextKind.Error : TextKind.Search;
        return new TextClassification(kind, confidence, signals.AsReadOnly(), metadata);
    }
}
