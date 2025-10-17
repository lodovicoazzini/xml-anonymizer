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
}



