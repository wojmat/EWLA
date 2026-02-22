using Ewla.Core.Classification;
using Ewla.Core.Ocr;

namespace Ewla.Core.Providers;

public interface IActionProvider
{
    Task<ResponseModel> GenerateResponseAsync(TextClassification classification, OcrResult ocrResult);
}
