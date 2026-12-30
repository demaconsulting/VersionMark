## SharpYaml

### Verification Approach

`SharpYaml` is an OTS YAML parsing library. The Configuration subsystem uses it to parse `.versionmark.yaml` files
inside `VersionMarkConfig.Load`. All YAML node traversal, type checking, and source-location extraction performed
during configuration loading and linting depend on this library.

`SharpYaml` is a runtime dependency on the critical path of every configuration load, so it is verified by
transitive evidence from the Configuration unit tests rather than by a dedicated OTS test project: the tests parse
real YAML text with the real library, and each scenario below names a specific test whose outcome can only be
correct if the library behaves as required. SharpYaml is not mocked anywhere in the tests. A passing run of those
tests across all supported OS and .NET version matrix combinations confirms that SharpYaml is functioning correctly
in each environment, and satisfies all three requirements. The version is a plain (minimum) version, so an upgrade
that changes a behavior fails these tests first and is then reviewed against the evidence below.

### Test Scenarios

**SharpYaml_ParsesValidConfig**: `VersionMarkConfig.Load` with a well-formed YAML file returns a non-null `Config`
and no error issues, confirming that SharpYaml parses valid YAML input. This scenario is verified by
`VersionMarkConfig_Load_ValidConfig_ReturnsConfig` (requirement `VersionMark-OTS-SharpYaml-ParseYaml`).

**SharpYaml_ResolvesAnchorsAndAliases**: A mapping and a scalar are each anchored and reused through an alias, and
every tool has the aliased values, confirming that SharpYaml resolves aliases and keeps pairs in document order. This
scenario is verified by `VersionMarkConfig_Load_AnchorsAndAliases_AreResolved` (requirement
`VersionMark-OTS-SharpYaml-ParseYaml`).

**SharpYaml_KeepsScalarText**: A number, a tilde, and a block scalar are read as the text that was written (`123`,
`~`, and the lines of the block), confirming that SharpYaml presents the text of each scalar. This scenario is
verified by `VersionMarkConfig_Load_ScalarValues_KeepWrittenText` (requirement
`VersionMark-OTS-SharpYaml-ParseYaml`).

**SharpYaml_MergeKeyIsOrdinaryKey**: A tool whose only entry is `<<: *base` is not expanded: the key is an ordinary
key and its value is not a scalar. This scenario is verified by `VersionMarkConfig_Load_MergeKey_IsNotExpanded`
(requirement `VersionMark-OTS-SharpYaml-ParseYaml`).

**SharpYaml_ReportsParseError**: `VersionMarkConfig.Load` with invalid YAML returns a null `Config` and an
error-level `LintIssue` derived from the `YamlException` thrown by SharpYaml, confirming that SharpYaml surfaces
parse errors. This scenario is verified by `VersionMarkConfig_Load_InvalidYaml_ReturnsNullConfig` (requirement
`VersionMark-OTS-SharpYaml-SourcePositions`).

**SharpYaml_ReportsSyntaxErrorPosition**: A flow sequence that is never closed fails with a position inside the
text, which the loader reports as a line and column. This scenario is verified by
`VersionMarkConfig_Load_SyntaxError_ReportsPosition` (requirement `VersionMark-OTS-SharpYaml-SourcePositions`).

**SharpYaml_ReportsNodePosition**: A key given twice is refused at the position of the second occurrence, whether
the repeat is plain, quoted, or written through an alias. This scenario is verified by
`VersionMarkConfig_Load_DuplicateKey_ReportsPositionOfSecond` and
`VersionMarkConfig_Load_DuplicateKeyThroughAlias_ReportsError` (requirement
`VersionMark-OTS-SharpYaml-SourcePositions`).

**SharpYaml_ReportsUnknownAliasPosition**: An alias with no matching anchor fails at the position of the alias. This
scenario is verified by `VersionMarkConfig_Load_UnknownAlias_ReportsError` (requirement
`VersionMark-OTS-SharpYaml-SourcePositions`).

**SharpYaml_RefusesSecondDocumentAndBadTags**: A second document and a tag that is outside the Core schema or does
not fit its value fail with a reason and the position of the problem, because SharpYaml's tree loader ignores the
former and does not check the latter. These scenarios are verified by
`VersionMarkConfig_Load_SecondDocument_ReportsError`, `VersionMarkConfig_Load_TagOutsideCoreSchema_ReportsError`, and
`VersionMarkConfig_Load_CoreTagNotMatchingValue_ReportsError` (requirement `VersionMark-OTS-SharpYaml-SourcePositions`).

**SharpYaml_RefusesNestingBeyondLimit**: A value nested 70 levels deep, with the nesting limit of 64, fails with a
reason that names the limit, on the line of the value; a value nested 100,000 levels deep fails the same way and the
test process survives. These scenarios are verified by `VersionMarkConfig_Load_NestingBeyondLimit_ReportsError` and
`VersionMarkConfig_Load_NestingOneHundredThousandLevels_ReportsErrorWithoutOverflow` (requirement
`VersionMark-OTS-SharpYaml-Limits`).

**SharpYaml_RefusesAliasExpansionBeyondLimit**: Seven levels of aliases, each repeating the level below ten times,
fail with a reason that names the limit of 100,000 nodes instead of building millions of nodes. This scenario is
verified by `VersionMarkConfig_Load_AliasExpansionBeyondLimit_ReportsError` (requirement
`VersionMark-OTS-SharpYaml-Limits`).
