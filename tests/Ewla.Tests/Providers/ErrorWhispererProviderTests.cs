using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;
using Ewla.Providers.ErrorWhisperer;
using FluentAssertions;

namespace Ewla.Tests.Providers;

public class ErrorWhispererProviderTests
{
    private readonly ErrorWhispererProvider _sut = new();

    private static OcrResult MakeOcrResult(string text) =>
        new(text, [new OcrLine(text, 1)], 0.95f, "Test");

    private static TextClassification MakeClassification(string errorCode, params string[] signals) =>
        new(TextKind.Error, 0.6f, signals,
            new Dictionary<string, string> { ["errorCode"] = errorCode });

    [Theory]
    [InlineData("C2065", "undeclared identifier")]
    [InlineData("C2061", "syntax error")]
    [InlineData("C1083", "include file")]
    [InlineData("LNK2019", "unresolved external")]
    [InlineData("LNK1120", "unresolved external")]
    public async Task GenerateResponse_KnownErrorCode_ContainsRelevantExplanation(
        string errorCode, string expectedBodyFragment)
    {
        var classification = MakeClassification(errorCode, "msvc-error-code");
        var ocrResult = MakeOcrResult($"error {errorCode}: some details");
        var result = await _sut.GenerateResponseAsync(classification, ocrResult);
        result.Title.Should().Contain(errorCode);
        result.Body.Should().ContainEquivalentOf(expectedBodyFragment);
    }

    [Fact]
    public async Task GenerateResponse_KnownCode_HasCopyAndSearchActions()
    {
        var classification = MakeClassification("C2065", "msvc-error-code");
        var ocrResult = MakeOcrResult("error C2065: 'x': undeclared identifier");
        var result = await _sut.GenerateResponseAsync(classification, ocrResult);
        result.Actions.Should().Contain(a => a.Kind == ActionKind.Copy);
        result.Actions.Should().Contain(a => a.Kind == ActionKind.OpenUrl);
    }

    [Fact]
    public async Task GenerateResponse_KnownCode_HasExpandDetailAction()
    {
        var classification = MakeClassification("C2065", "msvc-error-code");
        var ocrResult = MakeOcrResult("error C2065: 'x': undeclared identifier");
        var result = await _sut.GenerateResponseAsync(classification, ocrResult);
        result.Actions.Should().Contain(a => a.Kind == ActionKind.ExpandDetail);
    }

    [Fact]
    public async Task GenerateResponse_UnknownCode_ReturnsGenericExplanation()
    {
        var classification = MakeClassification("C9999", "msvc-error-code");
        var ocrResult = MakeOcrResult("error C9999: something unusual");
        var result = await _sut.GenerateResponseAsync(classification, ocrResult);
        result.Title.Should().Contain("C9999");
        result.Body.Should().NotBeNullOrWhiteSpace();
        result.Actions.Should().Contain(a => a.Kind == ActionKind.Copy);
        result.Actions.Should().Contain(a => a.Kind == ActionKind.OpenUrl);
    }
}
