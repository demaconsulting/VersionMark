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

using System.Runtime.InteropServices;
using DemaConsulting.TestResults.IO;
using DemaConsulting.VersionMark.Capture;
using DemaConsulting.VersionMark.Cli;
using DemaConsulting.VersionMark.Utilities;

namespace DemaConsulting.VersionMark.SelfTest;

/// <summary>
///     Provides self-validation functionality for the VersionMark.
/// </summary>
internal static class Validation
{
    /// <summary>
    ///     Runs self-validation tests and optionally writes results to a file.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    public static void Run(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Print validation header
        PrintValidationHeader(context);

        // Create test results collection
        var testResults = new DemaConsulting.TestResults.TestResults
        {
            Name = "VersionMark Self-Validation"
        };

        // Run core functionality tests
        RunCaptureTest(context, testResults);
        RunPublishTest(context, testResults);
        RunLintValidTest(context, testResults);
        RunLintInvalidTest(context, testResults);

        // Calculate totals
        var totalTests = testResults.Results.Count;
        var passedTests = testResults.Results.Count(t => t.Outcome == DemaConsulting.TestResults.TestOutcome.Passed);
        var failedTests = testResults.Results.Count(t => t.Outcome == DemaConsulting.TestResults.TestOutcome.Failed);

        // Print summary
        context.WriteLine("");
        context.WriteLine($"Total Tests: {totalTests}");
        context.WriteLine($"Passed: {passedTests}");
        if (failedTests > 0)
        {
            context.WriteError($"Failed: {failedTests}");
        }
        else
        {
            context.WriteLine($"Failed: {failedTests}");
        }

