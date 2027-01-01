# VersionMark

![VersionMark Structure](VersionMarkSystemView.svg)

## Architecture

VersionMark is structured as a single system comprising six subsystems. There is no
system-level code — the system is a collection of subsystems and units.

```mermaid
graph TD
    Cli["Cli Subsystem\n(Program, Context, HelpCommand)"]
    Configuration["Configuration Subsystem\n(VersionMarkConfig, ToolConfig, LintIssue)"]
    Capture["Capture Subsystem\n(VersionInfo)"]
    Publishing["Publishing Subsystem\n(MarkdownFormatter)"]
    SelfTest["SelfTest Subsystem\n(Validation)"]
    Utilities["Utilities Subsystem\n(GlobMatcher, PathHelpers)"]

    Cli --> Configuration
    Cli --> Capture
    Cli --> Publishing
    Cli --> SelfTest
    Cli --> Utilities
    SelfTest --> Capture
    SelfTest --> Utilities
    Publishing --> Capture
    Capture --> Utilities
```

| Subsystem | Units | Responsibility |
| --------------- | ------------------------------------------ | ----------------------------------------------------- |
| Cli | Program, Context, HelpCommand | Argument parsing, mode dispatch, output routing, built-in help |
| Configuration | VersionMarkConfig, ToolConfig, LintIssue | YAML config loading, validation, version capture |
| Capture | VersionInfo | JSON serialization of captured version data |
| Publishing | MarkdownFormatter | Markdown report generation from captured data |
| SelfTest | Validation | Built-in self-verification of all operational modes |
| Utilities | GlobMatcher, PathHelpers | Glob-pattern matching and safe path combination |

The tool operates in four distinct modes, selected by command-line flags:

| Mode | Flag | Description |
| ---------- | -------------- | ---------------------------------------------------------- |
| Capture | `--capture` | Runs configured commands and saves versions to JSON |
| Publish | `--publish` | Reads JSON files and generates a markdown version report |
| Lint | `--lint` | Validates the `.versionmark.yaml` configuration file |
| Validate | `--validate` | Runs built-in self-verification tests |

In addition, the `help` command, given as the first argument, is answered by `HelpCommand`
(Cli Subsystem) from the built-in help cards before the mode flags are parsed (see *Help Command*).

### Inter-Subsystem Interactions

The subsystems interact as follows during the four operational modes.

#### Capture Mode

1. The Cli Subsystem (Program) parses arguments and calls `RunCapture`.
2. `RunCapture` uses the Configuration Subsystem to load `.versionmark.yaml` and call
   `FindVersions`, which executes shell commands and extracts version strings.
3. The result is saved to disk by `VersionInfo.SaveToFile` (Capture Subsystem).

#### Publish Mode

1. The Cli Subsystem (Program) parses arguments and calls `RunPublish`.
2. `RunPublish` uses `GlobMatcher.FindMatchingFiles` (Utilities Subsystem) to resolve glob
   patterns into a concrete list of JSON file paths.
3. The Capture Subsystem loads each JSON file via `VersionInfo.LoadFromFile`.
4. The Publishing Subsystem (`MarkdownFormatter.Format`) converts the loaded records into
   a markdown string, which is written to the report file.

#### Lint Mode

1. The Cli Subsystem (Program) calls `RunLint`, which resolves the config file path,
   defaulting to `.versionmark.yaml`.
2. `RunLint` delegates to `VersionMarkConfig.Load`, which validates the YAML structure and
   returns a `VersionMarkLoadResult` containing all `LintIssue` records found.
3. `RunLint` calls `result.ReportIssues` to write all issues to the context. When no issues
   are found, no console output is produced — consistent with the integration tests asserting
   `string.IsNullOrEmpty(output)` for a clean lint run.

#### Validate Mode

1. The Cli Subsystem (Program) calls `Validation.Run`.
2. The SelfTest Subsystem exercises capture, publish, and lint modes end-to-end,
   using `PathHelpers` to safely construct paths inside a temporary directory.

The self-validation suite includes the following named tests:

| Test Name | What it Verifies |
| --- | --- |
| `VersionMark_CapturesVersions` | Capture mode correctly runs commands and saves version JSON |
| `VersionMark_GeneratesMarkdownReport` | Publish mode correctly reads JSON and produces a markdown report |
| `VersionMark_LintPassesForValidConfig` | Lint mode passes for a valid `.versionmark.yaml` configuration |
| `VersionMark_LintReportsErrorsForInvalidConfig` | Lint mode reports errors for an invalid configuration |

## External Interfaces

**Command-line arguments**: The primary input interface for all operational modes.

