using System.Text.Json;

namespace XmlAnonymizer.Core.Anonymizers;

/// <summary>
/// Factory for creating anonymizer instances from rule methods and parameters.
/// </summary>
public class AnonymizerFactory
{
    private readonly byte[] _globalSalt;

    public AnonymizerFactory(byte[] globalSalt)
    {
        _globalSalt = globalSalt;
    }

    public IAnonymizer Create(string method, Dictionary<string, object>? parameters)
    {
        var lowerMethod = method.ToLowerInvariant();

        return lowerMethod switch
        {
            "replace_constant" => CreateReplaceConstant(parameters),
            "remove" => new RemoveAnonymizer(),
            "hash" => CreateHash(parameters),
            "regex_substitute" => CreateRegexSubstitute(parameters),
            "shuffle_alpha" => CreateShuffleAlpha(parameters),
            "mask_number" => CreateMaskNumber(parameters),
            "date_shift" => CreateDateShift(parameters),
            _ => throw new NotSupportedException($"Anonymization method '{method}' is not supported.")
        };
    }

    private IAnonymizer CreateReplaceConstant(Dictionary<string, object>? parameters)
    {
        var value = GetStringParam(parameters, "value", "[REDACTED]") ?? "[REDACTED]";
        return new ReplaceConstantAnonymizer(value);
    }

    private IAnonymizer CreateHash(Dictionary<string, object>? parameters)
    {
        var format = GetStringParam(parameters, "format", "hex") ?? "hex";
        return new HashAnonymizer(_globalSalt, format);
    }

    private IAnonymizer CreateRegexSubstitute(Dictionary<string, object>? parameters)
    {
        var pattern = GetStringParam(parameters, "pattern") 
            ?? throw new InvalidOperationException("regex_substitute requires 'pattern' parameter.");
        var replacement = GetStringParam(parameters, "replacement", "") ?? "";
        return new RegexSubstituteAnonymizer(pattern, replacement);
    }

    private IAnonymizer CreateShuffleAlpha(Dictionary<string, object>? parameters)
    {
        // Use global salt's hash code as seed
        var seed = BitConverter.ToInt32(_globalSalt, 0);
        return new ShuffleAlphaAnonymizer(seed);
    }

    private IAnonymizer CreateMaskNumber(Dictionary<string, object>? parameters)
    {
        var maskChar = GetStringParam(parameters, "mask_char", "0")?[0] ?? '0';
        return new MaskNumberAnonymizer(maskChar);
    }

    private IAnonymizer CreateDateShift(Dictionary<string, object>? parameters)
    {
        var days = GetIntParam(parameters, "days", 0);
        string[]? formats = null;

        if (parameters != null && parameters.TryGetValue("formats", out var formatsValue))
        {
            if (formatsValue is JsonElement element && element.ValueKind == JsonValueKind.Array)
            {
                formats = element.EnumerateArray()
                    .Select(e => e.GetString() ?? "yyyy-MM-dd")
                    .ToArray();
            }
        }

        return new DateShiftAnonymizer(days, formats);
    }

    private string? GetStringParam(Dictionary<string, object>? parameters, string key, string? defaultValue = null)
    {
        if (parameters == null || !parameters.TryGetValue(key, out var value))
        {
            return defaultValue;
        }

        if (value is JsonElement element && element.ValueKind == JsonValueKind.String)
        {
            return element.GetString() ?? defaultValue;
        }

        return value?.ToString() ?? defaultValue;
    }

    private int GetIntParam(Dictionary<string, object>? parameters, string key, int defaultValue = 0)
    {
        if (parameters == null || !parameters.TryGetValue(key, out var value))
        {
            return defaultValue;
        }

        if (value is JsonElement element && element.ValueKind == JsonValueKind.Number)
        {
            return element.GetInt32();
        }

        if (int.TryParse(value?.ToString(), out var result))
        {
            return result;
        }

        return defaultValue;
    }
}

