# Contributing

Fluence.Wpf welcomes bug fixes and focused control work. Read the [developer handbook](AGENTS.md) for project conventions and the [documentation site](https://fluencewpf.com) for user-facing documentation.

## Build

Build on Windows with a stable .NET 10 SDK at or above the version in `global.json`. When none is installed, the SDK resolver uses a later stable major version. Run these commands from the repository root.

```powershell
dotnet restore Fluence.Wpf.sln
dotnet build Fluence.Wpf.sln -c Debug
```

The library targets .NET Framework 4.7.2 and .NET 10 for Windows. The gallery targets .NET Framework 4.7.2 and .NET 10; the MVVM demo targets .NET 10. The PowerShell module is outside the solution and has its own build and verification scripts.

## Run the .NET tests

The xunit.v3 suite uses Microsoft Testing Platform. Build the solution, then run the executable for the target framework. Run the .NET Framework suite as two complementary class filters because its whole-assembly process can abort. The .NET 10 suite can run in one pass locally; CI splits both target frameworks into two lanes. See the [test project README](Fluence.Wpf.Tests/README.md) for exact commands.

```powershell
Fluence.Wpf.Tests/bin/Debug/net10.0-windows10.0.26100.0/Fluence.Wpf.Tests.exe --filter-not-trait "Category=Screenshots" --no-ansi --progress off
```

Run tests relevant to a change across each affected target framework. UI tests need Windows and an interactive desktop.

CI uses `tools/Test-XunitLanes.ps1` for complementary lanes on both full test targets. The same commands work locally after a Debug build:

```powershell
$net472 = 'Fluence.Wpf.Tests/bin/Debug/net472/Fluence.Wpf.Tests.exe'
$net10 = 'Fluence.Wpf.Tests/bin/Debug/net10.0-windows10.0.26100.0/Fluence.Wpf.Tests.exe'
pwsh -NoProfile -File tools/Test-XunitLanes.ps1 -Framework net472 -Lane A -Executable $net472 -ResultsDirectory artifacts/test-lanes/net472
pwsh -NoProfile -File tools/Test-XunitLanes.ps1 -Framework net472 -Lane B -Executable $net472 -ResultsDirectory artifacts/test-lanes/net472
pwsh -NoProfile -File tools/Test-XunitLanes.ps1 -Framework net472 -ResultsDirectory artifacts/test-lanes/net472
pwsh -NoProfile -File tools/Test-XunitLanes.ps1 -Framework net10 -Lane A -Executable $net10 -ResultsDirectory artifacts/test-lanes/net10
pwsh -NoProfile -File tools/Test-XunitLanes.ps1 -Framework net10 -Lane B -Executable $net10 -ResultsDirectory artifacts/test-lanes/net10
pwsh -NoProfile -File tools/Test-XunitLanes.ps1 -Framework net10 -ResultsDirectory artifacts/test-lanes/net10
```

The verifier checks case identities and outcomes against the reviewed runtime inventory and explicit skip allowlist. After adding, removing, or renaming a case, run both lanes for each full target. A test runner update can also change how theory arguments appear in case names. Pass `-RecordInventory` with two fresh TRX files per target and review the proposed diff. For a display-only change, match each old case to the same method and arguments in the new report and verify that the case count and allowed skips are unchanged.

## Verify the PowerShell module

Build and stage the library assemblies before testing the module:

```powershell
dotnet build Fluence.Wpf/Fluence.Wpf.csproj -c Release
pwsh -NoProfile -File Fluence.Wpf.PowerShell.Module/build/Build-Module.ps1 -Configuration Release
pwsh -NoProfile -File Fluence.Wpf.PowerShell.Module/build/Test-Module.ps1
powershell.exe -NoProfile -STA -File Fluence.Wpf.PowerShell.Module/build/Test-Module.ps1
```

The [module README](Fluence.Wpf.PowerShell.Module/README.md) documents prerequisites, PowerShell 7 MTA, and render lanes. Run the lanes applicable to a module change.

For release desktop qualification, run `pwsh -NoProfile -File tools/Test-PowerShellDesktop.ps1` from an unlocked desktop after staging the release assemblies. It runs the window transport and progress lifetime regressions under PowerShell 7.6 STA and MTA and Windows PowerShell 5.1 STA. Each lane records its host, apartment, results, and process exit under `artifacts/powershell-desktop/`. Use a fresh `-ResultsDirectory` for a repeat run.

## Verify generated documentation

Build the .NET 10 library and stage the PowerShell module, then write and check references in the same ignored output directories. `-Check` compares every expected byte and rejects extra generated pages. It needs an existing output from the preceding write.

```powershell
dotnet build Fluence.Wpf/Fluence.Wpf.csproj -c Release -f net10.0-windows10.0.26100.0
pwsh -NoProfile -File tools/ApiDocs/Generate-ApiDocs.ps1 -Configuration Release -OutputRoot artifacts/docs/api -CoveragePath artifacts/docs/coverage.md
pwsh -NoProfile -File tools/ApiDocs/Generate-ApiDocs.ps1 -Configuration Release -OutputRoot artifacts/docs/api -CoveragePath artifacts/docs/coverage.md -Check
pwsh -NoProfile -File Fluence.Wpf.PowerShell.Module/build/Build-Module.ps1 -Configuration Release -Build
Install-Module Alt3.Docusaurus.Powershell -RequiredVersion 2.0.1 -Scope CurrentUser
pwsh -NoProfile -File tools/Docs/Generate-PowerShellReference.ps1 -OutputRoot artifacts/docs/powershell/reference
pwsh -NoProfile -File tools/Docs/Generate-PowerShellReference.ps1 -OutputRoot artifacts/docs/powershell/reference -Check
```

Run the documentation tooling tests with the repository's pinned Pester 6.2.0:

```powershell
Import-Module Pester -RequiredVersion 6.2.0
$testPaths = @('tools/ApiDocs/Generate-ApiDocs.Tests.ps1', 'Fluence.Wpf.PowerShell.Module/tests/Generate-PowerShellReference.Tests.ps1', 'tools/Docs/SourceDocsManifest.Tests.ps1', 'tools/Docs/Sync-WebsiteDocs.Tests.ps1', 'tools/Docs/Select-VisualCaptures.Tests.ps1', 'tools/Docs/Review-VisualCaptures.Tests.ps1')
$result = Invoke-Pester -Path $testPaths -PassThru
if ($result.Result -ne 'Passed') { throw "Documentation tooling tests ended with $($result.Result); $($result.FailedCount) assertion(s) failed." }
```

Generated pages, coverage, and capture candidates under `artifacts/docs/` are local artifacts. The [documentation tooling guide](tools/Docs/README.md) explains website sync and separate visual review. Check `git status --short` after generation; source output should not create tracked changes.

## Source and documentation rules

- Keep the repository's BSD 3-Clause header on every C# source file. Document public APIs with XML comments.
- Follow the nullable and analyzer settings in `Directory.Build.props` and `.editorconfig`. Warnings are build errors.
- Use the existing theme architecture and canonical resource keys. The [theming guide](https://fluencewpf.com/docs/theming) and [developer handbook](AGENTS.md) describe the contract.
- Public website authoring and publishing are maintained in the separate [website repository](https://github.com/sintaxasn/Fluence.Wpf.Website). Use this repository for library source, generators, the public changelog, and authored product guides. The website owns tracked published generated pages and images.
- Preserve public change facts in [CHANGELOG.md](CHANGELOG.md) and document breaking changes there. The workflow in [.github/workflows/build.yml](.github/workflows/build.yml) is the source of truth for CI packaging and publication behavior.

### Upstream alignment

Compare against a read-only copy of the reviewed PSAppDeployToolkit (PSADT) revision. Apply the result in Fluence.Wpf. [PSADT coding instructions](https://github.com/PSAppDeployToolkit/PSAppDeployToolkit/tree/main/.github/instructions)

- **Rule or formatting change.** Compare the upstream rule and its scope, then check the effective compiler, formatter, or PowerShell analyzer settings. Record the reason and owner approval beside any scoped exception.
- **Package change, including Dependabot.** Look up the package in PSADT's root version file first. For packages it leaves to its vendored Fluence project, use that project's version file. Apply the upstream version in Fluence even when that requires a downgrade. Review upstream before accepting a newer NuGet release. [PSADT package versions](https://github.com/PSAppDeployToolkit/PSAppDeployToolkit/blob/main/Directory.Packages.props), [vendored Fluence package versions](https://github.com/PSAppDeployToolkit/PSAppDeployToolkit/blob/main/vendor/Fluence.Wpf/Directory.Packages.props)
- **Standalone Meziantou tools.** The owner approved the two standalone versions of Meziantou.Analyzer and Meziantou.Polyfill recorded in the policy baseline. When PSADT builds its vendored Fluence source, both packages take their versions from PSADT. Verify both restore graphs whenever either pin changes.
- **Compatibility proof.** Standalone restore uses `packages.lock.json`. Restore under PSADT's `vendor/Fluence.Wpf` uses `packages.psadt.lock.json`. Regenerate each affected file with NuGet in its own layout and save it with LF line endings. Run locked restore, the policy check, the Release build with warnings as errors, and the informational formatter. For a change to a shipped dependency, build a disposable PSADT checkout against the revised Fluence source with PSADT's own SDK and committed consumer locks. For Source Link changes, pack the library and verify that the portable PDB for every target maps tracked sources to the expected repository and commit.

### Pre-commit checks

Run each applicable block from the repository root in PowerShell 7. The `&&` chains stop at the first failure. Check `$LASTEXITCODE` after each block and commit only when every applicable block exits with code 0.

**Every commit.** The text policy checks the working tree, including new nonignored files, for required encoding, line endings, and whitespace. Check the staged diff for whitespace as well.

```powershell
pwsh -NoProfile -File .claude/hooks/post-tool-util.ps1 -CheckAll -IncludeUntracked &&
git diff --cached --check
```

If you stage only part of a change, run the applicable checks against a checkout of the staged snapshot. An unstaged fix can otherwise make the working tree pass while the commit still fails.

**Solution changes.** For C# source (including tests and XML documentation comments), project or solution files, or build and analyzer settings, run the same Release build and solution-wide format check as CI.

```powershell
$env:Configuration = 'Release'
dotnet restore Fluence.Wpf.sln --locked-mode &&
pwsh -NoProfile -File tools/Test-CodePolicy.ps1 &&
dotnet build Fluence.Wpf.sln -c Release --no-restore -v minimal -warnaserror &&
dotnet format Fluence.Wpf.sln --verify-no-changes --severity info --no-restore
```

Setting `Configuration` makes the formatter load the WPF source generated by the Release build. On a clean checkout, formatting against Debug can report XAML-created types as unused. The formatter can also exit with code 2 on informational findings, including redundant qualification in XML `cref` references and xUnit assertion style, even when the build has zero warnings. Fix the reported locations, review the diff, then rerun the Release build and formatter across the solution.

**Library packaging changes.** When changing target frameworks, package contents, or package validation settings, run the CI baseline check against the Release build. Enable validation explicitly in a local shell.

```powershell
dotnet restore Fluence.Wpf/Fluence.Wpf.csproj --locked-mode -p:EnablePackageValidation=true &&
dotnet pack Fluence.Wpf/Fluence.Wpf.csproj -c Release --no-build -p:EnablePackageValidation=true -o artifacts/package-validation
```

The regular policy check runs offline against the reviewed rules and packages. When refreshing the baseline, compare the current official PSADT revision with the revision in [the package policy](tools/PSADTPackagePolicy.psd1). Run the following against a pristine copy of the selected revision. It checks both upstream package files, the vendored library's Source Link graph, the coding rules and the banned APIs.

```powershell
$psadt = Resolve-Path ../PSAppDeployToolkit
pwsh -NoProfile -File tools/Test-CodePolicy.ps1 -ReferencePSADTRoot $psadt -ReferenceEditorConfig "$psadt/.editorconfig" -ReferenceBannedSymbols "$psadt/BannedSymbols.txt"
```

For package changes, run `pwsh -NoProfile -File tools/Test-CodePolicy.ps1 -RestorePSADTPackages` as well. This repeats CI's locked restore of the vendored Fluence projects in a temporary PSADT directory. It can run from a standalone Fluence checkout.

For changes to the standalone BannerDrawingGenerator or Fluence.WindowProbe project, use the same `Configuration` setting and run locked restore, the Release build and the informational formatter on that project. CI checks both projects and passes `-IncludeTools` to the policy check after restoring them. The Release build uses `-warnaserror` so package build warnings also fail verification.

**PowerShell module scripts.** Run the analyzer and the PSADT Allman formatting preset when you change the module's `PSScriptAnalyzerSettings.psd1` or scripts under its `src`, `build`, `examples`, or `tests` directories. The runner needs the [pinned Pester and PSScriptAnalyzer versions](Fluence.Wpf.PowerShell.Module/README.md#run-the-module-gate) even with `-SkipPester`. The [full module test](#verify-the-powershell-module) also runs these checks.

```powershell
pwsh -NoProfile -File Fluence.Wpf.PowerShell.Module/build/Test-Module.ps1 -SkipPester
```

## Pull requests

Describe the user-facing change, affected target frameworks, and the verification you ran. Include screenshots for visual changes in Light, Dark, and High Contrast when relevant. Link the documentation page or example that teaches the new behavior. The workflow in [.github/workflows/build.yml](.github/workflows/build.yml) is the source of truth for CI packaging and publication behavior.
