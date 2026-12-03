// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Reflection;
using System.Text.Json;
using DemaConsulting.VersionMark.Capture;
using DemaConsulting.VersionMark.Cli;
using DemaConsulting.VersionMark.Configuration;
using DemaConsulting.VersionMark.Publishing;
using DemaConsulting.VersionMark.SelfTest;
using DemaConsulting.VersionMark.Utilities;

namespace DemaConsulting.VersionMark;

/// <summary>
///     Main program entry point for the VersionMark.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Default configuration file name used when no explicit path is provided.
    /// </summary>
    private const string DefaultConfigFile = ".versionmark.yaml";

    /// <summary>
    ///     Default glob pattern used to locate capture JSON files when none are specified.
    /// </summary>
    private const string DefaultGlobPattern = "versionmark-*.json";

    /// <summary>
    ///     Gets the application version string.
    /// </summary>
    public static string Version
    {
        get
        {
            // Get the assembly containing this program
            var assembly = typeof(Program).Assembly;

            // Try to get version from assembly attributes, fallback to AssemblyVersion, or default to 0.0.0
            return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                   ?? assembly.GetName().Version?.ToString()
                   ?? "0.0.0";
        }
    }

    /// <summary>
    ///     Main entry point for the VersionMark.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The <c>help</c> command is answered first, by <see cref="HelpCommand"/>, before the
    ///         command-line options are parsed: <c>help</c> is a command and not an option, so
    ///         <see cref="Context.Create"/> would reject it. Its exit code is returned as is.
    ///     </para>
    ///     <para>
    ///         Expected failures (see <see cref="IsExpectedError"/>) have their messages written to
    ///         stderr as <c>Error: {message}</c>, and exit code 1 is returned without a stack trace. All
    ///         other exception types indicate unexpected conditions and are re-thrown after printing a
    ///         message.
    ///     </para>
    /// </remarks>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code: 0 for success, non-zero for failure.</returns>
    public static int Main(string[] args)
    {
        try
        {
            // Answer the help command before the options are parsed
            if (HelpCommand.Default.TryRun(args, out var helpExitCode))
            {
                return helpExitCode;
            }

            // Create context from command-line arguments
            using var context = Context.Create(args);

            // Run the program logic
            Run(context);

            // Return the exit code from the context
            return context.ExitCode;
        }
        catch (Exception ex) when (IsExpectedError(ex))
        {
            // Print expected failures (bad arguments, file or data problems) and return error code
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            // Print unexpected exceptions and re-throw to generate event logs
            Console.Error.WriteLine($"Unexpected error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    ///     Determines whether an exception is an expected failure that is reported as a plain error.
    /// </summary>
    /// <param name="ex">The exception that reached <see cref="Main"/>. Must not be null.</param>
    /// <returns>
    ///     <see langword="true"/> for argument and operation errors, file-system errors
    ///     (<see cref="IOException"/> and its subclasses, <see cref="UnauthorizedAccessException"/>),
    ///     bad-data errors (<see cref="FormatException"/>, <see cref="InvalidDataException"/>), and JSON
    ///     parser errors (<see cref="JsonException"/>); otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    ///     These failures come from what the user supplied (arguments, files, data), so a one-line
    ///     <c>Error:</c> message and exit code 1 serve the user better than a stack trace and a runtime
    ///     crash code. YAML parser errors are not listed because <see cref="VersionMarkConfig"/>, the only
    ///     unit that uses YamlDotNet, reports them itself; VersionMark makes no network calls, so no HTTP
    ///     exception is listed either. Stateless and thread-safe.
    /// </remarks>
    internal static bool IsExpectedError(Exception ex) =>
        ex is ArgumentException
            or InvalidOperationException
            or IOException
            or UnauthorizedAccessException
            or FormatException
            or InvalidDataException
            or JsonException;

    /// <summary>
    ///     Runs the program logic based on the provided context.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    public static void Run(Context context)
    {
        // Priority 1: Version query
        if (context.Version)
        {
            context.WriteLine(Version);
            return;
        }

        // Print application banner (suppressed only when lint is the dispatched action for clean issue-only output)
        var isLintDispatched = context.Lint && !context.Help && !context.Validate;
        if (!isLintDispatched)
        {
            PrintBanner(context);
        }

        // Priority 2: Help
        if (context.Help)
        {
            PrintHelp(context);
            return;
        }

        // Priority 3: Self-Validation
        if (context.Validate)
        {
            Validation.Run(context);
            return;
        }

        // Priority 4: Lint command
        if (context.Lint)
        {
            RunLint(context);
            return;
        }

        // Priority 5: Capture command
        if (context.Capture)
        {
            RunCapture(context);
            return;
        }

        // Priority 6: Publish command
        if (context.Publish)
        {
            RunPublish(context);
            return;
        }

        // Priority 7: Main tool functionality
        RunToolLogic(context);
    }

    /// <summary>
    ///     Prints the application banner.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintBanner(Context context)
    {
        context.WriteLine($"VersionMark version {Version}");
        context.WriteLine("Copyright (c) DEMA Consulting");
        context.WriteLine("");
    }

    /// <summary>
    ///     Prints usage information, ending with a pointer to the built-in help topics.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintHelp(Context context)
    {
        context.WriteLine($"Usage: {HelpCommand.ToolName} [options]");
        context.WriteLine($"       {HelpCommand.ToolName} --lint [<config-file>]");
        context.WriteLine($"       {HelpCommand.ToolName} --capture --job-id <id> [options] [-- tool1 tool2 ...]");
        context.WriteLine($"       {HelpCommand.ToolName} --publish --report <file> [options] [-- pattern1 pattern2 ...]");
        context.WriteLine($"       {HelpCommand.ToolName} help [topic]");
        context.WriteLine("");
        context.WriteLine("Options:");
        context.WriteLine("  -v, --version              Display version information");
        context.WriteLine("  -?, -h, --help             Display this help message");
        context.WriteLine("  --silent                   Suppress console output");
        context.WriteLine("  --depth <depth>            Heading depth for self-validation and --report-depth default (default: 1, range: 1-6)");
        context.WriteLine("  --validate                 Run self-validation");
        context.WriteLine("  --results <file>           Write validation results to file (.trx or .xml)");
        context.WriteLine("  --log <file>               Write output to log file");
        context.WriteLine("");
        context.WriteLine("Lint Mode:");
        context.WriteLine("  --lint [<config-file>]     Check configuration file for issues");
        context.WriteLine("                             (default: .versionmark.yaml)");
        context.WriteLine("");
        context.WriteLine("Capture Mode:");
        context.WriteLine("  --capture                  Capture tool versions");
        context.WriteLine("  --job-id <id>              Job ID for this capture (required)");
        context.WriteLine("  --output <file>            Output JSON file (default: versionmark-<job-id>.json)");
        context.WriteLine("  -- <tools...>              List of tool names to capture (default: all tools)");
        context.WriteLine("");
        context.WriteLine("Publish Mode:");
        context.WriteLine("  --publish                  Generate markdown report from JSON files");
        context.WriteLine("  --report <file>            Output markdown file (required)");
        context.WriteLine("  --report-depth <depth>     Heading depth for markdown (default: --depth value, range: 1-6)");
        context.WriteLine("  -- <patterns...>           Glob patterns for JSON files (default: versionmark-*.json)");
        context.WriteLine("");
        context.WriteLine(HelpCommand.Default.Footer);
    }

    /// <summary>
    ///     Runs the lint command logic.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    private static void RunLint(Context context)
    {
        // Use specified file, or default to the standard config file name
        var configFile = context.LintFile ?? DefaultConfigFile;

        // Load the configuration, which performs all validation in a single pass
        var result = VersionMarkConfig.Load(configFile);

        // Report all discovered issues to the context
        result.ReportIssues(context);
    }

    /// <summary>
    ///     Runs the capture command logic.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    private static void RunCapture(Context context)
    {
        // Validate required arguments
        if (string.IsNullOrEmpty(context.JobId))
        {
            context.WriteError("Error: --job-id is required for capture mode");
            return;
        }

        // Determine output file path
        var outputFile = context.OutputFile ?? $"versionmark-{context.JobId}.json";

        context.WriteLine($"Capturing tool versions for job '{context.JobId}'...");
        context.WriteLine($"Output file: {outputFile}");

        // Load and validate configuration, reporting all issues before proceeding
        var loadResult = VersionMarkConfig.Load(DefaultConfigFile);
        loadResult.ReportIssues(context);

        // Abort capture if the configuration could not be loaded
        if (loadResult.Config == null)
        {
            return;
        }

        try
        {
            // Determine which tools to capture
            var toolNames = context.ToolNames.Length > 0
                ? context.ToolNames
                : loadResult.Config.Tools.Keys.ToArray();

            context.WriteLine($"Capturing {toolNames.Length} tool(s)...");

            // Capture versions
            var versionInfo = loadResult.Config.FindVersions(toolNames, context.JobId);

            // Save to file
            versionInfo.SaveToFile(outputFile);

            // Display the captured versions to the user for verification
            context.WriteLine("");
            context.WriteLine("Captured versions:");
            foreach (var (tool, version) in versionInfo.Versions)
            {
                context.WriteLine($"  {tool}: {version}");
            }

            // Confirm successful save with output file location
            context.WriteLine("");
            context.WriteLine($"Version information saved to {outputFile}");
        }
        catch (Exception ex) when (IsExpectedError(ex))
        {
            // Report expected failures (such as an output folder that cannot be created) through the
            // context, so --silent and --log apply to them like to every other error of the run
            context.WriteError($"Error: {ex.Message}");
        }
    }

    /// <summary>
    ///     Runs the publish command logic.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    private static void RunPublish(Context context)
    {
        // Validate required arguments
        if (string.IsNullOrEmpty(context.ReportFile))
        {
            context.WriteError("Error: --report is required for publish mode");
            return;
        }

        context.WriteLine($"Publishing version report to '{context.ReportFile}'...");

        try
        {
            // Get glob patterns (default to the standard pattern if none specified)
            var globPatterns = context.GlobPatterns.Length > 0
                ? context.GlobPatterns
                : new[] { DefaultGlobPattern };

            context.WriteLine($"Searching for JSON files with patterns: {string.Join(", ", globPatterns)}");

            // Find matching JSON files using glob patterns
            var jsonFiles = GlobMatcher.FindMatchingFiles(globPatterns);

            // Check if any files were found
            if (jsonFiles.Count == 0)
            {
                context.WriteError($"Error: No JSON files found matching patterns: {string.Join(", ", globPatterns)}");
                return;
            }

            context.WriteLine($"Found {jsonFiles.Count} JSON file(s)");

            // Load all version info files
            var versionInfos = LoadVersionInfoFiles(jsonFiles);

            context.WriteLine($"Loaded version information from {versionInfos.Count} file(s)");

            // Generate markdown report
            var markdown = MarkdownFormatter.Format(versionInfos, context.ReportDepth);

            // Create the folder of the report file when it does not exist, then write the file
            PathHelpers.CreateParentDirectory(context.ReportFile);
            File.WriteAllText(context.ReportFile, markdown, System.Text.Encoding.UTF8);

            context.WriteLine("");
            context.WriteLine($"Report successfully written to {context.ReportFile}");
        }
        catch (Exception ex) when (IsExpectedError(ex))
        {
            // Report expected failures (such as an output folder that cannot be created) through the
            // context, so --silent and --log apply to them like to every other error of the run
            context.WriteError($"Error: {ex.Message}");
        }
    }

    /// <summary>
    ///     Loads VersionInfo instances from the specified JSON files.
    /// </summary>
    /// <param name="jsonFiles">List of JSON file paths to load.</param>
    /// <returns>List of loaded VersionInfo instances.</returns>
    /// <exception cref="ArgumentException">Thrown when a file cannot be read or parsed.</exception>
    private static List<VersionInfo> LoadVersionInfoFiles(List<string> jsonFiles)
    {
        // Load each JSON file using Select to map file paths to VersionInfo instances
        return jsonFiles.Select(VersionInfo.LoadFromFile).ToList();
    }

    /// <summary>
    ///     Runs the main tool logic.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    private static void RunToolLogic(Context context)
    {
        context.WriteLine("VersionMark - Demo Functionality");
        context.WriteLine("This is a template project demonstrating best practices.");
        context.WriteLine("");
        context.WriteLine("Replace this with your actual tool implementation.");
    }
}
