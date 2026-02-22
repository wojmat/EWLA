using System.Text.RegularExpressions;

namespace Ewla.Core.Classification;

public record ClassifierRule(
    Regex Pattern,
    string Signal,
    float ConfidenceBoost,
    int MaxMatches = 1,
    string? MetadataKey = null,
    string? MetadataGroupName = null);
