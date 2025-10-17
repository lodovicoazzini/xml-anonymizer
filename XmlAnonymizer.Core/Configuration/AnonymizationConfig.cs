using System.Text.Json.Serialization;

namespace XmlAnonymizer.Core.Configuration;

/// <summary>
/// Root configuration object loaded from JSON.
/// </summary>
public class AnonymizationConfig
{
    [JsonPropertyName("namespaces")]
    public Dictionary<string, string>? Namespaces { get; set; }

    [JsonPropertyName("defaults")]
    public RuleDefaults? Defaults { get; set; }

    [JsonPropertyName("rules")]
    public List<AnonymizationRule> Rules { get; set; } = new();
}

/// <summary>
/// Global defaults for rules.
/// </summary>
public class RuleDefaults
{
    [JsonPropertyName("method")]
    public string? Method { get; set; }
}

/// <summary>
/// A single anonymization rule.
/// </summary>
public class AnonymizationRule
{
    /// <summary>
    /// Unique identifier for the rule (for reporting).
    /// </summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>
    /// XPath-like selector (absolute path, supports * and **).
    /// Example: /root/user/email or /root/**/email
    /// </summary>
    [JsonPropertyName("selector")]
    public string Selector { get; set; } = string.Empty;

    /// <summary>
    /// Target type: "text" or "attribute".
    /// </summary>
    [JsonPropertyName("target")]
    public string Target { get; set; } = "text";

    /// <summary>
    /// Attribute name (required when target is "attribute").
    /// </summary>
    [JsonPropertyName("attribute")]
    public string? Attribute { get; set; }

    /// <summary>
    /// Anonymization method.
    /// </summary>
    [JsonPropertyName("method")]
    public string Method { get; set; } = string.Empty;

    /// <summary>
    /// Method-specific parameters.
    /// </summary>
    [JsonPropertyName("params")]
    public Dictionary<string, object>? Params { get; set; }

    /// <summary>
    /// Whether to cascade replacements across all text nodes in the file.
    /// </summary>
    [JsonPropertyName("cascade")]
    public bool? Cascade { get; set; }

    /// <summary>
    /// Whether cascade matching should be case-sensitive (default: false).
    /// </summary>
    [JsonPropertyName("case_sensitive")]
    public bool? CaseSensitive { get; set; }
}



