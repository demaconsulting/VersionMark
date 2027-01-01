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
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Testing;
using DemaConsulting.VersionMark.Capture;
using DemaConsulting.VersionMark.Cli;
using DemaConsulting.VersionMark.Utilities;

namespace DemaConsulting.VersionMark.Tests;

/// <summary>
///     Integration tests that run the VersionMark application through dotnet.
/// </summary>
[Collection("Sequential")]
public class IntegrationTests
{
    private readonly string _dllPath;
    private readonly string _testDataPath;

    /// <summary>
    ///     Initializes a new instance of IntegrationTests by locating the VersionMark DLL and the test data.
    /// </summary>
    public IntegrationTests()
    {
        // The DLL should be in the same directory as the test assembly
        // because the test project references the main project
        var baseDir = AppContext.BaseDirectory;
        _dllPath = PathHelpers.SafePathCombine(baseDir, "DemaConsulting.VersionMark.dll");
        _testDataPath = PathHelpers.SafePathCombine(baseDir, "TestData");

        Assert.True(File.Exists(_dllPath), $"Could not find VersionMark DLL at {_dllPath}");
    }

    /// <summary>
    ///     Test that version flag outputs version information.
    /// </summary>
    [Fact]
    public void IntegrationTest_VersionFlag_OutputsVersion()
    {
        // Arrange & Act - Run the application with --version flag
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--version");

        // Assert - Verify success and version output
        Assert.Equal(0, exitCode);

        // Verify version is output
        Assert.False(string.IsNullOrWhiteSpace(output));
        Assert.DoesNotContain("Error", output);
        Assert.DoesNotContain("Copyright", output);
    }

    /// <summary>
    ///     Test that help flag outputs usage information.
    /// </summary>
    [Fact]
    public void IntegrationTest_HelpFlag_OutputsUsageInformation()
    {
        // Arrange & Act - Run the application with --help flag
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--help");

        // Assert - Verify success and usage information output
        Assert.Equal(0, exitCode);

        // Verify usage information is output
        Assert.Contains("Usage:", output);
        Assert.Contains("Options:", output);
        Assert.Contains("--version", output);
    }

    /// <summary>
    ///     Test that validate flag runs self-validation.
    /// </summary>
    [Fact]
    public void IntegrationTest_ValidateFlag_RunsValidation()
    {
        // Arrange & Act - Run the application with --validate flag
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--validate");

        // Assert - Verify success and validation output
        Assert.Equal(0, exitCode);

        // Verify validation output
        Assert.Contains("Total Tests:", output);
        Assert.Contains("Passed:", output);
    }

    /// <summary>
    ///     Test that validate with results flag generates TRX file.
    /// </summary>
    [Fact]
    public void IntegrationTest_ValidateWithResults_GeneratesTrxFile()
    {
        // Arrange - Create temp file path for results
        var resultsFile = Path.GetTempFileName();
        resultsFile = Path.ChangeExtension(resultsFile, ".trx");

        try
        {
            // Act - Run the application with --validate and --results flags
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--validate",
                "--results",
                resultsFile);

            // Assert - Verify success and TRX file creation
            Assert.Equal(0, exitCode);

            // Verify TRX file was created
            Assert.True(File.Exists(resultsFile), "Results file was not created");

            // Verify TRX file contains expected content
            var trxContent = File.ReadAllText(resultsFile);
            Assert.Contains("<TestRun", trxContent);
            Assert.Contains("</TestRun>", trxContent);
        }
        finally
        {
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that validate with results flag generates JUnit XML file.
    /// </summary>
    [Fact]
    public void IntegrationTest_ValidateWithResults_GeneratesJUnitFile()
    {
        // Arrange - Create temp file path for results
        var resultsFile = Path.GetTempFileName();
        resultsFile = Path.ChangeExtension(resultsFile, ".xml");

        try
        {
            // Act - Run the application with --validate and --results flags
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--validate",
                "--results",
                resultsFile);

            // Assert - Verify success and JUnit file creation
            Assert.Equal(0, exitCode);

            // Verify JUnit file was created
            Assert.True(File.Exists(resultsFile), "Results file was not created");

            // Verify JUnit file contains expected content
            var xmlContent = File.ReadAllText(resultsFile);
            Assert.Contains("<testsuites", xmlContent);
        }
        finally
        {
            if (File.Exists(resultsFile))
            {
                File.Delete(resultsFile);
            }
        }
    }

