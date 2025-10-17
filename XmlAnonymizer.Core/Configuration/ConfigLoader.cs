using System.Text.Json;

namespace XmlAnonymizer.Core.Configuration;

/// <summary>
/// Loads and validates configuration from JSON files.
/// </summary>
public class ConfigLoader
{
    public static AnonymizationConfig LoadFromFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Configuration file not found: {path}");
        }

        var json = File.ReadAllText(path);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        var config = JsonSerializer.Deserialize<AnonymizationConfig>(json, options);
        if (config == null)
        {
            throw new InvalidOperationException("Failed to deserialize configuration.");
        }

        ValidateConfig(config);
        return config;
    }

    private static void ValidateConfig(AnonymizationConfig config)
    {
        if (config.Rules == null || config.Rules.Count == 0)
        {
            throw new InvalidOperationException("Configuration must contain at least one rule.");
        }

        for (int i = 0; i < config.Rules.Count; i++)
        {
            var rule = config.Rules[i];
            if (string.IsNullOrWhiteSpace(rule.Selector))
            {
                throw new InvalidOperationException($"Rule {i}: Selector cannot be empty.");
            }

            if (!rule.Selector.StartsWith('/'))
            {
                throw new InvalidOperationException($"Rule {i}: Selector must be an absolute path starting with '/'.");
            }

            if (string.IsNullOrWhiteSpace(rule.Target))
            {
                throw new InvalidOperationException($"Rule {i}: Target cannot be empty.");
            }

            if (rule.Target != "text" && rule.Target != "attribute")
            {
                throw new InvalidOperationException($"Rule {i}: Target must be 'text' or 'attribute'.");
            }

            if (rule.Target == "attribute" && string.IsNullOrWhiteSpace(rule.Attribute))
            {
                throw new InvalidOperationException($"Rule {i}: Attribute name is required when target is 'attribute'.");
            }

            if (string.IsNullOrWhiteSpace(rule.Method))
            {
                // Try to use default method
                if (config.Defaults?.Method != null)
                {
                    rule.Method = config.Defaults.Method;
                }
                else
                {
                    throw new InvalidOperationException($"Rule {i}: Method cannot be empty and no default is specified.");
                }
            }

            // Assign ID if not provided
            if (string.IsNullOrWhiteSpace(rule.Id))
            {
                rule.Id = $"rule_{i}";
            }
        }
    }
}



