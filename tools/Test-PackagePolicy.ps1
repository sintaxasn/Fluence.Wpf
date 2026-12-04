# Check the declared versions and the actual NuGet graph after locked restore.
[CmdletBinding()]
param(
    [string]$ReferencePSADTRoot,
    [switch]$RestorePSADTPackages
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$policy = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'PSADTPackagePolicy.psd1')
$upstream = $policy.Packages + $policy.VendoredOnly
$standalone = $upstream.Clone()
foreach ($entry in $policy.Standalone.GetEnumerator())
{
    $standalone[$entry.Key] = $entry.Value
}

function Get-PackageVersions([string]$Path)
{
    $versions = @{}
    $document = [xml](Get-Content -LiteralPath $Path -Raw)
    foreach ($pin in $document.SelectNodes('/Project/ItemGroup/PackageVersion'))
    {
        $versions.Add($pin.GetAttribute('Include'), $pin.GetAttribute('Version'))
    }
    return $versions
}

function Assert-Version([string]$Location, [string]$Package, [string]$Expected, [string]$Actual)
{
    if ($Expected -cne $Actual)
    {
        throw "${Location}: expected $Package '$Expected' under PSADT package policy, got '$Actual'."
    }
}

function Assert-PackageMap([string]$Location, [hashtable]$Expected, [hashtable]$Actual)
{
    foreach ($id in @($Expected.Keys) + @($Actual.Keys) | Sort-Object -Unique)
    {
        Assert-Version $Location $id $Expected[$id] $Actual[$id]
    }
}

function Get-EvaluatedPackages([string]$Project)
{
    $result = & dotnet msbuild $Project -nologo -property:TargetFramework=net472 -getItem:PackageVersion -getProperty:NuGetLockFilePath
    if ($LASTEXITCODE -ne 0)
    {
        throw "Could not evaluate NuGet's inputs for ${Project}: $result"
    }
    $evaluation = ($result -join "`n") | ConvertFrom-Json
    $versions = @{}
    foreach ($item in $evaluation.Items.PackageVersion)
    {
        $versions.Add($item.Identity, $item.Version)
    }
    return [pscustomobject]@{ Versions = $versions; Lock = $evaluation.Properties.NuGetLockFilePath }
}

function Write-HostPackages([string]$Path, [hashtable]$Versions)
{
    $document = [xml]'<Project><ItemGroup /></Project>'
    foreach ($entry in $Versions.GetEnumerator())
    {
        $item = $document.CreateElement('PackageVersion')
        $item.SetAttribute('Include', $entry.Key)
        $item.SetAttribute('Version', $entry.Value)
        [void]$document.Project.FirstChild.AppendChild($item)
    }
    $document.Save($Path)
}

if ($ReferencePSADTRoot)
{
    $vendor = Join-Path $ReferencePSADTRoot 'vendor/Fluence.Wpf'
    $firstParty = Get-PackageVersions (Join-Path $ReferencePSADTRoot 'Directory.Packages.props')
    $vendorOnly = Get-PackageVersions (Join-Path $vendor 'Directory.Packages.props')
    foreach ($id in $firstParty.Keys)
    {
        $vendorOnly.Remove($id)
    }
    Assert-PackageMap "PSADT central package snapshot ($($policy.Revision))" $firstParty $policy.Packages
    Assert-PackageMap "PSADT vendored package snapshot ($($policy.Revision))" $vendorOnly $policy.VendoredOnly

    $libraryLock = Get-Content -LiteralPath (Join-Path $vendor 'Fluence.Wpf/packages.lock.json') -Raw | ConvertFrom-Json
    foreach ($framework in $libraryLock.dependencies.PSObject.Properties)
    {
        $dependencies = @{}
        $provider = $framework.Value.'Microsoft.SourceLink.GitHub'
        foreach ($dependency in $provider.dependencies.PSObject.Properties)
        {
            if (!$upstream.ContainsKey($dependency.Name))
            {
                $dependencies[$dependency.Name] = $framework.Value.($dependency.Name).resolved
            }
        }
        Assert-PackageMap "PSADT vendored SourceLink graph ($($framework.Name))" $dependencies $policy.SourceLinkDependencies
    }
}

