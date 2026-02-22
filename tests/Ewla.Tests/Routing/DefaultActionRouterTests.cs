using Ewla.Core.Classification;
using Ewla.Core.Ocr;
using Ewla.Core.Providers;
using Ewla.Core.Routing;
using FluentAssertions;

namespace Ewla.Tests.Routing;

public class DefaultActionRouterTests
{
    [Fact]
    public void Route_ErrorKind_ReturnsErrorProvider()
    {
        var errorProvider = new StubProvider("error");
        var searchProvider = new StubProvider("search");
        var router = new DefaultActionRouter(errorProvider, searchProvider);

        var classification = new TextClassification(TextKind.Error, 0.8f, ["msvc-error-code"], new());
        var result = router.Route(classification);

        result.Should().BeSameAs(errorProvider);
    }

    [Fact]
    public void Route_SearchKind_ReturnsSearchProvider()
    {
        var errorProvider = new StubProvider("error");
        var searchProvider = new StubProvider("search");
        var router = new DefaultActionRouter(errorProvider, searchProvider);

        var classification = new TextClassification(TextKind.Search, 0f, [], new());
        var result = router.Route(classification);

        result.Should().BeSameAs(searchProvider);
    }

    private class StubProvider(string name) : IActionProvider
    {
        public Task<ResponseModel> GenerateResponseAsync(TextClassification classification, OcrResult ocrResult) =>
            Task.FromResult(new ResponseModel(name, "", []));
    }
}
