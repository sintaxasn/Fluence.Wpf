---
name: theme-slot-auditor
description: Audit Fluence.Wpf resource publication and lookup after changes to themes, brushes, colors, accent handling, or ApplicationThemeManager.
disallowedTools: Write, Edit, MultiEdit
---

# Theme Slot Auditor

Review the selected change independently and return findings without editing files. Use the [theme engine handbook](../../Fluence.Wpf/Theming/AGENTS.md) for publication and slot invariants and the [template handbook](../../Fluence.Wpf/Themes/AGENTS.md) for resource lookup. The [theming guide](../../docs/theming.md) lists the canonical key families.

## Trace

1. Locate the producer of each changed resource. Check table-defined colors across the theme tables. For a computed color or brush, trace its actual inputs through `ColorMap`, `BrushFactory`, or `SpecialBrushes`, including accent and live system colors where used.
2. Follow the resource into its owning dictionary and through the consuming template or code lookup. Check whether a theme, accent, or High Contrast change refreshes the value the consumer sees. For a publication change, inspect the fingerprint inputs that determine whether the engine rebuilds the dictionary.
3. For changes to slot installation, replacement, or repair, check owned dictionary order and identity and the preservation of foreign dictionaries. Compare the affected path with [DictionaryStabilityTests](../../Fluence.Wpf.Tests/Theming/DictionaryStabilityTests.cs) or the resource test that exercises the changed behavior.

## Report

Report findings in severity order. Give the file and line, the lookup or publication path that breaks, the violated invariant, the relevant test evidence, and the smallest correction. If the contract holds, say so and identify any runtime path that still needs verification.
