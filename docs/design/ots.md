# OTS Integration Design

VersionMark consumes four runtime Off-The-Shelf (OTS) libraries:
**YamlDotNet**, **Microsoft.Extensions.FileSystemGlobbing**,
**DemaConsulting.TestResults**, and **DemaConsulting.HelpCards**. These runtime OTS items ship with
the tool: they are parts of the system in `docs/sysml2/model/ots.sysml`, and each unit that uses one
declares a dependency on it. The repository is also built, tested, and documented by OTS tools that
never ship (see *OTS Tools*). This document describes the overall integration strategy and provides a
cross-reference to the per-item design files.

## Integration Strategy

The runtime OTS items YamlDotNet, Microsoft.Extensions.FileSystemGlobbing,
DemaConsulting.TestResults, and DemaConsulting.HelpCards are each consumed only through a single
local unit that acts as an adapter boundary. No OTS type leaks beyond the unit that owns it:

| OTS Item | Consuming Unit | Subsystem |
| --- | --- | --- |
| YamlDotNet | VersionMarkConfig | Configuration |
| Microsoft.Extensions.FileSystemGlobbing | GlobMatcher | Utilities |
| DemaConsulting.TestResults | Validation | SelfTest |
| DemaConsulting.HelpCards | HelpCommand | Cli |

Restricting each OTS item to a single consuming unit minimizes the blast radius of an API
change during an upgrade: only the adapter unit needs to change. The test project also uses the
test helpers of DemaConsulting.HelpCards to validate the help cards and run their examples.

See the individual per-item design files for details of features used and initialization
requirements:

- See *YamlDotNet Integration Design*
- See *Microsoft.Extensions.FileSystemGlobbing Integration Design*
- See *DemaConsulting.TestResults Integration Design*
- See *DemaConsulting.HelpCards Integration Design*

## OTS Tools

OTS tools build, test, and document the tool but never ship. They are installed from
`.config/dotnet-tools.json` (xUnit from the test project) and invoked from `build.ps1`, `lint.ps1`,
`fix.ps1`, and the GitHub Actions workflow; they operate on the repository rather than on any in-house
unit, so no unit depends on them. They are parts of the `Toolchain` in `docs/sysml2/model/tools.sysml`,
and their requirements and verification evidence are in the `ots/tools/` folders:

![OTS Tools](ToolchainView.svg)

- BuildMark — build-notes documentation tool
- CanvasNet — diagram and image rendering tool
- FileAssert — document assertion tool
- LintMark — Markdown lint and auto-fix tool
- Pandoc — Markdown-to-HTML conversion tool
- ReqStream — requirements traceability tool
- ReviewMark — file review enforcement tool
- SarifMark — SARIF report conversion tool
- SbomMark — package SBOM generation and checking tool
- SonarMark — SonarCloud quality report tool
- SonarScanner — SonarCloud static analysis scanner
- SysML2Tools — architecture model validation and diagram rendering tool; see *SysML2Tools OTS Design*
- TextLint — spell-checking tool
- WeasyPrint — HTML-to-PDF conversion tool
- xUnit — unit-testing framework
- YamlLint — YAML lint and auto-fix tool

VersionMark itself is not an OTS tool of this repository. The pipeline lints `.versionmark.yaml` and captures and
publishes the tool versions with the VersionMark it has just built (self-hosting): `lint.ps1` runs the tool from the
local build output, and each CI job that captures or publishes versions installs the package built by the same run,
only from that run's build artifact, after its unit tests have passed, and self-validates it with `--validate` before
using it. No earlier release of VersionMark is pinned in `.config/dotnet-tools.json` or captured through
`.versionmark.yaml`; the build notes record the version being built.