- *Type*: CLI (POSIX-style flags).
- *Role*: Consumer — VersionMark reads arguments from the OS process argument array.
- *Contract*: Parsed by `Context.Create`; mode flags (`--capture`, `--publish`, `--lint`,
  `--validate`) select the operational mode; `--` separates mode-specific positional
  arguments (tool names for capture, glob patterns for publish).
- *Constraints*: Unknown flags cause `ArgumentException`, and so does one of the tool's own
  option names given as the value of another option (for example `--log --silent`). The full
  flag set is defined in the Cli Subsystem design. The `help` command is accepted as the first
  argument (see *Help Command*).
  *Error reporting and `--silent`/`--log`*: argument errors, and a log file that cannot be
  opened, are found while the `Context` is being created, before `--silent` and `--log` take
  effect, so they are always printed to stderr and never logged. Every error found after that
  is reported through `Context.WriteError`: `--silent` hides it from the console, `--log`
  records it, and the exit code is 1 either way. An expected failure that escapes to
  `Program.Main` (an argument, operation, file-system, or bad-data exception) is printed to
  stderr as `Error: {message}` like an argument error, with exit code 1.

**Help Command**: Built-in help, answered from help cards embedded in the tool assembly.

- *Type*: CLI
- *Role*: Provider (the tool answers the `help` command from the shell)
- *Contract*: `versionmark help` prints the topic index and `versionmark help <topic>` prints a
  topic card with its examples; HelpCards adds `--example`, `--search`, and `--json`. Returns exit
  code 0 for success, 2 for a wrong help argument or an unknown topic, and 70 for a defective card
  catalog.
- *Constraints*: `help` must be the first argument. It is answered before the options are parsed,
  so `--silent` and `--log` do not apply and no banner is printed.

**`.versionmark.yaml`**: The tool configuration file.

- *Type*: File (YAML, UTF-8).
- *Role*: Consumer — VersionMark reads this file in capture and lint modes.
- *Contract*: Must contain a `tools` mapping with at least one entry. Each tool entry must
  have a `command` and a `regex` with a named `version` capture group. OS-specific overrides
  (`command-win`, `regex-linux`, etc.) are optional.
- *Constraints*: File must exist when capture or lint mode is invoked. Validation issues are
  reported with file name and line/column location.

**`versionmark-<id>.json`**: Capture output / publish input file.

- *Type*: File (JSON indented UTF-8, no byte order mark).
- *Role*: Provider (written by capture mode) and Consumer (read by publish mode).
- *Contract*: Contains `JobId` (string) and `Versions` (object mapping tool names to version
  strings). Property names match C# property names directly. Default filename is
  `versionmark-<job-id>.json`; overridden with `--output`. The folder of the file is created when it
  does not exist.
- *Constraints*: Written by capture mode; read by publish mode. Overwritten if already exists. Written without a
  byte order mark (RFC 8259 section 8.1), but a file that starts with one, as written by VersionMark 2.1.1 and
  earlier, is still read.

**`<report>.md`**: Markdown version report.

- *Type*: File (Markdown UTF-8, no byte order mark).
- *Role*: Provider — written by publish mode.
- *Contract*: Contains a `Tool Versions` section with markdown bullet items. Heading level
  controlled by `--report-depth` (default: value of `--depth`, which defaults to `1`).
  Conflicting versions across jobs are listed with contributing job IDs in parentheses. The folder
  of the file is created when it does not exist.
- *Constraints*: Requires `--report` flag. Overwritten if the file already exists.

**`<log>.log`**: Optional log file.

- *Type*: File (plain text UTF-8, no byte order mark, auto-flush).
- *Role*: Provider — optionally written when `--log <file>` is specified.
- *Contract*: Contains the same output as stdout, including error messages. Its folder is created
  when it does not exist.
- *Constraints*: Created or overwritten when `--log` is specified; absent otherwise. A folder that
  cannot be created, or a file that cannot be opened, is an error with exit code 1.

**`<results>.trx` / `<results>.xml`**: Optional validation results file.

- *Type*: File (TRX XML or JUnit XML UTF-8, no byte order mark).
- *Role*: Provider — optionally written when `--results <file>` is specified in validate mode.
- *Contract*: `.trx` extension → TRX format (MSTest compatible); `.xml` extension → JUnit
  XML format. Other extensions produce an error via `context.WriteError`. The folder of the file is
  created when it does not exist.
- *Constraints*: Only written when `--validate` is also specified. A folder that cannot be created,
  or a file that cannot be written, is reported through `context.WriteError` with exit code 1.

**Shell environment**: OS command execution for version capture.

