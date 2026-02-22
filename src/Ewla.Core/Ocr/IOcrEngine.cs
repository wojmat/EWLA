namespace Ewla.Core.Ocr;

public interface IOcrEngine
{
    Task<OcrResult> RecognizeAsync(byte[] pngBytes);
}
