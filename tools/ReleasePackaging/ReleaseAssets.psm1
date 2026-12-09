Set-StrictMode -Version Latest

$script:manifestName = 'Fluence.ReleaseManifest.json'

function Get-ReleaseFileName
{
    param([string]$Tag)

    $version = $Tag.Substring(1)
    @(
        "Fluence.Wpf-$Tag-net472.zip"
        "Fluence.Wpf-$Tag-net10.0-windows.zip"
        "Fluence.Wpf.Demo-$Tag-net472.zip"
        "Fluence.Wpf.$version.nupkg"
        "Fluence.Wpf.$version.snupkg"
        "Fluence.Wpf.PowerShell-$version.zip"
        "Fluence.Wpf.PowerShell.$version.nupkg"
    )
}

<#
.SYNOPSIS
    Records the hashes and build provenance of a complete release candidate.
#>
function New-FluenceReleaseManifest
{
    [CmdletBinding(SupportsShouldProcess)]
    param(
        [Parameter(Mandatory)] [string]$Directory,
        [Parameter(Mandatory)] [ValidatePattern('^v\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')] [string]$Tag,
        [Parameter(Mandatory)] [ValidatePattern('^[0-9a-f]{40}$')] [string]$Commit,
        [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+$')] [string]$Sdk
    )

    $names = @(Get-ReleaseFileName -Tag $Tag)
    $present = @(Get-ChildItem -LiteralPath $Directory -File | ForEach-Object Name)
    if ($present.Count -ne $names.Count -or (Compare-Object $names $present -CaseSensitive))
    {
        throw "The staged release directory does not contain exactly the expected assets for $Tag."
    }

    $files = foreach ($name in $names)
    {
        $path = Join-Path $Directory $name
        $length = (Get-Item -LiteralPath $path).Length
        if ($length -le 0) { throw "The staged asset '$name' is empty." }
        [ordered]@{
            name = $name
            length = $length
            sha256 = (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()
        }
    }
    $manifestPath = Join-Path $Directory $script:manifestName
    if ($PSCmdlet.ShouldProcess($manifestPath, 'Write release manifest'))
    {
        [ordered]@{
            schema = 1
            tag = $Tag
            commit = $Commit
            sdk = $Sdk
            files = @($files)
        } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding utf8NoBOM
    }
}

function Read-ReleaseManifest
{
    param([string]$Directory, [string]$Tag, [string]$Commit, [string]$Digest)

    $path = Join-Path $Directory $script:manifestName
    if ((Get-FileHash -LiteralPath $path -ErrorAction Stop).Hash -ine $Digest)
    {
        throw "The release manifest for $Tag does not match its recorded SHA-256."
    }
    $manifest = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -ErrorAction Stop
    if ($manifest.schema -ne 1 -or $manifest.tag -cne $Tag -or $manifest.commit -cne $Commit -or
        $manifest.sdk -notmatch '^\d+\.\d+\.\d+$')
    {
        throw "The release manifest does not match $Tag at commit $Commit or has invalid provenance."
    }

    $expected = @(Get-ReleaseFileName -Tag $Tag)
    $listed = @($manifest.files | ForEach-Object name)
    if ($listed.Count -ne $expected.Count -or (Compare-Object $expected $listed -CaseSensitive))
    {
        throw "The release manifest for $Tag has an unexpected asset list."
    }
    foreach ($file in $manifest.files)
    {
        if ($file.sha256 -notmatch '^[0-9a-f]{64}$' -or $file.length -le 0)
        {
            throw "The release manifest has invalid integrity data for '$($file.name)'."
        }
    }

    @([pscustomobject]@{ name = $script:manifestName; length = (Get-Item -LiteralPath $path).Length; sha256 = $Digest }) +
        @($manifest.files)
}

function Assert-ReleaseFile
{
    param([string]$Path, [pscustomobject]$File)

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf) -or
        (Get-Item -LiteralPath $Path).Length -ne $File.length -or
        (Get-FileHash -LiteralPath $Path).Hash -ine $File.sha256)
    {
        throw "Release asset '$($File.name)' does not match the recorded length and SHA-256."
    }
}

function Invoke-ReleaseGh
{
    param([string[]]$ArgumentList)

    $output = & gh @ArgumentList
    if ($LASTEXITCODE -ne 0)
    {
        throw "GitHub CLI failed (exit $LASTEXITCODE) while running '$($ArgumentList[0]) $($ArgumentList[1])'."
    }
    $output
}

