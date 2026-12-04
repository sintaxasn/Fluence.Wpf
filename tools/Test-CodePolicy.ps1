# Run after restoring the solution. Reference paths support offline review of an updated upstream policy.
[CmdletBinding()]
param(
    [string]$ReferenceEditorConfig,
    [string]$ReferenceBannedSymbols,
    [string]$ReferencePSADTRoot,
    [switch]$RestorePSADTPackages,
    # The two tools are outside the solution. Restore them before requesting their compiler checks.
    [switch]$IncludeTools
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $root 'Fluence.Wpf.sln'
$symbolsPath = Join-Path $root 'BannedSymbols.txt'

function Get-SymbolIds([string]$Path)
{
    foreach ($line in Get-Content -LiteralPath $Path)
    {
        $id = $line.Split(';', 2)[0].Trim()
        if ($id -and !$id.StartsWith('#'))
        {
            $id
        }
    }
}

function Get-EditorSections([string]$Path)
{
    $section = [pscustomobject]@{ Selector = ''; Values = @{} }
    foreach ($line in Get-Content -LiteralPath $Path)
    {
        $line = $line.Trim()
        if (!$line -or $line.StartsWith('#') -or $line.StartsWith(';'))
        {
            continue
        }
        if ($line.StartsWith('[') -and $line.EndsWith(']'))
        {
            $section
            $section = [pscustomobject]@{ Selector = $line; Values = @{} }
            continue
        }
        $parts = $line.Split('=', 2)
        if ($parts.Count -ne 2)
        {
            throw "Invalid EditorConfig setting in ${Path}: $line"
        }
        $key = $parts[0].Trim().ToLowerInvariant()
        $value = $parts[1].Trim()
        # Standard EditorConfig values, severities and booleans are case-insensitive. Custom analyzer
        # values can carry case-sensitive strings, such as naming prefixes and regular expressions.
        if ($key -in 'root', 'charset', 'end_of_line', 'indent_style', 'indent_size', 'tab_width' -or
            $key.EndsWith('.severity', [StringComparison]::Ordinal) -or $value -in 'true', 'false', 'unset')
        {
            $value = $value.ToLowerInvariant()
        }
        $section.Values[$key] = $value
    }
    $section
}

function Get-PolicyHash([string[]]$Lines)
{
    $bytes = [System.Text.Encoding]::UTF8.GetBytes(($Lines -join "`n"))
    $sha256 = [System.Security.Cryptography.SHA256]::Create()
    try
    {
        return [System.BitConverter]::ToString($sha256.ComputeHash($bytes)).Replace('-', '')
    }
    finally
    {
        $sha256.Dispose()
    }
}

$symbols = @(Get-SymbolIds $symbolsPath)
[Array]::Sort($symbols, [StringComparer]::Ordinal)
if ($ReferenceBannedSymbols)
{
    $referenceSymbols = @(Get-SymbolIds $ReferenceBannedSymbols)
    $missing = @($referenceSymbols | Where-Object { $_ -cnotin $symbols })
    if ($missing.Count)
    {
        throw "Missing reference banned symbols: $($missing -join ', ')"
    }
    $localOnly = @($symbols | Where-Object { $_ -cnotin $referenceSymbols })
    if ($localOnly.Count)
    {
        throw "Banned symbols absent from the supplied reference: $($localOnly -join ', ')"
    }
}
if ($ReferenceEditorConfig)
{
    # The root policy also has filename-specific exceptions for types activated by compiled XAML.
    # Their exact filenames, keys, and values are checked by the local fingerprint below.
    $local = @(Get-EditorSections (Join-Path $root '.editorconfig') | Where-Object {
        $_.Selector -cnotmatch '^\[Fluence\.Wpf(?:\.Demo)?/[^*?\[\]{}]+\.cs\]$'
    })
    $position = 0
    foreach ($expected in Get-EditorSections $ReferenceEditorConfig)
    {
        $selector = $expected.Selector
        if ($selector -ceq '[modules/PSAppDeployToolkit/lib/**]')
        {
            $selector = '[Fluence.Wpf.PowerShell.Module/src/Fluence.Wpf.PowerShell/lib/**]'
        }
        if ($position -ge $local.Count -or $local[$position].Selector -cne $selector)
        {
            throw "Reference EditorConfig section '$selector' is missing or out of order."
        }
        $actual = $local[$position++].Values
        foreach ($entry in $expected.Values.GetEnumerator())
        {
            if (!$actual.ContainsKey($entry.Key) -or $actual[$entry.Key] -cne $entry.Value)
            {
                throw "Reference mismatch in $selector for $($entry.Key): expected '$($entry.Value)', got '$($actual[$entry.Key])'."
            }
        }
        foreach ($key in $actual.Keys)
        {
            if (!$expected.Values.ContainsKey($key) -and !($selector -ceq '[*]' -and $key -ceq 'end_of_line'))
            {
                throw "Fluence option '$key' in $selector is absent from the supplied reference."
            }
        }
    }
    if ($position -lt $local.Count)
    {
        throw "Fluence section '$($local[$position].Selector)' is absent from the supplied reference."
    }
}

# Hash every tracked and nonignored EditorConfig. A new nested config can override its parent's rules.
$paths = & git -C $root ls-files -z --cached --others --exclude-standard --deduplicate -- .editorconfig ':(glob)**/.editorconfig'
if ($LASTEXITCODE -ne 0)
{
    throw "Could not enumerate repository EditorConfig files (exit $LASTEXITCODE)."
}
$paths = ($paths -join "`n").Split([char[]]@([char]0), [StringSplitOptions]::RemoveEmptyEntries)
[Array]::Sort($paths, [StringComparer]::Ordinal)
$settings = foreach ($path in $paths)
{
    $path
    foreach ($section in Get-EditorSections (Join-Path $root $path))
    {
        # Later globs override earlier ones. Within one section only the final value of a key counts.
        $section.Selector
        $keys = [string[]]$section.Values.Keys
        [Array]::Sort($keys, [StringComparer]::Ordinal)
        foreach ($key in $keys)
        {
            "$key=$($section.Values[$key])"
        }
    }
}

# Reviewed against PSAppDeployToolkit 18b4ca38316fb5e1e0605092cc3e2d557f7e319a.
# After an intentional policy change, compare the two reference files before updating these fingerprints.
$symbolHash = Get-PolicyHash $symbols
$settingsHash = Get-PolicyHash $settings
if ($symbolHash -cne 'DE549AC36BBEA7C6F584C0BFE631BF658361EB45A8C0FF4C1D10A3C09AFC72A9')
{
    throw "Banned API identifiers changed ($symbolHash). Review BannedSymbols.txt against the reference."
}
if ($settingsHash -cne '5213E74F11866D0101F119E0642768C471A81BCFD5155864B3C8D610ADC6A8E2')
{
    throw "EditorConfig policy changed ($settingsHash). Review the shared scopes, nested files and file-specific exceptions."
}

& (Join-Path $PSScriptRoot 'Test-PackagePolicy.ps1') -ReferencePSADTRoot $ReferencePSADTRoot -RestorePSADTPackages:$RestorePSADTPackages

$projects = @($solution)
if ($IncludeTools)
{
    $projects += Join-Path $root 'tools/BannerDrawingGenerator/BannerDrawingGenerator.csproj'
    $projects += Join-Path $root 'tools/Fluence.WindowProbe/Fluence.WindowProbe.csproj'
}
foreach ($project in $projects)
{
    & dotnet msbuild $project -nologo -v:minimal -p:Configuration=Release -target:CheckFluenceCodePolicy
    if ($LASTEXITCODE -ne 0)
    {
        throw "The effective code policy check failed for $project (exit $LASTEXITCODE)."
    }
}
