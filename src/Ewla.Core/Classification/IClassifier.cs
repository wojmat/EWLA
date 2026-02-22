namespace Ewla.Core.Classification;

public interface IClassifier
{
    TextClassification Classify(string text);
}
