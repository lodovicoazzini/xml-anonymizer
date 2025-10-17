namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Interface for anonymization methods.
/// </summary>
public interface IAnonymizer
{
    /// <summary>
    /// Anonymizes the input value.
    /// </summary>
    /// <param name="input">The original value.</param>
    /// <returns>The anonymized value.</returns>
    string Anonymize(string input);
}