function Get-GitHubRelease
{
    param([string]$Repository, [string]$Tag)

    # List includes drafts for writers. An API/auth error must not be treated as a missing release.
    $json = Invoke-ReleaseGh @('api', "repos/$Repository/releases?per_page=50", '--paginate', '--slurp')
    $pages = ($json -join "`n") | ConvertFrom-Json -NoEnumerate
    $matchesForTag = @(
        foreach ($page in $pages)
        {
            $page | Where-Object { $_.tag_name -ceq $Tag }
        }
    )
    if ($matchesForTag.Count -gt 1) { throw "More than one GitHub release exists for $Tag." }
    $matchesForTag
}

function Get-GitHubReleaseAsset
{
    param([string]$Repository, [long]$ReleaseId)

    $json = Invoke-ReleaseGh @('api', "repos/$Repository/releases/$ReleaseId/assets?per_page=100", '--paginate', '--slurp')
    $pages = ($json -join "`n") | ConvertFrom-Json -NoEnumerate
    foreach ($page in $pages) { $page }
}

function Save-GitHubReleaseDownload
{
    param([string]$Endpoint, [string]$Accept, [string]$Path)

    $null = Invoke-WebRequest -Uri "https://api.github.com/$Endpoint" -Headers @{
        Authorization = "Bearer $env:GH_TOKEN"
        Accept = $Accept
        'X-GitHub-Api-Version' = '2022-11-28'
    } -OutFile $Path -ErrorAction Stop
}

function Get-MissingReleaseFile
{
    param([object[]]$Files, [object[]]$Assets)

    foreach ($asset in $Assets)
    {
        if ($asset.name -cnotin $Files.name)
        {
            throw "GitHub has an asset named '$($asset.name)' outside the recorded release."
        }
    }

    foreach ($file in $Files)
    {
        $entries = @($Assets | Where-Object { $_.name -ceq $file.name })
        if ($entries.Count -eq 0)
        {
            [pscustomobject]@{ File = $file; StarterId = $null }
            continue
        }
        if ($entries.Count -gt 1) { throw "GitHub contains duplicate assets named '$($file.name)'." }

        $remote = $entries[0]
        if ($remote.state -eq 'starter' -and $remote.size -eq 0)
        {
            # A failed upload can leave an empty starter. Only this non-asset may be discarded.
            [pscustomobject]@{ File = $file; StarterId = $remote.id }
        }
        elseif ($remote.state -ne 'uploaded' -or $remote.size -ne $file.length -or
            $remote.digest -ine "sha256:$($file.sha256)")
        {
            throw "GitHub asset '$($file.name)' differs from the recorded release. Existing uploaded assets will not be replaced."
        }
    }
}

<#
.SYNOPSIS
    Completes a GitHub release from its recorded immutable candidate.
.DESCRIPTION
    Verifies existing assets, uploads missing assets from the original candidate,
    and writes verified packages to the output directory for subsequent feed pushes.
