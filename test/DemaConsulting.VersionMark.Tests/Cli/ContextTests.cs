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

using DemaConsulting.VersionMark.Cli;

namespace DemaConsulting.VersionMark.Tests.Cli;

/// <summary>
///     Unit tests for the Context class.
/// </summary>
[Collection("Sequential")]
public class ContextTests
{
    /// <summary>
    ///     Test creating a context with no arguments.
    /// </summary>
    [Fact]
    public void Context_Create_NoArguments_ReturnsDefaultContext()
    {
        // Arrange & Act - Create context with no arguments
        using var context = Context.Create([]);

        // Assert - Verify default context state
        Assert.False(context.Version);
        Assert.False(context.Help);
        Assert.False(context.Silent);
        Assert.False(context.Validate);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the version flag.
    /// </summary>
    [Fact]
    public void Context_Create_VersionFlag_SetsVersionTrue()
    {
        // Arrange & Act - Create context with --version flag
        using var context = Context.Create(["--version"]);

        // Assert - Verify version flag is set
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short version flag.
    /// </summary>
    [Fact]
    public void Context_Create_ShortVersionFlag_SetsVersionTrue()
    {
        // Arrange & Act - Create context with -v flag
        using var context = Context.Create(["-v"]);

        // Assert - Verify version flag is set
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the help flag.
    /// </summary>
    [Fact]
    public void Context_Create_HelpFlag_SetsHelpTrue()
    {
        // Arrange & Act - Create context with --help flag
        using var context = Context.Create(["--help"]);

        // Assert - Verify help flag is set
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short help flag -h.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_H_SetsHelpTrue()
    {
        // Arrange & Act - Create context with -h flag
        using var context = Context.Create(["-h"]);

        // Assert - Verify help flag is set
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short help flag -?.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_Question_SetsHelpTrue()
    {
        // Arrange & Act - Create context with -? flag
        using var context = Context.Create(["-?"]);

        // Assert - Verify help flag is set
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the silent flag.
    /// </summary>
    [Fact]
    public void Context_Create_SilentFlag_SetsSilentTrue()
    {
        // Arrange & Act - Create context with --silent flag
        using var context = Context.Create(["--silent"]);

        // Assert - Verify silent flag is set
        Assert.True(context.Silent);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the validate flag.
    /// </summary>
    [Fact]
    public void Context_Create_ValidateFlag_SetsValidateTrue()
    {
        // Arrange & Act - Create context with --validate flag
        using var context = Context.Create(["--validate"]);

        // Assert - Verify validate flag is set
        Assert.True(context.Validate);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the results flag.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_SetsResultsFile()
    {
        // Arrange & Act - Create context with --results flag
        using var context = Context.Create(["--results", "test.trx"]);

        // Assert - Verify results file is set
        Assert.Equal("test.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the legacy result flag (alias for --results).
    /// </summary>
    [Fact]
    public void Context_Create_ResultFlag_SetsResultsFile()
    {
        // Arrange & Act - Create context with --result flag (legacy alias)
        using var context = Context.Create(["--result", "test.trx"]);

        // Assert - Verify results file is set
        Assert.Equal("test.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the log flag.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_OpensLogFile()
    {
        // Arrange
        var logFile = Path.GetTempFileName();
        try
        {
            // Act
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");

                // Assert - Verify exit code is success
                Assert.Equal(0, context.ExitCode);
            }

            // Assert - Verify log file was written
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Test message", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test that the log file is written as UTF-8 without a byte order mark.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_WritesLogWithoutByteOrderMark()
    {
        // Arrange
        var logFile = Path.GetTempFileName();
        try
        {
            // Act
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message é");
            }

            // Assert: the log starts with its text, not EF BB BF, and is still UTF-8
            var bytes = File.ReadAllBytes(logFile);
            Assert.False(bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }),
                "The log file must not start with a UTF-8 byte order mark");
            Assert.Contains("Test message é", File.ReadAllText(logFile));
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with an unknown argument throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_ThrowsArgumentException()
    {
        // Arrange & Act - Create context with unknown argument
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));

        // Assert - Verify exception is thrown with correct message
        Assert.Contains("Unsupported argument", exception.Message);
    }

    /// <summary>
    ///     Test WriteLine writes to console output when not silent.
    /// </summary>
    [Fact]
    public void Context_WriteLine_NotSilent_WritesToConsole()
    {
        // Arrange - Redirect console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act - Create context and write message
            using var context = Context.Create([]);
            context.WriteLine("Test message");

            // Assert - Verify message was written to console
            var output = outWriter.ToString();
            Assert.Contains("Test message", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test WriteLine does not write to console when silent.
    /// </summary>
    [Fact]
    public void Context_WriteLine_Silent_DoesNotWriteToConsole()
    {
        // Arrange - Redirect console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act - Create silent context and write message
            using var context = Context.Create(["--silent"]);
            context.WriteLine("Test message");

            // Assert - Verify message was not written to console
            var output = outWriter.ToString();
            Assert.DoesNotContain("Test message", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that WriteError suppresses stderr when the silent flag is set.
    ///     What is tested: WriteError respects Silent — no stderr output when silent is active
    ///     What the assertions prove: Silent mode suppresses all output; callers detect failure via ExitCode
    /// </summary>
    [Fact]
    public void Context_WriteError_Silent_SuppressesStderr()
    {
        // Arrange - Redirect console error output
        var originalError = Console.Error;
        try
        {
            using var errorWriter = new StringWriter();
            Console.SetError(errorWriter);

            // Act - Create silent context and call WriteError
            using var context = Context.Create(["--silent"]);
            context.WriteError("Error message");

            // Assert - Verify no output was written to stderr in silent mode
            var output = errorWriter.ToString();
            Assert.Empty(output);

            // Assert - Verify errors are still tracked via exit code
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that WriteError sets the exit code to 1.
    ///     What is tested: WriteError marks the context as having errors
    ///     What the assertions prove: ExitCode is 1 after WriteError is called
    /// </summary>
    [Fact]
    public void Context_WriteError_SetsErrorExitCode()
    {
        // Arrange - Create context with silent flag to avoid console output
        using var context = Context.Create(["--silent"]);

        // Act - Call WriteError
        context.WriteError("Error message");

        // Assert - Verify exit code is 1
        Assert.Equal(1, context.ExitCode);
    }

    /// <summary>
    ///     Test that WriteError writes to stderr when not silent.
    ///     What is tested: WriteError writes to Console.Error (stderr) when not silent
    ///     What the assertions prove: Error messages go to stderr, not stdout
    /// </summary>
    [Fact]
    public void Context_WriteError_NotSilent_WritesToConsole()
    {
        // Arrange - Redirect console error output
        var originalError = Console.Error;
        try
        {
            using var errorWriter = new StringWriter();
            Console.SetError(errorWriter);

            // Act - Create context and call WriteError
            using var context = Context.Create([]);
            context.WriteError("Error message");

            // Assert - Verify error message was written to stderr
            var output = errorWriter.ToString();
            Assert.Contains("Error message", output);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that WriteError writes to log file when logging is enabled.
    ///     What is tested: WriteError writes to log file alongside stderr
    ///     What the assertions prove: Error messages are recorded in the log file
    /// </summary>
    [Fact]
    public void Context_WriteError_WritesToLogFile()
    {
        var logFile = Path.GetTempFileName();
        var originalError = Console.Error;
        try
        {
            // Suppress console error output during test
            Console.SetError(TextWriter.Null);

            using (var context = Context.Create(["--log", logFile]))
            {
                // Act - Call WriteError
                context.WriteError("Error message");
            }

            // Assert - Verify error was written to log file
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Error message", logContent);
        }
        finally
        {
            Console.SetError(originalError);
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with --log flag without a value throws ArgumentException.
    ///     What is tested: --log flag requires a filename argument
    ///     What the assertions prove: Missing value for --log raises ArgumentException
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_WithoutValue_ThrowsArgumentException()
    {
        // Arrange & Act - Create context with --log flag but no value
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log"]));

        // Assert - Verify exception is thrown
        Assert.Contains("--log", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --results flag without a value throws ArgumentException.
    ///     What is tested: --results flag requires a filename argument
    ///     What the assertions prove: Missing value for --results raises ArgumentException
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException()
    {
        // Arrange & Act - Create context with --results flag but no value
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--results"]));

        // Assert - Verify exception is thrown
        Assert.Contains("--results", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with the publish flag.
    ///     What is tested: --publish flag parsing sets Publish property to true
    ///     What the assertions prove: The Publish flag is correctly parsed and stored
    /// </summary>
    [Fact]
    public void Context_Create_PublishFlag_SetsPublishTrue()
    {
        // Arrange & Act - Create context with --publish and --report flags
        using var context = Context.Create(["--publish", "--report", "output.md"]);

        // Assert - Verify publish mode is enabled
        // What is proved: --publish flag is correctly recognized and sets Publish property
        Assert.True(context.Publish);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the report parameter.
    ///     What is tested: --report parameter parsing captures the output file path
    ///     What the assertions prove: The report file path is correctly parsed and stored
    /// </summary>
    [Fact]
    public void Context_Create_ReportParameter_SetsReportFile()
    {
        // Arrange & Act - Create context with --publish and --report flags
        using var context = Context.Create(["--publish", "--report", "output.md"]);

        // Assert - Verify report file path is captured
        // What is proved: --report parameter value is correctly captured
        Assert.Equal("output.md", context.ReportFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the report-depth parameter.
    ///     What is tested: --report-depth parameter parsing captures the depth value
    ///     What the assertions prove: The report depth is correctly parsed as an integer
    /// </summary>
    [Fact]
    public void Context_Create_ReportDepthParameter_SetsReportDepth()
    {
        // Arrange & Act - Create context with --publish, --report, and --report-depth flags
        using var context = Context.Create(["--publish", "--report", "output.md", "--report-depth", "3"]);

        // Assert - Verify report depth is captured
        // What is proved: --report-depth parameter value is correctly parsed as an integer
        Assert.Equal(3, context.ReportDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with default report-depth.
    ///     What is tested: Default report-depth value when not specified
    ///     What the assertions prove: The default report depth is 1 (matching the --depth default)
    /// </summary>
    [Fact]
    public void Context_Create_NoReportDepth_DefaultsToDepthOne()
    {
        // Arrange & Act - Create context without --report-depth
        using var context = Context.Create(["--publish", "--report", "output.md"]);

        // Assert - Verify default report depth is 1 (the default --depth value)
        // What is proved: Report depth defaults to the --depth value (1) when not specified
        Assert.Equal(1, context.ReportDepth);
    }

    /// <summary>
    ///     Test that --report-depth 0 throws ArgumentException.
    ///     What is tested: Validation rejects a depth value less than 1
    ///     What the assertions prove: ArgumentException is thrown for report-depth values less than 1
    /// </summary>
    [Fact]
    public void Context_Create_ReportDepthZero_ThrowsArgumentException()
    {
        // Arrange & Act & Assert - Zero is not a valid heading depth
        Assert.Throws<ArgumentException>(() =>
            Context.Create(["--publish", "--report", "output.md", "--report-depth", "0"]));
    }

    /// <summary>
    ///     Test that a negative --report-depth throws ArgumentException.
    ///     What is tested: Validation rejects negative depth values
    ///     What the assertions prove: ArgumentException is thrown for negative report-depth values
    /// </summary>
    [Fact]
    public void Context_Create_ReportDepthNegative_ThrowsArgumentException()
    {
        // Arrange & Act & Assert - Negative values are not valid heading depths
        Assert.Throws<ArgumentException>(() =>
            Context.Create(["--publish", "--report", "output.md", "--report-depth", "-1"]));
    }

    /// <summary>
    ///     Test that --report-depth 7 throws ArgumentException.
    ///     What is tested: Validation rejects a depth value greater than 6
    ///     What the assertions prove: ArgumentException is thrown for report-depth values greater than 6
    /// </summary>
    [Fact]
    public void Context_Create_ReportDepthSeven_ThrowsArgumentException()
    {
        // Arrange & Act & Assert - 7 exceeds the maximum Markdown heading level of 6
        Assert.Throws<ArgumentException>(() =>
            Context.Create(["--publish", "--report", "output.md", "--report-depth", "7"]));
    }

    /// <summary>
    ///     Test creating a context with the depth parameter.
    ///     What is tested: --depth parameter parsing captures the depth value
    ///     What the assertions prove: The depth is correctly parsed as an integer
    /// </summary>
    [Fact]
    public void Context_Create_DepthParameter_SetsDepth()
    {
        // Arrange & Act - Create context with --depth flag
        using var context = Context.Create(["--depth", "3"]);

        // Assert - Verify depth is captured
        // What is proved: --depth parameter value is correctly parsed as an integer
        Assert.Equal(3, context.Depth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with no depth parameter.
    ///     What is tested: Default depth value when not specified
    ///     What the assertions prove: The depth defaults to 1
    /// </summary>
    [Fact]
    public void Context_Create_NoDepth_DefaultsToOne()
    {
        // Arrange & Act - Create context without --depth
        using var context = Context.Create([]);

        // Assert - Verify default depth is 1
        // What is proved: Depth defaults to 1 when not specified
        Assert.Equal(1, context.Depth);
    }

    /// <summary>
    ///     Test that --depth sets the default for --report-depth.
    ///     What is tested: --depth value is used as default for ReportDepth when --report-depth not specified
    ///     What the assertions prove: ReportDepth equals Depth when --report-depth is not given
    /// </summary>
    [Fact]
    public void Context_Create_DepthParameter_SetsDefaultReportDepth()
    {
        // Arrange & Act - Create context with --depth but no --report-depth
        using var context = Context.Create(["--publish", "--report", "output.md", "--depth", "3"]);

        // Assert - Verify report depth defaults to the depth value
        // What is proved: --depth value is used as the default for ReportDepth
        Assert.Equal(3, context.ReportDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that explicit --report-depth overrides --depth.
    ///     What is tested: --report-depth takes precedence over --depth for ReportDepth
    ///     What the assertions prove: ReportDepth equals the explicit --report-depth value, not --depth
    /// </summary>
    [Fact]
    public void Context_Create_ExplicitReportDepthOverridesDepth()
    {
        // Arrange & Act - Create context with both --depth and --report-depth
        using var context = Context.Create(["--publish", "--report", "output.md", "--depth", "2", "--report-depth", "4"]);

        // Assert - Verify explicit --report-depth takes precedence over --depth
        // What is proved: --report-depth value (4) overrides --depth value (2) for ReportDepth
        Assert.Equal(4, context.ReportDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that --depth 0 throws ArgumentException.
    ///     What is tested: Validation rejects a depth value less than 1
    ///     What the assertions prove: ArgumentException is thrown for depth values less than 1
    /// </summary>
    [Fact]
    public void Context_Create_DepthZero_ThrowsArgumentException()
    {
        // Arrange & Act & Assert - Zero is not a valid heading depth
        Assert.Throws<ArgumentException>(() =>
            Context.Create(["--depth", "0"]));
    }

    /// <summary>
    ///     Test that a negative --depth throws ArgumentException.
    ///     What is tested: Validation rejects negative depth values
    ///     What the assertions prove: ArgumentException is thrown for negative depth values
    /// </summary>
    [Fact]
    public void Context_Create_DepthNegative_ThrowsArgumentException()
    {
        // Arrange & Act & Assert - Negative values are not valid heading depths
        Assert.Throws<ArgumentException>(() =>
            Context.Create(["--depth", "-1"]));
    }

    /// <summary>
    ///     Test that --depth 7 throws ArgumentException.
    ///     What is tested: Validation rejects a depth value greater than 6
    ///     What the assertions prove: ArgumentException is thrown for depth values greater than 6
    /// </summary>
    [Fact]
    public void Context_Create_DepthSeven_ThrowsArgumentException()
    {
        // Arrange & Act & Assert - 7 exceeds the maximum Markdown heading level of 6
        Assert.Throws<ArgumentException>(() =>
            Context.Create(["--depth", "7"]));
    }

    /// <summary>
    ///     Test creating a context with glob patterns after -- separator.
    ///     What is tested: Glob patterns after -- are captured in GlobPatterns array
    ///     What the assertions prove: Multiple glob patterns are correctly parsed and stored
    /// </summary>
    [Fact]
    public void Context_Create_GlobPatternsAfterSeparator_CapturesPatterns()
    {
        // Arrange & Act - Create context with glob patterns after --
        using var context = Context.Create([
            "--publish",
            "--report", "output.md",
            "--",
            "versionmark-*.json",
            "results/*.json"
        ]);

        // Assert - Verify glob patterns are captured
        // What is proved: Arguments after -- are correctly captured in GlobPatterns array
        Assert.Equal(2, context.GlobPatterns.Length);
        Assert.Equal("versionmark-*.json", context.GlobPatterns[0]);
        Assert.Equal("results/*.json", context.GlobPatterns[1]);
    }

    /// <summary>
    ///     Test that publish flag is set without --report parameter (validation happens in Program.Run).
    ///     What is tested: --publish flag can be parsed without --report in Context.Create
    ///     What the assertions prove: Context parsing accepts --publish without --report (error checked later)
    /// </summary>
    [Fact]
    public void Context_Create_PublishWithoutReport_ParsesSuccessfully()
    {
        // Arrange & Act - Create context with --publish but no --report
        using var context = Context.Create(["--publish"]);

        // Assert - Verify publish mode is enabled (validation happens in Program.Run)
        // What is proved: --publish flag is parsed successfully without --report
        Assert.True(context.Publish);
        Assert.Null(context.ReportFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that glob patterns is empty when not specified (default applied in Program.RunPublish).
    ///     What is tested: GlobPatterns array when none provided after --
    ///     What the assertions prove: GlobPatterns is empty array when not specified
    /// </summary>
    [Fact]
    public void Context_Create_NoGlobPatterns_EmptyArray()
    {
        // Arrange & Act - Create context without glob patterns
        using var context = Context.Create(["--publish", "--report", "output.md"]);

        // Assert - Verify glob patterns array is empty (default applied in Program.RunPublish)
        // What is proved: When no glob patterns specified, GlobPatterns is an empty array
        Assert.Empty(context.GlobPatterns);
    }

    /// <summary>
    ///     Test creating a context with the lint flag.
    /// </summary>
    [Fact]
    public void Context_Create_LintFlag_SetsLintTrue()
    {
        // Arrange & Act - Create context with --lint flag
        using var context = Context.Create(["--lint"]);

        // Assert - Verify lint flag is set
        Assert.True(context.Lint);
        Assert.Null(context.LintFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the lint flag and a config file argument.
    /// </summary>
    [Fact]
    public void Context_Create_LintFlag_WithFile_SetsLintFile()
    {
        // Arrange & Act - Create context with --lint and a file argument
        using var context = Context.Create(["--lint", "custom.yaml"]);

        // Assert - Verify lint flag and file are set
        Assert.True(context.Lint);
        Assert.Equal("custom.yaml", context.LintFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that lint flag without a file does not consume the next flag argument.
    /// </summary>
    [Fact]
    public void Context_Create_LintFlag_FollowedByFlag_DoesNotConsumeFlagAsFile()
    {
        // Arrange & Act - Create context with --lint followed by another flag
        using var context = Context.Create(["--lint", "--silent"]);

        // Assert - Verify lint flag is set and silent is also set, LintFile is null
        Assert.True(context.Lint);
        Assert.Null(context.LintFile);
        Assert.True(context.Silent);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the capture flag.
    /// </summary>
    [Fact]
    public void Context_Create_CaptureFlag_SetsCaptureTrue()
    {
        // Arrange & Act - Create context with --capture flag
        using var context = Context.Create(["--capture"]);

        // Assert - Verify capture flag is set
        Assert.True(context.Capture);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the job-id parameter.
    /// </summary>
    [Fact]
    public void Context_Create_JobIdFlag_SetsJobId()
    {
        // Arrange & Act - Create context with --capture and --job-id parameter
        using var context = Context.Create(["--capture", "--job-id", "test-job"]);

        // Assert - Verify job ID is set
        Assert.Equal("test-job", context.JobId);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the output parameter.
    /// </summary>
    [Fact]
    public void Context_Create_OutputFlag_SetsOutputFile()
    {
        // Arrange & Act - Create context with --capture and --output parameter
        using var context = Context.Create(["--capture", "--output", "output.json"]);

        // Assert - Verify output file is set
        Assert.Equal("output.json", context.OutputFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with --depth flag without a value throws ArgumentException.
    ///     What is tested: --depth flag requires a value argument
    ///     What the assertions prove: Missing value for --depth raises ArgumentException
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException()
    {
        // Arrange & Act - Create context with --depth flag but no value
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth"]));

        // Assert - Verify exception is thrown with relevant message
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test that using the -- separator outside capture or publish mode throws ArgumentException.
    ///     What is tested: -- separator is only valid in capture or publish mode
    ///     What the assertions prove: ArgumentException is thrown when -- is used outside those modes
    /// </summary>
    [Fact]
    public void Context_Create_SeparatorOutsideMode_ThrowsArgumentException()
    {
        // Arrange & Act - Use -- separator without --capture or --publish
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--", "tool1"]));

        // Assert - Verify exception mentions the constraint
        Assert.Contains("capture or publish", exception.Message);
    }

    /// <summary>
    ///     Test that argument errors carry no parameter name, so the printed message does not end in
    ///     "(Parameter 'args')".
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_MessageHasNoParameterName()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));

        // Assert
        Assert.Equal("Unsupported argument '--unknown'", exception.Message);
        Assert.Null(exception.ParamName);
    }

    /// <summary>
    ///     Test that an option of the tool is not taken as the value of another option.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: --silent is an option of the tool, not a log file name
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log", "--silent"]));

        // Assert: reported as a missing value, and no file named --silent was created
        Assert.Equal("--log requires a filename argument", exception.Message);
        Assert.False(File.Exists("--silent"));
    }

    /// <summary>
    ///     Test that an option of the tool is not taken as the value of an integer option.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "--validate"]));

        // Assert
        Assert.Equal("--depth requires a depth value", exception.Message);
    }

    /// <summary>
    ///     Test that a value starting with '-' that is not an option of the tool is still accepted.
    /// </summary>
    [Fact]
    public void Context_Create_JobIdFlag_DashValue_SetsJobId()
    {
        // Act
        using var context = Context.Create(["--capture", "--job-id", "-build-1"]);

        // Assert
        Assert.Equal("-build-1", context.JobId);
    }

    /// <summary>
    ///     Test that the log file is written into a folder that did not exist.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_MissingFolder_CreatesFolder()
    {
        // Arrange: a log file path in a folder that does not exist yet
        var root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        var logFile = Path.Combine(root, "logs", "versionmark.log");
        try
        {
            // Act
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
            }

            // Assert
            Assert.Contains("Test message", File.ReadAllText(logFile));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    /// <summary>
    ///     Test that a log folder that cannot be created is reported as an error.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FolderIsFile_ThrowsInvalidOperationException()
    {
        // Arrange: the folder of the log file is an existing file
        var blocker = Path.GetTempFileName();
        try
        {
            var logFile = Path.Combine(blocker, "versionmark.log");

            // Act & Assert
            var exception = Assert.Throws<InvalidOperationException>(() => Context.Create(["--log", logFile]));
            Assert.StartsWith("Failed to open log file", exception.Message);
        }
        finally
        {
            File.Delete(blocker);
        }
    }
}