$library = 'Fluence.Wpf/Fluence.Wpf.csproj'
$sourceLink = 'Microsoft.SourceLink.GitHub', 'Microsoft.Build.Tasks.Git'
$projects = & git -C $root ls-files -z --cached --others --exclude-standard --deduplicate -- ':(glob)**/*.csproj' ':(exclude,glob)templates/**'
if ($LASTEXITCODE -ne 0)
{
    throw "Could not enumerate repository projects (exit $LASTEXITCODE)."
}
$projects = ($projects -join "`n").Split([char[]]@([char]0), [StringSplitOptions]::RemoveEmptyEntries)
if ($library -notin $projects)
{
    throw "Missing library project: $library"
}
$lockNames = 'packages.lock.json', 'packages.psadt.lock.json'
$paths = foreach ($project in $projects)
{
    foreach ($lockName in $lockNames)
    {
        $path = Join-Path (Split-Path -Parent $project) $lockName
        if (!(Test-Path -LiteralPath (Join-Path $root $path) -PathType Leaf))
        {
            throw "Missing lock file for ${project}: $path"
        }
        $path
    }
}
if ($env:GITHUB_ACTIONS -eq 'true')
{
    # Locked restore can recreate an absent file. CI must test the locks actually supplied by the PR.
    & git -C $root ls-files --error-unmatch -- @paths | Out-Null
    if ($LASTEXITCODE -ne 0)
    {
        throw 'Every project must commit both its standalone and PSADT lock files.'
    }
}

# Exercise SDK import order in a disposable PSADT vendor directory.
$temp = Get-Item -LiteralPath ([IO.Path]::GetTempPath())
$scratch = New-Item -ItemType Directory -Path (Join-Path $temp.FullName ('fluence-package-policy-' + [guid]::NewGuid().ToString('N')))
try
{
    $vendor = Join-Path $scratch.FullName 'vendor/Fluence.Wpf'
    $projectFolder = New-Item -ItemType Directory -Path (Join-Path $vendor 'Fluence.Wpf') -Force
    $probe = Join-Path $vendor $library
    Copy-Item -LiteralPath (Join-Path $root $library) -Destination $probe
    Copy-Item -LiteralPath (Join-Path $root 'Directory.Packages.props') -Destination $vendor
    Copy-Item -LiteralPath (Join-Path $root 'Directory.Build.props') -Destination $vendor
    $evaluation = Get-EvaluatedPackages $probe
    $local = $evaluation.Versions
    if ($evaluation.Lock)
    {
        Assert-Version 'Standalone library' 'lock file' (Join-Path $projectFolder.FullName 'packages.lock.json') ([IO.Path]::GetFullPath($evaluation.Lock))
    }
    foreach ($id in $local.Keys)
    {
        if ($standalone.ContainsKey($id))
        {
            Assert-Version 'Standalone Directory.Packages.props' $id $standalone[$id] $local[$id]
        }
    }
    # Without both explicit references, the SDK can supply its own SourceLink tasks.
    foreach ($id in $sourceLink)
    {
        Assert-Version 'Standalone Directory.Packages.props' $id $upstream[$id] $local[$id]
    }

    [IO.File]::WriteAllText((Join-Path $scratch.FullName 'PSADT.slnx'), '<Solution />')
    $hostPins = $policy.Packages.Clone()
    # A different host revision must win, including for a package previously pinned only in the vendor.
    $hostPins['Meziantou.Analyzer'] = '1.2.3-test'
    $hostPins['Meziantou.Polyfill'] = '7.8.9-test'
    $hostPins['Microsoft.SourceLink.GitHub'] = '4.5.6-test'
    $hostProps = Join-Path $scratch.FullName 'Directory.Packages.props'
    Write-HostPackages $hostProps $hostPins
    $hostEvaluation = Get-EvaluatedPackages $probe
    $expectedHost = $local.Clone()
    foreach ($id in $local.Keys)
    {
        if ($hostPins.ContainsKey($id))
        {
            $expectedHost[$id] = $hostPins[$id]
        }
    }
    Assert-PackageMap 'MSBuild in PSADT vendor directory' $expectedHost $hostEvaluation.Versions
    Assert-Version 'MSBuild in PSADT vendor directory' 'lock file' (Join-Path $projectFolder.FullName 'packages.psadt.lock.json') ([IO.Path]::GetFullPath($hostEvaluation.Lock))

    foreach ($id in $policy.Standalone.Keys)
    {
        $hostPins.Remove($id)
        $expectedHost.Remove($id)
    }
    Write-HostPackages $hostProps $hostPins
    Assert-PackageMap 'MSBuild with missing PSADT pins' $expectedHost (Get-EvaluatedPackages $probe).Versions

    if ($RestorePSADTPackages)
    {
        Write-HostPackages $hostProps $policy.Packages
        Copy-Item -LiteralPath (Join-Path $root 'Directory.Build.targets') -Destination $vendor
        $solution = [xml]'<Solution />'
        foreach ($project in $projects)
        {
            $relative = Split-Path -Parent $project
            $source = Join-Path $root $relative
            $destination = New-Item -ItemType Directory -Path (Join-Path $vendor $relative) -Force
            Copy-Item -LiteralPath (Join-Path $root $project), (Join-Path $source 'packages.psadt.lock.json') -Destination $destination.FullName
            $item = $solution.CreateElement('Project')
            $item.SetAttribute('Path', $project)
            [void]$solution.DocumentElement.AppendChild($item)
        }
        $restore = Join-Path $vendor 'PackagePolicy.slnx'
        $solution.Save($restore)
        & dotnet restore $restore --locked-mode --configfile (Join-Path $root 'nuget.config')
        if ($LASTEXITCODE -ne 0)
        {
            throw "PSADT locked restore failed (exit $LASTEXITCODE)."
        }
    }
}
finally
{
    if ($scratch.Parent.FullName -ne $temp.FullName.TrimEnd([IO.Path]::DirectorySeparatorChar))
    {
        throw "Unexpected package probe location: $($scratch.FullName)"
    }
    Remove-Item -LiteralPath $scratch.FullName -Force -Recurse
}

