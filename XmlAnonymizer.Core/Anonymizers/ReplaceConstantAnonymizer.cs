namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Replaces the value with a constant string.
/// </summary>
public class ReplaceConstantAnonymizer : IAnonymizer
{
    private readonly string _replacement;

    public ReplaceConstantAnonymizer(string replacement)
    {
        _replacement = replacement;
    }

    public string Anonymize(string input)
    {
        return _replacement;
    }
}



