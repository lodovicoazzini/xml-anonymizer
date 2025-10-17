namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Removes the value entirely (returns empty string).
/// </summary>
public class RemoveAnonymizer : IAnonymizer
{
    public string Anonymize(string input)
    {
        return string.Empty;
    }
}



