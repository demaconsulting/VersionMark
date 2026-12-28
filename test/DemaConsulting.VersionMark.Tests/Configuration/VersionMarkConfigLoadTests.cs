// Copyright (c) 2025 DEMA Consulting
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

using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using DemaConsulting.VersionMark.Configuration;

namespace DemaConsulting.VersionMark.Tests.Configuration;

/// <summary>
///     Unit tests for the <see cref="VersionMarkConfig.Load"/> method.
/// </summary>
public class VersionMarkConfigLoadTests
{
    /// <summary>
    ///     Test that a valid configuration file returns a non-null config with no errors.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_ValidConfig_ReturnsConfig()
    {
        // Arrange - Create a well-formed .versionmark.yaml config file
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Load the config from the valid file
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be returned with no error issues
            Assert.NotNull(config);
            Assert.DoesNotContain(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a non-existent file returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_MissingFile_ReturnsNullConfig()
    {
        // Arrange - Use a path that does not exist
        var nonExistentFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".yaml");

        // Act - Attempt to load config from a missing file
        var (config, issues) = VersionMarkConfig.Load(nonExistentFile);

        // Assert - Config should be null and issues should contain an error
        Assert.Null(config);
        Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
    }

    /// <summary>
    ///     Test that a file containing invalid YAML returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_InvalidYaml_ReturnsNullConfig()
    {
        // Arrange - Write syntactically broken YAML to a temp file
        var tempFile = Path.GetTempFileName();
        try
        {
            const string invalidYaml = """
                tools:
                  dotnet:
                    command: [unclosed bracket
                """;
            File.WriteAllText(tempFile, invalidYaml);

            // Act - Attempt to load config from malformed YAML
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null and issues should contain a parse error
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a config without a 'tools' section returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_MissingToolsSection_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file that has no 'tools' key at the root
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                version: 1
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config that lacks a 'tools' section
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because 'tools' is required
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a YAML file whose root node is not a mapping returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_NonMappingRoot_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file whose root is a plain scalar, not a mapping
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = "just a plain scalar";
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with a non-mapping root node
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because the root must be a mapping
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a config with an empty 'tools' section returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_EmptyToolsSection_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file that has a 'tools' mapping with no entries
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools: {}
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with an empty tools section
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because at least one tool is required
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool without a 'command' field returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_MissingCommand_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file where the tool entry has no 'command' key
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    regex: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with a tool missing its 'command' field
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because 'command' is required
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool with an empty 'command' field returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_EmptyCommand_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file where the tool has an empty 'command' value
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: ''
                    regex: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with an empty command
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because an empty command is invalid
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool without a 'regex' field returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_MissingRegex_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file where the tool entry has no 'regex' key
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with a tool missing its 'regex' field
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because 'regex' is required
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool with an empty 'regex' field returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_EmptyRegex_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file where the tool has an empty 'regex' value
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: ''
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with an empty regex
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because an empty regex is invalid
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool with an invalid 'regex' value returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_InvalidRegex_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file with a syntactically broken regex (unclosed group)
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: '(?<version'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with a regex that cannot be compiled
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because the regex is invalid
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool with a regex missing the 'version' group returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_RegexMissingVersionGroup_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file with a valid regex that lacks the required 'version' named group
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: '\d+\.\d+\.\d+'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with a regex that has no 'version' group
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because the 'version' capture group is required
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that an unknown top-level key produces a warning but config is still returned.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_UnknownTopLevelKey_ReturnsConfig()
    {
        // Arrange - Write a YAML file with a valid tool plus an unknown top-level key
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                unknown-top-level-key: some-value
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Load config that has an unknown top-level key
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be returned; unknown keys produce warnings, not errors
            Assert.NotNull(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Warning);
            Assert.DoesNotContain(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that an unknown tool key produces a warning but config is still returned.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_UnknownToolKey_ReturnsConfig()
    {
        // Arrange - Write a YAML file with a valid tool plus an unknown key inside the tool
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: '(?<version>\d+\.\d+\.\d+)'
                    unknown-tool-key: should-not-fail
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Load config containing an unknown tool key
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be returned; unknown tool keys produce warnings, not errors
            Assert.NotNull(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Warning);
            Assert.DoesNotContain(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that an empty OS-specific command override returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_OsSpecificEmptyCommand_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file with an empty command-win override
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    command-win: ''
                    regex: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with an empty OS-specific command override
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because empty OS-specific overrides are not allowed
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that an empty OS-specific regex override returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_OsSpecificEmptyRegex_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file with an empty regex-linux override
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: '(?<version>\d+\.\d+\.\d+)'
                    regex-linux: ''
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with an empty OS-specific regex override
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because empty OS-specific regex overrides are not allowed
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that an OS-specific regex missing the 'version' group returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_OsSpecificRegexMissingVersionGroup_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file with an OS-specific regex that has no 'version' named group
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: '(?<version>\d+\.\d+\.\d+)'
                    regex-macos: '\d+\.\d+\.\d+'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with an OS-specific regex missing the 'version' group
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because the 'version' group is required in all regexes
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that an OS-specific regex that is invalid returns null config with an error issue.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_OsSpecificInvalidRegex_ReturnsNullConfig()
    {
        // Arrange - Write a YAML file with a broken OS-specific regex (unclosed group)
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    command: dotnet --version
                    regex: '(?<version>\d+\.\d+\.\d+)'
                    regex-win: '(?<version'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Attempt to load config with an invalid OS-specific regex
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null because the OS-specific regex cannot be compiled
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that multiple errors in different tools are all reported in a single Load call.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_MultipleErrors_ReportsAll()
    {
        // Arrange - Write a config where tool1 is missing 'regex' and tool2 is missing 'command'
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  tool1:
                    command: tool1 --version
                  tool2:
                    regex: '(?<version>\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Load a config containing errors in multiple tools
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null and issues should reference both tool1 and tool2
            Assert.Null(config);
            Assert.True(
                issues.Any(i => i.Severity == LintSeverity.Error && i.Description.Contains("tool1")),
                "Issues should contain an error mentioning tool1 (missing regex)");
            Assert.True(
                issues.Any(i => i.Severity == LintSeverity.Error && i.Description.Contains("tool2")),
                "Issues should contain an error mentioning tool2 (missing command)");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that all issues include the file path of the configuration file.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_IssuesContainFilePath()
    {
        // Arrange - Write a config with a missing required field to force an error issue
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  dotnet:
                    regex: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act - Load the config and inspect the returned issues
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - All issues should reference the path of the config file that was loaded
            Assert.Null(config);
            Assert.True(
                issues.Any(i => i.FilePath == tempFile),
                "At least one issue should contain the config file path");
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool with only OS-specific commands is valid.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_OsOnlyCommand_ReturnsConfig()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  tool:
                    command-win: tool.exe --version
                    command-linux: tool-linux --version
                    command-macos: tool-macos --version
                    regex: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert
            Assert.NotNull(config);
            Assert.DoesNotContain(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool with only OS-specific regex is valid.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_OsOnlyRegex_ReturnsConfig()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  tool:
                    command: tool --version
                    regex-win: '(?<version>\d+\.\d+\.\d+)'
                    regex-linux: '(?<version>\d+\.\d+\.\d+)'
                    regex-macos: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert
            Assert.NotNull(config);
            Assert.DoesNotContain(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that a tool with only OS-specific commands and regex is valid.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_OsOnlyCommandAndRegex_ReturnsConfig()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();
        try
        {
            const string yaml = """
                ---
                tools:
                  tool:
                    command-win: tool.exe --version
                    command-linux: tool-linux --version
                    command-macos: tool-macos --version
                    regex-win: '(?<version>\d+\.\d+\.\d+)'
                    regex-linux: '(?<version>\d+\.\d+\.\d+)'
                    regex-macos: '(?<version>\d+\.\d+\.\d+)'
                """;
            File.WriteAllText(tempFile, yaml);

            // Act
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert
            Assert.NotNull(config);
            Assert.DoesNotContain(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Test that an unreadable file (permission denied) returns null config with an error issue.
    /// </summary>
    [Fact]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("osx")]
    public void VersionMarkConfig_Load_UnreadableFile_ReturnsError()
    {
        // Skip on non-Unix platforms where Unix file permissions are not supported
        Assert.SkipUnless(OperatingSystem.IsLinux() || OperatingSystem.IsMacOS(), "Requires Unix file permissions");

        // Arrange - Create a temp file and remove all read permissions
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, "tools:\n  dotnet:\n    command: dotnet --version\n");
            File.SetUnixFileMode(tempFile, UnixFileMode.None);

            // Act - Attempt to load config from an unreadable file
            var (config, issues) = VersionMarkConfig.Load(tempFile);

            // Assert - Config should be null and issues should contain an I/O error
            Assert.Null(config);
            Assert.Contains(issues, i => i.Severity == LintSeverity.Error);
        }
        finally
        {
            // Restore permissions so the file can be deleted
            File.SetUnixFileMode(tempFile, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Writes YAML text to a temporary file, loads it, and deletes the file.
    /// </summary>
    /// <param name="yaml">The YAML text to load.</param>
    /// <returns>The result of loading the text.</returns>
    private static VersionMarkLoadResult LoadYaml(string yaml)
    {
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, yaml);
            return VersionMarkConfig.Load(tempFile);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    ///     Loads YAML text that must fail to parse and returns the one error that is reported.
    /// </summary>
    /// <param name="yaml">The YAML text to load.</param>
    /// <returns>The single error issue.</returns>
    private static LintIssue LoadSingleParseError(string yaml)
    {
        var (config, issues) = LoadYaml(yaml);
        Assert.Null(config);
        var issue = Assert.Single(issues);
        Assert.Equal(LintSeverity.Error, issue.Severity);
        Assert.StartsWith("Failed to parse YAML file: ", issue.Description);
        return issue;
    }

    /// <summary>
    ///     Test that a syntax error is reported at the position the loader has always reported.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_SyntaxError_ReportsPosition()
    {
        // Arrange - A flow sequence that is never closed
        const string yaml = "tools:\n  dotnet:\n    command: [unclosed bracket\n";

        // Act - Load the text
        var issue = LoadSingleParseError(yaml);

        // Assert - The position is the end of the text, as it has always been reported
        Assert.Multiple(
            () => Assert.Equal(5, issue.Line),
            () => Assert.Equal(2, issue.Column));
    }

    /// <summary>
    ///     Test that a repeated key is reported at the position of the second occurrence.
    /// </summary>
    [Theory]
    [InlineData("tools:\n  dotnet:\n    command: a\n    regex: '(?<version>1)'\n    command: b\n", 6, 6)]
    [InlineData("tools:\n  dotnet:\n    command: a\n    'command': b\n", 5, 6)]
    [InlineData("tools:\n  a: {}\ntools:\n  b: {}\n", 4, 2)]
    public void VersionMarkConfig_Load_DuplicateKey_ReportsPositionOfSecond(string yaml, int line, int column)
    {
        // Act - Load text that repeats a key within one mapping
        var issue = LoadSingleParseError(yaml);

        // Assert - The error names the repeat and is at the second occurrence
        Assert.Multiple(
            () => Assert.Contains("Duplicate key", issue.Description),
            () => Assert.Equal(line, issue.Line),
            () => Assert.Equal(column, issue.Column));
    }

    /// <summary>
    ///     Test that a repeated key written through an alias is refused.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_DuplicateKeyThroughAlias_ReportsError()
    {
        // Arrange - A key that an alias stands for, then the same key as plain text
        const string yaml = "x: &k command\ntools:\n  dotnet:\n    *k : a\n    command: b\n";

        // Act - Load the text
        var issue = LoadSingleParseError(yaml);

        // Assert - The repeat is found at the second occurrence
        Assert.Multiple(
            () => Assert.Contains("Duplicate key", issue.Description),
            () => Assert.Equal(6, issue.Line),
            () => Assert.Equal(6, issue.Column));
    }

    /// <summary>
    ///     Test that an alias of an anchor that is not defined is a positioned parse error.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_UnknownAlias_ReportsError()
    {
        // Arrange - An alias with no anchor
        const string yaml = "tools:\n  dotnet:\n    command: *nope\n";

        // Act - Load the text
        var issue = LoadSingleParseError(yaml);

        // Assert - The error names the alias and is at the alias
        Assert.Multiple(
            () => Assert.Contains("nope", issue.Description),
            () => Assert.Equal(4, issue.Line),
            () => Assert.Equal(15, issue.Column));
    }

    /// <summary>
    ///     Test that a second document is an error at the place where it starts, whatever it holds.
    /// </summary>
    [Theory]
    [InlineData("tools:\n  a:\n    command: x\n    regex: '(?<version>1)'\n---\nother: 1\n", 6, 2)]
    [InlineData("tools:\n  a:\n    command: x\n    regex: '(?<version>1)'\n...\n---\nother: 1\n", 7, 2)]
    [InlineData("tools:\n  a:\n    command: x\n    regex: '(?<version>1)'\n---\n", 6, 2)]
    [InlineData("---\ntools:\n  a:\n    command: x\n    regex: '(?<version>1)'\n---\n[unclosed\n", 7, 2)]
    [InlineData("a: &x 1\n---\nb: *x\n", 3, 2)]
    public void VersionMarkConfig_Load_SecondDocument_ReportsError(string yaml, int line, int column)
    {
        // Act - Load text that holds a second document: valid, empty, malformed, or aliasing the first
        var issue = LoadSingleParseError(yaml);

        // Assert - The error is at the start of the second document, before its content is read
        Assert.Multiple(
            () => Assert.Contains("Expected 'StreamEnd', got 'DocumentStart'", issue.Description),
            () => Assert.Equal(line, issue.Line),
            () => Assert.Equal(column, issue.Column));
    }

    /// <summary>
    ///     Test that a document end marker does not make a second document.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_DocumentEndMarker_IsOneDocument()
    {
        // Arrange - One document with an explicit start and end marker
        const string yaml = "---\ntools:\n  a:\n    command: x\n    regex: '(?<version>1)'\n...\n";

        // Act - Load the text
        var (config, issues) = LoadYaml(yaml);

        // Assert - The document is the configuration
        Assert.NotNull(config);
        Assert.Empty(issues);
    }

    /// <summary>
    ///     Test that a tag outside the YAML Core schema is an error at the tagged node.
    /// </summary>
    [Theory]
    [InlineData("tools:\n  a:\n    command: !foo x\n    regex: '(?<version>1)'\n", "!foo", 4, 15)]
    [InlineData("tools:\n  a:\n    command: !!timestamp 2001-01-01\n    regex: '(?<version>1)'\n", "tag:yaml.org,2002:timestamp", 4, 15)]
    [InlineData("tools:\n  a:\n    command: !!binary aGk=\n    regex: '(?<version>1)'\n", "tag:yaml.org,2002:binary", 4, 15)]
    [InlineData("tools:\n  a:\n    command: !!set {x}\n    regex: '(?<version>1)'\n", "tag:yaml.org,2002:set", 4, 15)]
    [InlineData("tools: !custom\n  a:\n    command: x\n    regex: '(?<version>1)'\n", "!custom", 2, 9)]
    [InlineData("!!pairs\ntools: {}\n", "tag:yaml.org,2002:pairs", 2, 2)]
    public void VersionMarkConfig_Load_TagOutsideCoreSchema_ReportsError(string yaml, string tag, int line, int column)
    {
        // Act - Load text with a tag that the Core schema does not define
        var issue = LoadSingleParseError(yaml);

        // Assert - The error names the tag and is at the tagged node
        Assert.Multiple(
            () => Assert.Contains($"Encountered an unresolved tag '{tag}'", issue.Description),
            () => Assert.Equal(line, issue.Line),
            () => Assert.Equal(column, issue.Column));
    }

    /// <summary>
    ///     Test that a Core tag that does not match its value is an error, so a tag never converts a value.
    /// </summary>
    [Theory]
    [InlineData("!!int abc")]
    [InlineData("!!int 1_000")]
    [InlineData("!!int 0b11")]
    [InlineData("!!int 1:30")]
    [InlineData("!!int ''")]
    [InlineData("!!int 1.5")]
    [InlineData("!!bool yes")]
    [InlineData("!!bool on")]
    [InlineData("!!bool 'tRuE'")]
    [InlineData("!!float 1_0.5")]
    [InlineData("!!float abc")]
    [InlineData("!!null x")]
    [InlineData("!!seq x")]
    [InlineData("!!map x")]
    [InlineData("!!seq {a: b}")]
    [InlineData("!!map [a]")]
    public void VersionMarkConfig_Load_CoreTagNotMatchingValue_ReportsError(string value)
    {
        // Arrange - A command value with a Core tag that its text does not fit
        var yaml = $"tools:\n  a:\n    command: {value}\n    regex: '(?<version>1)'\n";

        // Act - Load the text
        var issue = LoadSingleParseError(yaml);

        // Assert - The error says that the tag does not match, and is at the value
        Assert.Multiple(
            () => Assert.Contains("does not match the value", issue.Description),
            () => Assert.Equal(4, issue.Line),
            () => Assert.Equal(15, issue.Column));
    }

    /// <summary>
    ///     Test that a Core tag on a value that fits it is accepted and the written text is kept.
    /// </summary>
    [Theory]
    [InlineData("!!str 123", "123")]
    [InlineData("!!str true", "true")]
    [InlineData("!!str", "")]
    [InlineData("!!int 123", "123")]
    [InlineData("!!int 0x1F", "0x1F")]
    [InlineData("!!int '42'", "42")]
    [InlineData("!!bool true", "true")]
    [InlineData("!!bool FALSE", "FALSE")]
    [InlineData("!!float 1.5e3", "1.5e3")]
    [InlineData("!!float 12", "12")]
    [InlineData("!!float .inf", ".inf")]
    [InlineData("!!null ~", "~")]
    [InlineData("!!null", "")]
    public void VersionMarkConfig_Load_CoreTagMatchingValue_KeepsWrittenText(string value, string expected)
    {
        // Arrange - A command value with a Core tag that its text fits
        var yaml = $"tools:\n  a:\n    command: {value}\n    regex: '(?<version>1)'\n";

        // Act - Load the text; an empty value is refused by the tool's own check, so give a second command
        var (config, issues) = LoadYaml(yaml + $"    command-win: x\n");

        // Assert - The tag raised no parse error and did not convert the text
        Assert.DoesNotContain(issues, i => i.Description.StartsWith("Failed to parse YAML file", StringComparison.Ordinal));
        if (expected.Length > 0)
        {
            Assert.NotNull(config);
            Assert.Equal(expected, config.Tools["a"].GetEffectiveCommand("linux"));
        }
    }

    /// <summary>
    ///     Test that a Core collection tag on a collection that fits it, and a tag on a key, are accepted.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_CoreTagsOnCollectionsAndKeys_AreAccepted()
    {
        // Arrange - Tags that fit: a mapping, a string key, and a sequence value
        const string yaml = "!!map\ntools: !!map\n  !!str a: !!map\n    command: x\n    regex: '(?<version>1)'\n    extra: !!seq [1]\n";

        // Act - Load the text
        var (config, issues) = LoadYaml(yaml);

        // Assert - Only the sequence value, which a tool may not hold, is reported
        Assert.Null(config);
        Assert.DoesNotContain(issues, i => i.Description.StartsWith("Failed to parse YAML file", StringComparison.Ordinal));
        Assert.Contains(issues, i => i.Description.Contains("must be scalar values"));
    }

    /// <summary>
    ///     Test that anchors and aliases of scalar values and mappings are resolved.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_AnchorsAndAliases_AreResolved()
    {
        // Arrange - A scalar and a mapping that are each reused through an alias
        const string yaml = """
            base: &b
              command: dotnet --version
              regex: '(?<version>\d+)'
            tools:
              dotnet: *b
              other:
                command: &c node --version
                regex: '(?<version>\d+)'
              third:
                command: *c
                regex: '(?<version>\d+)'
            """;

        // Act - Load the text
        var (config, issues) = LoadYaml(yaml);

        // Assert - Every tool has the aliased values
        Assert.NotNull(config);
        Assert.Single(issues, i => i.Severity == LintSeverity.Warning);
        Assert.Multiple(
            () => Assert.Equal("dotnet --version", config.Tools["dotnet"].GetEffectiveCommand("")),
            () => Assert.Equal("node --version", config.Tools["third"].GetEffectiveCommand("")));
    }

    /// <summary>
    ///     Test that a merge key is an ordinary key, not a merge.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_MergeKey_IsNotExpanded()
    {
        // Arrange - A tool whose only entry is a merge of an anchored mapping
        const string yaml = """
            base: &b
              command: dotnet --version
              regex: '(?<version>\d+)'
            tools:
              dotnet:
                <<: *b
            """;

        // Act - Load the text
        var (config, issues) = LoadYaml(yaml);

        // Assert - The merge is not expanded, so the tool has neither field and the value is not a scalar
        Assert.Null(config);
        Assert.Multiple(
            () => Assert.Contains(issues, i => i.Description.Contains("must be scalar values")),
            () => Assert.Contains(issues, i => i.Description.Contains("must have a 'command'")),
            () => Assert.Contains(issues, i => i.Description.Contains("must have a 'regex'")));
    }

    /// <summary>
    ///     Test that scalar values keep the text that was written, whatever their type.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_ScalarValues_KeepWrittenText()
    {
        // Arrange - A number, a tilde, and a block scalar as command values
        const string yaml = "tools:\n  dotnet:\n    command: 123\n    command-win: ~\n    command-linux: |\n      lit\n    regex: '(?<version>1)'\n";

        // Act - Load the text
        var (config, _) = LoadYaml(yaml);

        // Assert - Each value is its written text
        Assert.NotNull(config);
        var tool = config.Tools["dotnet"];
        Assert.Multiple(
            () => Assert.Equal("123", tool.GetEffectiveCommand("macos")),
            () => Assert.Equal("~", tool.GetEffectiveCommand("win")),
            () => Assert.Equal("lit\n", tool.GetEffectiveCommand("linux")));
    }

    /// <summary>
    ///     Test that a document that holds only a marker is not a mapping.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_MarkerOnly_ReportsNonMappingRoot()
    {
        // Act - Load a document with only a start marker
        var (config, issues) = LoadYaml("---\n");

        // Assert - The empty document is not a mapping
        Assert.Null(config);
        Assert.Contains(issues, i => i.Description == "Root node must be a YAML mapping");
    }

    /// <summary>
    ///     Test that a comment-only file holds no document.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_CommentOnly_ReportsNoDocuments()
    {
        // Act - Load a file with only a comment
        var (config, issues) = LoadYaml("# nothing here\n");

        // Assert - The file has no document
        Assert.Null(config);
        Assert.Contains(issues, i => i.Description == "YAML file contains no documents");
    }

    /// <summary>
    ///     Test that nesting beyond the fixed limit is a positioned error.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_NestingBeyondLimit_ReportsError()
    {
        // Arrange - A value nested 70 levels deep, beyond the fixed limit of 64
        var yaml = "tools:\n  a:\n    command: " + new string('[', 70) + new string(']', 70) + "\n";

        // Act - Load the text
        var issue = LoadSingleParseError(yaml);

        // Assert - The error names the limit and is on the line of the value
        Assert.Multiple(
            () => Assert.Contains("64", issue.Description),
            () => Assert.Equal(4, issue.Line));
    }

    /// <summary>
    ///     Test that nesting far beyond the fixed limit fails cleanly instead of overflowing the stack.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_NestingOneHundredThousandLevels_ReportsErrorWithoutOverflow()
    {
        // Arrange - A value nested 100,000 levels deep, which would end the process without a limit
        const int depth = 100_000;
        var yaml = "x: " + new string('[', depth) + new string(']', depth) + "\n";

        // Act - Load the text
        var issue = LoadSingleParseError(yaml);

        // Assert - The error is reported like any other
        Assert.Equal(2, issue.Line);
    }

    /// <summary>
    ///     Test that a document whose aliases expand beyond the fixed limit is reported.
    /// </summary>
    [Fact]
    public void VersionMarkConfig_Load_AliasExpansionBeyondLimit_ReportsError()
    {
        // Arrange - Seven levels of aliases that each repeat the level below ten times
        var builder = new StringBuilder("a0: &a0 [x, x, x, x, x, x, x, x, x, x]\n");
        for (var level = 1; level <= 6; level++)
        {
            var below = string.Join(", ", Enumerable.Repeat($"*a{level - 1}", 10));
            builder.Append(CultureInfo.InvariantCulture, $"a{level}: &a{level} [{below}]\n");
        }

        // Act - Load the text
        var issue = LoadSingleParseError(builder.ToString());

        // Assert - The error names the limit of 100,000 nodes
        Assert.Contains("100000", issue.Description);
    }
}
