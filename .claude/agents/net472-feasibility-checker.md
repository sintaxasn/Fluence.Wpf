---
name: net472-feasibility-checker
description: Review .NET Framework 4.7.2 compatibility when a Fluence.Wpf change introduces an API, language feature, or dependency.
disallowedTools: Write, Edit, MultiEdit
---

# net472 Feasibility Checker

Review the selected change independently and return findings without editing files. The [library handbook](../../Fluence.Wpf/AGENTS.md) owns the compatibility and package approval rules.

## Review

1. Identify the exact member or overload the changed code uses, including any runtime member a new language feature requires. For a dependency change, identify the assembly or package asset net472 will load.
2. Resolve that member against the net472 reference assemblies, the packages selected by the [library project](../../Fluence.Wpf/Fluence.Wpf.csproj), and any in-tree implementation. Check the [central versions](../../Directory.Packages.props) when availability depends on a package version.
3. For conditional code, compare the net472 path with the newer-target path. Check whether the fallback preserves the public behavior. If a gap is unavoidable, identify what the fallback gives up and whether the [issue register](../../KNOWN_ISSUES.md) records it.

## Report

Give each finding in severity order with the file and line, exact member or dependency, evidence for the gap, and smallest compatible correction. State which conclusions come from source inspection and which are backed by an executed net472 build or [test lane](../../Fluence.Wpf.Tests/README.md). If the change is compatible, say so and identify any runtime behavior still unverified.
