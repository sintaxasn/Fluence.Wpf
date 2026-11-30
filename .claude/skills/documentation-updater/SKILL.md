---
name: documentation-updater
description: Update Fluence.Wpf documentation when public behavior, APIs, or PowerShell help change, or when a repository README, guide, reference, or changelog update is requested.
---

# Update Fluence.Wpf documentation

1. Start from the requested document, selected diff, or stated revision range. For a direct documentation request, compare the existing text with the implementation or tooling it describes. For code-driven drift, identify what changed for callers.
2. Use the [repository handbook](../../../AGENTS.md) and [documentation ownership rules](../../../docs/AGENTS.md#ownership-and-source) to find each affected source. Edit authored prose in its README or guide, C# reference text in XML comments, PowerShell reference text in comment-based help, and generated formatting in the generator. Preserve existing user edits. Obtain the user's approval before creating a top-level documentation file, license file, or GitHub special file.
3. For a public API or behavior change, update [CHANGELOG.md](../../../CHANGELOG.md) under `## [Unreleased]`. Match the neighboring past-tense entries in `Added`, `Changed`, or `Fixed`. State any change in test-case count for each full test target framework.
4. Verify each output the change affects.
   - For an authored README or guide, check the changed facts, links, and examples.
   - For a generated reference, follow [CONTRIBUTING.md](../../../CONTRIBUTING.md#verify-generated-documentation) to generate into ignored `artifacts/docs/` and run the matching `-Check` against that output.
   - For a published page or image, follow the [website sync and capture guide](../../../tools/Docs/README.md). Published images require separate visual review.
5. Check each affected public change against the updated sources and explain any case where the existing text already covers it. Run the [repository text checks](../../../CONTRIBUTING.md#source-and-documentation-rules). Report the files changed, check results, and any remaining drift or blocked verification.
