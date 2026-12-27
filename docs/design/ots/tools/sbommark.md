## SbomMark

### Purpose

SbomMark (`DemaConsulting.SbomMark.MSBuild` and `DemaConsulting.SbomMark.Tool`) is chosen to give the
tool package its software bill of materials (SBOM): a CycloneDX 1.6 and an SPDX 2.3 document that
describe the package, the components it contains, and the files it ships. Consumers of the package
can use them to inventory its dependencies and match them against vulnerability data. The tool ships
the runtime packages it references (HelpCards, TestResults, YamlDotNet, and the globbing library)
together with their transitive dependencies, so the SBOMs list each of them; the build-time packages
are listed only as components that do not ship.

### Features Used

- Generation of the SBOMs during `dotnet pack`, embedded in the package at
  `_manifest/cyclonedx_1.6/manifest.cdx.json` and `_manifest/spdx_2.3/manifest.spdx.json`
- Package verification (`sbommark verify`), which compares every file of the package with the files
  that the SBOM lists
- Conformance checking (`sbommark check --profile ntia-2021`), which evaluates the SBOM against the
  NTIA 2021 minimum elements
- Extraction (`sbommark extract`), which writes the embedded SBOMs as standalone files that carry the
  SHA-512 of the package, for the release assets
- The dependency report (`sbommark report`), which lists the shipped and the build-time components for
  the Build Notes
- Built-in self-validation suite (`--validate`)

### Integration Pattern

The MSBuild extension is a build-time package reference of the tool project
(`PrivateAssets="all"`), so it never becomes a dependency of the tool package. The identity of the
package in the SBOM comes from the nuspec of the package, and its supplier defaults to the package
authors. The tool project sets `SbomMarkConformance` to `ntia-2021`, so that `dotnet pack` evaluates
the same conformance profile as the CI gate. It also sets `SbomMarkRandomIdentity` to `true` and
`SbomMarkNamespaceBaseUri` to `https://github.com/demaconsulting/VersionMark/sbom`, so that every pack
gives its SBOMs a random SPDX document namespace and CycloneDX serial number under a namespace base
that the project owns: the default identity, derived from the package name and version, would be
shared by the different packages of the three CI operating systems and by every rebuild of a version.
The project lists `SBM3046` and `SBM3049` in `WarningsNotAsErrors`, so that a stale license review stays
a visible warning and does not fail a dependency bump. The project states reviewed license conclusions
for the shipped third-party packages with `SbomMarkConclude` items and credits the author of Polyfill
through the decoration file `sbom-decoration.yaml`.

The `sbommark` command is also consumed as a dotnet tool restored from the tool manifest. The CI
build job runs `dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`
before the packing. After `dotnet pack` it loops over the packages in
`src/DemaConsulting.VersionMark/bin/Release/*.nupkg` and, for each one, runs
`dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`, which fail
the build on any finding. A further informational step runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package and never fails the job.
The build job then runs
`dotnet sbommark extract <package> --output src/DemaConsulting.VersionMark/bin/Release` for each package,
and `dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`, which asserts that the
package contains both SBOMs and that the extraction wrote one `DemaConsulting.VersionMark.<version>.cdx.json`
and one `.spdx.json`, and stores the results as OTS evidence. The job uploads the two files with the
package, so that the release attaches them as assets. The documentation job runs
`dotnet sbommark report <package> --depth 1 --dependencies all --group license --build-dependencies` on
the package of the Windows build and includes the result in the Build Notes; its FileAssert
`build-notes` assertions check that the report lists the build-time components. Each invocation is a single
process call with no persistent state.
