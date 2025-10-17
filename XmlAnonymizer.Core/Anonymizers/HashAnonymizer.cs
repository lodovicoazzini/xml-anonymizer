using System.Security.Cryptography;
using System.Text;

namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Produces a deterministic cryptographic hash of the input.
/// </summary>
public class HashAnonymizer : IAnonymizer
{
    private readonly byte[] _salt;
    private readonly string _format;

    public HashAnonymizer(byte[] salt, string format = "hex")
    {
        _salt = salt;
        _format = format;
    }

    public string Anonymize(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        using var sha256 = SHA256.Create();
        var inputBytes = Encoding.UTF8.GetBytes(input);
        var saltedInput = new byte[inputBytes.Length + _salt.Length];
        Buffer.BlockCopy(inputBytes, 0, saltedInput, 0, inputBytes.Length);
        Buffer.BlockCopy(_salt, 0, saltedInput, inputBytes.Length, _salt.Length);

        var hashBytes = sha256.ComputeHash(saltedInput);

        return _format.ToLowerInvariant() switch
        {
            "hex" => Convert.ToHexString(hashBytes).ToLowerInvariant(),
            "base64" => Convert.ToBase64String(hashBytes),
            _ => Convert.ToHexString(hashBytes).ToLowerInvariant()
        };
    }
}



