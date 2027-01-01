### Program

#### Verification Approach

The `Program` unit is the entry point for the VersionMark tool. It dispatches to the
appropriate subsystem based on parsed context flags and exposes a static `Version` property
for the tool version string. Unit tests are in `ProgramTests.cs` and cover every dispatch
path including each supported flag, invalid argument handling, capture, publish, and lint
workflows. Tests construct a `Context` with specific arguments and call `Program.Run`, then
assert on console output and exit code. All console output is captured using `StringWriter`
so no real I/O is required for most scenarios. Capture and publish tests use temporary
directories and configuration files created during test setup.

#### Test Environment

N/A - standard test environment. Tests that require file I/O use temporary directories
created during test setup. The `FindVersions` scenarios require the `dotnet` command to be
available on `PATH`.

#### Acceptance Criteria

- All unit tests for `Program` pass with zero failures across all supported OS and .NET
  version matrix combinations (Windows, Linux, macOS × .NET 10, .NET 11).
- `Program.Main` answers the `help` command before the options are parsed, and the usage
  information ends with the pointer to the help command.
- Every requirement for the `Program` unit is covered by at least one named test scenario.

#### Test Scenarios

**Program_Version_ReturnsNonEmptyString**: `Program.Version` returns a non-empty version
string. This scenario is tested by `Program_Version_ReturnsNonEmptyString`.

**Program_Run_WithVersionFlag_DisplaysVersionOnly**: A `Context` with `--version` calls
`Program.Run`, which writes the version string only (no copyright) and exits with code 0.
This scenario is tested by `Program_Run_WithVersionFlag_DisplaysVersionOnly`.

**Program_Run_WithHelpFlag_DisplaysUsageInformation**: A `Context` with `--help` calls
`Program.Run`, which writes usage information, including the `versionmark help [topic]` usage
line, ends with the pointer to the help command, and exits with code 0. This scenario is
tested by `Program_Run_WithHelpFlag_DisplaysUsageInformation`.

**Program_Main_HelpVerb_PrintsHelpIndex**: `Program.Main` is invoked with `help`, which is not
an option; it exits with code 0, the output has the `Help topics (versionmark help <topic>):` header
and an `id  description` row for every topic, and no banner is
printed, confirming the help command is answered before the options are parsed. This scenario
is tested by `Program_Main_HelpVerb_PrintsHelpIndex`.

**Program_Run_WithValidateFlag_RunsValidation**: A `Context` with `--validate` calls
`Program.Run`, which writes output containing "Total Tests:" and exits with code 0. This
scenario is tested by `Program_Run_WithValidateFlag_RunsValidation`.

**Program_Run_NoArguments_DisplaysDefaultBehavior**: A `Context` with no arguments calls
`Program.Run`, which writes the banner with version and copyright and exits with code 0.
This scenario is tested by `Program_Run_NoArguments_DisplaysDefaultBehavior`.

**Program_Run_WithCaptureCommand_CapturesToolVersions**: A `Context` with `--capture
--job-id --output -- dotnet` calls `Program.Run`, which creates the output JSON file
containing the captured version. This scenario is tested by
`Program_Run_WithCaptureCommand_CapturesToolVersions`.

**Program_Run_WithCaptureCommandNoToolFilter_CapturesAllConfiguredTools**: A `Context` with
`--capture` and no tool filter patterns calls `Program.Run`, which captures all tools
defined in the configuration. This scenario is tested by
`Program_Run_WithCaptureCommandNoToolFilter_CapturesAllConfiguredTools`.

**Program_Run_WithCaptureCommandWithoutJobId_ReturnsError**: A `Context` with `--capture`
but no `--job-id` calls `Program.Run`, which returns a non-zero exit code. This scenario
is tested by `Program_Run_WithCaptureCommandWithoutJobId_ReturnsError`.

**Program_Run_WithCaptureCommandWithMissingConfig_ReturnsError**: A `Context` with
`--capture` pointing to a missing `.versionmark.yaml` calls `Program.Run`, which returns
a non-zero exit code. This scenario is tested by
`Program_Run_WithCaptureCommandWithMissingConfig_ReturnsError`.

**Program_Run_WithPublishCommandWithoutReport_ReturnsError**: A `Context` with `--publish`
but no `--report` calls `Program.Run`, which returns a non-zero exit code. This scenario
is tested by `Program_Run_WithPublishCommandWithoutReport_ReturnsError`.

**Program_Run_WithPublishCommandNoMatchingFiles_ReturnsError**: A `Context` with `--publish`
and a glob pattern matching no files calls `Program.Run`, which returns a non-zero exit
code. This scenario is tested by `Program_Run_WithPublishCommandNoMatchingFiles_ReturnsError`.

