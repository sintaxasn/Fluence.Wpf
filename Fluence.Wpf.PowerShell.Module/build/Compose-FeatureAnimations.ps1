<#
Copyright (c) 2026, Dan Cunningham. All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice,
   this list of conditions and the following disclaimer.
2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.
3. Neither the name of the copyright holder nor the names of its
   contributors may be used to endorse or promote products derived from
   this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE
FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
#>

<#
.SYNOPSIS
    Composes captured feature animation segments into a candidate GIF.
.DESCRIPTION
    Capture each state using Capture-FeatureAnimations.ps1 -Only <variant>
    -SegmentIndex <index> in its own process. This script validates the source
    timelines and uses ffmpeg to crossfade the last 12 frames of each state into
    the next, including the last-to-first transition. The fades are editorial:
    they do not represent runtime theme or backdrop animation. Review the GIF,
    timing and provenance before copying it to the separately owned website.
.PARAMETER Only
    One theme, accent, or backdrop animation variant.
.PARAMETER CaptureRoot
    Directory containing the segment directories. Defaults to the source
    checkout's ignored artifacts/feature-animation directory.
.PARAMETER MaxCaptureGapMilliseconds
    Reject timelines whose longest sampling gap exceeds this value. The default
    is 50 ms. This is a bound on capture quality, not a playback guarantee.
.EXAMPLE
    pwsh -NoProfile -File build/Compose-FeatureAnimations.ps1 -Only themes-light
