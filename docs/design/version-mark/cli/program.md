### Program

![Cli Structure](CliView.svg)

#### Purpose

`Program` (`Program.cs`) is the top-level entry point for VersionMark. It owns the `Main`
method, hands the `help` command to `HelpCommand`, otherwise constructs the `Context` from
command-line arguments, dispatches to the appropriate
operational mode, and handles top-level exception translation. It also contains the private
helpers `RunCapture`, `RunPublish`, and `RunLint` that implement each operational mode.

#### Data Model

`Program` has no instance state. The single static `Version` property reads the
assembly's `AssemblyInformationalVersionAttribute` at runtime, falling back to
`AssemblyVersion` or `"0.0.0"` if neither is available.

#### Key Methods

**`Main(string[] args)` (public static)** — First calls `HelpCommand.Default.TryRun(args, out exitCode)`. The `help`
command is not an option, so `Context.Create` would reject it; when the help command answers, `Main` returns its exit
code (see *Help Command* in the system design). Otherwise `Main` constructs a `Context` from command-line arguments,
calls `Run`, and returns `context.ExitCode`. Any exception for which `IsExpectedError` returns true is caught and
written to `Console.Error` as `Error: {message}`, returning exit code 1. Other exceptions are written as
`Unexpected error: {message}` and re-thrown to generate event-log entries.

**`IsExpectedError(Exception ex)` (internal static)** — Returns true for `ArgumentException`,
`InvalidOperationException`, `IOException` (and its subclasses), `UnauthorizedAccessException`,
`FormatException`, `InvalidDataException`, and `JsonException`; false otherwise. These failures come
from what the user supplied (arguments, files, or data), so they are reported as a plain error rather
than as a defect. YAML parser errors are not listed because `VersionMarkConfig`, the only unit that uses
SharpYaml, reports them itself; VersionMark makes no network calls. Stateless; no side effects.

**`Run(Context context)` (static)** — Implements the following priority-ordered dispatch:

| Priority | Condition | Action |
| ---------- | -------------------- | ---------------------------------------------------------------- |
| 1 | `context.Version` | Print version string and return |
| — | Print banner | Executed after priority 1; **skipped when lint is dispatched** |
| 2 | `context.Help` | Print usage and return |
| 3 | `context.Validate` | Run self-validation and return |
| 4 | `context.Lint` | Run lint mode and return |
| 5 | `context.Capture` | Run capture mode and return |
| 6 | `context.Publish` | Run publish mode and return |
| 7 | Default | Print placeholder message |

**`RunCapture(Context context)` (private static)** — Validates required arguments
(`--job-id`), resolves the default output file name (`versionmark-<job-id>.json`), loads
the configuration via `VersionMarkConfig.Load`, reports lint issues, calls
`VersionMarkConfig.FindVersions`, and saves the result with `VersionInfo.SaveToFile`.

**`RunPublish(Context context)` (private static)** — Validates required arguments (`--report`), resolves capture files
via `GlobMatcher.FindMatchingFiles`, loads each with `VersionInfo.LoadFromFile`, generates the report with
`MarkdownFormatter.Format`, creates the folder of the report file with `PathHelpers.CreateParentDirectory` when it does
not exist, and writes the report file as UTF-8 without a byte order mark (`PathHelpers.Utf8NoBom`). `RunCapture` and
`RunPublish` catch every failure for which `IsExpectedError` returns true (including `IOException` and
`UnauthorizedAccessException` from creating the output folder) and report it with `context.WriteError`, so `--silent`
and `--log` apply to it and the exit code is 1.

**`RunLint(Context context)` (private static)** — Resolves the configuration file path
(defaulting to `.versionmark.yaml` when `context.LintFile` is null), calls
`VersionMarkConfig.Load`, and reports all discovered issues via `result.ReportIssues`.

**`PrintHelp(Context context)` (private static)** — Writes the usage synopsis (including
`versionmark help [topic]`) and the options of every mode to the context output, and ends with
`HelpCommand.Default.Footer`, the pointer to the help command.

**`PrintBanner(Context context)` (private static)** — Writes the application name, version
string, and copyright line to the context output. Raises no exceptions; output is suppressed
automatically by `context.WriteLine` when `--silent` is set.

**`RunToolLogic(Context context)` (private static)** — Executes the default tool logic when
no specific operational mode flag is given. Currently prints a placeholder message; intended
to be replaced with the main tool implementation.

**`LoadVersionInfoFiles(List<string> jsonFiles)` (private static)** — Maps a list of JSON
file paths to `VersionInfo` instances by calling `VersionInfo.LoadFromFile` on each entry.
Throws `ArgumentException` (propagated from `LoadFromFile`) when a file cannot be read or
parsed.

#### Error Handling

| Condition | Behavior |
| ---------------------------------------- | -------------------------------------------------------------------- |
| `IsExpectedError` failure in capture or publish | `context.WriteError`; `ExitCode` set to 1 |
| `ArgumentException` or `InvalidOperationException` from `Context.Create` | Written to `Console.Error`; exit code `1` |
| Other `IsExpectedError` failure reaching `Main` | `Error: {message}` to stderr; exit code `1` |
| Unexpected exception from `Main` | Re-thrown to propagate as unhandled exception |
| First argument is `help` | `HelpCommand` answers; its exit code is returned without creating a `Context` |
| `--job-id` missing in capture mode | `context.WriteError`; return |
| `--report` missing in publish mode | `context.WriteError`; return |
| No files match glob patterns | `context.WriteError` listing the patterns; return |
| Lint errors found | `context.WriteError` per issue; `ExitCode` set to 1 |

Errors from `Context.Create` are written directly to `Console.Error` because no context object exists yet.

#### Dependencies

- `HelpCommand` (Cli subsystem) — answers the `help` command before the options are parsed, and
  supplies the footer that ends the usage text.
- `Context` (Cli subsystem) — command-line state and output routing.
- `VersionMarkConfig` (Configuration subsystem) — configuration loading and version capture.
- `VersionInfo` (Capture subsystem) — JSON serialization of captured versions.
- `MarkdownFormatter` (Publishing subsystem) — markdown report generation.
- `GlobMatcher` (Utilities subsystem) — glob-pattern resolution of capture files.
- `PathHelpers` (Utilities subsystem) — creates the folder of the report file.
- `Validation` (SelfTest subsystem) — self-validation test runner.

#### Callers

- `Main` is called by the .NET runtime as the application entry point.
- `Validation.RunCaptureTest`, `Validation.RunPublishTest`, `Validation.RunLintValidTest`,
  and `Validation.RunLintInvalidTest` call `Program.Run` re-entrantly for self-validation.
