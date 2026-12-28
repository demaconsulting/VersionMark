# Introduction

This document contains the build notes for VersionMark.

## Purpose

This document provides a record of the changes, new features, and bug fixes included
in this release of VersionMark. It also records the versions of all tools used in
the build pipeline, providing traceability between the software artifacts and the
environment that produced them.

## Scope

This build notes report covers:

- Version information and commit details for this release
- Changes and new features implemented since the previous version
- Bugs fixed in this release
- Versions of all tools used in the build and compliance pipeline
- The software bill of materials (SBOM) of the VersionMark package, which lists the components it ships

The Software Bill of Materials section lists the components shipped in the package; its embedded CycloneDX and
SPDX SBOMs conform to the NTIA 2021 minimum elements.

## Behavior Changes

VersionMark reads `.versionmark.yaml` as strict YAML 1.2 with the Core schema. The following input, which was accepted
before, is now an error that is reported with its line and column. No real configuration file known to DEMA Consulting
uses any of it.

- **A second YAML document** (YAML 1.2 section 9.2: a stream may hold several documents, but a configuration file is
  defined as one). It used to be checked and then ignored. It is refused where it starts, with
  `Expected 'StreamEnd', got 'DocumentStart'`.
- **A tag outside the YAML Core schema** (section 10.3: the Core schema defines only `!!null`, `!!bool`, `!!int`,
  `!!float`, `!!str`, `!!seq`, and `!!map`), such as `!foo` or `!!timestamp`. It used to be accepted and its text
  used. It is refused with `Encountered an unresolved tag`.
- **A Core tag that does not match its value** (section 10.3.2: a tagged scalar must be a value of that tag's type),
  such as `!!int abc` or `!!bool yes`. It used to be accepted and its text used. It is refused with
  `The tag ... does not match the value`.

## References

N/A