#>
[CmdletBinding()]
[OutputType([void])]
param
(
    [Parameter(Mandatory)]
    [ValidateSet('controls-light', 'controls-dark', 'themes-light', 'themes-dark', 'accents-light', 'accents-dark', 'backdrops-light', 'backdrops-dark')]
    [string]$Only,

    [Parameter()]
    [string]$CaptureRoot,

    [Parameter()]
    [ValidateRange(20, 1000)]
    [double]$MaxCaptureGapMilliseconds = 50
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
if ([string]::IsNullOrWhiteSpace($CaptureRoot)) { $CaptureRoot = Join-Path $repo 'artifacts/feature-animation' }
$captureRoot = (Resolve-Path -LiteralPath $CaptureRoot -ErrorAction Stop).ProviderPath
$ffmpeg = (Get-Command ffmpeg -ErrorAction Stop).Source
$stateMap = @{
    'controls-light' = @('Light')
    'controls-dark' = @('Dark')
    'themes-light' = @('Light', 'Dark', 'HighContrast')
    'themes-dark' = @('Dark', 'Light', 'HighContrast')
    'accents-light' = @('Red', 'Orange', 'Yellow', 'LightGreen', 'DarkGreen', 'DarkBlue', 'LightBlue', 'Purple', 'Pink')
    'accents-dark' = @('Red', 'Orange', 'Yellow', 'LightGreen', 'DarkGreen', 'DarkBlue', 'LightBlue', 'Purple', 'Pink')
    'backdrops-light' = @('LightMica', 'LightAcrylic', 'DarkAcrylic')
    'backdrops-dark' = @('DarkMica', 'DarkAcrylic', 'LightAcrylic')
}
$states = $stateMap[$Only]
$timelines = [System.Collections.Generic.List[object]]::new()
$sourceLibrary = $null
$sourceGeometry = $null
$sourceWallpaper = $null
for ($segmentIndex = 0; $segmentIndex -lt $states.Count; $segmentIndex++)
{
    $directory = Join-Path $captureRoot ('{0}-segment-{1}' -f $Only, $segmentIndex)
    $timeline = Get-Content -LiteralPath (Join-Path $directory 'timeline.json') -Raw | ConvertFrom-Json
    if ($timeline.variant -ne $Only -or $timeline.framesPerSecond -ne 50 -or
        $timeline.framesPerState -ne 100 -or @($timeline.states).Count -ne 1 -or
        $timeline.states[0] -ne $states[$segmentIndex] -or @($timeline.frames).Count -ne 100)
    {
        throw "Unexpected metadata in $directory."
    }
    if ($null -eq $sourceLibrary) { $sourceLibrary = $timeline.librarySha256 }
    if ([string]::IsNullOrWhiteSpace($sourceLibrary) -or $timeline.librarySha256 -ne $sourceLibrary)
    {
        throw 'Segments must use the same identified Fluence.Wpf library.'
    }
    $first = $timeline.frames[0]
    $geometry = '{0},{1},{2},{3}' -f $first.captureX, $first.captureY, $first.width, $first.height
    $dimensions = '{0},{1}' -f $first.width, $first.height
    if ($null -eq $sourceGeometry) { $sourceGeometry = $dimensions }
    if ($dimensions -ne $sourceGeometry) { throw 'Segment capture dimensions differ.' }
    if ($Only.StartsWith('backdrops-'))
    {
        $wallpaper = $timeline.wallpaper | ConvertTo-Json -Compress
        $backdropGeometry = "$geometry|$wallpaper"
        if ($null -eq $sourceWallpaper) { $sourceWallpaper = $backdropGeometry }
        if ($backdropGeometry -ne $sourceWallpaper) { throw 'Backdrop capture geometry or wallpaper differs.' }
    }
    for ($frameIndex = 0; $frameIndex -lt 100; $frameIndex++)
    {
        $frame = $timeline.frames[$frameIndex]
        $path = Join-Path $directory ('frame-{0:D4}.png' -f $frameIndex)
        if ($frame.index -ne $frameIndex -or -not (Test-Path -LiteralPath $path -PathType Leaf) -or
            ('{0},{1},{2},{3}' -f $frame.captureX, $frame.captureY, $frame.width, $frame.height) -ne $geometry -or
            ($Only.StartsWith('backdrops-') -and (-not $frame.windowActive -or -not $frame.wallpaperHostVisible -or
                $frame.windowCloak -ne 0 -or $frame.wallpaperHostCloak -ne 0)))
        {
            throw "Missing frame or inconsistent capture geometry in $directory at $frameIndex."
        }
        if ([string]::IsNullOrWhiteSpace($frame.sha256) -or
            (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $frame.sha256)
        {
            throw "Capture frame hash mismatch in $directory at frame $frameIndex."
        }
        if ($frameIndex -gt 0)
        {
            $gap = $frame.actualMilliseconds - $timeline.frames[$frameIndex - 1].actualMilliseconds
            if ($gap -lt 0 -or $gap -gt $MaxCaptureGapMilliseconds)
            {
                throw "Capture gap $gap ms is outside the allowed range in $directory at frame $frameIndex."
            }
        }
    }
    $elapsed = $timeline.frames[99].actualMilliseconds - $first.actualMilliseconds
    if ([Math]::Abs($elapsed - 1980) -gt 150) { throw "Unexpected segment duration $elapsed ms in $directory." }
    $timelines.Add($timeline)
}

$runRoot = Join-Path $captureRoot ('composition-{0}-{1}' -f $Only, [guid]::NewGuid().ToString('N'))
$combined = Join-Path $runRoot 'frames'
$null = [System.IO.Directory]::CreateDirectory($combined)
for ($segmentIndex = 0; $segmentIndex -lt $states.Count; $segmentIndex++)
{
    $nextIndex = ($segmentIndex + 1) % $states.Count
    $firstInput = Join-Path $captureRoot ('{0}-segment-{1}/frame-%04d.png' -f $Only, $segmentIndex)
    $nextInput = Join-Path $captureRoot ('{0}-segment-{1}/frame-%04d.png' -f $Only, $nextIndex)
    $part = Join-Path $runRoot ('segment-{0}' -f $segmentIndex)
    $null = [System.IO.Directory]::CreateDirectory($part)
    $filter = "[0:v]format=rgba[a];[1:v]format=rgba[b];[a][b]blend=all_expr='A*(1-min((T*50+1)/12,1))+B*min((T*50+1)/12,1)':shortest=1,format=rgba"
    & $ffmpeg -hide_banner -loglevel error -y -threads 1 -filter_complex_threads 1 -framerate 50 -start_number 88 -i $firstInput -framerate 50 -start_number 88 -i $nextInput `
        -filter_complex $filter -frames:v 12 -start_number 88 (Join-Path $part 'frame-%04d.png')
    if ($LASTEXITCODE -ne 0) { throw "ffmpeg could not compose segment $segmentIndex." }
    for ($frameIndex = 0; $frameIndex -lt 100; $frameIndex++)
    {
        $from = if ($frameIndex -lt 88)
        {
            Join-Path $captureRoot ('{0}-segment-{1}/frame-{2:D4}.png' -f $Only, $segmentIndex, $frameIndex)
        }
        else { Join-Path $part ('frame-{0:D4}.png' -f $frameIndex) }
        $to = Join-Path $combined ('frame-{0:D4}.png' -f (($segmentIndex * 100) + $frameIndex))
        Copy-Item -LiteralPath $from -Destination $to
    }
}
$gif = Join-Path $runRoot ($Only + '.gif')
$palette = '[0:v]split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=sierra2_4a:diff_mode=rectangle'
& $ffmpeg -hide_banner -loglevel error -y -threads 1 -filter_complex_threads 1 -framerate 50 -i (Join-Path $combined 'frame-%04d.png') `
    -filter_complex $palette -loop 0 $gif
if ($LASTEXITCODE -ne 0) { throw 'ffmpeg could not encode the candidate GIF.' }
$posterIndex = if ($Only.StartsWith('backdrops-')) { 1 } else { 0 }
$posterSource = Join-Path $captureRoot ('{0}-segment-{1}/frame-0000.png' -f $Only, $posterIndex)
Copy-Item -LiteralPath $posterSource -Destination (Join-Path $runRoot ($Only + '.png'))
$firstTimeline = Join-Path $captureRoot ('{0}-segment-0/timeline.json' -f $Only)
Copy-Item -LiteralPath $firstTimeline -Destination (Join-Path $runRoot 'timeline.json')
$manifest = [ordered]@{
    variant = $Only
    framesPerSecond = 50
    framesPerState = 100
    transitionFrames = if ($states.Count -gt 1) { 12 } else { 0 }
    transition = if ($states.Count -gt 1) { 'Editorial crossfade between separately captured WPF states' } else { 'None' }
    librarySha256 = $sourceLibrary
    gifSha256 = (Get-FileHash -LiteralPath $gif -Algorithm SHA256).Hash
    sourceTimelines = @($timelines | ForEach-Object { $_ })
}
[System.IO.File]::WriteAllText((Join-Path $runRoot 'composition.json'),
    (($manifest | ConvertTo-Json -Depth 10) + "`n"), [System.Text.UTF8Encoding]::new($true))
Write-Output "Composed candidate: $gif"
Write-Output "Review the candidate and its source timelines before importing it into the website."