foreach ($lockPath in $paths)
{
    $expected = if ((Split-Path -Leaf $lockPath) -eq 'packages.lock.json') { $standalone } else { $upstream }
    $lock = Get-Content -LiteralPath (Join-Path $root $lockPath) -Raw | ConvertFrom-Json
    foreach ($framework in $lock.dependencies.PSObject.Properties)
    {
        $location = "$lockPath ($($framework.Name))"
        $graph = $framework.Value
        if ((Split-Path -Parent $lockPath) -eq 'Fluence.Wpf' -and !$framework.Name.Contains('/'))
        {
            foreach ($id in $sourceLink)
            {
                Assert-Version $location "$id reference type" 'Direct' $graph.$id.type
            }
        }
        if ($graph.'Microsoft.SourceLink.GitHub')
        {
            foreach ($entry in $policy.SourceLinkDependencies.GetEnumerator())
            {
                Assert-Version $location $entry.Key $entry.Value $graph.($entry.Key).resolved
            }
        }
        foreach ($package in $graph.PSObject.Properties)
        {
            $id = $package.Name
            $isRequested = $package.Value.type -in 'Direct', 'CentralTransitive'
            if (!$expected.ContainsKey($id) -or !($isRequested -or $local.ContainsKey($id)))
            {
                continue
            }
            $version = $expected[$id]
            $isRange = $version.StartsWith('[') -or $version.StartsWith('(')
            if (!$isRange)
            {
                Assert-Version $location $id $version $package.Value.resolved
            }
            if ($isRequested)
            {
                # NuGet lock files express an ordinary central version as an inclusive minimum.
                $requested = if ($isRange) { $version } else { "[$version,)" }
                Assert-Version $location "$id request" ($requested -replace '\s') ($package.Value.requested -replace '\s')
            }
        }
    }
}
Write-Host "Verified standalone and PSADT package versions for $($projects.Count) project lock pairs."