        // Write results file if requested
        if (context.ResultsFile != null)
        {
            WriteResultsFile(context, testResults);
        }
    }

    /// <summary>
    ///     Minimum width of the value column of the validation information table.
    /// </summary>
    /// <remarks>
    ///     Typical values fit in 50 characters; a longer value widens the whole column so every row
    ///     of the table keeps the same width.
    /// </remarks>
    private const int MinimumValueWidth = 50;

    /// <summary>
    ///     Prints the validation header with system information.
    /// </summary>
    /// <param name="context">The context for output.</param>
    private static void PrintValidationHeader(Context context)
    {
        var headingPrefix = new string('#', context.Depth);
        context.WriteLine($"{headingPrefix} DEMA Consulting VersionMark");
        context.WriteLine("");
        WriteInformationTable(context,
        [
            ("Tool Version", Program.Version),
            ("Machine Name", Environment.MachineName),
            ("OS Version", RuntimeInformation.OSDescription),
            ("DotNet Runtime", RuntimeInformation.FrameworkDescription),
            ("Time Stamp", $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC")
        ]);
        context.WriteLine("");
    }

    /// <summary>
    ///     Writes the validation information table with every line at the same width.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="rows">The information rows (name and value); must not be empty.</param>
    /// <remarks>
    ///     The name column is as wide as the longest name (or the "Information" heading), and the value
    ///     column is <see cref="MinimumValueWidth"/> characters or the longest value, so the header, the
    ///     separator, and every row line up.
    /// </remarks>
    internal static void WriteInformationTable(Context context, (string Name, string Value)[] rows)
    {
        // Compute both column widths from the content so every line of the table has the same width
        const string NameHeading = "Information";
        const string ValueHeading = "Value";
        var nameWidth = Math.Max(NameHeading.Length, rows.Max(row => row.Name.Length));
        var valueWidth = Math.Max(MinimumValueWidth, rows.Max(row => row.Value.Length));

        // Write the header, the separator, and the rows with the same padding
        context.WriteLine($"| {NameHeading.PadRight(nameWidth)} | {ValueHeading.PadRight(valueWidth)} |");
        context.WriteLine($"| :{new string('-', nameWidth - 1)} | :{new string('-', valueWidth - 1)} |");
        foreach (var (name, value) in rows)
        {
            context.WriteLine($"| {name.PadRight(nameWidth)} | {value.PadRight(valueWidth)} |");
        }
    }

    /// <summary>
    ///     Runs a test to verify the capture functionality works correctly.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunCaptureTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult("VersionMark_CapturesVersions");

        try
        {
            using var tempDir = new TemporaryDirectory();
            var logFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "capture-test.log");
            var configFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, ".versionmark.yaml");
            var outputFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "versions.json");

            // Create minimal config file with just dotnet tool
            var configContent = @"---
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'
";
            File.WriteAllText(configFile, configContent, PathHelpers.Utf8NoBom);

            // Build command line arguments for capture
            var args = new List<string>
            {
                "--silent",
                "--log", logFile,
                "--capture",
                "--job-id", "test-job",
                "--output", outputFile
            };

            // Save the current directory and change to temp directory
            var originalDir = Directory.GetCurrentDirectory();
            try
            {
                Directory.SetCurrentDirectory(tempDir.DirectoryPath);

                // Run the program
                int exitCode;
                using (var testContext = Context.Create([.. args]))
                {
                    Program.Run(testContext);
                    exitCode = testContext.ExitCode;
                }

                // Check if execution succeeded
                if (exitCode == 0)
                {
                    // Verify output file was created
                    if (File.Exists(outputFile))
                    {
                        // Parse JSON and validate structure
                        var versionInfo = VersionInfo.LoadFromFile(outputFile);

                        // Verify job-id is correct
                        if (versionInfo.JobId != "test-job")
                        {
                            test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                            test.ErrorMessage = $"Expected job-id 'test-job', got '{versionInfo.JobId}'";
                            context.WriteError($"✗ Captures Versions Test - FAILED: Wrong job-id");
                        }
                        // Verify dotnet version was captured and is not empty
                        else if (!versionInfo.Versions.TryGetValue("dotnet", out var dotnetVersion))
                        {
                            test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                            test.ErrorMessage = "Output JSON missing 'dotnet' version";
                            context.WriteError($"✗ Captures Versions Test - FAILED: Missing dotnet version");
                        }
                        // Verify dotnet version is not empty
                        else if (string.IsNullOrWhiteSpace(dotnetVersion))
                        {
                            test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                            test.ErrorMessage = "Dotnet version is empty";
                            context.WriteError($"✗ Captures Versions Test - FAILED: Empty dotnet version");
                        }
                        else
                        {
                            test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                            context.WriteLine($"✓ Captures Versions Test - PASSED");
                        }
                    }
                    else
                    {
                        test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                        test.ErrorMessage = "Output file was not created";
                        context.WriteError($"✗ Captures Versions Test - FAILED: No output file");
                    }
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = $"Program exited with code {exitCode}";
                    context.WriteError($"✗ Captures Versions Test - FAILED: Exit code {exitCode}");
                }
            }
            finally
            {
                Directory.SetCurrentDirectory(originalDir);
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, "Captures Versions Test", ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test to verify that publish mode generates markdown report from JSON files.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunPublishTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult("VersionMark_GeneratesMarkdownReport");

        try
        {
            using var tempDir = new TemporaryDirectory();
            var logFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "publish-valid.log");
            var reportFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "report.md");
            var jsonFile1 = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "versionmark-job1.json");
            var jsonFile2 = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "versionmark-job2.json");

            // Create test JSON files
            var versionInfo1 = new VersionInfo("job1", new Dictionary<string, string>
            {
                { "dotnet", "8.0.0" },
                { "node", "20.0.0" }
            });
            versionInfo1.SaveToFile(jsonFile1);

            var versionInfo2 = new VersionInfo("job2", new Dictionary<string, string>
            {
                { "dotnet", "8.0.0" },
                { "node", "20.0.0" }
            });
            versionInfo2.SaveToFile(jsonFile2);

            // Build command line arguments for publish
            var args = new List<string>
            {
                "--silent",
                "--log", logFile,
                "--publish",
                "--report", reportFile,
                "--report-depth", "2",
                "--",
                "versionmark-*.json"
            };

            // Save the current directory and change to temp directory
            var originalDir = Directory.GetCurrentDirectory();
            try
            {
                Directory.SetCurrentDirectory(tempDir.DirectoryPath);

                // Run the program
                int exitCode;
                using (var testContext = Context.Create([.. args]))
                {
                    Program.Run(testContext);
                    exitCode = testContext.ExitCode;
                }

                // Check if execution succeeded
                if (exitCode == 0)
                {
                    // Verify report file was created
                    if (File.Exists(reportFile))
                    {
                        var reportContent = File.ReadAllText(reportFile);

                        // Verify report contains expected content
                        if (reportContent.Contains("## Tool Versions") &&
                            reportContent.Contains("**dotnet**") &&
                            reportContent.Contains("**node**") &&
                            reportContent.Contains("8.0.0") &&
                            reportContent.Contains("20.0.0"))
                        {
                            test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                            context.WriteLine($"✓ Generates Markdown Report Test - PASSED");
                        }
                        else
                        {
                            test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                            test.ErrorMessage = "Report content missing expected elements";
                            context.WriteError($"✗ Generates Markdown Report Test - FAILED: Missing content");
                        }
                    }
                    else
                    {
                        test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                        test.ErrorMessage = "Report file was not created";
                        context.WriteError($"✗ Generates Markdown Report Test - FAILED: No report file");
                    }
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = $"Program exited with code {exitCode}";
                    context.WriteError($"✗ Generates Markdown Report Test - FAILED: Exit code {exitCode}");
                }
            }
            finally
            {
                Directory.SetCurrentDirectory(originalDir);
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, "Generates Markdown Report Test", ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test to verify that lint mode passes for a valid configuration file.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunLintValidTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult("VersionMark_LintPassesForValidConfig");

        try
        {
            using var tempDir = new TemporaryDirectory();
            var logFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "lint-valid.log");
            var configFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, ".versionmark.yaml");

            // Create a valid config file
            var configContent = @"---
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'
";
            File.WriteAllText(configFile, configContent, PathHelpers.Utf8NoBom);

            // Build command line arguments for lint
            var args = new List<string>
            {
                "--silent",
                "--log", logFile,
                "--lint", configFile
            };

            // Run the program
            int exitCode;
            using (var testContext = Context.Create([.. args]))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            if (exitCode == 0)
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                context.WriteLine("✓ Lint Passes For Valid Config Test - PASSED");
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Lint reported errors for valid config (exit code {exitCode})";
                context.WriteError("✗ Lint Passes For Valid Config Test - FAILED: Lint reported errors for valid config");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, "Lint Passes For Valid Config Test", ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test to verify that lint mode reports errors for an invalid configuration file.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunLintInvalidTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult("VersionMark_LintReportsErrorsForInvalidConfig");

        try
        {
            using var tempDir = new TemporaryDirectory();
            var logFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "lint-invalid.log");
            var configFile = PathHelpers.SafePathCombine(tempDir.DirectoryPath, "bad.versionmark.yaml");

            // Create an invalid config file (missing required 'regex' field)
            var configContent = @"---
