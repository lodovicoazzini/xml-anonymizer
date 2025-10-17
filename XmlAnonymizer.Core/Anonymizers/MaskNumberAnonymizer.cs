using System.Text;

namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Replaces all digits with a mask character (default '0').
/// </summary>
public class MaskNumberAnonymizer : IAnonymizer
{
    private readonly char _maskChar;

    public MaskNumberAnonymizer(char maskChar = '0')
    {
        _maskChar = maskChar;
    }

    public string Anonymize(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var result = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (char.IsDigit(ch))
            {
                result.Append(_maskChar);
            }
            else
            {
                result.Append(ch);
            }
        }

        return result.ToString();
    }
}



