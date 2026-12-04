---
title: Errors and exit codes
summary: What the exit codes mean, and how to fix the common error messages.
aliases:
  - errors
  - exit-codes
tags:
  - troubleshooting
order: 7
see-also:
  - command-line
  - configuration
  - capture
  - publish
examples:
  - name: unknown-option
    kind: command
    language: shell
    description: An unknown argument. Exits 1.
    content: '{{tool}} --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: silent-error
    kind: command
    language: shell
    description: An argument error is printed even with --silent. Exits 1.
    content: '{{tool}} --silent --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: separator
    kind: command
    language: shell
    description: The -- separator without --capture or --publish before it. Exits 1.
    content: '{{tool}} -- dotnet'
    exit: 1
    expect: 'The -- separator is only valid in capture or publish mode'
  - name: unknown-topic
    kind: command
    language: shell
    description: A help topic that does not exist. Exits 2.
    content: '{{tool}} help no-such-topic'
    exit: 2
    expect: "Unknown help card 'no-such-topic'"
---
Read the exit code first, then find the message you see below and apply the fix after it.

- 0: Success, also for a lint run with warnings only.
- 1: An error, a lint error, or a failed self-test.
- 2: A wrong help argument or an unknown help topic.

## Messages

- `--job-id is required for capture mode`: Add --job-id ID ([[capture]]).
- `Configuration file not found`: --capture reads .versionmark.yaml in the current folder. Run the tool there.
- `Failed to parse YAML file`: The file is not valid YAML. The message gives the line and column.
- `must contain a named 'version' capture group`: Add `(?<version>...)` to the expression ([[configuration]]).
- `Tool 'NAME' not found in configuration`: A name after -- is not a key under tools.
- `Failed to run command`: The command exited with an error or could not start. Run it by hand in the same folder;
  the message shows its error output.
- `Failed to extract version`: The expression does not match the output of the command. Run the command by hand and
  compare.
- `No default command specified`: The tool has only commands for other operating systems. Add `command`.
- `No default regex specified`: The tool has only expressions for other operating systems. Add `regex`.
- `--report is required for publish mode`: Add --report FILE ([[publish]]).
- `No JSON files found matching patterns`: No capture file is in the current folder, or the patterns are wrong.
- `Failed to parse JSON file`: A capture file is not valid JSON. Capture it again.
- `Failed to open log file`: The folder of --log cannot be created (a file has its name) or the file is locked.
- `Unsupported argument`: A misspelled option, a stray value, or a help command that is not the first
  argument. Check the spelling against [[command-line]] (example: [[#unknown-option]]).
- `The -- separator is only valid in capture or publish mode`: Put --capture or --publish before -- (example:
  [[#separator]]).
- `Unknown help card`: The topic does not exist. The message lists the topics (example: [[#unknown-topic]]).

A line `Unexpected error: ...` means a defect in the tool; please report it.

## Silent runs and the log file

Errors are printed to standard error and set the exit code. Errors found during a run, such as a failed command, are
hidden by --silent and kept in the --log file. Errors in the arguments, and a log file that cannot be opened, are
found before the run starts: they are always printed and never reach the log file (example: [[#silent-error]]).
