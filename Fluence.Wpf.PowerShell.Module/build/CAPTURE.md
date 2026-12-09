# PowerShell screenshot capture

These PNGs show actual WPF controls rendered from the current PowerShell module by
`Fluence.Wpf.PowerShell.Module/build/Capture-Documentation.ps1`. The script loads the staged module
assemblies and opens each scene in a separate Windows PowerShell STA process.

The published captures use WPF `RenderTargetBitmap`. The module's Mica window surface is
transparent to offscreen rendering, so the script composites the window over the library's
`ApplicationBackgroundBrush`. The images show the control templates, title bar text and icon,
theme colors, accent colors, and selected states. They do not include the desktop, native DWM
backdrop, or a DWM shadow. The PNG outside the WPF window has no transparent shadow region.
The Windows screen capture API returned `The handle is invalid` in the capture host, including
when invoked through the standard screenshot helper. A desktop capture on an interactive Windows
session can use the script's `-CaptureMode Desktop` to record the real shadow if DWM draws it.

To regenerate all images after building and staging the module:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Fluence.Wpf.PowerShell.Module/build/Capture-Documentation.ps1
```

Scenes include message (normal and warning), form, image dialog, single and multiple list
selection, determinate and indeterminate progress, restart prompt, XAML hosted window, and purple
and green custom accents. Light and dark pairs are provided where the control benefits from a
direct comparison. The file name identifies the scene and theme.

## Controls Tour

`Capture-ControlsTour.ps1` is the source for the thirteen-page Controls Tour screenshots. It opens
the actual `examples/06-ControlsTour.ps1` window and runs its `-Initialize` block, so the data
grid contains the example's five PowerShell objects and category switching uses the script's
own handlers. Run it after staging the module:

```powershell
powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -File Fluence.Wpf.PowerShell.Module/build/Capture-ControlsTour.ps1
```

The default run creates 26 Light and Dark PNGs in ignored `artifacts/docs/screenshots/`.
`powershell-light.png` and `powershell-dark.png` show Inputs. The other categories use
`powershell-{color|selection|commands|data|navigation|status|surfaces|acrylic|layout|workflows|editing|panels}-{light|dark}.png`.
For a focused capture, pass `-Theme Dark -Category Color`; `-OutputDirectory` chooses another
candidate location. A fresh STA process is used for each theme, and each PNG replaces its
previous candidate atomically. The companion `powershell-controls-tour-*.json` files record
the source script, capture script, staged library hashes, Git HEAD and tracked dirty state.
Each capture also records the page viewport and direct content extent in device-independent
pixels, and the renderer fails when content exceeds the page viewport. To check the declared
minimum window, use `-WindowWidth 1000 -WindowHeight 880` with a separate `-OutputDirectory`
so the minimum-size images and receipts do not replace the default 1120 x 900 candidates.

These images are opaque WPF `RenderTargetBitmap` output composited over
`ApplicationBackgroundBrush`. They show the WPF control surface and theme resources, not
native DWM Mica, caption pixels, or the desktop shadow. Review the candidates visually before
copying them to the website. The opt-in `GalleryScreenshotHarness` delegates its Controls
Tour IDs to this same capture script, so it cannot produce an XAML-only replacement.

The Acrylic pair selects **Use solid fallback** and verifies the host has entered its opaque
fallback before capture. Its receipt records `WpfRenderFallback` because WPF software bitmap
rendering skips Shader Model 3 effects.

`Capture-Documentation.ps1` remains the producer for the separate PowerShell command scenes
described above; it does not capture the Controls Tour categories.

## Feature animations

`Capture-FeatureAnimations.ps1` records screen pixels from a live `FluenceWindow`. Its original
whole-clip mode remains at 30 fps. For a 50 fps candidate, capture each state separately with
`-SegmentIndex` and compose the states with `Compose-FeatureAnimations.ps1`. This approach
avoids sampling while theme or accent changes block the WPF dispatcher. It buffers 100 frames
per state before writing PNGs, so allow memory for the capture. The capture and composition
scripts require Windows, an unlocked desktop, a staged Release module, and `ffmpeg` on PATH.
Backdrop segments also require the website's backdrop wallpaper. Capture each light and dark
pair with the same wallpaper, positioning, overscan, display scaling, and desktop geometry.

The following example captures the three Light theme states in separate Windows PowerShell
STA processes. Run from the repository root after staging the Release module:

```powershell
$variant = 'themes-light'
foreach ($index in 0..2)
{
    powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -File Fluence.Wpf.PowerShell.Module/build/Capture-FeatureAnimations.ps1 -Only $variant -SegmentIndex $index
    if ($LASTEXITCODE -ne 0) { throw "Capture failed for $variant segment $index." }
}
pwsh -NoProfile -File Fluence.Wpf.PowerShell.Module/build/Compose-FeatureAnimations.ps1 -Only $variant
if ($LASTEXITCODE -ne 0) { throw "Composition failed for $variant." }
```

Use index `0` for controls, `0..2` for themes and backdrops, and `0..8` for accents. For each
backdrop capture, add `-WallpaperPath <path>` and, if needed, the same `-WallpaperOverscan`
or explicit paired capture coordinates. Each segment writes PNG frames and `timeline.json`
under ignored `artifacts/feature-animation/<variant>-segment-<index>/`. The default capture
rejects sampling gaps over 50 ms; `-MaxCaptureGapMilliseconds` changes that bound. A failed
or interrupted capture must be repeated before composition. Check actual frame times rather
than treating the requested frame rate as a playback guarantee.

Composition validates state order, frame counts, each captured PNG hash, dimensions, source library hash, timing and,
for backdrops, matching wallpaper and foreground capture geometry. It writes the GIF, a
reduced-motion poster, the first capture timeline and `composition.json` into a unique ignored
`artifacts/feature-animation/composition-<variant>-<id>/` directory. Multi-state clips include
an editorial 12-frame crossfade between actual captured states, including the loop boundary;
those fades are not a recording of a runtime transition. Review the frames and browser playback,
then copy the approved media and capture provenance to the website checkout. Frame hashes are
recorded in new segment timelines; older prototype timelines without hashes cannot be composed
by this workflow.

For backdrop geometry, the website script reads the first timeline and composed files from
specific paths in this source checkout. After independently reviewing both candidates, set the
three paths below to the two `composition-...` directories and the website checkout. The
following stages the files at those required paths, copies them to the website and regenerates
geometry. It overwrites candidate media at those exact paths.

```powershell
$source = (Get-Location).Path
$lightRun = '<reviewed light composition directory>'
$darkRun = '<reviewed dark composition directory>'
$website = '<website checkout>'
foreach ($theme in @('light', 'dark'))
{
    $candidate = if ($theme -eq 'light') { $lightRun } else { $darkRun }
    $timelineDirectory = Join-Path $source "artifacts/feature-animation/backdrops-$theme"
    $sourceMedia = Join-Path $source 'website/static/images/features'
    $websiteMedia = Join-Path $website 'website/static/images/features'
    New-Item -ItemType Directory -Force -Path $timelineDirectory, $sourceMedia | Out-Null
    Copy-Item -LiteralPath (Join-Path $candidate 'timeline.json') -Destination $timelineDirectory -Force
    foreach ($extension in @('gif', 'png'))
    {
        $name = "backdrops-$theme.$extension"
        Copy-Item -LiteralPath (Join-Path $candidate $name) -Destination $sourceMedia -Force
        Copy-Item -LiteralPath (Join-Path $candidate $name) -Destination $websiteMedia -Force
    }
}
Push-Location (Join-Path $website 'website')
try
{
    node scripts/backdrop-geometry.mjs --write $source
    if ($LASTEXITCODE -ne 0) { throw 'Backdrop geometry update failed.' }
}
finally { Pop-Location }
```

Earlier website GIFs may have been produced using separate prototypes, so this workflow
reproduces the method and checks rather than guaranteeing byte-identical historical outputs.