    /// <summary>
    ///     Test that silent flag suppresses output.
    /// </summary>
    [Fact]
    public void IntegrationTest_SilentFlag_SuppressesOutput()
    {
        // Arrange & Act - Run the application with --silent flag
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--silent");

        // Assert - Verify success
        Assert.Equal(0, exitCode);

        // Verify the tool's normal output is suppressed
        Assert.DoesNotContain("VersionMark version", output);
        Assert.DoesNotContain("Copyright (c) DEMA Consulting", output);
    }

    /// <summary>
    ///     Test that log flag writes output to file.
    /// </summary>
    [Fact]
    public void IntegrationTest_LogFlag_WritesOutputToFile()
    {
        // Arrange - Create temp log file path
        var logFile = Path.GetTempFileName();

        try
        {
            // Act - Run the application with --log flag
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--log",
                logFile);

            // Assert - Verify success and log file creation
            Assert.Equal(0, exitCode);

            // Verify log file was created
            Assert.True(File.Exists(logFile), "Log file was not created");

            // Verify log file contains output
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("VersionMark version", logContent);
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
    ///     Test that unknown argument returns error.
    /// </summary>
    [Fact]
    public void IntegrationTest_UnknownArgument_ReturnsError()
    {
        // Arrange & Act - Run the application with unknown argument
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--unknown");

        // Assert - Verify error is returned
        Assert.NotEqual(0, exitCode);
        Assert.Contains("Error", output);
    }

    /// <summary>
    ///     Test that capture command captures tool versions.
    /// </summary>
    [Fact]
    public void IntegrationTest_CaptureCommand_CapturesToolVersions()
    {
        // Arrange - Set up unique temp directory with config file
        using var testDir = new TestDirectory(copyConfig: true);
        var outputFile = PathHelpers.SafePathCombine(testDir.Path, "output.json");

        // Act - Run the capture command with specific tools
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--capture",
            "--job-id", $"test-job-{Guid.NewGuid():N}",
            "--output", outputFile,
            "--", "dotnet", "git");

        // Assert - Verify the command succeeded and captured the expected tool versions
        // Verify success
        Assert.Equal(0, exitCode);

        // Verify output contains expected information
        Assert.Contains("Capturing tool versions", output);
        Assert.Contains("dotnet", output);
        Assert.Contains("git", output);

        // Verify output file was created
        Assert.True(File.Exists(outputFile));

        // Verify output file contains expected data
        var versionInfo = VersionInfo.LoadFromFile(outputFile);
        Assert.True(versionInfo.Versions.ContainsKey("dotnet"));
        Assert.True(versionInfo.Versions.ContainsKey("git"));
    }

    /// <summary>
    ///     Helper class for managing isolated test directories.
    ///     Creates a unique temp directory with optional .versionmark.yaml config.
    ///     Automatically cleans up on disposal.
    /// </summary>
    private sealed class TestDirectory : IDisposable
    {
        private readonly string _originalDirectory;
        private bool _disposed;

        /// <summary>
        ///     Gets the path to the test directory.
        /// </summary>
        public string Path { get; }

        /// <summary>
        ///     Creates a new isolated test directory.
        /// </summary>
        /// <param name="copyConfig">Whether to copy .versionmark.yaml from repo root.</param>
        public TestDirectory(bool copyConfig = false)
        {
            _originalDirectory = Directory.GetCurrentDirectory();
            Path = PathHelpers.SafePathCombine(System.IO.Path.GetTempPath(), $"versionmark-test-{Guid.NewGuid():N}");

            Directory.CreateDirectory(Path);

            if (copyConfig)
            {
                var repoRoot = FindRepositoryRoot(_originalDirectory);
                if (!string.IsNullOrEmpty(repoRoot))
                {
                    var configSource = PathHelpers.SafePathCombine(repoRoot, ".versionmark.yaml");
                    var configDest = PathHelpers.SafePathCombine(Path, ".versionmark.yaml");
                    File.Copy(configSource, configDest);
                }
            }

            Directory.SetCurrentDirectory(Path);
        }

