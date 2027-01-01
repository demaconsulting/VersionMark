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

using DemaConsulting.VersionMark.Utilities;

namespace DemaConsulting.VersionMark.Cli;

/// <summary>
///     Context class that handles command-line arguments and program output.
/// </summary>
/// <remarks>This class is not thread-safe and is intended for single-threaded use only.</remarks>
internal sealed class Context : IDisposable
{
    /// <summary>
    ///     Log file stream writer (if logging is enabled).
    /// </summary>
    private StreamWriter? _logWriter;

    /// <summary>
    ///     Indicates whether errors have been reported.
    /// </summary>
    private bool _hasErrors;

    /// <summary>
    ///     Gets a value indicating whether the version flag was specified.
    /// </summary>
    public bool Version { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the help flag was specified.
    /// </summary>
    public bool Help { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the silent flag was specified.
    /// </summary>
    public bool Silent { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the validate flag was specified.
    /// </summary>
    public bool Validate { get; private init; }

    /// <summary>
    ///     Gets the validation results file path.
    /// </summary>
    public string? ResultsFile { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the lint flag was specified.
    /// </summary>
    public bool Lint { get; private init; }

    /// <summary>
    ///     Gets the configuration file path for lint mode.
    /// </summary>
    public string? LintFile { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the capture command was specified.
    /// </summary>
    public bool Capture { get; private init; }

    /// <summary>
    ///     Gets the job ID for capture mode.
    /// </summary>
    public string? JobId { get; private init; }

    /// <summary>
    ///     Gets the output file path for capture mode.
    /// </summary>
    public string? OutputFile { get; private init; }

    /// <summary>
    ///     Gets the list of tool names to capture.
    /// </summary>
    public string[] ToolNames { get; private init; } = [];

    /// <summary>
    ///     Gets a value indicating whether the publish command was specified.
    /// </summary>
    public bool Publish { get; private init; }

    /// <summary>
    ///     Gets the report file path for publish mode.
    /// </summary>
    public string? ReportFile { get; private init; }

    /// <summary>
    ///     Gets the markdown header depth for the self-validation report and default for publish mode.
    /// </summary>
    public int Depth { get; private init; } = 1;

    /// <summary>
    ///     Gets the report depth for markdown heading levels in publish mode.
    /// </summary>
    public int ReportDepth { get; private init; } = 1;

    /// <summary>
    ///     Gets the list of glob patterns for JSON files in publish mode.
    /// </summary>
    public string[] GlobPatterns { get; private init; } = [];

    /// <summary>
    ///     Gets the proposed exit code for the application (0 for success, 1 for errors).
    /// </summary>
    public int ExitCode => _hasErrors ? 1 : 0;

    /// <summary>
    ///     Private constructor - use Create factory method instead.
    /// </summary>
    private Context()
    {
    }

    /// <summary>
    ///     Creates a Context instance from command-line arguments.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>A new Context instance.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="args"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when arguments are invalid.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the log file specified by <c>--log</c> cannot be opened.
    /// </exception>
    public static Context Create(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var parser = new ArgumentParser();
        parser.ParseArguments(args);

        var result = new Context
        {
            Version = parser.Version,
            Help = parser.Help,
            Silent = parser.Silent,
            Validate = parser.Validate,
            ResultsFile = parser.ResultsFile,
            Lint = parser.Lint,
            LintFile = parser.LintFile,
            Capture = parser.Capture,
            JobId = parser.JobId,
            OutputFile = parser.OutputFile,
            ToolNames = parser.ToolNames,
            Publish = parser.Publish,
            ReportFile = parser.ReportFile,
            Depth = parser.Depth,
            ReportDepth = parser.ReportDepth,
            GlobPatterns = parser.GlobPatterns
        };

        // Open log file if specified
        if (parser.LogFile != null)
        {
            result.OpenLogFile(parser.LogFile);
        }

        return result;
    }

    /// <summary>
    ///     Opens the log file for writing
    /// </summary>
    /// <param name="logFile">Log file path</param>
    /// <remarks>
    ///     The folder of the log file is created when it does not exist.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the folder cannot be created or the file cannot be opened.
    /// </exception>
    private void OpenLogFile(string logFile)
    {
        try
        {
            // Create the folder of the log file when it does not exist
            PathHelpers.CreateParentDirectory(logFile);

            _logWriter = new StreamWriter(logFile, append: false, PathHelpers.Utf8NoBom) { AutoFlush = true };
        }
        // Generic catch is justified here to wrap any file system exception with context.
        // Expected exceptions include IOException, UnauthorizedAccessException, ArgumentException,
        // NotSupportedException, and other file system-related exceptions.
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to open log file '{logFile}': {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Helper class for parsing command-line arguments
    /// </summary>
    private sealed class ArgumentParser
    {
        /// <summary>
        ///     Every option name the parser accepts; keep in step with <see cref="ParseArgument"/>.
        /// </summary>
        /// <remarks>
        ///     An option that takes a value must not swallow another option of the tool as that value
        ///     (for example <c>--log --silent</c>), so the next token is checked against this exact list.
        ///     Other values that start with <c>-</c> are still accepted.
        /// </remarks>
        private static readonly HashSet<string> KnownOptions = new(StringComparer.Ordinal)
        {
            "-v", "--version",
            "-?", "-h", "--help",
            "--silent",
            "--validate",
            "--lint",
            "--log",
            "--results", "--result",
            "--capture",
            "--job-id",
            "--output",
            "--publish",
            "--report",
            "--report-depth",
            "--depth"
        };

        /// <summary>
        ///     Gets a value indicating whether the version flag was specified.
        /// </summary>
        public bool Version { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the help flag was specified.
        /// </summary>
        public bool Help { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the silent flag was specified.
        /// </summary>
        public bool Silent { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the validate flag was specified.
        /// </summary>
        public bool Validate { get; private set; }

        /// <summary>
        ///     Gets the log file path.
        /// </summary>
        public string? LogFile { get; private set; }

        /// <summary>
        ///     Gets the validation results file path.
        /// </summary>
        public string? ResultsFile { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the lint flag was specified.
        /// </summary>
        public bool Lint { get; private set; }

        /// <summary>
        ///     Gets the configuration file path for lint mode.
        /// </summary>
        public string? LintFile { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the capture flag was specified.
        /// </summary>
        public bool Capture { get; private set; }

        /// <summary>
        ///     Gets the job ID for capture mode.
        /// </summary>
        public string? JobId { get; private set; }

        /// <summary>
        ///     Gets the output file path for capture mode.
        /// </summary>
        public string? OutputFile { get; private set; }

        /// <summary>
        ///     Gets the list of tool names to capture.
        /// </summary>
        public string[] ToolNames { get; private set; } = [];

        /// <summary>
        ///     Gets a value indicating whether the publish flag was specified.
        /// </summary>
        public bool Publish { get; private set; }

        /// <summary>
        ///     Gets the report file path for publish mode.
        /// </summary>
        public string? ReportFile { get; private set; }

        /// <summary>
        ///     Gets the markdown header depth for the self-validation report and default for publish mode.
        /// </summary>
        public int Depth { get; private set; } = 1;

        /// <summary>
        ///     Backing field for the explicitly-specified report depth.
        /// </summary>
        private int? _explicitReportDepth;

        /// <summary>
        ///     Gets the report depth for markdown heading levels in publish mode.
        /// </summary>
        public int ReportDepth => _explicitReportDepth ?? Depth;

        /// <summary>
        ///     Gets the list of glob patterns for JSON files in publish mode.
        /// </summary>
        public string[] GlobPatterns { get; private set; } = [];

        /// <summary>
        ///     Parses command-line arguments
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="args"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an unrecognized or invalid argument is encountered.</exception>
        public void ParseArguments(string[] args)
        {
            ArgumentNullException.ThrowIfNull(args);
            int i = 0;
            while (i < args.Length)
            {
                var arg = args[i++];

                // Check for -- separator (tool names or glob patterns follow)
                if (arg == "--")
                {
                    // Remaining arguments depend on the mode
                    var remainingArgs = new List<string>();
                    while (i < args.Length)
                    {
                        remainingArgs.Add(args[i++]);
                    }

                    // In capture mode, these are tool names
                    // In publish mode, these are glob patterns
                    // Outside capture/publish context, -- is not valid
                    if (Capture)
                    {
                        ToolNames = [.. remainingArgs];
                    }
                    else if (Publish)
                    {
                        GlobPatterns = [.. remainingArgs];
                    }
                    else
                    {
                        throw new ArgumentException(
                            "The -- separator is only valid in capture or publish mode");
                    }

                    break;
                }

                i = ParseArgument(arg, args, i);
            }
        }

        /// <summary>
        ///     Parses a single argument
        /// </summary>
        /// <param name="arg">Argument to parse</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <returns>Updated index</returns>
        private int ParseArgument(string arg, string[] args, int index)
        {
            switch (arg)
            {
                case "-v":
                case "--version":
                    Version = true;
                    return index;

                case "-?":
                case "-h":
                case "--help":
                    Help = true;
                    return index;

                case "--silent":
                    Silent = true;
                    return index;

                case "--validate":
                    Validate = true;
                    return index;

                case "--lint":
                    Lint = true;
                    LintFile = GetOptionalStringArgument(args, index);
                    return LintFile != null ? index + 1 : index;

                case "--log":
                    LogFile = GetRequiredStringArgument(arg, args, index, "a filename argument");
                    return index + 1;

                case "--result":
                case "--results":
                    ResultsFile = GetRequiredStringArgument(arg, args, index, "a results filename argument");
                    return index + 1;

                case "--capture":
                    Capture = true;
                    return index;

                case "--job-id":
                    JobId = GetRequiredStringArgument(arg, args, index, "a job ID argument");
                    return index + 1;

                case "--output":
                    OutputFile = GetRequiredStringArgument(arg, args, index, "an output filename argument");
                    return index + 1;

                case "--publish":
                    Publish = true;
                    return index;

                case "--report":
                    ReportFile = GetRequiredStringArgument(arg, args, index, "a report filename argument");
                    return index + 1;

                case "--report-depth":
                    _explicitReportDepth = GetRequiredIntArgument(arg, args, index, "a depth value");
                    if (_explicitReportDepth is < 1 or > 6)
                    {
                        throw new ArgumentException($"{arg} requires an integer value between 1 and 6");
                    }

                    return index + 1;

                case "--depth":
                    Depth = GetRequiredIntArgument(arg, args, index, "a depth value");
                    if (Depth is < 1 or > 6)
                    {
                        throw new ArgumentException($"{arg} requires an integer value between 1 and 6");
                    }

                    return index + 1;

                default:
                    // No parameter name: Program prints the message, which must not end in "(Parameter 'args')"
                    throw new ArgumentException($"Unsupported argument '{arg}'");
            }
        }

        /// <summary>
        ///     Gets a required string argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <param name="description">Description of what's required</param>
        /// <returns>Argument value</returns>
        /// <exception cref="ArgumentException">
        ///     Thrown when the value is missing or is one of the tool's own option names.
        /// </exception>
        private static string GetRequiredStringArgument(string arg, string[] args, int index, string description)
        {
            // A missing value, or another option of the tool in its place, is a missing value
            if (index >= args.Length || KnownOptions.Contains(args[index]))
            {
                throw new ArgumentException($"{arg} requires {description}");
            }

            return args[index];
        }

        /// <summary>
        ///     Gets an optional string argument value (returns null if next arg starts with '-' or is absent).
        /// </summary>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <returns>Argument value, or null if not present</returns>
        private static string? GetOptionalStringArgument(string[] args, int index)
        {
            if (index >= args.Length)
            {
                return null;
            }

            // If the next token looks like a flag, do not consume it
            if (args[index].StartsWith('-'))
            {
                return null;
            }

            return args[index];
        }

        /// <summary>
        ///     Gets a required integer argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <param name="description">Description of what's required</param>
        /// <returns>Argument value</returns>
        /// <exception cref="ArgumentException">Thrown when the required argument value is missing.</exception>
        /// <exception cref="ArgumentException">Thrown when the argument value is not a valid integer.</exception>
        private static int GetRequiredIntArgument(string arg, string[] args, int index, string description)
        {
            // A missing value, or another option of the tool in its place, is a missing value
            if (index >= args.Length || KnownOptions.Contains(args[index]))
            {
                throw new ArgumentException($"{arg} requires {description}");
            }

            if (!int.TryParse(args[index], out var value))
            {
                throw new ArgumentException($"{arg} requires a valid integer value");
            }

            return value;
        }
    }

    /// <summary>
    ///     Writes a line of output to the console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The message to write.</param>
    public void WriteLine(string message)
    {
        // Write to console unless silent mode is enabled
        if (!Silent)
        {
            Console.WriteLine(message);
        }

        // Write to log file if logging is enabled
        _logWriter?.WriteLine(message);
    }

    /// <summary>
    ///     Writes an error message to the error console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The error message to write.</param>
    public void WriteError(string message)
    {
        // Mark that we have encountered errors
        _hasErrors = true;

        // Write to stderr unless silent mode is enabled. In silent mode, the caller
        // detects failures via the process exit code (ExitCode property) rather than
        // stderr output — this supports self-validation scenarios that deliberately
        // trigger errors without producing unwanted output.
        if (!Silent)
        {
            var previousColor = Console.ForegroundColor;
            try
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Error.WriteLine(message);
            }
            finally
            {
                Console.ForegroundColor = previousColor;
            }
        }

        // Write to log file if logging is enabled
        _logWriter?.WriteLine(message);
    }

    /// <summary>
    ///     Disposes resources used by the Context.
    /// </summary>
    public void Dispose()
    {
        // Close and dispose the log file writer if it exists
        _logWriter?.Dispose();
        _logWriter = null;
    }
}