#>
function Sync-FluenceGitHubRelease
{
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)] [string]$Repository,
        [Parameter(Mandatory)] [ValidatePattern('^v\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')] [string]$Tag,
        [Parameter(Mandatory)] [ValidatePattern('^[0-9a-f]{40}$')] [string]$Commit,
        [Parameter(Mandatory)] [string]$CandidateDirectory,
        [Parameter(Mandatory)] [ValidateRange(1, [long]::MaxValue)] [long]$CandidateArtifactId,
        [Parameter(Mandatory)] [string]$NotesFile,
        [Parameter(Mandatory)] [string]$OutputDirectory
    )

    if (Test-Path -LiteralPath $OutputDirectory) { throw "Release output directory already exists: $OutputDirectory" }
    $null = New-Item -ItemType Directory -Path $OutputDirectory

    $candidateManifest = Join-Path $CandidateDirectory $script:manifestName
    $candidateDigest = (Get-FileHash -LiteralPath $candidateManifest).Hash.ToLowerInvariant()
    $release = Get-GitHubRelease -Repository $Repository -Tag $Tag
    if ($null -eq $release)
    {
        # Validate all files before creating the draft. Store the immutable origin in the same operation.
        foreach ($file in (Read-ReleaseManifest -Directory $CandidateDirectory -Tag $Tag -Commit $Commit -Digest $candidateDigest))
        {
            Assert-ReleaseFile (Join-Path $CandidateDirectory $file.name) $file
        }
        $notes = Get-Content -LiteralPath $NotesFile -Raw
        $draftNotes = Join-Path $OutputDirectory 'draft-notes.md'
        "$notes`n<!-- fluence-release-origin: artifact=$CandidateArtifactId manifest=$candidateDigest -->" |
            Set-Content -LiteralPath $draftNotes -Encoding utf8NoBOM
        $create = @('release', 'create', $Tag, '--repo', $Repository, '--draft', '--verify-tag',
            '--title', "Fluence.Wpf $Tag", '--notes-file', $draftNotes)
        if ($Tag.Contains('-')) { $create += '--prerelease' }
        $null = Invoke-ReleaseGh $create
        # The release listing can lag draft creation. Retry the lookup without creating again.
        for ($attempt = 0; $attempt -lt 5 -and $null -eq $release; $attempt++)
        {
            if ($attempt -gt 0) { Start-Sleep -Milliseconds 500 }
            $release = Get-GitHubRelease -Repository $Repository -Tag $Tag
        }
        if ($null -eq $release) { throw "The draft release for $Tag could not be read after creation." }
    }

    $origins = [regex]::Matches(($release.body ?? ''), '<!-- fluence-release-origin: artifact=([1-9][0-9]*) manifest=([0-9a-f]{64}) -->')
    if ($origins.Count -ne 1)
    {
        throw "The existing GitHub release for $Tag must have exactly one recorded artifact origin to resume safely."
    }
    $origin = $origins[0]
    $artifactId = $origin.Groups[1].Value
    $digest = $origin.Groups[2].Value
    $assets = @(Get-GitHubReleaseAsset -Repository $Repository -ReleaseId $release.id)
    $sourceDirectory = $null

    if ($digest -ceq $candidateDigest)
    {
        $sourceDirectory = $CandidateDirectory
        $files = @(Read-ReleaseManifest -Directory $sourceDirectory -Tag $Tag -Commit $Commit -Digest $digest)
    }
    else
    {
        $remoteManifest = $assets | Where-Object { $_.name -ceq $script:manifestName -and $_.state -eq 'uploaded' }
        if ($null -ne $remoteManifest)
        {
            $manifestPath = Join-Path $OutputDirectory $script:manifestName
            Save-GitHubReleaseDownload -Endpoint "repos/$Repository/releases/assets/$($remoteManifest.id)" -Accept 'application/octet-stream' -Path $manifestPath
            $files = @(Read-ReleaseManifest -Directory $OutputDirectory -Tag $Tag -Commit $Commit -Digest $digest)
        }
        else
        {
            $files = @()
        }
    }

    $missing = @(if ($files.Count -gt 0) { Get-MissingReleaseFile -Files $files -Assets $assets })
    if ($null -eq $sourceDirectory -and ($files.Count -eq 0 -or $missing.Count -gt 0))
    {
        # Only needed for an interrupted upload from a different build attempt. Once all
        # assets are on the release, the release itself survives Actions artifact expiry.
        $archive = Join-Path $OutputDirectory 'retained-release.zip'
        Save-GitHubReleaseDownload -Endpoint "repos/$Repository/actions/artifacts/$artifactId/zip" -Accept 'application/vnd.github+json' -Path $archive
        $sourceDirectory = Join-Path $OutputDirectory 'retained-release'
        Expand-Archive -LiteralPath $archive -DestinationPath $sourceDirectory
        $files = @(Read-ReleaseManifest -Directory $sourceDirectory -Tag $Tag -Commit $Commit -Digest $digest)
        $missing = @(Get-MissingReleaseFile -Files $files -Assets $assets)
    }

    if ($null -ne $sourceDirectory)
    {
        foreach ($file in $files) { Assert-ReleaseFile (Join-Path $sourceDirectory $file.name) $file }
    }
    foreach ($item in $missing)
    {
        if ($item.StarterId)
        {
            $null = Invoke-ReleaseGh @('api', '--method', 'DELETE', "repos/$Repository/releases/assets/$($item.StarterId)")
        }
        $path = Join-Path $sourceDirectory $item.File.name
        $null = Invoke-ReleaseGh @('release', 'upload', $Tag, $path, '--repo', $Repository)
    }

    $assets = @(Get-GitHubReleaseAsset -Repository $Repository -ReleaseId $release.id)
    if (Get-MissingReleaseFile -Files $files -Assets $assets) { throw "GitHub release $Tag is missing expected assets after upload." }

    # Prepare the verified packages for both feeds before publishing the draft.
    foreach ($file in $files | Where-Object { $_.name -match '\.s?nupkg$' })
    {
        $output = Join-Path $OutputDirectory $file.name
        if ($null -ne $sourceDirectory)
        {
            Copy-Item -LiteralPath (Join-Path $sourceDirectory $file.name) -Destination $output
        }
        else
        {
            $remote = $assets | Where-Object { $_.name -ceq $file.name }
            Save-GitHubReleaseDownload -Endpoint "repos/$Repository/releases/assets/$($remote.id)" -Accept 'application/octet-stream' -Path $output
        }
        Assert-ReleaseFile $output $file
    }

    if ($release.draft)
    {
        $null = Invoke-ReleaseGh @('release', 'edit', $Tag, '--draft=false', '--repo', $Repository)
    }
}

