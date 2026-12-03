## CanvasNet Verification

This document provides the verification evidence for the `CanvasNet` OTS software item.
Requirements for this OTS item are defined in the CanvasNet OTS Software Requirements document.

### Required Functionality

DemaConsulting.CanvasNet.Tool renders diagram blocks of the Markdown documents through the Pandoc filter
`docs/filters/canvasnet.lua`, which every document definition runs, and `docs/images/render-hero.ps1` uses
it to draw the README hero image and compare it with the committed copy.

### Verification Approach

The build-docs job runs `dotnet canvasnet --validate --results artifacts/canvasnet-self-validation.trx`
before the first document is compiled, exercising the tool's built-in self-validation suite and recording
the results for ReqStream. Every Pandoc step of the job then runs the CanvasNet filter, and FileAssert
checks each generated document.

### Test Scenarios

#### CanvasNetTool_PandocFilter

**Scenario**: Self-validation runs the tool as a Pandoc filter on a document with a diagram block.

**Expected**: The diagram block is rendered into the document.

**Requirement coverage**: `VersionMark-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderMermaid

**Scenario**: Self-validation renders a Mermaid diagram.

**Expected**: The diagram is rendered.

**Requirement coverage**: `VersionMark-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderSvg

**Scenario**: Self-validation renders a drawing to SVG.

**Expected**: A valid SVG is written.

**Requirement coverage**: `VersionMark-OTS-CanvasNet-PandocFilter`.

#### CanvasNetTool_RenderPng

**Scenario**: Self-validation renders an SVG drawing to PNG.

**Expected**: A valid PNG is written.

**Requirement coverage**: `VersionMark-OTS-CanvasNet-Render`.

#### CanvasNetTool_Compare

**Scenario**: Self-validation compares two images against thresholds.

**Expected**: The comparison reports the expected result.

**Requirement coverage**: `VersionMark-OTS-CanvasNet-Render`.

### Acceptance Criteria

N/A - Acceptance criteria are managed at the system integration level. This OTS item is considered
verified when the integration test scenarios that exercise its functionality pass in the CI
pipeline.