        /// <summary>
        ///     Disposes the test directory and restores the original directory.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                Directory.SetCurrentDirectory(_originalDirectory);
            }
            catch
            {
                // Ignore errors restoring directory
            }

            try
            {
                if (Directory.Exists(Path))
                {
                    Directory.Delete(Path, true);
                }
            }
            catch
            {
                // Ignore cleanup errors
            }

            _disposed = true;
        }

        /// <summary>
        ///     Helper method to find the repository root.
        /// </summary>
        /// <param name="startPath">Starting directory.</param>
        /// <returns>Repository root path or empty string if not found.</returns>
        private static string FindRepositoryRoot(string startPath)
        {
            var dir = new DirectoryInfo(startPath);
            while (dir != null)
            {
                if (File.Exists(PathHelpers.SafePathCombine(dir.FullName, ".versionmark.yaml")))
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }
            return string.Empty;
        }
    }

    /// <summary>
    ///     Test that capture command without job ID returns error.
    /// </summary>
    [Fact]
    public void IntegrationTest_CaptureCommandWithoutJobId_ReturnsError()
    {
        // Arrange - No special setup needed for testing error condition

        // Act - Run capture command without required --job-id parameter
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--capture");

        // Assert - Verify the command fails with appropriate error message
        Assert.NotEqual(0, exitCode);
        Assert.Contains("--job-id is required", output);
    }

    /// <summary>
    ///     Test that capture command with missing config file returns error.
    /// </summary>
    [Fact]
    public void IntegrationTest_CaptureCommandWithMissingConfig_ReturnsError()
    {
        // Arrange - Create temp directory without .versionmark.yaml config file
        using var testDir = new TestDirectory(copyConfig: false);

        // Act - Run capture command in directory without config file
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--capture",
            "--job-id", "test-job");

        // Assert - Verify the command fails with error message about missing config
        Assert.NotEqual(0, exitCode);
        Assert.Contains("error:", output);
    }

    /// <summary>
    ///     Test that capture command with default output filename works.
    /// </summary>
    [Fact]
    public void IntegrationTest_CaptureCommandWithDefaultOutput_UsesDefaultFilename()
    {
        // Arrange - Set up to test default output filename generation
        // Use a unique job ID to avoid conflicts with parallel test execution
        var jobId = $"integration-test-job-{Guid.NewGuid():N}";
        var outputFile = $"versionmark-{jobId}.json";

        using var testDir = new TestDirectory(copyConfig: true);

        // Act - Run capture command without specifying --output parameter
        var exitCode = Runner.Run(
            out var _,
            "dotnet",
            _dllPath,
            "--capture",
            "--job-id", jobId,
            "--", "dotnet");

        // Assert - Verify command succeeded and created file with default name pattern
        // Verify success
        Assert.Equal(0, exitCode);

        // Verify output file was created with default name
        Assert.True(File.Exists(outputFile), $"Output file '{outputFile}' was not created");

        // Verify output file contains expected data
        var versionInfo = VersionInfo.LoadFromFile(outputFile);
        Assert.Equal(jobId, versionInfo.JobId);
    }

    /// <summary>
    ///     Integration test that publish command generates markdown report.
    ///     What is tested: PUB-001, PUB-002, FMT-001 - End-to-end publish workflow
    ///     What the assertions prove: Publish command processes JSON files and creates markdown
    /// </summary>
    [Fact]
    public void VersionMark_PublishCommand_GeneratesMarkdownReport()
    {
        // Arrange - Set up unique temp directory with multiple JSON files
        using var testDir = new TestDirectory(copyConfig: false);
        var json1File = PathHelpers.SafePathCombine(testDir.Path, "versionmark-job1.json");
        var json2File = PathHelpers.SafePathCombine(testDir.Path, "versionmark-job2.json");
        var reportFile = PathHelpers.SafePathCombine(testDir.Path, "report.md");

        // Create test JSON files
        var versionInfo1 = new VersionInfo(
            "job-1",
            new Dictionary<string, string>
            {
                ["dotnet"] = "8.0.0",
                ["node"] = "18.0.0",
                ["python"] = "3.11.0"
            });
        var versionInfo2 = new VersionInfo(
            "job-2",
            new Dictionary<string, string>
            {
                ["dotnet"] = "8.0.0",
                ["node"] = "20.0.0",
                ["python"] = "3.11.0"
            });

        versionInfo1.SaveToFile(json1File);
        versionInfo2.SaveToFile(json2File);

        // Act - Run publish command
        var exitCode = Runner.Run(
            out var _,
            "dotnet",
            _dllPath,
            "--publish",
            "--report", reportFile);

        // Assert - Verify command succeeded
        // What is proved: Publish command successfully generates markdown from JSON files
        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(reportFile), "Report file was not created");

        var reportContent = File.ReadAllText(reportFile);

        // Verify markdown structure
        Assert.Contains("# Tool Versions", reportContent);

        // Verify tools are present and sorted alphabetically
        Assert.Contains("dotnet", reportContent);
        Assert.Contains("node", reportContent);
        Assert.Contains("python", reportContent);

        // Verify version formatting (uniform versions show just the version)
        Assert.Contains("- **dotnet**: 8.0.0", reportContent); // dotnet uniform, no job IDs
        Assert.Contains("- **python**: 3.11.0", reportContent); // python uniform, no job IDs

        // Verify version formatting (different versions show job IDs in parentheses)
        Assert.Contains("18.0.0 (job-", reportContent);
        Assert.Contains("20.0.0 (job-", reportContent);
    }

    /// <summary>
    ///     Integration test that publish command handles custom report depth.
    ///     What is tested: PUB-003, FMT-005 - Custom report depth parameter
    ///     What the assertions prove: --report-depth controls markdown heading level
    /// </summary>
    [Fact]
    public void VersionMark_PublishCommand_WithReportDepth_AdjustsHeadingLevels()
    {
        // Arrange - Set up unique temp directory with JSON file
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(System.IO.Path.GetTempPath(), $"versionmark-test-{Guid.NewGuid():N}");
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

            // Act - Run publish command with custom depth
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--publish",
                "--report", reportFile,
                "--report-depth", "4");

            // Assert - Verify command succeeded and used custom depth
            // What is proved: --report-depth parameter controls heading level
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("#### Tool Versions", reportContent);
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
    ///     Integration test that publish command requires --report parameter.
    ///     What is tested: PUB-004 - --report is required with --publish
    ///     What the assertions prove: Command fails when --report is missing
    /// </summary>
    [Fact]
    public void VersionMark_PublishCommandWithoutReport_ReturnsError()
    {
        // Arrange & Act - Run publish command without --report
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--publish");

        // Assert - Verify command failed with appropriate error
        // What is proved: --publish requires --report parameter
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: --report is required for publish mode", output);
    }

    /// <summary>
    ///     Integration test that publish command handles no matching files.
    ///     What is tested: PUB-007 - Error when no JSON files match glob patterns
    ///     What the assertions prove: Command fails with clear error when no files found
    /// </summary>
    [Fact]
    public void VersionMark_PublishCommandWithNoMatchingFiles_ReturnsError()
    {
        // Arrange - Set up empty temp directory
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(System.IO.Path.GetTempPath(), $"versionmark-test-{Guid.NewGuid():N}");
        var reportFile = PathHelpers.SafePathCombine(tempDir, "report.md");

        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);

            // Act - Run publish command with pattern that matches no files
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--publish",
                "--report", reportFile,
                "--", "nonexistent-*.json");

            // Assert - Verify command failed with appropriate error
            // What is proved: No matching files results in an error
            Assert.Equal(1, exitCode);
            Assert.Contains("Error: No JSON files found matching patterns:", output);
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
    ///     Integration test that publish command handles invalid JSON files.
    ///     What is tested: PUB-008 - Error when JSON files cannot be parsed
    ///     What the assertions prove: Command fails with clear error for malformed JSON
    /// </summary>
    [Fact]
    public void VersionMark_PublishCommandWithInvalidJson_ReturnsError()
    {
        // Arrange - Set up temp directory with invalid JSON file
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(System.IO.Path.GetTempPath(), $"versionmark-test-{Guid.NewGuid():N}");
        var invalidJsonFile = PathHelpers.SafePathCombine(tempDir, "versionmark-invalid.json");
        var reportFile = PathHelpers.SafePathCombine(tempDir, "report.md");

        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);

            // Create invalid JSON file
            File.WriteAllText(invalidJsonFile, "{ this is not valid JSON }");

            // Act - Run publish command with invalid JSON file
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--publish",
                "--report", reportFile);

            // Assert - Verify command failed with appropriate error
            // What is proved: Invalid JSON results in an error
            Assert.Equal(1, exitCode);
            Assert.Contains("Error: Failed to parse JSON file", output);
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
    ///     Integration test that publish command uses custom glob patterns.
    ///     What is tested: PUB-005 - Custom glob patterns after -- separator
    ///     What the assertions prove: Custom patterns correctly filter JSON files
    /// </summary>
    [Fact]
    public void VersionMark_PublishCommandWithCustomGlobPatterns_FiltersFiles()
    {
        // Arrange - Set up temp directory with multiple JSON files
        var currentDir = Directory.GetCurrentDirectory();
        var tempDir = PathHelpers.SafePathCombine(System.IO.Path.GetTempPath(), $"versionmark-test-{Guid.NewGuid():N}");
        var includedFile = PathHelpers.SafePathCombine(tempDir, "included-job1.json");
        var excludedFile = PathHelpers.SafePathCombine(tempDir, "versionmark-excluded.json");
        var reportFile = PathHelpers.SafePathCombine(tempDir, "report.md");

        try
        {
            Directory.CreateDirectory(tempDir);
            Directory.SetCurrentDirectory(tempDir);

            // Create test JSON files
            var includedInfo = new VersionInfo(
                "included-job",
                new Dictionary<string, string> { ["tool1"] = "1.0.0" });
            var excludedInfo = new VersionInfo(
                "excluded-job",
                new Dictionary<string, string> { ["tool2"] = "2.0.0" });

            includedInfo.SaveToFile(includedFile);
            excludedInfo.SaveToFile(excludedFile);

            // Act - Run publish command with custom glob pattern
            var exitCode = Runner.Run(
                out var _,
                "dotnet",
                _dllPath,
                "--publish",
                "--report", reportFile,
                "--", "included-*.json");

            // Assert - Verify only matching files were included
            // What is proved: Custom glob patterns correctly filter input files
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(reportFile), "Report file was not created");

            var reportContent = File.ReadAllText(reportFile);
            Assert.Contains("tool1", reportContent); // From included file
            Assert.DoesNotContain("tool2", reportContent); // From excluded file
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
    ///     Integration test that lint command passes for a valid config file.
    /// </summary>
    [Fact]
    public void IntegrationTest_LintFlag_ValidConfig_ReturnsSuccess()
    {
        // Arrange - Set up temp directory with a valid config file
        var tempDir = PathHelpers.SafePathCombine(System.IO.Path.GetTempPath(), $"versionmark-test-{Guid.NewGuid():N}");
        var configFile = PathHelpers.SafePathCombine(tempDir, ".versionmark.yaml");

        try
        {
            Directory.CreateDirectory(tempDir);
            File.WriteAllText(configFile, @"---
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'
");

            // Act - Run the application with --lint flag and valid config
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--lint", configFile);

            // Assert - Verify success with no output (lint mode is silent when no issues)
            Assert.Equal(0, exitCode);
            Assert.True(string.IsNullOrEmpty(output), "Lint mode should produce no output when there are no issues");
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Integration test that lint command reports errors for an invalid config file.
    /// </summary>
    [Fact]
    public void IntegrationTest_LintFlag_InvalidConfig_ReturnsError()
    {
        // Arrange - Set up temp directory with an invalid config file
        var tempDir = PathHelpers.SafePathCombine(System.IO.Path.GetTempPath(), $"versionmark-test-{Guid.NewGuid():N}");
        var configFile = PathHelpers.SafePathCombine(tempDir, ".versionmark.yaml");

        try
        {
            Directory.CreateDirectory(tempDir);

            // Missing required 'regex' field
            File.WriteAllText(configFile, @"---
tools:
  dotnet:
    command: dotnet --version
");

            // Act - Run the application with --lint flag and invalid config
            var exitCode = Runner.Run(
                out var output,
                "dotnet",
                _dllPath,
                "--lint", configFile);

            // Assert - Verify error is reported
            Assert.Equal(1, exitCode);
            Assert.Contains("error", output);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    /// <summary>
    ///     Integration test that lint command reports error for missing config file.
    /// </summary>
    [Fact]
    public void IntegrationTest_LintFlag_MissingConfig_ReturnsError()
    {
        // Arrange - Use a path that doesn't exist
        var nonExistentFile = PathHelpers.SafePathCombine(System.IO.Path.GetTempPath(), $"does-not-exist-{Guid.NewGuid():N}.yaml");

        // Act - Run the application with --lint flag and missing file
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "--lint", nonExistentFile);

        // Assert - Verify error is reported
        Assert.Equal(1, exitCode);
        Assert.Contains("error", output);
    }

    /// <summary>
    ///     Test that the help verb lists the help topics.
    /// </summary>
    [Fact]
    public void VersionMark_HelpTopics_HelpVerb_ListsTopics()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: run the tool with the help verb
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "help");

        // Assert: the topic header and every topic's "id  description" row are printed, without the banner
        Assert.Equal(0, exitCode);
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

    /// <summary>
    ///     Test that an unknown help topic returns the usage-error exit code.
    /// </summary>
    [Fact]
    public void VersionMark_HelpTopics_UnknownTopic_ReturnsUsageError()
    {
        // Arrange: (none — constructor initializes _dllPath)

        // Act: ask for a topic that does not exist
        var exitCode = Runner.Run(
            out var output,
            "dotnet",
            _dllPath,
            "help",
            "no-such-topic");

        // Assert: exit code 2 and a message that names the topic
        Assert.Equal(2, exitCode);
        Assert.Contains("no-such-topic", output);
    }

    /// <summary>
    ///     Test that every command example in the help cards gives the result that its card states.
    /// </summary>
    [Fact]
    public void VersionMark_HelpExamples_AllCommandExamples_GiveStatedResults()
    {
        // Arrange: the catalog the tool ships, and the configuration and capture files that the examples read
        var catalog = HelpCatalog.Create(HelpCommand.CreateOptions().GetCatalogConfiguration());
        var exampleFiles = Directory.GetFiles(PathHelpers.SafePathCombine(_testDataPath, "HelpExamples"));

        // Act: run every command example against the built tool in the runner's scratch folder; the runner
        // compares the exit codes and the 'expect' fragments. The input files are copied in before every
        // command, so that a command that overwrites a file cannot affect the next one.
        var report = HelpExampleRunner.Run(catalog, invocation =>
        {
            foreach (var file in exampleFiles)
            {
                File.Copy(file, PathHelpers.SafePathCombine(invocation.WorkingDirectory, Path.GetFileName(file)), true);
            }

            var exitCode = Runner.RunInDirectory(
                out var output,
                invocation.WorkingDirectory,
                "dotnet",
                [_dllPath, .. invocation.Arguments]);
            return new HelpExampleOutcome(exitCode, output);
        });

        // Assert: the cards hold command examples, and every one gave the result its card states
        Assert.True(report.CommandsRun > 0, "The help cards contain no command examples.");
        report.AssertSucceeded();
    }

    /// <summary>
    ///     Test that an option of the tool given as the value of --log is reported as a missing value,
    ///     without a parameter name in the message.
    /// </summary>
    [Fact]
    public void VersionMark_LogFlag_FollowedByOption_ReportsMissingValue()
    {
        // Act
        var exitCode = Runner.Run(out var output, "dotnet", _dllPath, "--log", "--silent");

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: --log requires a filename argument", output);
        Assert.DoesNotContain("(Parameter", output);
    }

    /// <summary>
    ///     Test that the log and results files are written into folders that did not exist.
    /// </summary>
    [Fact]
    public void VersionMark_OutputFiles_MissingFolder_CreatesFolders()
    {
        // Arrange: log and results paths in folders that do not exist yet
        var root = PathHelpers.SafePathCombine(Path.GetTempPath(), Path.GetRandomFileName());
        var logFile = PathHelpers.SafePathCombine(root, Path.Combine("logs", "validate.log"));
        var resultsFile = PathHelpers.SafePathCombine(root, Path.Combine("results", "validate.trx"));
        try
        {
            // Act
            var exitCode = Runner.Run(
                out _, "dotnet", _dllPath, "--validate", "--silent", "--log", logFile, "--results", resultsFile);

            // Assert
            Assert.Equal(0, exitCode);
            Assert.True(File.Exists(logFile));
            Assert.True(File.Exists(resultsFile));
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
    ///     Test that every file the tool writes (capture, log, results, and report) is UTF-8 without a byte order mark.
    /// </summary>
    [Fact]
    public void VersionMark_OutputFiles_AreWrittenWithoutByteOrderMark()
    {
        // Arrange: paths for every kind of output file
        using var testDir = new TestDirectory(copyConfig: true);
        var captureFile = PathHelpers.SafePathCombine(testDir.Path, "capture.json");
        var reportFile = PathHelpers.SafePathCombine(testDir.Path, "report.md");
        var logFile = PathHelpers.SafePathCombine(testDir.Path, "validate.log");
        var resultsFile = PathHelpers.SafePathCombine(testDir.Path, "validate.trx");

        // Act: capture, publish, and validate with log and results
        var captureExit = Runner.Run(
            out _, "dotnet", _dllPath, "--capture", "--job-id", "bom-job", "--output", captureFile, "--", "dotnet");
        var publishExit = Runner.Run(
            out _, "dotnet", _dllPath, "--publish", "--report", reportFile, "--", captureFile);
        var validateExit = Runner.Run(
            out _, "dotnet", _dllPath, "--validate", "--log", logFile, "--results", resultsFile);

        // Assert: each file exists, has content, and does not start with EF BB BF
        Assert.Equal(0, captureExit);
        Assert.Equal(0, publishExit);
        Assert.Equal(0, validateExit);
        foreach (var file in new[] { captureFile, reportFile, logFile, resultsFile })
        {
            var bytes = File.ReadAllBytes(file);
            Assert.NotEmpty(bytes);
            Assert.False(bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }),
                $"'{Path.GetFileName(file)}' must not start with a UTF-8 byte order mark");
        }
    }

    /// <summary>
    ///     Test that a log folder that cannot be created is reported as an error with exit code 1.
    /// </summary>
    [Fact]
    public void VersionMark_LogFlag_FolderCannotBeCreated_ReportsError()
    {
        // Arrange: the folder of the log file is an existing file
        var blocker = Path.GetTempFileName();
        try
        {
            // Act
            var exitCode = Runner.Run(
                out var output, "dotnet", _dllPath, "--version", "--log", Path.Combine(blocker, "out.log"));

            // Assert
            Assert.Equal(1, exitCode);
            Assert.Contains("Error: Failed to open log file", output);
            Assert.DoesNotContain("Unexpected error", output);
        }
        finally
        {
            File.Delete(blocker);
        }
    }

    /// <summary>
    ///     Test that a results folder that cannot be created is reported as an error with exit code 1.
    /// </summary>
    [Fact]
    public void VersionMark_ResultsFlag_FolderCannotBeCreated_ReportsError()
    {
        // Arrange: the folder of the results file is an existing file
        var blocker = Path.GetTempFileName();
        try
        {
            // Act
            var exitCode = Runner.Run(
                out var output, "dotnet", _dllPath, "--validate", "--results", Path.Combine(blocker, "out.trx"));

            // Assert
            Assert.Equal(1, exitCode);
            Assert.Contains("Error: Failed to write results file:", output);
        }
        finally
        {
            File.Delete(blocker);
        }
    }
}
