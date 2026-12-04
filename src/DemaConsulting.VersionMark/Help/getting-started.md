---
title: Getting started
summary: Install the tool, capture tool versions, and publish a version report.
aliases:
  - start
  - quickstart
  - examples
tags:
  - tutorial
order: 1
see-also:
  - configuration
  - capture
  - publish
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository.
    content: |
      dotnet new tool-manifest
      dotnet tool install --local DemaConsulting.VersionMark
  - name: run-in-ci
    kind: snippet
    language: shell
    save-as: run-in-ci.sh
    description: Restore the manifest tools in CI, then run the tool.
    content: |
      dotnet tool restore
      dotnet {{tool}} --capture --job-id build
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: lint
    kind: command
    language: shell
    description: Check .versionmark.yaml in the current folder. Prints nothing when it has no issues.
    content: '{{tool}} --lint'
  - name: capture
    kind: command
    language: shell
    description: Run the configured commands and save the versions for the job 'build'.
    content: '{{tool}} --capture --job-id build'
    expect: 'Version information saved to versionmark-build.json'
  - name: publish
    kind: command
    language: shell
    description: Combine every versionmark-*.json file in the current folder into one report.
    content: '{{tool}} --publish --report versions.md'
    expect: 'Report successfully written to versions.md'
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the capture topic.
    content: '{{tool}} help capture'
    expect: '--job-id'
---
{{tool}} records which versions of the build tools each CI job used, and turns the records of all jobs into one
Markdown report for the build notes.

1. Install it in your repository as a local tool (needs the .NET 10 SDK or later). A local tool runs as
   `dotnet {{tool}}`, as in every command below:

   ```shell
   dotnet new tool-manifest
   dotnet tool install --local DemaConsulting.VersionMark
   ```

2. Write .versionmark.yaml in the folder the tool runs in. It lists each tool with the command that prints its
   version and a regular expression that finds the version (more in [[configuration]]). Check it; a file without
   issues prints nothing and exits 0:

   ```shell
   dotnet {{tool}} --lint
   ```

3. In each CI job, capture the versions under a job id. This one saves them to versionmark-build.json (more in
   [[capture]]):

   ```shell
   dotnet {{tool}} --capture --job-id build
   ```

4. Collect the capture files of all jobs in one folder and combine them into one report (more in [[publish]]):

   ```shell
   dotnet {{tool}} --publish --report versions.md
   ```

5. To show that the installed tool works on the build machine, run `dotnet {{tool}} --validate`
   ([[self-validation]]).

The other topics write commands as `{{tool}} ...`, the global form; with a local tool, start them with
`dotnet {{tool}}`. Print a topic with `{{tool}} help TOPIC`, find one with `{{tool}} help --search WORDS`, and add
--json to get any help answer as JSON.

## Install details

Skip `dotnet new tool-manifest` when .config/dotnet-tools.json already exists, and commit that file. In CI, set up
.NET 10 first when the runner has an older one (for example actions/setup-dotnet with `dotnet-version: 10.x`), then
restore the tools and run them with the `dotnet` prefix:

```shell
dotnet tool restore
dotnet {{tool}} --capture --job-id build
```

For one machine, install it globally with `dotnet tool install -g DemaConsulting.VersionMark` and run it as {{tool}},
without the `dotnet` prefix. A global {{tool}} and a local one can be different versions.
This help describes {{tool}} {{version}}.
