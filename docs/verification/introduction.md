# Introduction

This document describes the verification design for the VersionMark .NET tool. It defines
how each requirement is verified through named test scenarios, providing traceability from
requirements to tests for regulatory review.

## Purpose

The purpose of this document is to:

- Define the verification approach for all in-house VersionMark software items
- Map every requirement to at least one named test scenario
- Identify what is tested at each level (system, subsystem, unit) and how
- Provide OTS verification evidence for all third-party components used
- Enable reviewers to confirm test completeness without reading implementation code

## Scope

This document covers verification of six in-house subsystems within the VersionMark system:

- The **Cli Subsystem**: argument parsing, program dispatch, and the built-in help via `Program`,
  `Context`, and `HelpCommand`
- The **Configuration Subsystem**: YAML configuration loading and validation via
  `VersionMarkConfig`, `ToolConfig`, and `LintIssue`
- The **Capture Subsystem**: tool version capture and JSON serialization via `VersionInfo`
- The **Publishing Subsystem**: markdown report generation via `MarkdownFormatter`
- The **SelfTest Subsystem**: built-in self-validation via `Validation`
- The **Utilities Subsystem**: glob-pattern file matching and safe path combination via
  `GlobMatcher` and `PathHelpers`

It also covers verification evidence for the following Off-The-Shelf (OTS) components:

- **DemaConsulting.HelpCards** - built-in help library (runtime)
- **DemaConsulting.TestResults** - TRX/JUnit result serialization library (runtime)
- **Microsoft.Extensions.FileSystemGlobbing** - glob-pattern file matching library (runtime)
- **YamlDotNet** - YAML parsing library (runtime)
- **BuildMark** - build notes generation tool
- **CanvasNet** - diagram and image rendering tool
- **FileAssert** - file content assertion tool
- **LintMark** - Markdown lint and auto-fix tool
- **Pandoc** - document conversion tool
- **ReqStream** - requirements traceability tool
- **ReviewMark** - code review enforcement tool
- **SarifMark** - SARIF report tool
- **SbomMark** - package SBOM generation and checking tool
- **SonarMark** - SonarCloud report tool
- **SonarScanner** - SonarCloud static analysis scanner
- **SysML2Tools** - SysML2 architecture modeling and diagram rendering tool
- **TextLint** - spell-checking tool
- **WeasyPrint** - HTML-to-PDF conversion tool
- **xUnit** - unit testing framework
- **YamlLint** - YAML lint and auto-fix tool

This document does not cover installation, end-user usage patterns, or CI/CD pipeline
configuration. Those topics are addressed in the VersionMark User Guide and the
VersionMark Requirements documents.

## Companion Artifact Structure

In-house items have parallel artifacts in the following locations:

- Requirements: `docs/reqstream/version-mark.yaml` for the system, with subsystem and unit
  requirements in paths such as `docs/reqstream/version-mark/cli.yaml` and
  `docs/reqstream/version-mark/cli/context.yaml`
- Design: `docs/design/version-mark.md` for the system, with subsystem and unit design
  documents in paths such as `docs/design/version-mark/cli.md` and
  `docs/design/version-mark/cli/context.md`
- Verification: `docs/verification/version-mark.md` for the system, with subsystem and unit
  verification documents in paths such as `docs/verification/version-mark/cli.md` and
  `docs/verification/version-mark/cli/context.md`
- Source: implementation files under `src/DemaConsulting.VersionMark/`, such as
  `src/DemaConsulting.VersionMark/Program.cs`,
  `src/DemaConsulting.VersionMark/Configuration/VersionMarkConfig.cs`, and
  `src/DemaConsulting.VersionMark/Utilities/PathHelpers.cs`
- Tests: verification evidence under `test/DemaConsulting.VersionMark.Tests/`, such as
  `test/DemaConsulting.VersionMark.Tests/ProgramTests.cs`,
  `test/DemaConsulting.VersionMark.Tests/Configuration/VersionMarkConfigTests.cs`, and
  `test/DemaConsulting.VersionMark.Tests/Utilities/PathHelpersTests.cs`

Runtime OTS items have artifacts in `docs/reqstream/ots/`, `docs/design/ots/`, and
`docs/verification/ots/`, for example `docs/verification/ots/yaml-dot-net.md`. OTS tools never ship
and have artifacts in the `ots/tools/` folders:

- Requirements: `docs/reqstream/ots/tools/`, for example `docs/reqstream/ots/tools/buildmark.yaml`
- Verification: `docs/verification/ots/tools/`, for example `docs/verification/ots/tools/buildmark.md`

Review-sets are defined in `.reviewmark.yaml`.

## References

- [VersionMark releases](https://github.com/demaconsulting/VersionMark/releases)
