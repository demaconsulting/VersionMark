## SharpYaml

### Purpose

SharpYaml is a YAML parser for .NET. VersionMark uses it to read the `.versionmark.yaml` configuration file inside
`VersionMarkConfig.Load`. It is chosen because it exposes a node tree (mappings, sequences, and scalars) and parsing
events in which every node and every syntax error carries a line and column, which is what the positioned lint issues
need; because the tree and the events do not rely on reflection; and because it lets the loader bound what it reads:
a nesting limit, a limit on alias expansion, and the YAML 1.2 Core schema. It is faster and uses less memory than the
library it replaced, which has no limit on nesting (a deeply nested file overflows the stack, which ends the process
and cannot be caught). It is a runtime dependency that ships with the tool.

### Features Used

- `YamlSerializer.Deserialize<YamlElement>(string, YamlSerializerOptions)` to build the node tree of the first
  document, with `MaxDepth`, `MaxAliasExpansion`, and `Schema = YamlSchemaKind.Core` set explicitly
- `YamlMapping`, `YamlSequence`, and `YamlValue` to traverse the top-level mapping and each tool's mapping and to
  read the written text of scalars (the command, regex, and key names)
- The `Scalar`, `MappingStart`, and `SequenceStart` events of a node to obtain the zero-based start `Mark` (line and
  column) of each node for lint issue locations
- `Parser.CreateParser(TextReader, int)` and its events to read the whole text with the same nesting limit, without
  building a tree, to find a repeated key, an alias of an unknown anchor, a second document, a tag that is not in the
  Core schema or does not fit its node, and a syntax error
- `YamlException` (`Reason` and `Start`) to catch every parse failure, including the ones that the loader raises
  itself, and convert it to an error-level `LintIssue`

Deliberately not used: the unbounded model loader (`YamlStream.Load`), which has no limit on alias expansion; the
overloads that take a `Stream`, which decode strictly and throw for a byte that is not UTF-8; and the typed
deserializer, which would make the loader reflection-dependent and hide node positions.

### Integration Pattern

SharpYaml is consumed as a package reference of the tool, at a plain (minimum) version. `VersionMarkConfig` is the only
unit that uses it, in its `VersionMarkConfig.Yaml.cs` part: each `Load` reads the configuration text as events once, to
find what the tree does not check, and then builds the tree with the bounded deserializer, and the rest of
`VersionMarkConfig` reads the nodes by hand. No state is shared between loads and nothing needs disposal or
initialization. No SharpYaml type appears in a public signature.

1. The file is decoded with `File.ReadAllText` (UTF-8, byte-order mark honored, an undecodable byte replaced). A
   missing file or an I/O failure is caught before SharpYaml is invoked and returned as an error `LintIssue`.
2. The text is given to SharpYaml as a string. The nesting limit is 64 levels, on the event parser and on the
   deserializer, and the alias expansion limit is 100,000 nodes; both are stated explicitly because a fresh
   `YamlSerializerOptions` means the defaults of the library. The nesting limit is the only protection between a
   hostile file and a stack overflow.
3. `Deserialize` reads the first document and ignores the rest, accepts a repeated key, and does not check tags.
   The loader therefore reads the whole text as events first, as strict YAML 1.2 with the Core schema: a second
   document is refused where it starts (`Expected 'StreamEnd', got 'DocumentStart'`), a syntax error fails the load,
   an alias must name an anchor defined earlier, and a repeated key in any mapping is refused with the
   position of the second occurrence (keys are compared by their text, plain or quoted, an alias of a scalar key
   included; an alias is not a `NodeEvent` in SharpYaml, so it is checked explicitly). A tag outside the Core schema
   (`tag:yaml.org,2002:null`, `bool`, `int`, `float`, `str`, `seq`, `map`) is refused as unresolved, and a Core tag
   must fit the node it is on (`!!int` only on text that is a Core integer, `!!seq` only on a sequence, and so on), so
   a tag never converts a value. The text of a scalar is always kept as written.
4. A `YamlException` is converted to an error `LintIssue` using its `Start` for the location and its `Reason` for the
   text. The `Reason` is used rather than the message because the message starts with a position of its own.
5. The document root is expected to be a `YamlMapping`. Each key is read as a `YamlValue` and its written text is
   compared against the known key set (`tools`, plus the tool keys). Unknown keys produce a `LintIssue` of severity
   Warning. `<<` is an ordinary key, not a merge.
6. Marks count from zero; the loader converts them to the line and column of its issues in one place, keeping the
   offset that the issues of the tool have always had.

The package version is a plain (minimum) version, not a pin, although the behavior that the loader relies on (the
limits, the reasons and positions of errors) can change between releases. The Configuration tests record that
behavior, so an upgrade that changes it fails them first and is then handled in the same change that reviews the
license in the package SBOM and updates this design, the OTS requirements, and the verification evidence.