function Get-PackageIdentity
{
    param([string]$Path)

    $package = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try
    {
        $entry = $package.Entries | Where-Object { $_.FullName -like '*.nuspec' -and $_.FullName -notmatch '[\\/]' } | Select-Object -First 1
        if ($null -eq $entry) { return $null }
        $reader = [System.IO.StreamReader]::new($entry.Open())
        try
        {
            [xml]$nuspec = $reader.ReadToEnd()
        }
        catch
        {
            return $null
        }
        finally
        {
            $reader.Dispose()
        }

        $idNode = $nuspec.SelectSingleNode('/*[local-name()="package"]/*[local-name()="metadata"]/*[local-name()="id"]')
        $versionNode = $nuspec.SelectSingleNode('/*[local-name()="package"]/*[local-name()="metadata"]/*[local-name()="version"]')
        if ($null -eq $idNode -or $null -eq $versionNode) { return $null }
        $id = [string]$idNode.InnerText
        $version = [string]$versionNode.InnerText
        if ([string]::IsNullOrWhiteSpace($id) -or [string]::IsNullOrWhiteSpace($version)) { return $null }
        return [pscustomobject]@{ Id = $id; Version = $version }
    }
    finally
    {
        $package.Dispose()
    }
}

function Get-PackageEntryHash
{
    param([string]$Path)

    $package = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try
    {
        $names = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
        foreach ($entry in $package.Entries)
        {
            # Repository signing changes the archive bytes, but must leave payload entries intact.
            if ($entry.FullName -ceq '.signature.p7s' -or $entry.FullName.EndsWith('/')) { continue }
            if (-not $names.Add($entry.FullName)) { throw "Package contains a duplicate entry '$($entry.FullName)'." }
            $stream = $entry.Open()
            try
            {
                "$((Get-FileHash -InputStream $stream).Hash) $($entry.FullName)"
            }
            finally
            {
                $stream.Dispose()
            }
        }
    }
    finally
    {
        $package.Dispose()
    }
}

<#
.SYNOPSIS
    Checks whether a public feed already contains the verified release payload.
.DESCRIPTION
    Returns false for a missing package and throws for conflicting content or a feed error.
    A feed that answers with a different package version is missing the requested version.
    Archive bytes may differ when a feed appends its repository signature.
#>
function Test-FluencePublishedPackage
{
    [CmdletBinding()]
    [OutputType([bool])]
    param(
        [Parameter(Mandatory)] [string]$CanonicalPackage,
        [Parameter(Mandatory)] [uri]$FeedUri
    )

    $temporary = [System.IO.Path]::GetTempFileName()
    try
    {
        $response = Invoke-WebRequest -Uri $FeedUri -OutFile $temporary -PassThru -SkipHttpErrorCheck -ErrorAction Stop
        if ($response.StatusCode -eq 404) { return $false }
        if ($response.StatusCode -ne 200) { throw "Package lookup returned HTTP $($response.StatusCode) for $FeedUri." }

        $expectedIdentity = Get-PackageIdentity -Path $CanonicalPackage
        $publishedIdentity = Get-PackageIdentity -Path $temporary
        if ($null -ne $expectedIdentity -and $null -ne $publishedIdentity -and
            (-not [string]::Equals($expectedIdentity.Id, $publishedIdentity.Id, [System.StringComparison]::Ordinal) -or
             -not [string]::Equals($expectedIdentity.Version, $publishedIdentity.Version, [System.StringComparison]::Ordinal)))
        {
            return $false
        }

        $expected = @(Get-PackageEntryHash -Path $CanonicalPackage)
        $published = @(Get-PackageEntryHash -Path $temporary)
        if ($expected.Count -eq 0 -or (Compare-Object $expected $published -CaseSensitive))
        {
            throw "The published package at $FeedUri differs from the recorded release."
        }
        return $true
    }
    finally
    {
        [System.IO.File]::Delete($temporary)
    }
}

Export-ModuleMember -Function New-FluenceReleaseManifest, Sync-FluenceGitHubRelease, Test-FluencePublishedPackage
