## SbomMark Verification

This document provides the verification evidence for the `SbomMark` OTS software item.
Requirements for this OTS item are defined in the SbomMark OTS Software Requirements document.

### Required Functionality

SbomMark embeds a CycloneDX 1.6 and an SPDX 2.3 SBOM in the tool package during `dotnet pack`, and its
`sbommark` command verifies that the SBOMs describe the files of the package and checks them against a
conformance profile. It also extracts the SBOMs as standalone files for the release assets, and writes the
dependency report, including the build-time components, for the Build Notes. The tool project states a reviewed
concluded license for every shipped third-party package with `SbomMarkConclude` items, so the SBOMs record those
licenses with the provenance `review`. A decoration file (`SbomMarkDecorationFile`) credits the author of Polyfill
as its supplier and manufacturer, whose nuspec names only "Polyfill", and records its source repository and a
description.

### Verification Approach

SbomMark is verified by three complementary layers of evidence. First, the CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`, exercising SbomMark's
built-in self-validation suite and recording the results for ReqStream.

Second, after `dotnet pack` the CI build job loops over the packages in
`src/DemaConsulting.VersionMark/bin/Release/*.nupkg` and, for each package it just built, runs
`dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`. Either command
exits with an error on any finding, so a package whose SBOMs do not match its files, or that lacks an NTIA 2021
minimum element, fails the build. An informational step also runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package; it reports the BSI TR-03183-2
status and never fails the job. The job then runs
`dotnet sbommark extract <package> --output src/DemaConsulting.VersionMark/bin/Release`, which fails the build
if the package embeds no SBOM.

Third, FileAssert checks the outputs. The CI build job runs
`dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark` after the extraction, which asserts
that the package contains exactly one CycloneDX 1.6 and one SPDX 2.3 SBOM at their standard paths, that the
CycloneDX SBOM lists the runtime packages that the tool ships, and that the extraction wrote exactly one
standalone SBOM of each format, named after the package, before the job uploads them for the release. The
documentation job runs `dotnet fileassert --results artifacts/fileassert-build-notes.trx build-notes`, which
asserts that the dependency report generated with `--build-dependencies` lists the build-time components.

### Test Scenarios

#### SbomMarkTool_GenerateBothFormats

**Scenario**: SbomMark self-validation generates the SBOMs of a package.

**Expected**: Writes both a CycloneDX and an SPDX document.

**Requirement coverage**: `VersionMark-OTS-SbomMark`.

#### SbomMarkTool_VerifyPackage

**Scenario**: SbomMark self-validation verifies a package against its embedded SBOMs.

**Expected**: Reports that the package matches its SBOMs.

**Requirement coverage**: `VersionMark-OTS-SbomMark`.

#### SbomMarkTool_ExtractSidecars

**Scenario**: SbomMark self-validation extracts the embedded SBOMs of a package as standalone files.

**Expected**: Writes the standalone CycloneDX and SPDX SBOMs of the package.

**Requirement coverage**: `VersionMark-OTS-SbomMark`.

#### SbomMarkTool_ReportDependencies

**Scenario**: SbomMark self-validation writes the dependency report of a package.

**Expected**: Writes the dependency report of the package as Markdown.

**Requirement coverage**: `VersionMark-OTS-SbomMark`.

#### SbomMark_PackageSboms

**Scenario**: After `dotnet pack`, FileAssert checks the entries of the tool package.

**Expected**: The package contains one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names CycloneDX and the
packages HelpCards, TestResults, YamlDotNet, and Microsoft.Extensions.FileSystemGlobbing, and one
`_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3.

**Requirement coverage**: `VersionMark-OTS-SbomMark`.

#### SbomMark_ExtractedSboms

**Scenario**: After `sbommark extract`, FileAssert checks the standalone SBOMs that the release attaches as
assets.

**Expected**: The package folder contains exactly one `DemaConsulting.VersionMark.*.cdx.json` file that names
CycloneDX and the package URL of the package, and exactly one `DemaConsulting.VersionMark.*.spdx.json` file that
names SPDX-2.3 and the package.

**Requirement coverage**: `VersionMark-OTS-SbomMark`.

#### SbomMark_ReportBuildDependencies

**Scenario**: After `sbommark report --build-dependencies`, FileAssert checks the dependency report that the
Build Notes include.

**Expected**: The report contains the Dependency Report title, the Shipped Components section, the
Build-Time and Development Dependencies section, and the build-time component `Microsoft.SourceLink.GitHub`.

**Requirement coverage**: `VersionMark-OTS-SbomMark`.

### Acceptance Criteria

N/A - Acceptance criteria are managed at the system integration level. This OTS item is considered
verified when the integration test scenarios that exercise its functionality pass in the CI
pipeline.
