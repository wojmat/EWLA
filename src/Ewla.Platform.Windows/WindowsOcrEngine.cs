using Ewla.Core.Ocr;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace Ewla.Platform.Windows;

public class WindowsOcrEngine : IOcrEngine
{
    public async Task<OcrResult> RecognizeAsync(byte[] pngBytes)
    {
        var ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages();
        if (ocrEngine is null)
        {
            throw new InvalidOperationException(
                "Windows OCR engine is not available. No supported language found.");
        }

        using var stream = new InMemoryRandomAccessStream();
        using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
        {
            writer.WriteBytes(pngBytes);
            await writer.StoreAsync();
        }

        var decoder = await BitmapDecoder.CreateAsync(stream);
        var softwareBitmap = await decoder.GetSoftwareBitmapAsync();
        var result = await ocrEngine.RecognizeAsync(softwareBitmap);

        var lines = result.Lines
            .Select((line, i) => new OcrLine(line.Text, i + 1))
            .ToList();

        var text = string.Join("\n", result.Lines.Select(l => l.Text));
        var confidence = result.Text.Length > 0 ? 0.9f : 0f;

        return new OcrResult(text, lines, confidence, "WindowsOcr");
    }
}
