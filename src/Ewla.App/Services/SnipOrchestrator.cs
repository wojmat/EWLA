using System.Windows.Media;
using Ewla.App.Views;
using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Routing;
using Ewla.Platform.Windows;
using Serilog;

namespace Ewla.App.Services;

public class SnipOrchestrator
{
    private readonly IOcrEngine _ocrEngine;
    private readonly IClassifier _classifier;
    private readonly IActionRouter _router;

    public SnipOrchestrator(IOcrEngine ocrEngine, IClassifier classifier, IActionRouter router)
    {
        _ocrEngine = ocrEngine;
        _classifier = classifier;
        _router = router;
    }

    public async void StartSnipAsync()
    {
        try
        {
            Log.Information("Snip mode started");
            var sw = System.Diagnostics.Stopwatch.StartNew();

            var overlay = new SnipOverlay();
            overlay.ShowDialog();

            if (overlay.WasCancelled || overlay.SelectedRegion.Width < 5)
            {
                Log.Information("Snip cancelled");
                return;
            }

            var region = overlay.SelectedRegion;
            Log.Debug("Region selected: {Region}", region);

            var source = PresentationSource.FromVisual(
                System.Windows.Application.Current.MainWindow ?? new System.Windows.Window());
            var dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
            var dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

            var pngBytes = ScreenCapture.CaptureRegion(
                (int)(region.X * dpiX),
                (int)(region.Y * dpiY),
                (int)(region.Width * dpiX),
                (int)(region.Height * dpiY));

            var ocrStart = sw.Elapsed;
            var ocrResult = await _ocrEngine.RecognizeAsync(pngBytes);
            Log.Information(
                "OCR completed in {Duration}ms, confidence={Confidence}",
                (sw.Elapsed - ocrStart).TotalMilliseconds,
                ocrResult.Confidence);

            if (string.IsNullOrWhiteSpace(ocrResult.Text))
            {
                Log.Information("OCR produced empty text");
                return;
            }

            var classifyStart = sw.Elapsed;
            var classification = _classifier.Classify(ocrResult.Text);
            Log.Information(
                "Classified as {Kind} with confidence={Confidence} in {Duration}ms",
                classification.Kind,
                classification.Confidence,
                (sw.Elapsed - classifyStart).TotalMilliseconds);

            var provider = _router.Route(classification);
            var response = await provider.GenerateResponseAsync(classification, ocrResult);

            Log.Information("Total pipeline: {Duration}ms", sw.ElapsedMilliseconds);

            var cursorPos = System.Windows.Forms.Cursor.Position;
            var popup = new ResultPopup(response, ocrResult.Text);
            popup.ShowNearCursor(cursorPos.X, cursorPos.Y);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error during snip pipeline");
        }
    }
}
