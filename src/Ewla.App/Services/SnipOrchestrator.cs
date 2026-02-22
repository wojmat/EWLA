using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Routing;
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
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error during snip pipeline");
        }
    }
}
