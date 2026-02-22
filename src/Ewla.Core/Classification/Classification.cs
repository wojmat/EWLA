namespace Ewla.Core.Classification;

public record TextClassification(
    TextKind Kind,
    float Confidence,
    IReadOnlyList<string> Signals,
    Dictionary<string, string> Metadata);