tools:
  dotnet:
    command: dotnet --version
";
            File.WriteAllText(configFile, configContent, PathHelpers.Utf8NoBom);

            // Build command line arguments for lint
            var args = new List<string>
            {
                "--silent",
                "--log", logFile,
                "--lint", configFile
            };

            // Run the program
            int exitCode;
            using (var testContext = Context.Create([.. args]))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            if (exitCode != 0)
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                context.WriteLine("✓ Lint Reports Errors For Invalid Config Test - PASSED");
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = "Lint did not report errors for invalid config";
                context.WriteError("✗ Lint Reports Errors For Invalid Config Test - FAILED: Lint did not report errors");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, "Lint Reports Errors For Invalid Config Test", ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Writes test results to a file in TRX or JUnit format.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results to write.</param>
    private static void WriteResultsFile(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        if (context.ResultsFile == null)
        {
            return;
        }

        try
        {
            var extension = Path.GetExtension(context.ResultsFile).ToLowerInvariant();
            string content;

            if (extension == ".trx")
            {
                content = TrxSerializer.Serialize(testResults);
            }
            else if (extension == ".xml")
            {
                // Assume JUnit format for .xml extension
                content = JUnitSerializer.Serialize(testResults);
            }
            else
            {
                context.WriteError($"Error: Unsupported results file format '{extension}'. Use .trx or .xml extension.");
                return;
            }

            // Create the folder of the results file when it does not exist, then write the file
            PathHelpers.CreateParentDirectory(context.ResultsFile);
            File.WriteAllText(context.ResultsFile, content, PathHelpers.Utf8NoBom);
            context.WriteLine($"Results written to {context.ResultsFile}");
        }
        // Generic catch is justified here as a top-level handler to log file write errors
        catch (Exception ex)
        {
            context.WriteError($"Error: Failed to write results file: {ex.Message}");
        }
    }

    /// <summary>
    ///     Creates a new test result object with common properties.
    /// </summary>
    /// <param name="testName">The name of the test.</param>
    /// <returns>A new test result object.</returns>
    private static DemaConsulting.TestResults.TestResult CreateTestResult(string testName)
    {
        return new DemaConsulting.TestResults.TestResult
        {
            Name = testName,
            ClassName = "Validation",
            CodeBase = "VersionMark"
        };
    }

    /// <summary>
    ///     Finalizes a test result by setting its duration and adding it to the collection.
    /// </summary>
    /// <param name="test">The test result to finalize.</param>
    /// <param name="startTime">The start time of the test.</param>
    /// <param name="testResults">The test results collection to add to.</param>
    private static void FinalizeTestResult(
        DemaConsulting.TestResults.TestResult test,
        DateTime startTime,
        DemaConsulting.TestResults.TestResults testResults)
    {
        test.Duration = DateTime.UtcNow - startTime;
        testResults.Results.Add(test);
    }

    /// <summary>
    ///     Handles test exceptions by setting failure information and logging the error.
    /// </summary>
    /// <param name="test">The test result to update.</param>
    /// <param name="context">The context for output.</param>
    /// <param name="testName">The name of the test for error messages.</param>
    /// <param name="ex">The exception that occurred.</param>
    private static void HandleTestException(
        DemaConsulting.TestResults.TestResult test,
        Context context,
        string testName,
        Exception ex)
    {
        test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
        test.ErrorMessage = $"Exception: {ex.Message}";
        context.WriteError($"✗ {testName} - FAILED: {ex.Message}");
    }

    /// <summary>
    ///     Represents a temporary directory that is automatically deleted when disposed.
    /// </summary>
    private sealed class TemporaryDirectory : IDisposable
    {
        /// <summary>
        ///     Gets the path to the temporary directory.
        /// </summary>
        public string DirectoryPath { get; }

        /// <summary>
        ///     Initializes a new instance of the <see cref="TemporaryDirectory"/> class.
        /// </summary>
        public TemporaryDirectory()
        {
            DirectoryPath = PathHelpers.SafePathCombine(Path.GetTempPath(), $"versionmark_validation_{Guid.NewGuid()}");

            try
            {
                Directory.CreateDirectory(DirectoryPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                throw new InvalidOperationException($"Failed to create temporary directory: {ex.Message}", ex);
            }
        }

        /// <summary>
        ///     Deletes the temporary directory and all its contents.
        /// </summary>
        public void Dispose()
        {
            try
            {
                if (Directory.Exists(DirectoryPath))
                {
                    Directory.Delete(DirectoryPath, true);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Ignore cleanup errors during disposal
            }
        }
    }
}
