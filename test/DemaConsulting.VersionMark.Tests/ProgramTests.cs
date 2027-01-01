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

using System.Text.RegularExpressions;
using DemaConsulting.VersionMark.Capture;
using DemaConsulting.VersionMark.Cli;
using DemaConsulting.VersionMark.Utilities;

namespace DemaConsulting.VersionMark.Tests;

/// <summary>
///     Unit tests for the Program class.
/// </summary>
[Collection("Sequential")]
public class ProgramTests
{
    /// <summary>
    ///     Test that Run with version flag displays version only.
    /// </summary>
    [Fact]
    public void Program_Run_WithVersionFlag_DisplaysVersionOnly()
    {
        // Arrange - Redirect console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act - Run with version flag
            using var context = Context.Create(["--version"]);
            Program.Run(context);

            // Assert - Verify version-only output
            var output = outWriter.ToString();
            Assert.False(string.IsNullOrWhiteSpace(output), "Version string should be printed");
            Assert.DoesNotContain("Copyright", output);
            Assert.DoesNotContain("VersionMark version", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with help flag displays usage information.
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_DisplaysUsageInformation()
    {
        // Arrange - Redirect console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act - Run with help flag
            using var context = Context.Create(["--help"]);
            Program.Run(context);

            // Assert - Verify usage information output
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Contains("--version", output);
            Assert.Contains("--help", output);
            Assert.Contains($"{HelpCommand.ToolName} help [topic]", output);
            Assert.EndsWith(HelpCommand.Default.Footer, output.TrimEnd());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main answers the help verb from the help cards before the options are parsed.
    /// </summary>
    [Fact]
    public void Program_Main_HelpVerb_PrintsHelpIndex()
    {
        // Arrange: capture console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act: invoke Main with the help verb, which is not an option
            var result = Program.Main(["help"]);

            // Assert: the topic index is printed without the banner, and the exit code is success
            var output = outWriter.ToString();
            Assert.Equal(0, result);
            var header = $"Help topics ({HelpCommand.ToolName} help <topic>):";
            var start = output.IndexOf(header, StringComparison.Ordinal);
            Assert.True(start >= 0, "The topic index header is missing");

            // The index section runs from the header to the next blank line; card text and links
            // elsewhere in the output also contain the ids, so only this section is searched
            var index = Regex.Split(output[start..], @"\r?\n[ \t]*\r?\n")[0];
            foreach (var topic in HelpCommand.RootCardIds)
            {
                Assert.True(
                    Regex.IsMatch(index, $"(?m)^[ \\t]*{Regex.Escape(topic)}[ \\t]{{2,}}\\S"),
                    $"No 'id  description' row for topic '{topic}'");
            }

            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with validate flag runs validation.
    /// </summary>
    [Fact]
    public void Program_Run_WithValidateFlag_RunsValidation()
    {
        // Arrange - Redirect console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act - Run with validate flag
            using var context = Context.Create(["--validate"]);
            Program.Run(context);

            // Assert - Verify validation output
            var output = outWriter.ToString();
            Assert.Contains("Total Tests:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with no arguments displays default behavior.
    /// </summary>
    [Fact]
    public void Program_Run_NoArguments_DisplaysDefaultBehavior()
    {
        // Arrange - Redirect console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act - Run with no arguments
            using var context = Context.Create([]);
            Program.Run(context);

            // Assert - Verify default output
            var output = outWriter.ToString();
            Assert.Contains("VersionMark version", output);
            Assert.Contains("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that version property returns non-empty version string.
    /// </summary>
    [Fact]
    public void Program_Version_ReturnsNonEmptyString()
    {
        // Arrange & Act - Get version property
        var version = Program.Version;

        // Assert - Verify version is non-empty
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    /// <summary>
    ///     Test that Run with capture command captures tool versions.
    /// </summary>
    [Fact]
    public void Program_Run_WithCaptureCommand_CapturesToolVersions()
    {
        // Arrange - Set up unique temp directory with config file and redirect console output
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var tempConfigFile = PathHelpers.SafePathCombine(tempDir, ".versionmark.yaml");
        var outputFile = PathHelpers.SafePathCombine(tempDir, "output.json");

        try
        {
            // Create unique temp directory for this test
            Directory.CreateDirectory(tempDir);

            // Create a temporary config file in temp directory
            File.WriteAllText(tempConfigFile, @"
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'
");

            // Change to temp directory so it finds the config
            Directory.SetCurrentDirectory(tempDir);

            var originalOut = Console.Out;
            try
            {
                using var outWriter = new StringWriter();
                Console.SetOut(outWriter);
                using var context = Context.Create([
                    "--capture",
                    "--job-id", "test-job",
                    "--output", outputFile,
                    "--", "dotnet"
                ]);

                // Act - Execute the capture command via Program.Run
                Program.Run(context);

                // Assert - Verify the command output, exit code, and captured data
                var output = outWriter.ToString();
                Assert.Contains("Capturing tool versions", output);
                Assert.Contains("test-job", output);
                Assert.Contains("dotnet", output);
                Assert.Equal(0, context.ExitCode);

                // Verify output file was created
                Assert.True(File.Exists(outputFile), "Output file was not created");

                // Verify output file contains expected data
                var versionInfo = VersionInfo.LoadFromFile(outputFile);
                Assert.Equal("test-job", versionInfo.JobId);
                Assert.True(versionInfo.Versions.ContainsKey("dotnet"));
            }
            finally
            {
                Console.SetOut(originalOut);
            }
        }
        finally
        {
            // Restore original directory
            Directory.SetCurrentDirectory(currentDir);

            // Clean up temp directory and all its contents
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with capture command and no tool filter captures all configured tools.
    /// </summary>
    [Fact]
    public void Program_Run_WithCaptureCommandNoToolFilter_CapturesAllConfiguredTools()
    {
        // Arrange - Set up unique temp directory with a two-tool config; do NOT specify tool names
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var tempConfigFile = PathHelpers.SafePathCombine(tempDir, ".versionmark.yaml");
        var outputFile = PathHelpers.SafePathCombine(tempDir, "output.json");

        try
        {
            Directory.CreateDirectory(tempDir);

            File.WriteAllText(tempConfigFile, @"
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'
  git:
    command: git --version
    regex: 'git version (?<version>\d+\.\d+\.\d+)'
");

            Directory.SetCurrentDirectory(tempDir);

            var originalOut = Console.Out;
            try
            {
                using var outWriter = new StringWriter();
                Console.SetOut(outWriter);

                // No tool names after -- : should capture all tools from configuration
                using var context = Context.Create([
                    "--capture",
                    "--job-id", "test-job",
                    "--output", outputFile
                ]);

                // Act - Execute the capture command without specifying tool names
                Program.Run(context);

                // Assert - All tools defined in configuration must be captured
                Assert.Equal(0, context.ExitCode);
                Assert.True(File.Exists(outputFile), "Output file was not created");

                var versionInfo = VersionInfo.LoadFromFile(outputFile);
                Assert.Equal("test-job", versionInfo.JobId);
                Assert.True(versionInfo.Versions.ContainsKey("dotnet"), "Expected 'dotnet' to be captured");
                Assert.True(versionInfo.Versions.ContainsKey("git"), "Expected 'git' to be captured");
            }
            finally
            {
                Console.SetOut(originalOut);
            }
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDir);

            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with capture command without job ID fails.
    /// </summary>
    [Fact]
    public void Program_Run_WithCaptureCommandWithoutJobId_ReturnsError()
    {
        // Arrange - Set up context with capture flag but no job-id
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            using var context = Context.Create(["--capture"]);

            // Act - Run the program with incomplete capture arguments
            Program.Run(context);

            // Assert - Verify error message on stderr and non-zero exit code
            var errorOutput = errWriter.ToString();
            Assert.Contains("--job-id is required", errorOutput);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Run with capture command with missing config file fails.
    /// </summary>
    [Fact]
    public void Program_Run_WithCaptureCommandWithMissingConfig_ReturnsError()
    {
        // Arrange - Create an isolated temp directory with no .versionmark.yaml present
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);

            var originalOut = Console.Out;
            var originalError = Console.Error;
            try
            {
                using var outWriter = new StringWriter();
                using var errWriter = new StringWriter();
                Console.SetOut(outWriter);
                Console.SetError(errWriter);
                using var context = Context.Create([
                    "--capture",
                    "--job-id", "test-job"
                ]);

                // Act - Run capture command without available config file
                Program.Run(context);

                // Assert - Verify error is reported on stderr and exit code indicates failure
                var errorOutput = errWriter.ToString();
                Assert.Contains("error:", errorOutput);
                Assert.Equal(1, context.ExitCode);
            }
            finally
            {
                Console.SetOut(originalOut);
                Console.SetError(originalError);
            }
        }
        finally
        {
            // Restore original directory and clean up temp directory
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with publish command requires --report parameter.
    ///     What is tested: PUB-004 - --report parameter is required in publish mode
    ///     What the assertions prove: Program exits with error when --report is missing
    /// </summary>
    [Fact]
    public void Program_Run_WithPublishCommandWithoutReport_ReturnsError()
    {
        // Arrange - Set up context without --report parameter
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            using var context = Context.Create(["--publish"]);

            // Act - Run publish command without --report parameter
            Program.Run(context);

            // Assert - Verify error message on stderr and non-zero exit code
            // What is proved: --publish without --report results in an error
            var errorOutput = errWriter.ToString();
            Assert.Contains("Error: --report is required for publish mode", errorOutput);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Run with publish command handles no matching files error.
    ///     What is tested: PUB-007 - Error reported when no JSON files match glob patterns
    ///     What the assertions prove: Program exits with error when no files are found
    /// </summary>
    [Fact]
    public void Program_Run_WithPublishCommandNoMatchingFiles_ReturnsError()
    {
        // Arrange - Set up unique temp directory with no JSON files
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var reportFile = PathHelpers.SafePathCombine(tempDir, "report.md");

        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);

            var originalOut = Console.Out;
            var originalError = Console.Error;
            try
            {
                using var outWriter = new StringWriter();
                using var errWriter = new StringWriter();
                Console.SetOut(outWriter);
                Console.SetError(errWriter);
                using var context = Context.Create([
                    "--publish",
                    "--report", reportFile,
                    "--", "nonexistent-*.json"
                ]);

                // Act - Run publish command with pattern that matches no files
                Program.Run(context);

                // Assert - Verify error message on stderr and non-zero exit code
                // What is proved: No matching files results in an error
                var errorOutput = errWriter.ToString();
                Assert.Contains("Error: No JSON files found matching patterns:", errorOutput);
                Assert.Equal(1, context.ExitCode);
            }
            finally
            {
                Console.SetOut(originalOut);
                Console.SetError(originalError);
            }
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with publish command handles invalid JSON files.
    ///     What is tested: PUB-008 - Error reported when JSON files cannot be parsed
    ///     What the assertions prove: Program exits with error when JSON is malformed
    /// </summary>
    [Fact]
    public void Program_Run_WithPublishCommandInvalidJson_ReturnsError()
    {
        // Arrange - Set up unique temp directory with invalid JSON file
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var invalidJsonFile = PathHelpers.SafePathCombine(tempDir, "versionmark-invalid.json");
        var reportFile = PathHelpers.SafePathCombine(tempDir, "report.md");

        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);

            // Create invalid JSON file
            File.WriteAllText(invalidJsonFile, "{ this is not valid JSON }");

            var originalOut = Console.Out;
            var originalError = Console.Error;
            try
            {
                using var outWriter = new StringWriter();
                using var errWriter = new StringWriter();
                Console.SetOut(outWriter);
                Console.SetError(errWriter);
                using var context = Context.Create([
                    "--publish",
                    "--report", reportFile
                ]);

                // Act - Run publish command with invalid JSON file
                Program.Run(context);

                // Assert - Verify error message on stderr and non-zero exit code
                // What is proved: Invalid JSON results in an error
                var errorOutput = errWriter.ToString();
                Assert.Contains("Error: Failed to parse JSON file", errorOutput);
                Assert.Equal(1, context.ExitCode);
            }
            finally
            {
                Console.SetOut(originalOut);
                Console.SetError(originalError);
            }
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with publish command generates markdown report.
    ///     What is tested: PUB-001, PUB-002, PUB-005, PUB-006, FMT-001 - Publish mode generates report
    ///     What the assertions prove: Valid JSON files are processed and markdown report is created
    /// </summary>
    [Fact]
    public void Program_Run_WithPublishCommand_GeneratesMarkdownReport()
    {
        // Arrange - Set up unique temp directory with multiple JSON files
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var json1File = PathHelpers.SafePathCombine(tempDir, "versionmark-job1.json");
        var json2File = PathHelpers.SafePathCombine(tempDir, "versionmark-job2.json");
        var reportFile = PathHelpers.SafePathCombine(tempDir, "report.md");

        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);

            // Create test JSON files
            var versionInfo1 = new VersionInfo(
                "job-1",
                new Dictionary<string, string>
                {
                    ["dotnet"] = "8.0.0",
                    ["node"] = "18.0.0"
                });
            var versionInfo2 = new VersionInfo(
                "job-2",
                new Dictionary<string, string>
                {
                    ["dotnet"] = "8.0.0",
                    ["node"] = "20.0.0"
                });

            versionInfo1.SaveToFile(json1File);
            versionInfo2.SaveToFile(json2File);

            var originalOut = Console.Out;
            try
            {
                using var outWriter = new StringWriter();
                Console.SetOut(outWriter);
                using var context = Context.Create([
                    "--publish",
                    "--report", reportFile
                ]);

                // Act - Run publish command
                Program.Run(context);

                // Assert - Verify report was created successfully
                // What is proved: Publish mode generates a markdown report from JSON files
                Assert.Equal(0, context.ExitCode);
                Assert.True(File.Exists(reportFile), "Report file was not created");

                var reportContent = File.ReadAllText(reportFile);
                Assert.Contains("# Tool Versions", reportContent);
                Assert.Contains("dotnet", reportContent);
                Assert.Contains("node", reportContent);
                Assert.Contains("8.0.0", reportContent);
            }
            finally
            {
                Console.SetOut(originalOut);
            }
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that publish reads a capture that starts with a byte order mark (written by VersionMark 2.1.1)
    ///     and writes the Markdown report as UTF-8 without a byte order mark.
    /// </summary>
    [Fact]
    public void Program_Run_WithPublishCommandBomCapture_ReadsCaptureAndWritesReportWithoutBom()
    {
        // Arrange - Set up a temp directory with a BOM-prefixed capture
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var jsonFile = PathHelpers.SafePathCombine(tempDir, "versionmark-old.json");
        var reportFile = PathHelpers.SafePathCombine(tempDir, "report.md");

        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);
            File.WriteAllText(
                jsonFile,
                "{\"JobId\":\"job-old\",\"Versions\":{\"dotnet\":\"8.0.0\"}}",
                System.Text.Encoding.UTF8);

            var originalOut = Console.Out;
            try
            {
                using var outWriter = new StringWriter();
                Console.SetOut(outWriter);
                using var context = Context.Create(["--publish", "--report", reportFile]);

                // Act - Run publish command
                Program.Run(context);

                // Assert - The old capture is read and the report has no byte order mark
                Assert.Equal(0, context.ExitCode);
                var bytes = File.ReadAllBytes(reportFile);
                Assert.False(bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }),
                    "The Markdown report must not start with a UTF-8 byte order mark");
                Assert.Contains("dotnet", File.ReadAllText(reportFile));
                Assert.Contains("8.0.0", File.ReadAllText(reportFile));
            }
            finally
            {
                Console.SetOut(originalOut);
            }
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with publish command respects report-depth parameter.
    ///     What is tested: PUB-003, FMT-005 - Report depth controls markdown heading levels
    ///     What the assertions prove: Custom report depth is applied to generated markdown
    /// </summary>
    [Fact]
    public void Program_Run_WithPublishCommandCustomDepth_AdjustsHeadingLevels()
    {
        // Arrange - Set up unique temp directory with JSON file
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var jsonFile = PathHelpers.SafePathCombine(tempDir, "versionmark-job1.json");
        var reportFile = PathHelpers.SafePathCombine(tempDir, "report.md");

        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);

            // Create test JSON file
            var versionInfo = new VersionInfo(
                "job-1",
                new Dictionary<string, string> { ["dotnet"] = "8.0.0" });
            versionInfo.SaveToFile(jsonFile);

            var originalOut = Console.Out;
            try
            {
                using var outWriter = new StringWriter();
                Console.SetOut(outWriter);
                using var context = Context.Create([
                    "--publish",
                    "--report", reportFile,
                    "--report-depth", "3"
                ]);

                // Act - Run publish command with custom depth
                Program.Run(context);

                // Assert - Verify report uses custom heading depth
                // What is proved: --report-depth parameter controls markdown heading level
                Assert.Equal(0, context.ExitCode);
                Assert.True(File.Exists(reportFile), "Report file was not created");

                var reportContent = File.ReadAllText(reportFile);
                Assert.Contains("### Tool Versions", reportContent);
            }
            finally
            {
                Console.SetOut(originalOut);
            }
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with lint flag passes for a valid config file.
    /// </summary>
    [Fact]
    public void Program_Run_WithLintFlag_ValidConfig_ReturnsSuccess()
    {
        // Arrange - Set up temp directory with a valid config file
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var configFile = PathHelpers.SafePathCombine(tempDir, ".versionmark.yaml");

        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            Directory.CreateDirectory(tempDir);
            File.WriteAllText(configFile, @"---
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'
");

            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            using var context = Context.Create(["--lint", configFile]);

            // Act - Run lint on valid config
            Program.Run(context);

            // Assert - Verify success with no output (lint mode is silent when no issues)
            Assert.Equal(0, context.ExitCode);
            var output = outWriter.ToString();
            Assert.True(string.IsNullOrEmpty(output), "Lint mode should produce no output when there are no issues");
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with lint flag fails for an invalid config file.
    /// </summary>
    [Fact]
    public void Program_Run_WithLintFlag_InvalidConfig_ReturnsError()
    {
        // Arrange - Set up temp directory with an invalid config file
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var configFile = PathHelpers.SafePathCombine(tempDir, ".versionmark.yaml");

        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            Directory.CreateDirectory(tempDir);

            // Missing required 'regex' field
            File.WriteAllText(configFile, @"---
tools:
  dotnet:
    command: dotnet --version
");

            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            using var context = Context.Create(["--lint", configFile]);

            // Act - Run lint on invalid config
            Program.Run(context);

            // Assert - Verify error is reported
            Assert.Equal(1, context.ExitCode);
            var errorOutput = errWriter.ToString();
            Assert.Contains("error", errorOutput);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with lint flag without file uses default .versionmark.yaml.
    /// </summary>
    [Fact]
    public void Program_Run_WithLintFlag_NoFile_UsesDefaultConfigFile()
    {
        // Arrange - Set up temp directory with a default config file
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var configFile = PathHelpers.SafePathCombine(tempDir, ".versionmark.yaml");

        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            Directory.CreateDirectory(tempDir);
            File.WriteAllText(configFile, @"---
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'
");
            Directory.SetCurrentDirectory(tempDir);

            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            using var context = Context.Create(["--lint"]);

            // Act - Run lint without specifying a config file
            Program.Run(context);

            // Assert - Verify it found and linted the default file (exit code 0 means success)
            Assert.Equal(0, context.ExitCode);
            Assert.True(string.IsNullOrEmpty(outWriter.ToString()),
                "Lint mode should produce no output when there are no issues");
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with lint flag suppresses the application banner.
    /// </summary>
    [Fact]
    public void Program_Run_WithLintFlag_ValidConfig_SuppressesBanner()
    {
        // Arrange - Set up temp directory with a valid config file
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var configFile = PathHelpers.SafePathCombine(tempDir, ".versionmark.yaml");

        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            Directory.CreateDirectory(tempDir);
            File.WriteAllText(configFile, @"---
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'
");

            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            using var context = Context.Create(["--lint", configFile]);

            // Act - Run lint on valid config
            Program.Run(context);

            // Assert - Verify the banner is not present in the output
            Assert.Equal(0, context.ExitCode);
            var output = outWriter.ToString();
            Assert.DoesNotContain("VersionMark version", output);
            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Run with lint flag outputs lint information in help.
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_IncludesLintInformation()
    {
        // Arrange - Redirect console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act - Run with help flag
            using var context = Context.Create(["--help"]);
            Program.Run(context);

            // Assert - Verify lint is documented in help output
            var output = outWriter.ToString();
            Assert.Contains("--lint", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that file, data, argument, and operation failures are classified as expected errors.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_UserFacingFailures_ReturnsTrue()
    {
        // Assert: each failure that comes from what the user supplied is an expected error
        Assert.True(Program.IsExpectedError(new ArgumentException("bad argument")));
        Assert.True(Program.IsExpectedError(new InvalidOperationException("bad operation")));
        Assert.True(Program.IsExpectedError(new IOException("disk")));
        Assert.True(Program.IsExpectedError(new DirectoryNotFoundException("folder")));
        Assert.True(Program.IsExpectedError(new UnauthorizedAccessException("denied")));
        Assert.True(Program.IsExpectedError(new FormatException("format")));
        Assert.True(Program.IsExpectedError(new InvalidDataException("data")));
        Assert.True(Program.IsExpectedError(new System.Text.Json.JsonException("json")));
    }

    /// <summary>
    ///     Test that other exceptions are not classified as expected errors.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_OtherException_ReturnsFalse()
    {
        // Assert: a programming error still reaches the unexpected-error path
        Assert.False(Program.IsExpectedError(new NullReferenceException("bug")));
    }

    /// <summary>
    ///     Test that Main reports a log folder that cannot be created as an error with exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_LogFolderIsFile_PrintsErrorAndReturnsOne()
    {
        // Arrange: the folder of the log file is an existing file; capture stderr
        var blocker = Path.GetTempFileName();
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act
            var result = Program.Main(["--log", Path.Combine(blocker, "versionmark.log"), "--version"]);

            // Assert
            Assert.Equal(1, result);
            Assert.StartsWith("Error: Failed to open log file", errWriter.ToString());
        }
        finally
        {
            Console.SetError(originalError);
            File.Delete(blocker);
        }
    }

    /// <summary>
    ///     Test that publish writes the report into a folder that did not exist.
    /// </summary>
    [Fact]
    public void Program_Run_WithPublishCommand_MissingReportFolder_CreatesFolder()
    {
        // Arrange: a JSON file in a temp folder and a report path in a missing subfolder
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var reportFile = PathHelpers.SafePathCombine(tempDir, Path.Combine("reports", "versions.md"));
        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);
            new VersionInfo("job-1", new Dictionary<string, string> { ["dotnet"] = "8.0.0" })
                .SaveToFile(PathHelpers.SafePathCombine(tempDir, "versionmark-job1.json"));

            var originalOut = Console.Out;
            try
            {
                using var outWriter = new StringWriter();
                Console.SetOut(outWriter);
                using var context = Context.Create(["--publish", "--report", reportFile]);

                // Act
                Program.Run(context);

                // Assert
                Assert.Equal(0, context.ExitCode);
                Assert.Contains("dotnet", File.ReadAllText(reportFile));
            }
            finally
            {
                Console.SetOut(originalOut);
            }
        }
        finally
        {
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that Main reports a report folder that cannot be created as an error with exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_PublishReportFolderIsFile_PrintsErrorAndReturnsOne()
    {
        // Arrange: a JSON file to publish, and a report path whose folder is an existing file
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var blocker = PathHelpers.SafePathCombine(tempDir, "blocker");
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);
            File.WriteAllText(blocker, "not a folder");
            new VersionInfo("job-1", new Dictionary<string, string> { ["dotnet"] = "8.0.0" })
                .SaveToFile(PathHelpers.SafePathCombine(tempDir, "versionmark-job1.json"));
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            // Act
            var result = Program.Main(["--publish", "--report", Path.Combine(blocker, "versions.md")]);

            // Assert: a plain error and exit code 1 instead of a crash
            Assert.Equal(1, result);
            Assert.StartsWith("Error: ", errWriter.ToString());
            Assert.DoesNotContain("Unexpected error", errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that publish reports a report folder that cannot be created through the context, so
    ///     --silent hides it from the console, --log records it, and the exit code is 1.
    /// </summary>
    [Fact]
    public void Program_Run_WithPublishCommand_ReportFolderIsFile_ReportsErrorThroughContext()
    {
        // Arrange: a JSON file to publish, a report path whose folder is an existing file, and a log file
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var blocker = PathHelpers.SafePathCombine(tempDir, "blocker");
        var logFile = PathHelpers.SafePathCombine(tempDir, "publish.log");
        var originalError = Console.Error;
        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);
            File.WriteAllText(blocker, "not a folder");
            new VersionInfo("job-1", new Dictionary<string, string> { ["dotnet"] = "8.0.0" })
                .SaveToFile(PathHelpers.SafePathCombine(tempDir, "versionmark-job1.json"));
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act
            int exitCode;
            using (var context = Context.Create(
                ["--silent", "--log", logFile, "--publish", "--report", Path.Combine(blocker, "versions.md")]))
            {
                Program.Run(context);
                exitCode = context.ExitCode;
            }

            // Assert: exit code 1, nothing on the console, and the error recorded in the log file
            Assert.Equal(1, exitCode);
            Assert.Equal(string.Empty, errWriter.ToString());
            Assert.Contains("Error: ", File.ReadAllText(logFile));
        }
        finally
        {
            Console.SetError(originalError);
            Directory.SetCurrentDirectory(currentDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
}