**Program_Run_WithPublishCommandInvalidJson_ReturnsError**: A `Context` with `--publish`
pointing to an invalid JSON file calls `Program.Run`, which returns a non-zero exit code.
This scenario is tested by `Program_Run_WithPublishCommandInvalidJson_ReturnsError`.

**Program_Run_WithPublishCommand_GeneratesMarkdownReport**: A full publish invocation calls
`Program.Run`, which generates a markdown report file at the specified path. This scenario
is tested by `Program_Run_WithPublishCommand_GeneratesMarkdownReport`.

**Program_Run_WithPublishCommandCustomDepth_AdjustsHeadingLevels**: A publish invocation
with a custom `--depth` value calls `Program.Run`, which adjusts heading levels in the
report accordingly. This scenario is tested by
`Program_Run_WithPublishCommandCustomDepth_AdjustsHeadingLevels`.

**Program_Run_WithLintFlag_ValidConfig_ReturnsSuccess**: A `Context` with `--lint <file>`
pointing to a valid configuration calls `Program.Run`, which exits with code 0. This
scenario is tested by `Program_Run_WithLintFlag_ValidConfig_ReturnsSuccess`.

**Program_Run_WithLintFlag_ValidConfig_SuppressesBanner**: A `Context` with `--lint <file>`
on a valid configuration calls `Program.Run`, which suppresses the banner output. This
scenario is tested by `Program_Run_WithLintFlag_ValidConfig_SuppressesBanner`.

**Program_Run_WithLintFlag_InvalidConfig_ReturnsError**: A `Context` with `--lint <file>`
pointing to an invalid configuration calls `Program.Run`, which reports an error and
returns a non-zero exit code. This scenario is tested by
`Program_Run_WithLintFlag_InvalidConfig_ReturnsError`.

**Program_Run_WithLintFlag_NoFile_UsesDefaultConfigFile**: A `Context` with `--lint` and
no file argument calls `Program.Run`, which uses `.versionmark.yaml` as the default
configuration file path. This scenario is tested by
`Program_Run_WithLintFlag_NoFile_UsesDefaultConfigFile`.

**Program_Run_WithHelpFlag_IncludesLintInformation**: A `Context` with `--help` calls
`Program.Run`, which includes lint command information in the usage output. This scenario
is tested by `Program_Run_WithHelpFlag_IncludesLintInformation`.

**Program_IsExpectedError_UserFacingFailures_ReturnsTrue**: Argument, operation, file-system (including
`DirectoryNotFoundException`), access, format, invalid-data, and JSON exceptions are classified as expected errors. This
scenario is tested by `Program_IsExpectedError_UserFacingFailures_ReturnsTrue`.

**Program_IsExpectedError_OtherException_ReturnsFalse**: A `NullReferenceException` is not classified as an expected
error, so it still takes the unexpected-error path. This scenario is tested by
`Program_IsExpectedError_OtherException_ReturnsFalse`.

**Program_Main_LogFolderIsFile_PrintsErrorAndReturnsOne**: `Main` with a log folder that cannot be created prints
`Error: Failed to open log file` and returns 1. This scenario is tested by
`Program_Main_LogFolderIsFile_PrintsErrorAndReturnsOne`.

**Program_Main_PublishReportFolderIsFile_PrintsErrorAndReturnsOne**: `Main` in publish mode with a report folder that
cannot be created reports an `Error:` line through the context, not `Unexpected error`, and returns 1. This scenario is
tested by `Program_Main_PublishReportFolderIsFile_PrintsErrorAndReturnsOne`.

**Program_Run_WithPublishCommand_MissingReportFolder_CreatesFolder**: Publish mode writes the report into a folder that
did not exist. This scenario is tested by `Program_Run_WithPublishCommand_MissingReportFolder_CreatesFolder`.

**Program_Run_WithPublishCommand_ReportFolderIsFile_ReportsErrorThroughContext**: Publish mode with
`--silent`, `--log`, and a report folder that cannot be created sets exit code 1, writes nothing to
the console, and records the `Error:` line in the log file. This scenario is tested by
`Program_Run_WithPublishCommand_ReportFolderIsFile_ReportsErrorThroughContext`.

**Program_Run_WithPublishCommandBomCapture_ReadsCaptureAndWritesReportWithoutBom**: Publish mode reads a capture that
starts with a byte order mark and writes a Markdown report that does not. This scenario is tested by
`Program_Run_WithPublishCommandBomCapture_ReadsCaptureAndWritesReportWithoutBom`.
