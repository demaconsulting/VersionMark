### Validation

#### Verification Approach

The `Validation` unit implements the self-test suite that runs during `--validate`. It
exercises capture, publish, and lint workflows end-to-end inside a temporary directory and
writes results to a TRX or JUnit XML file. Tests are in `SelfTest/SelfTestTests.cs`. The
internal test names used by `Validation` are `VersionMark_CapturesVersions`,
`VersionMark_GeneratesMarkdownReport`, `VersionMark_LintPassesForValidConfig`, and
`VersionMark_LintReportsErrorsForInvalidConfig`; these appear in results files and serve
as platform-level traceability evidence. Tests use a temporary directory for results files
and intermediate artifacts. No external mocks are required.

#### Test Environment

N/A - standard test environment. Tests create temporary directories during setup and clean
them up afterwards.

#### Acceptance Criteria

- All unit tests for `Validation` pass with zero failures across all supported OS and
  .NET version matrix combinations (Windows, Linux, macOS x .NET 10, .NET 11).
- Every requirement for the `Validation` unit is covered by at least one named test
  scenario.

#### Test Scenarios

**SelfTest_Run_WithResultsFlag_WritesResultsFile**: A full validation run with `--results`
writes a TRX file containing all internal test results, verifying that the `Validation`
class exercises all four self-test scenarios: `VersionMark_CapturesVersions`,
`VersionMark_GeneratesMarkdownReport`, `VersionMark_LintPassesForValidConfig`, and
`VersionMark_LintReportsErrorsForInvalidConfig`. This scenario is tested by
`SelfTest_Run_WithResultsFlag_WritesResultsFile`.

**SelfTest_Run_WithResultsXmlFlag_WritesJUnitResultsFile**: A full validation run with a
JUnit results flag writes a JUnit XML file containing all internal test results. This
scenario is tested by `SelfTest_Run_WithResultsXmlFlag_WritesJUnitResultsFile`.

**SelfTest_Run_WithDepthTwo_WritesHashHashHeader**: Running validation with depth 2 produces
a `##` heading level in the validation output. This scenario is tested by
`SelfTest_Run_WithDepthTwo_WritesHashHashHeader`.

**SelfTest_Run_ResultsInMissingFolder_CreatesFolder**: `--results` in a folder that does not exist writes the results
file after the folder is created, with exit code 0. This scenario is tested by
`SelfTest_Run_ResultsInMissingFolder_CreatesFolder`.

**SelfTest_Run_ResultsFolderIsFile_ReportsError**: A results folder that cannot be created is reported as
`Error: Failed to write results file:` with exit code 1. This scenario is tested by
`SelfTest_Run_ResultsFolderIsFile_ReportsError`.

**SelfTest_Run_WithResultsFlag_WritesResultsFileWithoutByteOrderMark**: The TRX and JUnit XML results files do not
start with the `EF BB BF` byte order mark. This scenario is tested by
`SelfTest_Run_WithResultsFlag_WritesResultsFileWithoutByteOrderMark`.

**SelfTest_WriteInformationTable_LongValue_AllLinesSameWidth**: With a value longer than 50 characters, the header, the
separator, and every row of the information table have the same width. This scenario is tested by
`SelfTest_WriteInformationTable_LongValue_AllLinesSameWidth`.
