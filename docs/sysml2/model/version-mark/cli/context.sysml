package VersionMark_Context {
    private import SoftwareItemMetadata::*;

    part def Context {
        doc /* Command-line argument and output container (console, error, log file). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.VersionMark/Cli/Context.cs");
            testFiles = ("test/DemaConsulting.VersionMark.Tests/Cli/ContextTests.cs");
            designFiles = ("docs/design/version-mark/cli/context.md");
            verificationFiles = ("docs/verification/version-mark/cli/context.md");
            requirementFiles = ("docs/reqstream/version-mark/cli/context.yaml");
        }
    }

    // Context creates the folder of the log file before opening it.
    dependency Context to VersionMark_PathHelpers::PathHelpers;
}
