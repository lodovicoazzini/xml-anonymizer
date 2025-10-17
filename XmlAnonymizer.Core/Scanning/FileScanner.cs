using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;

namespace XmlAnonymizer.Core.Scanning;

/// <summary>
/// Scans directories for XML files matching include/exclude patterns.
/// </summary>
public class FileScanner
{
    private readonly string _rootDirectory;
    private readonly List<string> _includePatterns;
    private readonly List<string> _excludePatterns;

    public FileScanner(string rootDirectory, string includePatterns = "**/*.xml", string? excludePatterns = null)
    {
        _rootDirectory = Path.GetFullPath(rootDirectory);
        _includePatterns = includePatterns.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        _excludePatterns = excludePatterns?.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList() ?? new();
    }

    /// <summary>
    /// Scans for matching files and returns them in sorted order (for determinism).
    /// </summary>
    public List<string> Scan()
    {
        if (!Directory.Exists(_rootDirectory))
        {
            throw new DirectoryNotFoundException($"Root directory not found: {_rootDirectory}");
        }

        var matcher = new Matcher(StringComparison.OrdinalIgnoreCase);

        foreach (var pattern in _includePatterns)
        {
            matcher.AddInclude(pattern);
        }

        foreach (var pattern in _excludePatterns)
        {
            matcher.AddExclude(pattern);
        }

        var directoryInfo = new DirectoryInfoWrapper(new DirectoryInfo(_rootDirectory));
        var result = matcher.Execute(directoryInfo);

        var files = result.Files
            .Select(f => Path.Combine(_rootDirectory, f.Path))
            .OrderBy(f => f, StringComparer.Ordinal) // Deterministic sorting
            .ToList();

        return files;
    }
}



