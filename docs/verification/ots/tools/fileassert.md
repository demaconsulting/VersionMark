## FileAssert

### Verification Approach

FileAssert is an OTS tool developed by DEMA Consulting that asserts the content of
generated files against expected patterns. VersionMark uses FileAssert in its CI/CD
pipeline to verify that generated documents (PDF and other output types) are
produced correctly and contain the expected content.

FileAssert is verified through two mechanisms. First, the CI pipeline runs
`dotnet fileassert --validate --results artifacts/fileassert-self-validation.trx`, which
executes FileAssert's internal test suite and writes results to a TRX file. Second,
FileAssert is exercised in CI by asserting the content of each of the nine generated
document types (build notes, code quality report, code review plan, code review report,
design document, verification document, user guide, requirements document, and trace matrix).
A passing CI run with all
FileAssert assertions provides functional evidence that FileAssert is operating correctly.

### Test Environment

N/A — FileAssert is an OTS tool verified through the GitHub Actions CI pipeline. No
additional test environment configuration is required beyond a successful CI workflow run
with the FileAssert tool installed and the document artifacts produced by PrintMark.

### Acceptance Criteria

The self-validation TRX (`artifacts/fileassert-self-validation.trx`) must be produced and
contain zero failed tests. All document-assertion TRX files
(`artifacts/fileassert-build-notes.trx`, `artifacts/fileassert-code-quality.trx`,
`artifacts/fileassert-code-review.trx`, `artifacts/fileassert-design.trx`,
`artifacts/fileassert-verification.trx`, `artifacts/fileassert-user-guide.trx`,
`artifacts/fileassert-requirements.trx`, and `artifacts/fileassert-requirements-final.trx`) must be
produced and contain zero failed tests.

### Test Scenarios

**FileAssertSelfValidation**: The CI pipeline runs
`dotnet fileassert --validate --results artifacts/fileassert-self-validation.trx`, which
executes FileAssert's internal test suite. The TRX file must be produced and contain no
failed tests. This scenario is verified by `artifacts/fileassert-self-validation.trx`.
This scenario corresponds to test IDs `FileAssert_VersionDisplay` and
`FileAssert_HelpDisplay` in the requirements traceability matrix.

**FileAssertFunctionalEvidence**: The CI pipeline runs FileAssert assertions on each of
the nine generated document types (PDF). All assertions must pass, confirming
that FileAssert is evaluating file content correctly in the CI environment. This scenario
is verified by `artifacts/fileassert-build-notes.trx` (test `PrintMark_BuildNotesPdf`),
`artifacts/fileassert-code-quality.trx` (test `PrintMark_CodeQualityPdf`),
`artifacts/fileassert-code-review.trx` (tests `PrintMark_ReviewPlanPdf` and
`PrintMark_ReviewReportPdf`), `artifacts/fileassert-design.trx` (test `PrintMark_DesignPdf`),
`artifacts/fileassert-verification.trx` (test `PrintMark_VerificationPdf`),
`artifacts/fileassert-user-guide.trx` (test `PrintMark_UserGuidePdf`), and
`artifacts/fileassert-requirements.trx` (tests `PrintMark_RequirementsPdf` and
`PrintMark_TraceMatrixPdf`, the first-pass results that ReqStream consumes).
