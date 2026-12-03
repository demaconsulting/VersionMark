## SonarScanner Verification

This document provides the verification evidence for the `SonarScanner` OTS software item.
Requirements for this OTS item are defined in the SonarScanner OTS Software Requirements document.

### Required Functionality

dotnet-sonarscanner wraps the CI build and test run with its `begin` and `end` steps, collects the analyzer
results and OpenCover coverage, and submits them to SonarCloud, whose quality gate SonarMark reports in the
Code Quality document.

### Verification Approach

SonarScanner has no self-validation, so it is verified by the evidence of its CI run. After the
`dotnet dotnet-sonarscanner end` step, the build job runs
`dotnet fileassert --results artifacts/fileassert-sonarscanner-{os}.trx sonarscanner`, which asserts that the
scanner wrote its `report-task.txt` file with the identifier of the analysis task it submitted to SonarCloud.

### Test Scenarios

#### SonarScanner_AnalysisSubmitted

**Scenario**: FileAssert checks `.sonarqube/**/report-task.txt` after the `end` step of the build job.

**Expected**: The file exists and contains `ceTaskId=`, the identifier of the submitted analysis task.

**Requirement coverage**: `VersionMark-OTS-SonarScanner-Analysis`.

### Acceptance Criteria

N/A - Acceptance criteria are managed at the system integration level. This OTS item is considered
verified when the integration test scenarios that exercise its functionality pass in the CI
pipeline.
