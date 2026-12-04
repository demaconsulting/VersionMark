---
title: Command-line options
summary: Every option of the tool, and the order in which a run handles them.
aliases:
  - options
  - flags
tags:
  - reference
order: 2
see-also:
  - troubleshooting
  - configuration
examples:
  - name: usage
    kind: command
    language: shell
    description: Print the short usage text. It ends with a pointer to this help.
    content: '{{tool}} --help'
    expect: "Run '{{tool}} help' for topics and examples."
  - name: silent-log
    kind: command
    language: shell
    description: Hide the console output of a capture and keep it in a log file.
    content: '{{tool}} --silent --log versionmark.log --capture --job-id build'
  - name: missing-value
    kind: command
    language: shell
    description: An option without its value is an error. Exits 1.
    content: '{{tool}} --capture --job-id'
    exit: 1
    expect: '--job-id requires a job ID argument'
---
Every operation is an option, and options may come in any order. The only command is `{{tool}} help`, which must be
the first argument and takes topic names. Common runs:

```shell
{{tool}} --lint
{{tool}} --capture --job-id build
{{tool}} --publish --report versions.md
```

## Options

- -v, --version: Print only the version.
- -?, -h, --help: Print the short usage text.
- --silent: Hide console output. Errors still exit 1.
- --log FILE: Also write the output to a file, replacing it. A missing folder is created.
- --lint [FILE]: Check a configuration file, by default .versionmark.yaml ([[configuration]]).
- --capture: Capture tool versions ([[capture]]).
- --job-id ID: The id of the CI job. Required with --capture.
- --output FILE: The capture file. The default is versionmark-ID.json.
- --publish: Write a version report ([[publish]]).
- --report FILE: The Markdown report. Required with --publish.
- --report-depth N: First heading level of the report, 1 to 6. The default is --depth.
- --validate: Run the self-tests ([[self-validation]]).
- --results FILE: Write the self-test results as .trx or .xml. --result is an older name that still works.
- --depth N: Heading level of the self-test report, 1 to 6. The default is 1.
- -- NAMES: Tool names to capture, or file patterns to publish.

## Order

--version, when all arguments are valid, prints only the version and skips everything else. Otherwise the tool
prints a banner (not for a lint run), then handles the first of --help, --validate, --lint, --capture, and
--publish. Without any of them it prints only the banner and a placeholder text.

## Values

--lint takes the next argument as the file name unless it starts with `-`; without one it checks .versionmark.yaml.
Another option of the tool is never taken as a value, so --log --silent is a missing value. -- ends the options: the
rest of the line is tool names when --capture came before it, or file patterns when --publish did. Anywhere else --
is an error.

## Errors

An unknown argument, an option without its value, or a depth outside 1 to 6 prints `Error: ...` and exits 1 (example:
[[#missing-value]]). These errors are found before --silent and --log take effect, so they are always printed and
never logged. Errors found later, such as a results file that cannot be written, follow --silent and --log, and also
exit 1. A capture with --silent and --log writes its output to the log file only (example: [[#silent-log]]).

The help command is not an option and must be the first argument. --silent and --log do not apply to it, and an
unknown topic exits 2.
