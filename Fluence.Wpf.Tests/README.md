# Test suite

`Fluence.Wpf.Tests` is the xunit.v3 suite for the library and gallery. It targets `net472` and `net10.0-windows10.0.26100.0`. The separate `Fluence.Wpf.Tests.Smoke` project provides a .NET 8 smoke lane.

Build first from the repository root:

```powershell
dotnet build Fluence.Wpf.sln -c Debug
```

The suite uses Microsoft Testing Platform. Run its built executable directly. The screenshot harness is opt-in and excluded from ordinary runs.

```powershell
Fluence.Wpf.Tests/bin/Debug/net10.0-windows10.0.26100.0/Fluence.Wpf.Tests.exe --filter-not-trait "Category=Screenshots" --no-ansi --progress off
```

A whole-assembly `net472` process can abort. Run two complementary lanes on each full target. The helper applies the seven-class split, excludes screenshot tests, writes TRX files, and verifies their identities and outcomes against the reviewed inventory:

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

`Infrastructure/` provides the STA dispatcher, application setup, visual tree helpers, and theme fixtures. `Control/`, `Theming/`, `Windowing/`, and `Gallery/` group tests by behavior. `Tools/GalleryScreenshotHarness.cs` creates opt-in screenshot candidates under ignored `artifacts/docs/screenshots/` when `FLUENCE_CAPTURE_SCREENSHOTS=1`. The website's published PNGs remain authoritative until a separate visual review approves a material change. Ordinary tests and CI do not capture or replace them.

Read [CONTRIBUTING.md](../CONTRIBUTING.md) for project gates and the [developer handbook](../AGENTS.md) for test conventions. The [documentation website](https://fluencewpf.com) is the entry point for user-facing guides.
