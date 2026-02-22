namespace Ewla.Core.Ocr;

public record OcrResult(string Text, IReadOnlyList<OcrLine> Lines, float Confidence, string Engine);
public record OcrLine(string Text, int LineNumber);
