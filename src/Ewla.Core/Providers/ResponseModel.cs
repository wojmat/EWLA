namespace Ewla.Core.Providers;

public record ResponseModel(string Title, string Body, IReadOnlyList<ActionButton> Actions);
