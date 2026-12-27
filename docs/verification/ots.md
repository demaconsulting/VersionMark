# OTS Verification

VersionMark uses several Off-The-Shelf (OTS) components. This section documents the
verification evidence for each OTS component. OTS components are third-party tools and
libraries not developed in-house. Their verification relies on the vendor's own quality
assurance and, where available, self-validation mechanisms provided by the tool itself.

For OTS tools that include a `--validate` flag, VersionMark's CI pipeline runs
self-validation and captures the results as TRX artifacts. For tools without a built-in
self-validation mode, verification is based on functional evidence produced during the
build and document generation pipeline.

Runtime OTS items (DemaConsulting.HelpCards, DemaConsulting.TestResults,
Microsoft.Extensions.FileSystemGlobbing, and YamlDotNet) ship with the tool and have their
verification documents in `ots/`. OTS tools never ship; their verification documents are in
`ots/tools/`.

## Verification Strategy

OTS components are divided into two verification categories based on whether the tool
provides a built-in self-validation mode.

Tools that expose a `--validate` flag are verified by invoking that flag directly in the
CI pipeline. The following tools fall into this category: BuildMark, CanvasNet, FileAssert, LintMark,
ReqStream, ReviewMark, SarifMark, SbomMark, SonarMark, SysML2Tools, TextLint, and YamlLint. Each tool's
self-validation exercises its own
internal logic and reports results in TRX format. xUnit is treated similarly: the
`dotnet test` run that executes the VersionMark test suite simultaneously validates that
xUnit itself is operating correctly.

Tools without a built-in self-validation mode are verified through functional evidence produced during the CI document
generation pipeline. PrintMark falls into this category. The CI pipeline generates nine document types — build notes,
code quality report, code review plan, code review report, design document, verification document, user guide,
requirements document, and trace matrix — and FileAssert asserts the content of each generated document. The
requirements document and the trace matrix are compiled twice, and the first-pass FileAssert result is the evidence
that ReqStream consumes. Successful FileAssert assertions confirm that PrintMark
compiled its documents correctly. SonarScanner has no self-validation either: after its `end` step, FileAssert asserts
that it wrote `.sonarqube/**/report-task.txt` with the identifier of the analysis task it submitted to SonarCloud.
SbomMark's self-validation covers SBOM generation, package verification, extraction, and the dependency report; the
build job additionally runs `sbommark verify`, `sbommark check`, and `sbommark extract` on the package it packs, and
FileAssert asserts that the package carries both the CycloneDX and the SPDX SBOM and that the extraction wrote one
standalone file of each format.

DemaConsulting.TestResults is verified through the SelfTest subsystem integration tests
that exercise TRX and JUnit serialization. Microsoft.Extensions.FileSystemGlobbing is
verified through the GlobMatcher unit tests that exercise glob-pattern file matching.
YamlDotNet is verified through the Configuration subsystem unit and integration tests that
exercise YAML parsing. DemaConsulting.HelpCards is verified through the HelpCommand unit tests
and the help integration tests.

## Qualification Evidence

The following evidence artifacts are collected during each CI run:

For tools with built-in self-validation (BuildMark, CanvasNet, FileAssert, LintMark, ReqStream,
ReviewMark, SarifMark, SbomMark, SonarMark, SysML2Tools, TextLint, YamlLint), the CI pipeline captures TRX
result files stored as pipeline
artifacts under the path `artifacts/{tool}-self-validation.trx`, where `{tool}` is the
lowercase tool name (for example, `artifacts/buildmark-self-validation.trx`).

For xUnit, evidence is provided by the TRX files produced by `dotnet test` across the
supported platform matrix (Windows, Linux, macOS × .NET 10, .NET 11), stored at
`artifacts/validation-{os}-{dotnet}.trx`.

For PrintMark, evidence is provided by the FileAssert TRX results that assert
the content of each of the generated PDF documents. These TRX files are captured
alongside the other self-validation artifacts and confirm that document compilation
completed successfully and produced output matching the expected structure and content. For
SonarScanner, evidence is provided by the FileAssert TRX results of the build job
(`artifacts/fileassert-sonarscanner-{os}.trx`). For SbomMark, evidence is also provided by the FileAssert TRX
results of the build job (`artifacts/fileassert-sbommark-{os}.trx`), alongside its self-validation TRX
(`artifacts/sbommark-self-validation-{os}.trx`).

For DemaConsulting.TestResults, evidence is provided by the SelfTest integration tests
that produce and assert TRX and JUnit XML files. For Microsoft.Extensions.FileSystemGlobbing,
evidence is provided by the GlobMatcher unit tests. For YamlDotNet, evidence is provided
by the Configuration subsystem unit and integration tests. For DemaConsulting.HelpCards,
evidence is provided by the HelpCommand unit tests, which validate the shipped cards with
warnings treated as errors, and by the integration tests that run the compiled tool with
`help` arguments and run every command example of the cards.

## Regression Approach

When an OTS component is upgraded to a new version, the full CI pipeline is re-run against
that version before the upgrade is accepted.

For tools with built-in self-validation (BuildMark, CanvasNet, FileAssert, LintMark, ReqStream,
ReviewMark, SarifMark, SbomMark, SonarMark, SysML2Tools, TextLint, YamlLint, xUnit), the corresponding
self-validation TRX must complete
with zero failures. Any failure in the TRX output blocks the upgrade until the root cause is
resolved.

For PrintMark, all FileAssert assertions on the generated document types
must pass. A failure in any FileAssert assertion indicates that a compilation step produced
unexpected output and must be investigated before the upgrade proceeds.

For DemaConsulting.TestResults, Microsoft.Extensions.FileSystemGlobbing, YamlDotNet, and
DemaConsulting.HelpCards, the relevant subsystem and unit tests must pass with zero failures
across all supported platform matrix combinations.

In addition to executing the pipeline, the release notes for the new version are reviewed
to identify any changes in behavior that may affect the features used by VersionMark or
its document generation workflow. Behavioral changes that affect used features are assessed
and, where necessary, addressed before the upgrade is approved.
