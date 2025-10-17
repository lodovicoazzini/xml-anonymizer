using System.Text.RegularExpressions;

namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Applies regex substitution to the input.
/// </summary>
public class RegexSubstituteAnonymizer : IAnonymizer
{
    private readonly Regex _regex;
    private readonly string _replacement;

    public RegexSubstituteAnonymizer(string pattern, string replacement)
    {
        _regex = new Regex(pattern, RegexOptions.Compiled);
        _replacement = replacement;
    }

    public string Anonymize(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        return _regex.Replace(input, _replacement);
    }
}



