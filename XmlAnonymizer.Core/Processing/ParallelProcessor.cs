using System.Collections.Concurrent;
using System.Text;
using XmlAnonymizer.Core.Anonymizers;
using XmlAnonymizer.Core.Configuration;
using XmlAnonymizer.Core.Selectors;

namespace XmlAnonymizer.Core.Processing;

/// <summary>
/// Orchestrates parallel processing of multiple XML files.
/// </summary>
public class ParallelProcessor
{
    private readonly AnonymizationConfig _config;
    private readonly byte[] _globalSalt;
    private readonly int _maxParallel;
    private readonly Encoding? _outputEncoding;

    public ParallelProcessor(
        AnonymizationConfig config,
        byte[] globalSalt,
        int maxParallel = 0,
        Encoding? outputEncoding = null)
    {
        _config = config;
        _globalSalt = globalSalt;
        _maxParallel = maxParallel > 0 ? maxParallel : Environment.ProcessorCount;
        _outputEncoding = outputEncoding;
    }

    /// <summary>
    /// Processes files in parallel and returns aggregated statistics.
    /// </summary>
    public ProcessingStatistics ProcessFiles(
        List<string> inputFiles,
        string? outputDirectory,
        string rootDirectory,
        bool createBackup,
        bool dryRun,
        Action<string>? onFileProcessed = null)
    {
        // Compile rules once
        var compiledRules = _config.Rules.Select(r => new CompiledRule(r)).ToList();
        var globalStats = new ProcessingStatistics();
        var statsLock = new object();

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = _maxParallel
        };

        Parallel.ForEach(inputFiles, options, inputPath =>
        {
            try
            {
                var factory = new AnonymizerFactory(_globalSalt);
                var processor = new XmlAnonymizerProcessor(compiledRules, factory);

                // Determine output path
                string outputPath;
                if (outputDirectory != null)
                {
                    // Mirror directory structure
                    var relativePath = Path.GetRelativePath(rootDirectory, inputPath);
                    outputPath = Path.Combine(outputDirectory, relativePath);
                }
                else
                {
                    // In-place
                    outputPath = inputPath;
                }

                if (dryRun)
                {
                    // Dry run: process to a temporary location
                    var tempPath = Path.GetTempFileName();
                    try
                    {
                        processor.ProcessFile(inputPath, tempPath, _outputEncoding);
                        File.Delete(tempPath);
                    }
                    catch
                    {
                        if (File.Exists(tempPath))
                        {
                            File.Delete(tempPath);
                        }
                        throw;
                    }
                }
                else
                {
                    // Create backup if needed and in-place
                    if (createBackup && outputPath == inputPath)
                    {
                        var backupPath = inputPath + ".bak";
                        File.Copy(inputPath, backupPath, overwrite: true);
                    }

                    // Process to a temp file first, then move (atomic write)
                    var tempOutputPath = outputPath + ".tmp";
                    try
                    {
                        processor.ProcessFile(inputPath, tempOutputPath, _outputEncoding);

                        // Atomic move
                        File.Move(tempOutputPath, outputPath, overwrite: true);
                    }
                    catch
                    {
                        if (File.Exists(tempOutputPath))
                        {
                            File.Delete(tempOutputPath);
                        }
                        throw;
                    }
                }

                // Merge statistics
                lock (statsLock)
                {
                    globalStats.Merge(processor.Statistics);
                }

                onFileProcessed?.Invoke(inputPath);
            }
            catch (Exception ex)
            {
                lock (statsLock)
                {
                    globalStats.FilesProcessed++;
                    globalStats.FilesFailed++;
                    globalStats.Errors.Add($"{inputPath}: {ex.Message}");
                }
            }
        });

        return globalStats;
    }
}