- *Type*: OS shell.
- *Role*: Consumer — VersionMark invokes the OS shell to execute tool commands.
- *Contract*: `cmd.exe /c` on Windows; `/bin/sh -c` on Linux and macOS. Commands and
  regex patterns are defined in `.versionmark.yaml`. stdout and stderr are captured
  asynchronously to prevent pipe deadlock.
- *Constraints*: Non-zero exit code from a shell command raises `InvalidOperationException`.

**Console (`stdout`)**: Standard output for progress and tool version messages.

- *Type*: Console (plain text).
- *Role*: Provider — VersionMark writes to stdout.
- *Contract*: Progress messages, captured versions, and report confirmation are written here.
- *Constraints*: All stdout output is suppressed when `--silent` is specified.

**Console (`stderr`)**: Standard error for error messages.

- *Type*: Console (plain text, red).
- *Role*: Provider — VersionMark writes to stderr.
- *Contract*: Error messages always written in red. When source location is known (e.g. a
  lint issue), the message is prefixed as `filename(line,column): error: description`.
- *Constraints*: Errors reported through the context are suppressed when `--silent` is set; callers
  detect failures via the process exit code. Argument errors are always printed (see *Error
  reporting* under *Command-line arguments*).

## Dependencies

- **SharpYaml** — YAML parsing of `.versionmark.yaml`; see *SharpYaml
  Integration Design* for details.
- **Microsoft.Extensions.FileSystemGlobbing** — glob-pattern file matching in publish mode;
  see *Microsoft.Extensions.FileSystemGlobbing Integration Design* for details.
- **DemaConsulting.TestResults** — TRX and JUnit XML serialization of self-validation
  results; see *DemaConsulting.TestResults Integration Design* for details.
- **DemaConsulting.HelpCards** — loading, validation, and serving of the built-in help cards
  for the `help` command; see *DemaConsulting.HelpCards Integration Design* for details.

## Risk Control Measures

N/A — VersionMark is a build-tool and reporting aid with no patient-safety,
financial-transaction, or safety-critical responsibilities. No software item segregation
for risk control purposes is required.

## Data Flow

**Help** (user invokes `versionmark help [topic]`):

```text
Command-line args
      ↓
  HelpCommand.TryRun (Cli)   first argument is 'help': builds the card catalog
      ↓
  topic index or topic card written to the console; exit code returned
```

When the first argument is not `help`, `HelpCommand.TryRun` returns at once without building
the catalog, and the flows below apply.

**Capture mode** (user invokes `versionmark --capture --job-id <id>`):

```text
Command-line args
      ↓
  Context (Cli)            parses flags and arguments
      ↓
  VersionMarkConfig.Load   reads and validates .versionmark.yaml
      ↓
  VersionMarkConfig.FindVersions   executes shell commands via OS shell
      ↓
  VersionInfo.SaveToFile   writes versionmark-<id>.json to disk
```

**Publish mode** (user invokes `versionmark --publish --report <file> -- <patterns>`):

```text
Command-line args
      ↓
  Context (Cli)                   parses flags and glob patterns
      ↓
  GlobMatcher.FindMatchingFiles   resolves patterns to JSON file paths
      ↓
  VersionInfo.LoadFromFile (×N)   deserializes each JSON file
      ↓
  MarkdownFormatter.Format        consolidates versions into markdown string
      ↓
  <report>.md written to disk
```

**Lint mode** (user invokes `versionmark --lint [<file>]`):

```text
Command-line args
      ↓
  Context (Cli)            parses flags and optional config path
      ↓
  VersionMarkConfig.Load   validates .versionmark.yaml; collects LintIssue records
      ↓
  LintIssue.ReportIssues   writes issues to stdout/stderr
```

**Validate mode** (user invokes `versionmark --validate`):

```text
Command-line args
      ↓
  Context (Cli)
      ↓
  Validation.Run   exercises capture, publish, and lint modes in temp directories
      ↓
  results summary + optional TRX/JUnit file
```

## Design Constraints

| Constraint | Value / Description |
| -------------------------- | ---------------------------------------------------------------------------------- |
| Target frameworks | .NET 10, .NET 11 (multi-targeted) |
| Supported platforms | Windows, Linux, macOS |
| Shell execution | `cmd.exe /c` on Windows; `/bin/sh -c` on Linux and macOS |
| Nullable reference types | Enabled; all public APIs annotated |
| Warnings as errors | Enabled; build fails on any warning |
| Distribution | NuGet global tool (`dotnet tool install -g DemaConsulting.VersionMark`) |
| No network access | No network calls at runtime; all I/O is local file system and shell |
| Regex timeout | User-supplied regex patterns have a 1-second evaluation timeout |
| Output folders | Every output file path goes through `PathHelpers.CreateParentDirectory` before it is written |
