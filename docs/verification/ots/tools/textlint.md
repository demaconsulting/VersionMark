## TextLint Verification

This document provides the verification evidence for the `TextLint` OTS software item.
Requirements for this OTS item are defined in the TextLint OTS Software Requirements document.

### Required Functionality

DemaConsulting.TextLint.Tool spell-checks the files configured in `.textlint.yaml` and accepts the
technical terms of its dictionary. `lint.ps1` runs it in the CI quality-checks job, so a successful
pipeline run is evidence that the repository passed the spelling check.

### Verification Approach

The quality-checks job runs `dotnet textlint --validate --results artifacts/textlint-self-validation.trx`,
exercising the tool's built-in self-validation suite and recording the results for ReqStream. The same job
then runs `lint.ps1 -All`, which spell-checks the repository and fails the build on any reported issue.

### Test Scenarios

#### TextLintTool_CheckCleanFile

**Scenario**: Self-validation checks a correctly spelled file.

**Expected**: No issue is reported.

**Requirement coverage**: `VersionMark-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckMisspelling

**Scenario**: Self-validation checks a file with a misspelled word.

**Expected**: The misspelling is reported.

**Requirement coverage**: `VersionMark-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckSettingsFile

**Scenario**: Self-validation checks files with a settings file.

**Expected**: The settings file is read and applied.

**Requirement coverage**: `VersionMark-OTS-TextLint-SpellCheck`.

#### TextLintTool_CheckTechnicalTerms

**Scenario**: Self-validation checks a file containing configured technical terms.

**Expected**: The words of the technical-term dictionary are accepted.

**Requirement coverage**: `VersionMark-OTS-TextLint-SpellCheck`.

### Acceptance Criteria

N/A - Acceptance criteria are managed at the system integration level. This OTS item is considered
verified when the integration test scenarios that exercise its functionality pass in the CI
pipeline.
