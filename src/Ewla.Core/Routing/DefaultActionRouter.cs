using Ewla.Core.Classification;
using Ewla.Core.Providers;

namespace Ewla.Core.Routing;

public class DefaultActionRouter : IActionRouter
{
    private readonly IActionProvider _errorProvider;
    private readonly IActionProvider _searchProvider;

    public DefaultActionRouter(IActionProvider errorProvider, IActionProvider searchProvider)
    {
        _errorProvider = errorProvider;
        _searchProvider = searchProvider;
    }

    public IActionProvider Route(TextClassification classification)
    {
        return classification.Kind switch
        {
            TextKind.Error => _errorProvider,
            _ => _searchProvider,
        };
    }
}
