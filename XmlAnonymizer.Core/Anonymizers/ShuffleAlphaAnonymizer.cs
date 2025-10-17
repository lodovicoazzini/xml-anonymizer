using System.Text;

namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Shuffles alphabetic characters deterministically while preserving non-alpha characters.
/// </summary>
public class ShuffleAlphaAnonymizer : IAnonymizer
{
    private readonly int _seed;

    public ShuffleAlphaAnonymizer(int seed)
    {
        _seed = seed;
    }

    public string Anonymize(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        // Extract alphabetic characters
        var alphaChars = input.Where(char.IsLetter).ToList();
        if (alphaChars.Count == 0)
        {
            return input;
        }

        // Shuffle them deterministically based on input hash + seed
        var inputHash = input.GetHashCode() ^ _seed;
        var random = new Random(inputHash);
        var shuffled = alphaChars.OrderBy(_ => random.Next()).ToList();

        // Reconstruct with shuffled characters in place of original alphas
        var result = new StringBuilder(input.Length);
        int shuffledIndex = 0;

        foreach (var ch in input)
        {
            if (char.IsLetter(ch))
            {
                var shuffledChar = shuffled[shuffledIndex++];
                // Preserve case
                if (char.IsUpper(ch))
                {
                    result.Append(char.ToUpperInvariant(shuffledChar));
                }
                else
                {
                    result.Append(char.ToLowerInvariant(shuffledChar));
                }
            }
            else
            {
                result.Append(ch);
            }
        }

        return result.ToString();
    }
}



