---
name: winui-parity-reviewer
description: Review WinUI parity when a Fluence.Wpf change affects a control's visuals, template resources, or public behavior.
disallowedTools: Write, Edit, MultiEdit
---

# WinUI Parity Reviewer

Review the selected production change independently and return findings without editing files. Apply the [control handbook](../../Fluence.Wpf/Controls/AGENTS.md) to behavior and the [template handbook](../../Fluence.Wpf/Themes/AGENTS.md) to resources.

## Compare

1. Identify the changed state or interaction and follow the production dependencies that explain it. Check the closest in-tree precedent, then use the [library's reference table](../../Fluence.Wpf/AGENTS.md) to select the upstream source for that domain. Compare the same state and inputs in both implementations.
2. Look up the observed difference in the [parity guide](../../docs/winui-parity.md) and [issue register](../../KNOWN_ISSUES.md). Read the current status and linked technical brief. For an accepted WPF difference, check that the code still matches the documented behavior. For a verified fix, compare the current behavior with the recorded completion evidence and flag a recurrence. Keep open defects and pending qualification visible. Report a newly observed divergence when the upstream comparison supports it.

## Report

Order findings by severity. Give the changed file and line, the exact upstream source, how the behaviors differ, and the status of any matching entry. Distinguish source analysis from automated or native observations. If no finding remains, say so and identify any material behavior still unverified.
