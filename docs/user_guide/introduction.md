# Introduction

This guide describes how to install, configure, and use VersionMark.

## Purpose

VersionMark is a .NET tool for capturing and publishing tool version information across
CI/CD environments. It helps teams track which versions of build tools, compilers, and
dependencies are used in different jobs and environments, ensuring transparency,
reproducibility, and traceability between software artifacts and the build environment.

The workflow below shows how VersionMark is used: define your tools in `.versionmark.yaml`, run
`versionmark --capture` with a unique job ID in each CI job, publish the captured JSON files as a
consolidated markdown report, and use the report for documentation, traceability, and reviews.

![VersionMark workflow: define tools with a command and version regex in .versionmark.yaml and lint it, run
versionmark --capture --job-id in each CI job to save versionmark-job-id.json, publish the downloaded JSON files with
versionmark --publish --report into a consolidated markdown report, then use it for documentation, traceability,
comparing versions across jobs, and pull request reviews](workflow.svg)

VersionMark follows the [Continuous Compliance](https://github.com/demaconsulting/ContinuousCompliance)
methodology, which ensures compliance evidence is generated automatically on every CI run.

## Scope

This guide covers installation, configuration, capture and publish workflows,
command-line options, the built-in `versionmark help` command, self-validation, CI/CD
integration, troubleshooting, and best practices. Prerequisites: .NET 10 or later.

## References

- [Continuous Compliance](https://github.com/demaconsulting/ContinuousCompliance)
- [VersionMark releases](https://github.com/demaconsulting/VersionMark/releases)

# Continuous Compliance

VersionMark follows the [Continuous Compliance][continuous-compliance] methodology, which ensures
compliance evidence is generated automatically on every CI run.

## Key Practices

- **Requirements Traceability**: Every requirement is linked to passing tests, and a trace matrix is
  auto-generated on each release.
- **Linting Enforcement**: LintMark, TextLint, and YamlLint are enforced before any build proceeds.
- **Automated Audit Documentation**: Each release ships with generated requirements, justifications,
  trace matrix, and quality reports.
- **CodeQL and SonarCloud**: Security and quality analysis runs on every build.

# Installation

Install the tool globally using the .NET CLI:

```bash
dotnet tool install -g DemaConsulting.VersionMark
```

# Quick Start

## Step 1: Create Configuration File

Create a `.versionmark.yaml` file in your repository root:

```yaml
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'

  node:
    command: node --version
    regex: 'v(?<version>\d+\.\d+\.\d+)'

  gcc:
    command: gcc --version
    regex: 'gcc \(.*\) (?<version>\d+\.\d+\.\d+)'
```

## Step 2: Capture Tool Versions in CI/CD

In each CI/CD job, capture tool versions with a unique job identifier:

```bash
versionmark --capture --job-id "windows-net10"
```

This creates a JSON file (for example, `versionmark-windows-net10.json`) containing the
captured versions.

## Step 3: Publish Versions to Documentation

After all jobs complete, publish the captured versions:

```bash
versionmark --publish --report versions.md
```

This generates a Markdown file consolidating versions from all jobs.

# Command-Line Reference

## Options

| Option | Description |
| ------------------------ | --------------------------------------------------------------- |
| **General** | |
| `-v`, `--version` | Display version information |
| `-?`, `-h`, `--help` | Display help message |
| `--silent` | Suppress console output |
| `--log <file>` | Write output to log file |
| `--depth <depth>` | Heading depth for validation and publish mode (default: 1, 1-6) |
| **Lint Mode** | |
| `--lint [<config-file>]` | Check configuration file (default: `.versionmark.yaml`) |
| **Capture Mode** | |
| `--capture` | Enable capture mode |
| `--job-id <id>` | **(Required)** Unique identifier for this CI/CD job |
| `--output <file>` | Output JSON file (default: `versionmark-<job-id>.json`) |
| `-- <tools...>` | List of tool names to capture (default: all tools in config) |
| **Publish Mode** | |
| `--publish` | Enable publish mode |
| `--report <file>` | **(Required)** Output Markdown file path |
| `--report-depth <depth>` | Heading depth for Markdown output (default: `--depth` value) |
| `-- <patterns...>` | Glob patterns for JSON files (default: `versionmark-*.json`) |
| **Self-Validation** | |
| `--validate` | Run self-validation tests |
| `--results <file>` | Write validation results to file (`.trx` or `.xml`) |

The `--help` usage text ends with a pointer to the built-in help.

The folder of every file the tool writes (`--log`, `--output`, `--report`, and `--results`) is
created when it does not exist, for example with `--log artifacts/logs/versionmark.log`. Another
option of the tool is never taken as an option value: `--log --silent` reports that `--log` needs
a file name.

Argument errors, such as an unknown option or an option without its value, are found before
`--silent` and `--log` take effect, so they are always printed and never logged. Errors found
later, such as a results file that cannot be written, follow `--silent` and `--log`: they are
hidden from the console by `--silent`, written to the log file by `--log`, and still give exit
code 1.

## Built-in Help

The `help` command prints help topics that explain each task with worked examples, for people and
for AI agents that have only the installed tool. List the topics, then print one with its examples:

```shell
versionmark help
versionmark help getting-started
```

Add `--search <words>` to find a topic, `--example <name>` to print one example of a topic, and
`--json` to get any help answer as JSON. `help` is a command, not an option: it must be the first
argument, and `--silent` and `--log` do not apply to it. An unknown topic or a wrong help argument
prints a hint and exits with code 2 (see *Exit Codes*).

## Exit Codes

| Code | Meaning |
| --- | --- |
| `0` | Success, including a lint run that found only warnings |
| `1` | Error — invalid arguments, a lint error, a failed capture or publish, or a failed self-test |
| `2` | Unknown help topic or wrong `help` argument |

## Lint Mode

Validate a `.versionmark.yaml` configuration file for issues:

```bash
versionmark --lint [<config-file>]
```

### Lint Behavior

The lint command:

- Suppresses the application banner so the output contains only issue lines.
- Reports **all** issues found in the configuration file, not just the first.
- Includes the filename and line/column number for each issue.
- Exits with code `0` if no issues are found (producing no output) or when only warnings are
  reported.
- Exits with code `1` when errors are detected.
- Checks for:
  - Missing `tools` section.
  - Tools missing required `command` or `regex` fields.
  - Invalid regex patterns that cannot be compiled.
  - Regex patterns missing the required `(?<version>...)` capture group.
  - Unknown configuration keys, reported as warnings.

### Lint Examples

```bash
# Lint the default config file (.versionmark.yaml in the current directory)
versionmark --lint

# Lint a specific config file
versionmark --lint path/to/.versionmark.yaml

# Lint with silent mode (exit code only, no console output)
versionmark --lint --silent
```

### Lint Output

When issues are found, the lint command reports them in the format:

```text
filename(line,column): error: <description>
filename(line,column): warning: <description>
```

For example:

```text
.versionmark.yaml(5,5): error: Tool 'dotnet' must have a 'regex' field
.versionmark.yaml(8,5): error: Tool 'node' 'regex' contains an invalid regex: ...
```

## Capture Mode

Capture tool versions from the current environment:

```bash
versionmark --capture --job-id <job-identifier> [options] [-- tool1 tool2 ...]
```

### Examples

```bash
# Capture all tools defined in config
versionmark --capture --job-id "windows-dotnet10-release"

# Capture specific tools only
versionmark --capture --job-id "linux-gcc" -- gcc make cmake

# Specify output file
versionmark --capture --job-id "macos" --output versions/macos.json
```

## Publish Mode

Publish captured versions to Markdown documentation:

```bash
versionmark --publish --report <file> [options] [-- pattern1 pattern2 ...]
```

### Publish Examples

```bash
# Basic publish with default patterns (versionmark-*.json)
versionmark --publish --report versions.md

# Use custom glob patterns
versionmark --publish --report docs/tool-versions.md -- captured/*.json build/*.json

# Control heading depth (default is #, depth 1)
versionmark --publish --report versions.md --report-depth 3

# Use --depth to set both self-validation heading and report-depth default
versionmark --publish --report versions.md --depth 3

# Combine options
versionmark --publish --report docs/versions.md --report-depth 1 -- versionmark-*.json
```

### Glob Patterns

The publish command uses glob patterns to find JSON files. Multiple patterns can be specified
after the `--` separator:

- **Single pattern**: `-- versionmark-*.json` (default if not specified)
- **Multiple patterns**: `-- build/*.json test/*.json`
- **Subdirectories**: `-- captured/**/*.json`
- **Specific files**: `-- windows.json linux.json`

Common glob pattern syntax:

- `*` matches any characters within a directory.
- `**` matches any characters across multiple directory levels.
- `?` matches any single character.
- `[abc]` matches one character from the set.
- `{a,b}` matches either pattern `a` or pattern `b`.

# Configuration File Format

The `.versionmark.yaml` file defines which tools to capture and how to extract version information.

## Basic Configuration

```yaml
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'

  node:
    command: node --version
    regex: 'v(?<version>\d+\.\d+\.\d+)'

  python:
    command: python --version
    regex: 'Python (?<version>\d+\.\d+\.\d+)'
```

## Configuration Properties

Each tool entry in the `tools` dictionary supports the following properties:

| Property | Required | Description |
| --------------- | -------- | ---------------------------------------------------------------- |
| `command` | Yes* | Shell command to execute to get version information |
| `regex` | Yes* | Regular expression with named `version` group: `(?<version>...)` |
| `command-win` | No | Command override for Windows |
| `command-linux` | No | Command override for Linux |
| `command-macos` | No | Command override for macOS |
| `regex-win` | No | Regex override for Windows |
| `regex-linux` | No | Regex override for Linux |
| `regex-macos` | No | Regex override for macOS |

\* Required unless OS-specific variants (`command-win`/`command-linux`/`command-macos` or
`regex-win`/`regex-linux`/`regex-macos`) are provided instead.

## OS-Specific Overrides

You can provide platform-specific commands and regex patterns for tools that have different
behavior on different operating systems:

```yaml
tools:
  gcc:
    command: gcc --version
    command-win: gcc.exe --version
    command-linux: gcc-13 --version
    command-macos: gcc-14 --version
    regex: 'gcc \(.*\) (?<version>\d+\.\d+\.\d+)'
    regex-win: 'gcc\.exe \(.*\) (?<version>\d+\.\d+\.\d+)'
    regex-linux: 'gcc-13 \(.*\) (?<version>\d+\.\d+\.\d+)'
    regex-macos: 'gcc-14 \(.*\) (?<version>\d+\.\d+\.\d+)'

  powershell:
    command: pwsh --version
    command-win: powershell -Command "$PSVersionTable.PSVersion.ToString()"
    regex: 'PowerShell (?<version>\d+\.\d+\.\d+)'
    regex-win: '(?<version>\d+\.\d+\.\d+)'
```

The tool uses OS-specific overrides when running on the corresponding platform. If no override
is specified for the current platform, it falls back to the default `command` and `regex`
values.

## Commands with Spaces in Paths

When a tool's executable is installed at a path that contains spaces, the path must be enclosed
in double quotes so the shell treats it as a single token.

### Windows: Environment Variable Paths

Many Windows tools are installed at paths exposed via environment variables. Use the variable
inside double quotes:

```yaml
tools:
  # LLVM tools installed via LLVM_PATH environment variable
  clang-format:
    command-win: '"%LLVM_PATH%\bin\clang-format" --version'
    regex: 'clang-format version (?<version>.*)'

  # Visual Studio cl.exe via VSINSTALLDIR
  msvc:
    command-win: '"%VSINSTALLDIR%VC\Tools\MSVC\14.39.33519\bin\Hostx64\x64\cl.exe"'
    regex: 'Version (?<version>[\d.]+)'
```

> **Note:** The entire value is single-quoted in YAML so the inner double quotes are preserved
> literally. VersionMark executes the command via `cmd.exe` as `/c "{command}"`, preserving
> inner quoted paths and arguments while still allowing normal `%VAR%` expansion.

### Windows: Absolute Paths with Spaces

If you know the exact path, quote just the executable portion:

```yaml
tools:
  cmake:
    command-win: '"C:\Program Files\CMake\bin\cmake.exe" --version'
    command: cmake --version
    regex: 'cmake version (?<version>\d+\.\d+\.\d+)'
```

### Windows: Quoted Path with Quoted Arguments

When both the executable path **and** an argument value contain spaces, quote each part
independently:

```yaml
tools:
  custom-tool:
    command-win: '"C:\Program Files\My Tool\tool.exe" --output "C:\My Output\result.txt"'
    regex: 'version (?<version>\d+\.\d+\.\d+)'
```

### Unix/macOS: Paths with Spaces

On Unix-like systems use `$VAR` syntax and the same double-quoting convention:

```yaml
tools:
  custom-sdk:
    command-linux: '"$CUSTOM_SDK_PATH/bin/tool" --version'
    command-macos: '"$CUSTOM_SDK_PATH/bin/tool" --version'
    regex: 'tool version (?<version>\d+\.\d+\.\d+)'
```

### Common Cross-Platform Pattern

For a tool that needs quoting on all platforms, use the default `command` with each platform's
variable syntax, plus OS-specific overrides where the path format differs:

```yaml
tools:
  clang-format:
    command: '"$LLVM_PATH/bin/clang-format" --version'
    command-win: '"%LLVM_PATH%\bin\clang-format" --version'
    regex: 'clang-format version (?<version>.*)'
```

## Regular Expression Tips

The regex must contain a named `version` capture group using .NET syntax `(?<version>...)`
that captures the version number. Examples:

- **Simple version**: `(?<version>\d+\.\d+\.\d+)` captures `1.2.3`.
- **Prefixed version**: `Version (?<version>\d+\.\d+\.\d+)` captures `1.2.3` from
  `Version 1.2.3`.
- **Multiline output**: `(?m)version (?<version>\d+\.\d+\.\d+)` uses multiline mode.
- **Build metadata**: `(?<version>\d+\.\d+\.\d+[-+][a-zA-Z0-9.]+)` captures
  `1.2.3-beta.1`.

## Strict YAML 1.2 Input

VersionMark reads `.versionmark.yaml` as strict YAML 1.2 with the Core schema, and accepts no relaxed input. The
following is an error, reported with the file, line, and column of the problem:

- **A second document.** A configuration file is exactly one document, so a second `---` (or a document after a `...`
  marker) is refused where it starts. A single `---` at the top, and a closing `...`, are fine.
- **A tag outside the Core schema.** Only `!!null`, `!!bool`, `!!int`, `!!float`, `!!str`, `!!seq`, and `!!map` are
  allowed. A local tag such as `!foo`, and `!!timestamp`, `!!binary`, `!!set`, or `!!pairs`, are refused.
- **A Core tag that does not match its value.** A tag never converts text: `!!int abc`, `!!bool yes`,
  `!!int 1_000`, `!!null x`, or `!!seq` on a mapping are refused. `!!str 123` and `!!int 123` are accepted and the
  value is kept as written.

A key repeated within one mapping is also an error, and a `<<` merge key is not expanded: it is reported as an unknown
key, or as a value that is not a scalar.

# Output Formats

## Capture Output (JSON)

When you run the capture command, VersionMark creates a JSON file with the following structure:

```json
{
  "JobId": "windows-net10",
  "Versions": {
    "dotnet": "10.0.100",
    "node": "20.11.0",
    "gcc": "13.2.0",
    "cmake": "3.28.0"
  }
}
```

### JSON Structure

- **JobId**: The unique identifier provided via `--job-id`.
- **Versions**: Object mapping tool names to their captured versions.

## Publish Output (Markdown)

The publish command generates a Markdown file with a bulleted list of tool versions.

### Example 1: All Jobs Use Same Version

```markdown
# Tool Versions

- **dotnet**: 10.0.100
- **node**: 20.11.0
```

When all jobs capture the same version of a tool, only the version is displayed without job
identifiers.

### Example 2: Different Versions Across Jobs

```markdown
# Tool Versions

- **dotnet**: 10.0.100 (linux-net10, windows-net10)
- **dotnet**: 11.0.100 (linux-net11, windows-net11)
- **gcc**: 11.4.0 (windows-net10, windows-net11)
- **gcc**: 13.2.0 (linux-net10, linux-net11)
- **node**: 20.11.0 (linux-net10, windows-net10)
- **node**: 21.0.0 (linux-net11, windows-net11)
```

When a tool has different versions across jobs, each version is listed as a separate bullet with
jobs that use it shown in parentheses. Job IDs within each group are listed in alphabetical order.

### Output Format Details

- **Heading**: Controlled by `--report-depth` parameter (default: `#` for depth 1).
- **Tool Order**: Tools are listed in alphabetical order (case-insensitive).
- **Version Order**: When multiple versions exist, they are sorted alphabetically.
- **Job IDs**: Within each version group, job IDs are sorted alphabetically.

# Self-Validation

VersionMark includes built-in self-validation tests that verify the tool is functioning correctly
in its current environment.

## Running Validation

Run self-validation with the `--validate` flag:

```bash
versionmark --validate
```

To save results in TRX format (Visual Studio test results):

```bash
versionmark --validate --results results.trx
```

To save results in JUnit XML format:

```bash
versionmark --validate --results results.xml
```

Use `--silent` to suppress console output while still writing a results file:

```bash
versionmark --silent --validate --results results.trx
```

Use `--depth` to embed the self-validation report at a specific heading level within a larger
Markdown document:

```bash
versionmark --validate --depth 2
```

## Validation Report

Example output:

```text
# DEMA Consulting VersionMark

| Information    | Value                       |
| :------------- | :-------------------------- |
| Tool Version   | 1.2.3                       |
| Machine Name   | build-agent-01              |
| OS Version     | Ubuntu 22.04.3 LTS          |
| DotNet Runtime | .NET 10.0.0                 |
| Time Stamp     | 2025-01-01 12:00:00 UTC     |

✓ VersionMark_CapturesVersions - Passed
✓ VersionMark_GeneratesMarkdownReport - Passed
✓ VersionMark_LintPassesForValidConfig - Passed
✓ VersionMark_LintReportsErrorsForInvalidConfig - Passed

Total Tests: 4
Passed: 4
Failed: 0
```

If any tests fail, the exit code will be non-zero.

## Validation Tests

| Test | What It Proves |
| :--- | :--- |
| `VersionMark_CapturesVersions` | The tool can read a `.versionmark.yaml` config and capture versions to a JSON file. |
| `VersionMark_GeneratesMarkdownReport` | The tool can read captured JSON files and generate a Markdown report. |
| `VersionMark_LintPassesForValidConfig` | The lint command exits with code 0 for a valid configuration file. |
| `VersionMark_LintReportsErrorsForInvalidConfig` | The lint command exits with code 1 for an invalid config. |

# CI/CD Integration

## GitHub Actions Example

Here is a complete example of using VersionMark in a GitHub Actions workflow:

```yaml
name: Build

on: [push, pull_request]

jobs:
  build-windows:
    runs-on: windows-latest
    strategy:
      matrix:
        dotnet: ['10', '11']
    steps:
      - uses: actions/checkout@v7

      - name: Setup .NET
        uses: actions/setup-dotnet@v6
        with:
          dotnet-version: '${{ matrix.dotnet }}.x'

      - name: Install VersionMark
        run: dotnet tool install -g DemaConsulting.VersionMark

      - name: Capture tool versions
        run: versionmark --capture --job-id "windows-net${{ matrix.dotnet }}"

      - name: Upload version capture
        uses: actions/upload-artifact@v7
        with:
          name: versions-windows-net${{ matrix.dotnet }}
          path: versionmark-windows-net${{ matrix.dotnet }}.json

  build-linux:
    runs-on: ubuntu-latest
    strategy:
      matrix:
        dotnet: ['10', '11']
    steps:
      - uses: actions/checkout@v7

      - name: Setup .NET
        uses: actions/setup-dotnet@v6
        with:
          dotnet-version: '${{ matrix.dotnet }}.x'

      - name: Install VersionMark
        run: dotnet tool install -g DemaConsulting.VersionMark

      - name: Capture tool versions
        run: versionmark --capture --job-id "linux-net${{ matrix.dotnet }}"

      - name: Upload version capture
        uses: actions/upload-artifact@v7
        with:
          name: versions-linux-net${{ matrix.dotnet }}
          path: versionmark-linux-net${{ matrix.dotnet }}.json

  publish-versions:
    needs: [build-windows, build-linux]
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v7

      - name: Download all version captures
        uses: actions/download-artifact@v8
        with:
          pattern: versions-*
          merge-multiple: true

      - name: Install VersionMark
        run: dotnet tool install -g DemaConsulting.VersionMark

      - name: Publish versions
        run: versionmark --publish --report docs/tool-versions.md

      - name: Commit version documentation
        run: |
          git config user.name "github-actions[bot]"
          git config user.email "github-actions[bot]@users.noreply.github.com"
          git add docs/tool-versions.md
          git commit -m "Update tool versions" || echo "No changes"
          git push
```

## Key Integration Points

1. **Install VersionMark**: Install the tool in each job that needs to capture versions.
2. **Capture per Job**: Run `versionmark --capture` with a unique `--job-id` in each job.
3. **Upload Artifacts**: Save the captured JSON files as artifacts.
4. **Download Artifacts**: In the publish job, download all captured JSON files.
5. **Publish**: Run `versionmark --publish` to generate consolidated documentation.

# Common Workflows

## Workflow 1: Track Build Environment Versions

Use VersionMark to document which tool versions are used in your build environment:

```yaml
# .versionmark.yaml
tools:
  dotnet:
    command: dotnet --version
    regex: '(?<version>\d+\.\d+\.\d+)'

  msbuild:
    command: msbuild -version
    regex: '(?<version>\d+\.\d+\.\d+\.\d+)'
```

## Workflow 2: Compare Versions Across Platforms

Track how tool versions differ between Windows, Linux, and macOS:

```yaml
# .versionmark.yaml
tools:
  gcc:
    command: gcc --version
    regex: 'gcc.*?(?<version>\d+\.\d+\.\d+)'

  clang:
    command: clang --version
    regex: 'clang version (?<version>\d+\.\d+\.\d+)'
```

## Workflow 3: Monitor Dependency Versions

Track versions of runtime dependencies and tools:

```yaml
# .versionmark.yaml
tools:
  docker:
    command: docker --version
    regex: 'Docker version (?<version>\d+\.\d+\.\d+)'

  kubectl:
    command: kubectl version --client --short
    regex: 'v(?<version>\d+\.\d+\.\d+)'

  terraform:
    command: terraform version
    regex: 'Terraform v(?<version>\d+\.\d+\.\d+)'
```

# Troubleshooting

## Tool Path Contains Spaces (Windows)

If the tool executable is at a path with spaces and you see an error like:

```text
Error: Failed to run command '"C:\Program Files\...\tool"': '"C:\Program Files\...\tool"'
is not recognized as an internal or external command
```

The path must be double-quoted inside the command string. In YAML, single-quote the entire
value so the inner double quotes are preserved:

```yaml
# WRONG — spaces in path cause the shell to split the executable name
command-win: '"%LLVM_PATH%\bin\clang-format --version'

# CORRECT — double-quote the executable path
command-win: '"%LLVM_PATH%\bin\clang-format" --version'
```

See [Commands with Spaces in Paths](#commands-with-spaces-in-paths) for more examples.

## Tool Not Found

If a tool command fails because the tool is not installed:

- VersionMark aborts capture immediately and reports an error to stderr.
- No JSON output file is created for that job.
- Install the missing tool or remove it from the configuration, then rerun capture.

## Version Not Matched

If the regex does not match the command output:

- VersionMark aborts capture immediately and reports an error to stderr.
- No JSON output file is created for that job.
- Check the actual output of the command manually.
- Adjust the regex to match the format.
- Use online regex testers to validate your pattern.
- Remember to escape special regex characters.

## OS-Specific Issues

If a tool behaves differently on different platforms:

- Use OS-specific overrides to provide platform-specific commands.
- Test on each platform to ensure the commands work.
- Consider using platform-specific tools in separate configurations.

## No JSON Files Found

If the publish command reports "No JSON files found":

- Check that the glob patterns match your JSON file names.
- Verify that JSON files are in the current directory, or use full or relative paths in patterns.
- Use `-- versionmark-*.json` explicitly if files do not match the default pattern.
- Check that capture jobs successfully created JSON files before publishing.

## Invalid JSON Files

If a JSON file cannot be parsed during publish:

- Ensure the file was created by the capture command rather than manually edited.
- Check that the file is valid JSON format.
- Verify that the file contains the required `JobId` and `Versions` fields.
- Rerun the capture command if the file is corrupted.

# Best Practices

1. **Use Descriptive Job IDs**: Make job IDs descriptive, for example `windows-net10-release`
   instead of `job1`.
2. **Version Control Config**: Commit `.versionmark.yaml` to version control.
3. **Automate Publishing**: Integrate publishing into your CI/CD pipeline.
4. **Regular Updates**: Update captured versions regularly to track changes.
5. **Document Changes**: Review version changes in pull requests.
6. **Test Locally**: Test capture commands locally before adding them to CI/CD.
7. **Consistent Naming**: Use consistent naming for JSON files across jobs; the default pattern
   works well.
8. **Heading Depth**: Choose `--report-depth` based on where the report will be included, for
   example depth 3 for subsections.
9. **Artifact Management**: In CI/CD, upload JSON files as artifacts and download them before
   publishing.
10. **Review Generated Reports**: Check the generated Markdown to ensure version information is
    accurate.

[continuous-compliance]: https://github.com/demaconsulting/ContinuousCompliance
