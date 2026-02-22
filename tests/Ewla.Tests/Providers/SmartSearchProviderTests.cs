using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;
using Ewla.Providers.SmartSearch;
using FluentAssertions;

namespace Ewla.Tests.Providers;

public class SmartSearchProviderTests
{
    private readonly SmartSearchProvider _sut = new();

    private static OcrResult MakeOcrResult(string text) =>
        new(text, [new OcrLine(text, 1)], 0.95f, "Test");

    private static TextClassification MakeSearch(params string[] signals) =>
        new(TextKind.Search, 0f, signals, new Dictionary<string, string>());

    [Fact]
    public async Task GenerateResponse_CollapsesWhitespace()
    {
        var ocrResult = MakeOcrResult("how  to   center\n\na   div");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Body.Should().NotContain("  ");
        result.Body.Should().NotContain("\n");
    }

    [Fact]
    public async Task GenerateResponse_RemovesOcrArtifacts()
    {
        var ocrResult = MakeOcrResult("> | how to fix ~ error");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Body.Should().NotStartWith(">");
        result.Body.Should().NotContain("|");
        result.Body.Should().NotContain("~");
    }

    [Fact]
    public async Task GenerateResponse_TruncatesLongText()
    {
        var longText = new string('a', 500);
        var ocrResult = MakeOcrResult(longText);
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Body.Length.Should().BeLessThanOrEqualTo(210); // 200 + "..."
    }

    [Fact]
    public async Task GenerateResponse_PrependsContextHint_WhenMsvcSignals()
    {
        var classification = MakeSearch("msvc-warning");
        var ocrResult = MakeOcrResult("some warning text");
        var result = await _sut.GenerateResponseAsync(classification, ocrResult);

        result.Body.Should().StartWith("MSVC");
    }

    [Fact]
    public async Task GenerateResponse_HasSearchAction()
    {
        var ocrResult = MakeOcrResult("how to fix error");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Actions.Should().Contain(a => a.Kind == ActionKind.OpenUrl);
        result.Actions.First(a => a.Kind == ActionKind.OpenUrl).Payload
            .Should().StartWith("https://");
    }

    [Fact]
    public async Task GenerateResponse_HasCopyAction()
    {
        var ocrResult = MakeOcrResult("query text");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Actions.Should().Contain(a => a.Kind == ActionKind.Copy);
    }

    [Fact]
    public async Task GenerateResponse_Title_IndicatesSearch()
    {
        var ocrResult = MakeOcrResult("some text");
        var result = await _sut.GenerateResponseAsync(MakeSearch(), ocrResult);

        result.Title.Should().ContainEquivalentOf("search");
    }
}
