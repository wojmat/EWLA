using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;

namespace Ewla.Providers.ErrorWhisperer;

public class ErrorWhispererProvider : IActionProvider
{
    public Task<ResponseModel> GenerateResponseAsync(TextClassification classification, OcrResult ocrResult)
    {
        var errorCode = classification.Metadata.GetValueOrDefault("errorCode", "Unknown");

        if (ErrorDatabase.KnownErrors.TryGetValue(errorCode, out var explanation))
        {
            var response = new ResponseModel(
                $"MSVC Error {errorCode}: {explanation.Title}",
                explanation.Summary,
                [
                    new ActionButton("Copy", ActionKind.Copy, explanation.Summary),
                    new ActionButton("Search", ActionKind.OpenUrl,
                        $"https://www.google.com/search?q=MSVC+error+{errorCode}"),
                    new ActionButton("Why this happened", ActionKind.ExpandDetail, explanation.Detail),
                ]);
            return Task.FromResult(response);
        }

        var generic = new ResponseModel(
            $"Error {errorCode}",
            $"This appears to be a compiler or linker error ({errorCode}). Use the Search button to find more information.",
            [
                new ActionButton("Copy", ActionKind.Copy, ocrResult.Text),
                new ActionButton("Search", ActionKind.OpenUrl,
                    $"https://www.google.com/search?q=MSVC+error+{errorCode}"),
            ]);
        return Task.FromResult(generic);
    }
}
