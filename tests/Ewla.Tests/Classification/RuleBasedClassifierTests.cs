using Ewla.Core.Classification;
using FluentAssertions;

namespace Ewla.Tests.Classification;

public class RuleBasedClassifierTests
{
    private readonly RuleBasedClassifier _sut = new();

    [Theory]
    [InlineData("error C2065: 'foo': undeclared identifier", TextKind.Error, "msvc-error-code")]
    [InlineData("fatal error C1083: Cannot open include file: 'missing.h'", TextKind.Error, "msvc-fatal")]
    [InlineData("LINK : fatal error LNK2019: unresolved external symbol", TextKind.Error, "msvc-linker")]
    public void Classify_MsvcPatterns_ReturnsError(string text, TextKind expectedKind, string expectedSignal)
    {
        var result = _sut.Classify(text);
        result.Kind.Should().Be(expectedKind);
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.3f);
        result.Signals.Should().Contain(expectedSignal);
    }

    [Theory]
    [InlineData("Traceback (most recent call last):\n  File \"test.py\", line 1")]
    [InlineData("NullReferenceException: Object reference not set to an instance of an object")]
    public void Classify_GenericErrorPatterns_ReturnsError(string text)
    {
        var result = _sut.Classify(text);
        result.Kind.Should().Be(TextKind.Error);
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.3f);
    }

    [Theory]
    [InlineData("   at MyApp.Program.Main(String[] args) in C:\\src\\Program.cs:line 42\n   at MyApp.Startup.Run() in C:\\src\\Startup.cs:line 10")]
    public void Classify_StackTraceFrames_ReturnsError(string text)
    {
        var result = _sut.Classify(text);
        result.Kind.Should().Be(TextKind.Error);
        result.Signals.Should().Contain("stack-frame");
    }

    [Theory]
    [InlineData("how to center a div in css")]
    [InlineData("Hello world")]
    [InlineData("The quick brown fox jumps over the lazy dog")]
    public void Classify_PlainText_ReturnsSearch(string text)
    {
        var result = _sut.Classify(text);
        result.Kind.Should().Be(TextKind.Search);
    }

    [Fact]
    public void Classify_MsvcError_ExtractsErrorCodeInMetadata()
    {
        var result = _sut.Classify("error C2065: 'foo': undeclared identifier");
        result.Metadata.Should().ContainKey("errorCode");
        result.Metadata["errorCode"].Should().Be("C2065");
    }

    [Fact]
    public void Classify_LinkerError_ExtractsErrorCodeInMetadata()
    {
        var result = _sut.Classify("LINK : fatal error LNK2019: unresolved external symbol _main");
        result.Metadata.Should().ContainKey("errorCode");
        result.Metadata["errorCode"].Should().Be("LNK2019");
    }

    [Fact]
    public void Classify_EmptyString_ReturnsSearch()
    {
        var result = _sut.Classify("");
        result.Kind.Should().Be(TextKind.Search);
        result.Confidence.Should().Be(0f);
    }

    [Fact]
    public void Classify_MsvcWarningAlone_ReturnsSearch()
    {
        // warning with 0.3 confidence is below 0.6 threshold
        var result = _sut.Classify("warning C4244: conversion");
        result.Kind.Should().Be(TextKind.Search);
        result.Signals.Should().Contain("msvc-warning");
    }

    [Fact]
    public void Classify_MultipleSignals_CumulatesConfidence()
    {
        var text = "warning C4244: conversion\nError: something went wrong";
        var result = _sut.Classify(text);
        result.Kind.Should().Be(TextKind.Error);
        result.Confidence.Should().BeGreaterThanOrEqualTo(0.6f);
    }
}
