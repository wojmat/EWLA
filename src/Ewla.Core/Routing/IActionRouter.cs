using Ewla.Core.Classification;
using Ewla.Core.Providers;

namespace Ewla.Core.Routing;

public interface IActionRouter
{
    IActionProvider Route(TextClassification classification);
}
