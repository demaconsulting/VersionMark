---
title: Capture tool versions
summary: Run the configured commands in a CI job and save the tool versions as JSON.
aliases:
  - job-id
  - json
tags:
  - reference
order: 4
see-also:
  - configuration
  - publish
examples:
  - name: all
    kind: command
    language: shell
    description: Capture every tool in .versionmark.yaml for the job 'build'.
    content: '{{tool}} --capture --job-id build'
    expect: 'Captured versions:'
  - name: some
    kind: command
    language: shell
    description: Capture only the tools named after --.
    content: '{{tool}} --capture --job-id build -- dotnet git'
    expect: 'Capturing 2 tool(s)...'
  - name: output
    kind: command
    language: shell
    description: Save the capture under another file name.
    content: '{{tool}} --capture --job-id build --output versions.json'
    expect: 'Version information saved to versions.json'
  - name: no-job-id
    kind: command
    language: shell
    description: A capture without a job id. Exits 1.
    content: '{{tool}} --capture'
    exit: 1
    expect: 'Error: --job-id is required for capture mode'
  - name: unknown-tool
    kind: command
    language: shell
    description: A tool name that the configuration does not list. Exits 1.
    content: '{{tool}} --capture --job-id build -- node'
    exit: 1
    expect: "Error: Tool 'node' not found in configuration"
---
--capture runs the command of each tool in .versionmark.yaml in the current folder ([[configuration]]), finds its
version with the regular expression, and saves the versions of one CI job as JSON:

```shell
{{tool}} --capture --job-id build
```

The console lists the captured versions and ends with `Version information saved to versionmark-build.json`.
--job-id is required (example: [[#no-job-id]]).

## Choose the tools

Tool names after -- limit the capture to those tools:

```shell
{{tool}} --capture --job-id build -- dotnet git
```

A name that the file does not list is an error (example: [[#unknown-tool]]). When one tool fails, nothing is saved.

## Output file

The default file is versionmark-ID.json in the current folder, where ID is the value of --job-id; --output FILE
chooses another (example: [[#output]]). An existing file is overwritten, and a missing folder is created. The file
is indented JSON with two properties: JobId, the value of --job-id, and Versions, which maps each tool name to its
version:

```json
{
  "JobId": "build",
  "Versions": {
    "dotnet": "10.0.100",
    "git": "2.43.0"
  }
}
```

## Jobs

Give every CI job its own job id, such as the operating system or the build configuration, and upload the capture
file as a build artifact. A later job downloads all of them and publishes the report ([[publish]]).

## Errors

Issues in the configuration file are printed first, and errors stop the capture. A command that fails, or output
that the expression does not match, stops the capture with an error ([[troubleshooting]]).
