using System.Text.Json;

namespace XmlAnonymizer.Core.Processing;

/// <summary>
/// Tracks processing statistics and metrics.
/// </summary>
public class ProcessingStatistics
{
    public int FilesProcessed { get; set; }
    public int FilesSucceeded { get; set; }
    public int FilesFailed { get; set; }
    public Dictionary<string, int> RuleApplications { get; } = new();
    public Dictionary<string, Dictionary<string, string>> ReplacementMappingsByRule { get; } = new();
    public List<string> Errors { get; } = new();

    public void Merge(ProcessingStatistics other)
    {
        FilesProcessed += other.FilesProcessed;
        FilesSucceeded += other.FilesSucceeded;
        FilesFailed += other.FilesFailed;

        foreach (var (ruleId, count) in other.RuleApplications)
        {
            RuleApplications[ruleId] = RuleApplications.GetValueOrDefault(ruleId) + count;
        }

        foreach (var (ruleId, mappings) in other.ReplacementMappingsByRule)
        {
            if (!ReplacementMappingsByRule.ContainsKey(ruleId))
            {
                ReplacementMappingsByRule[ruleId] = new Dictionary<string, string>();
            }

            foreach (var (original, replacement) in mappings)
            {
                // Use the first mapping encountered for consistency
                if (!ReplacementMappingsByRule[ruleId].ContainsKey(original))
                {
                    ReplacementMappingsByRule[ruleId][original] = replacement;
                }
            }
        }

        Errors.AddRange(other.Errors);
    }

    public void PrintReport()
    {
        Console.WriteLine("\n=== Processing Report ===");
        Console.WriteLine($"Files processed: {FilesProcessed}");
        Console.WriteLine($"Files succeeded: {FilesSucceeded}");
        Console.WriteLine($"Files failed: {FilesFailed}");
        Console.WriteLine($"\nRule applications:");

        foreach (var (ruleId, count) in RuleApplications.OrderByDescending(x => x.Value))
        {
            Console.WriteLine($"  {ruleId}: {count}");
        }

        if (ReplacementMappingsByRule.Any())
        {
            Console.WriteLine($"\n=== Replacement Mappings ===");
            foreach (var (ruleId, mappings) in ReplacementMappingsByRule.OrderBy(x => x.Key))
            {
                if (mappings.Any())
                {
                    Console.WriteLine($"\nRule: {ruleId}");
                    foreach (var (original, replacement) in mappings.OrderBy(x => x.Key))
                    {
                        Console.WriteLine($"  '{original}' → '{replacement}'");
                    }
                }
            }
        }

        if (Errors.Any())
        {
            Console.WriteLine($"\nErrors ({Errors.Count}):");
            foreach (var error in Errors.Take(10))
            {
                Console.WriteLine($"  {error}");
            }
            if (Errors.Count > 10)
            {
                Console.WriteLine($"  ... and {Errors.Count - 10} more");
            }
        }
    }

    /// <summary>
    /// Exports replacement mappings to a JSON file.
    /// </summary>
    /// <param name="filePath">Path to the output JSON file</param>
    public void ExportMappingsToFile(string filePath)
    {
        if (!ReplacementMappingsByRule.Any())
        {
            // Create empty mappings file if no mappings exist
            var emptyMappings = new Dictionary<string, Dictionary<string, string>>();
            var emptyJson = JsonSerializer.Serialize(emptyMappings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(filePath, emptyJson);
            return;
        }

        // Ensure output directory exists
        var outputDir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        // Create export data structure
        var exportData = new
        {
            ExportTimestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            TotalRules = ReplacementMappingsByRule.Count,
            TotalMappings = ReplacementMappingsByRule.Values.Sum(m => m.Count),
            Mappings = ReplacementMappingsByRule.OrderBy(x => x.Key).ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.OrderBy(m => m.Key).ToDictionary(
                    mapping => mapping.Key,
                    mapping => mapping.Value
                )
            )
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        var json = JsonSerializer.Serialize(exportData, options);
        File.WriteAllText(filePath, json);
    }
}



