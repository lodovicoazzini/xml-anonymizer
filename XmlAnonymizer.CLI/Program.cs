using System.CommandLine;
using System.Text;
using XmlAnonymizer.Core.Configuration;
using XmlAnonymizer.Core.Processing;
using XmlAnonymizer.Core.Scanning;

namespace XmlAnonymizer.CLI;

class Program
{
    static async Task<int> Main(string[] args)
    {
        var rootOption = new Option<string>(
            name: "--root",
            description: "Root directory to scan for XML files")
        { IsRequired = true };

        var configOption = new Option<string>(
            name: "--config",
            description: "Path to JSON configuration file")
        { IsRequired = true };

        var outOption = new Option<string?>(
            name: "--out",
            description: "Output directory (optional; defaults to in-place)",
            getDefaultValue: () => null);

        var includeOption = new Option<string>(
            name: "--include",
            description: "Include pattern (glob)",
            getDefaultValue: () => "**/*.xml");

        var excludeOption = new Option<string?>(
            name: "--exclude",
            description: "Exclude pattern (glob)",
            getDefaultValue: () => null);

        var parallelOption = new Option<int>(
            name: "--parallel",
            description: "Maximum parallel file processing",
            getDefaultValue: () => Environment.ProcessorCount);

        var dryRunOption = new Option<bool>(
            name: "--dry-run",
            description: "Perform dry run without writing files",
            getDefaultValue: () => false);

        var backupOption = new Option<bool>(
            name: "--backup",
            description: "Create .bak files for in-place operations",
            getDefaultValue: () => false);

        var logLevelOption = new Option<string>(
            name: "--log",
            description: "Log level (trace|debug|info|warn|error)",
            getDefaultValue: () => "info");

        var seedOption = new Option<string>(
            name: "--seed",
            description: "Hex seed for deterministic anonymization",
            getDefaultValue: () => "00000000000000000000000000000000");

        var encodingOption = new Option<string?>(
            name: "--encoding",
            description: "Output encoding (default: source encoding or UTF-8)",
            getDefaultValue: () => null);

        var exportMappingsOption = new Option<string?>(
            name: "--export-mappings",
            description: "Export replacement mappings to specified file (JSON format)",
            getDefaultValue: () => null);

        var rootCommand = new RootCommand("XML Anonymizer - Anonymize XML files based on rules")
        {
            rootOption,
            configOption,
            outOption,
            includeOption,
            excludeOption,
            parallelOption,
            dryRunOption,
            backupOption,
            logLevelOption,
            seedOption,
            encodingOption,
            exportMappingsOption
        };

        rootCommand.SetHandler((context) =>
        {
            var root = context.ParseResult.GetValueForOption(rootOption)!;
            var config = context.ParseResult.GetValueForOption(configOption)!;
            var outDir = context.ParseResult.GetValueForOption(outOption);
            var include = context.ParseResult.GetValueForOption(includeOption)!;
            var exclude = context.ParseResult.GetValueForOption(excludeOption);
            var parallel = context.ParseResult.GetValueForOption(parallelOption);
            var dryRun = context.ParseResult.GetValueForOption(dryRunOption);
            var backup = context.ParseResult.GetValueForOption(backupOption);
            var logLevel = context.ParseResult.GetValueForOption(logLevelOption)!;
            var seed = context.ParseResult.GetValueForOption(seedOption)!;
            var encodingName = context.ParseResult.GetValueForOption(encodingOption);
            var exportMappingsPath = context.ParseResult.GetValueForOption(exportMappingsOption);

            var exitCode = Execute(root, config, outDir, include, exclude, parallel, dryRun, backup, logLevel, seed, encodingName, exportMappingsPath);
            context.ExitCode = exitCode;
            return Task.CompletedTask;
        });

        return await rootCommand.InvokeAsync(args);
    }

    static int Execute(
        string rootDirectory,
        string configPath,
        string? outputDirectory,
        string includePatterns,
        string? excludePatterns,
        int maxParallel,
        bool dryRun,
        bool createBackup,
        string logLevel,
        string seedHex,
        string? encodingName,
        string? exportMappingsPath)
    {
        try
        {
            Console.WriteLine("=== XML Anonymizer ===");
            Console.WriteLine($"Root directory: {rootDirectory}");
            Console.WriteLine($"Configuration: {configPath}");
            Console.WriteLine($"Output: {outputDirectory ?? "(in-place)"}");
            Console.WriteLine($"Include: {includePatterns}");
            if (!string.IsNullOrEmpty(excludePatterns))
            {
                Console.WriteLine($"Exclude: {excludePatterns}");
            }
            Console.WriteLine($"Max parallel: {maxParallel}");
            Console.WriteLine($"Dry run: {dryRun}");
            Console.WriteLine($"Backup: {createBackup}");
            Console.WriteLine();

            // Load configuration
            Console.WriteLine("Loading configuration...");
            var config = ConfigLoader.LoadFromFile(configPath);
            Console.WriteLine($"Loaded {config.Rules.Count} rules.");

            // Parse seed
            byte[] salt;
            try
            {
                salt = Convert.FromHexString(seedHex);
            }
            catch
            {
                Console.Error.WriteLine("Invalid seed format. Must be a hex string.");
                return 1;
            }

            // Parse encoding
            Encoding? encoding = null;
            if (!string.IsNullOrEmpty(encodingName))
            {
                try
                {
                    encoding = Encoding.GetEncoding(encodingName);
                }
                catch
                {
                    Console.Error.WriteLine($"Invalid encoding: {encodingName}");
                    return 1;
                }
            }

            // Scan for files
            Console.WriteLine("Scanning for files...");
            var scanner = new FileScanner(rootDirectory, includePatterns, excludePatterns);
            var files = scanner.Scan();
            Console.WriteLine($"Found {files.Count} files to process.");

            if (files.Count == 0)
            {
                Console.WriteLine("No files to process.");
                return 0;
            }

            // Process files
            Console.WriteLine($"\n{(dryRun ? "Dry run processing" : "Processing")} files...");
            var processor = new ParallelProcessor(config, salt, maxParallel, encoding);
            
            int processed = 0;
            var stats = processor.ProcessFiles(
                files,
                outputDirectory,
                rootDirectory,
                createBackup,
                dryRun,
                filePath =>
                {
                    var count = Interlocked.Increment(ref processed);
                    if (count % 10 == 0 || count == files.Count)
                    {
                        Console.WriteLine($"Processed {count}/{files.Count} files...");
                    }
                });

            // Print report
            stats.PrintReport();

            // Export mappings if requested
            if (!string.IsNullOrEmpty(exportMappingsPath))
            {
                try
                {
                    stats.ExportMappingsToFile(exportMappingsPath);
                    Console.WriteLine($"\nMappings exported to: {exportMappingsPath}");
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"\nError exporting mappings: {ex.Message}");
                    return 1;
                }
            }

            if (stats.FilesFailed > 0)
            {
                Console.Error.WriteLine($"\nCompleted with {stats.FilesFailed} failures.");
                return 1;
            }

            Console.WriteLine("\nCompleted successfully!");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"\nFatal error: {ex.Message}");
            if (logLevel == "debug" || logLevel == "trace")
            {
                Console.Error.WriteLine(ex.StackTrace);
            }
            return 1;
        }
    }
}
