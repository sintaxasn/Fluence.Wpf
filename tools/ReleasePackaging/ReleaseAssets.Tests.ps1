BeforeAll {
    Import-Module (Join-Path $PSScriptRoot 'ReleaseAssets.psm1') -Force -ErrorAction Stop

    $script:releaseTag = 'v0.9.8-rc.1'
    $script:releaseCommit = 'd' * 40
    $script:releaseSdk = '10.0.402'
    $script:releaseRepository = 'fixture/fluence'
    $script:expectedNames = @(
        'Fluence.Wpf-v0.9.8-rc.1-net472.zip'
        'Fluence.Wpf-v0.9.8-rc.1-net10.0-windows.zip'
        'Fluence.Wpf.Demo-v0.9.8-rc.1-net472.zip'
        'Fluence.Wpf.0.9.8-rc.1.nupkg'
        'Fluence.Wpf.0.9.8-rc.1.snupkg'
        'Fluence.Wpf.PowerShell-0.9.8-rc.1.zip'
        'Fluence.Wpf.PowerShell.0.9.8-rc.1.nupkg'
    )

    function New-ReleaseFixtureCandidate
    {
        param([string]$Directory, [string]$BuildMarker)

        $null = New-Item -ItemType Directory -Path $Directory
        foreach ($name in $script:expectedNames)
        {
            Set-Content -LiteralPath (Join-Path $Directory $name) -Value "$BuildMarker $name"
        }
        New-FluenceReleaseManifest -Directory $Directory -Tag $script:releaseTag -Commit $script:releaseCommit -Sdk $script:releaseSdk
    }

    function Invoke-ReleaseFixture
    {
        param([int]$Attempt)

        $candidate = if ($Attempt -eq 1) { $script:fixture.Canonical } else { $script:fixture.Rebuilt }
        $artifactId = if ($Attempt -eq 1) { 17 } else { 23 }
        Sync-FluenceGitHubRelease -Repository $script:releaseRepository -Tag $script:releaseTag -Commit $script:releaseCommit `
            -CandidateDirectory $candidate -CandidateArtifactId $artifactId -NotesFile $script:fixture.Notes `
            -OutputDirectory (Join-Path $script:fixture.Root "output-$Attempt")
    }

    function New-PackageFixture
    {
        param([string]$Path, [hashtable]$Entries)

        $archive = [System.IO.Compression.ZipFile]::Open($Path, [System.IO.Compression.ZipArchiveMode]::Create)
        try
        {
            foreach ($name in $Entries.Keys)
            {
                $writer = [System.IO.StreamWriter]::new($archive.CreateEntry($name).Open())
                try { $writer.Write($Entries[$name]) }
                finally { $writer.Dispose() }
            }
        }
        finally { $archive.Dispose() }
    }
}

Describe 'Recoverable GitHub release' {
    BeforeEach {
        $root = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        $script:fixture = @{
            Root = $root
            Canonical = Join-Path $root 'canonical'
            Rebuilt = Join-Path $root 'rebuilt'
            Remote = Join-Path $root 'remote'
            Notes = Join-Path $root 'notes.md'
            Archive = Join-Path $root 'retained.zip'
            Release = $null
            Assets = [System.Collections.Generic.List[object]]::new()
            Uploads = [System.Collections.Generic.List[string]]::new()
            Deleted = [System.Collections.Generic.List[long]]::new()
            NextAssetId = 100
            FailAfter = -1
            FailPublishing = $false
            CreateStarter = $false
            DraftReadDelay = 0
            ArchiveDownloads = 0
            Publications = 0
        }
        $null = New-Item -ItemType Directory -Path $script:fixture.Remote
        New-ReleaseFixtureCandidate $script:fixture.Canonical 'original'
        New-ReleaseFixtureCandidate $script:fixture.Rebuilt 'rebuilt with different bytes'
        [System.IO.Compression.ZipFile]::CreateFromDirectory($script:fixture.Canonical, $script:fixture.Archive)
        Set-Content -LiteralPath $script:fixture.Notes -Value 'Fixture notes'

        Mock Get-GitHubRelease -ModuleName ReleaseAssets {
            if ($script:fixture.Release -and $script:fixture.DraftReadDelay -gt 0)
            {
                $script:fixture.DraftReadDelay--
                return
            }
            $script:fixture.Release
        }
        Mock Get-GitHubReleaseAsset -ModuleName ReleaseAssets { $script:fixture.Assets }
        Mock Save-GitHubReleaseDownload -ModuleName ReleaseAssets {
            if ($Endpoint -eq "repos/$script:releaseRepository/actions/artifacts/17/zip")
            {
                $script:fixture.ArchiveDownloads++
                Copy-Item -LiteralPath $script:fixture.Archive -Destination $Path
                return
            }

            $assetId = [long]($Endpoint -split '/')[-1]
            $asset = $script:fixture.Assets | Where-Object id -eq $assetId
            Copy-Item -LiteralPath (Join-Path $script:fixture.Remote $asset.name) -Destination $Path
        }
        Mock Invoke-ReleaseGh -ModuleName ReleaseAssets {
            switch ($ArgumentList[0..1] -join ' ')
            {
                'release create' {
                    if ($script:fixture.Release) { throw 'Duplicate draft creation' }
                    $notesIndex = [array]::IndexOf($ArgumentList, '--notes-file') + 1
                    $script:fixture.Release = [pscustomobject]@{
                        id = 15
                        draft = $true
                        body = Get-Content -LiteralPath $ArgumentList[$notesIndex] -Raw -ErrorAction Stop
                    }
                }
                'release upload' {
                    $path = $ArgumentList[3]
                    $name = Split-Path $path -Leaf
                    if ($script:fixture.Assets | Where-Object name -ceq $name) { throw "Duplicate upload of $name" }
                    $asset = [pscustomobject]@{ id = $script:fixture.NextAssetId; name = $name; state = 'starter'; size = 0; digest = $null }
                    $script:fixture.NextAssetId++
                    if ($script:fixture.Uploads.Count -eq $script:fixture.FailAfter)
                    {
                        if ($script:fixture.CreateStarter) { $script:fixture.Assets.Add($asset) }
                        throw 'Injected interrupted upload'
                    }
                    $asset.state = 'uploaded'
                    $asset.size = (Get-Item -LiteralPath $path).Length
                    $asset.digest = 'sha256:' + (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant()
                    Copy-Item -LiteralPath $path -Destination $script:fixture.Remote
                    $script:fixture.Assets.Add($asset)
                    $script:fixture.Uploads.Add($name)
                }
                'api --method' {
                    $assetId = [long]($ArgumentList[-1] -split '/')[-1]
                    $asset = $script:fixture.Assets | Where-Object id -eq $assetId
                    if ($ArgumentList[2] -ne 'DELETE' -or $asset.state -ne 'starter' -or $asset.size -ne 0)
                    {
                        throw 'Tried to delete an uploaded asset'
                    }
                    $null = $script:fixture.Assets.Remove($asset)
                    $script:fixture.Deleted.Add($assetId)
                }
                'release edit' {
                    if ($script:fixture.FailPublishing) { throw 'Injected interrupted publication' }
                    $script:fixture.Release.draft = $false
                    $script:fixture.Publications++
                }
                default { throw "Unexpected GitHub operation: $($ArgumentList -join ' ')" }
            }
        }
    }

    It 'retries with the original bytes after <After> successful uploads' -ForEach @(0..7 | ForEach-Object { @{ After = $_ } }) {
        $script:fixture.FailAfter = $After
        { Invoke-ReleaseFixture 1 } | Should -Throw '*Injected interrupted upload*'
        $script:fixture.Release.draft | Should -BeTrue
        $script:fixture.Uploads.Count | Should -Be $After
        $script:fixture.FailAfter = -1

        Invoke-ReleaseFixture 2

        $script:fixture.Release.draft | Should -BeFalse
        $script:fixture.ArchiveDownloads | Should -Be 1
        $script:fixture.Uploads.Count | Should -Be ($script:expectedNames.Count + 1)
        $script:fixture.Deleted.Count | Should -Be 0
        $script:fixture.Publications | Should -Be 1
        foreach ($name in $script:expectedNames)
        {
            (Get-FileHash -LiteralPath (Join-Path $script:fixture.Remote $name)).Hash |
                Should -BeExactly (Get-FileHash -LiteralPath (Join-Path $script:fixture.Canonical $name)).Hash
        }
    }

    It 'removes an empty interrupted-upload starter and preserves completed uploads' {
        $script:fixture.CreateStarter = $true
        $script:fixture.FailAfter = 2
        { Invoke-ReleaseFixture 1 } | Should -Throw '*Injected interrupted upload*'
        $starterId = ($script:fixture.Assets | Where-Object state -eq 'starter').id
        $script:fixture.FailAfter = -1

        Invoke-ReleaseFixture 2

        $script:fixture.Deleted.Count | Should -Be 1
        $script:fixture.Deleted[0] | Should -Be $starterId
        $script:fixture.Uploads.Count | Should -Be ($script:expectedNames.Count + 1)
    }

    It 'reads a newly created draft through a temporary listing delay without recreating it' {
        $script:fixture.DraftReadDelay = 2
        Mock Start-Sleep -ModuleName ReleaseAssets {}

        Invoke-ReleaseFixture 1

        Should -Invoke Invoke-ReleaseGh -ModuleName ReleaseAssets -Times 1 -Exactly -ParameterFilter { $ArgumentList[1] -eq 'create' }
        $script:fixture.Publications | Should -Be 1
    }

    It 'recovers uploaded packages after draft publication fails and the Actions artifact expires' {
        $script:fixture.FailPublishing = $true
        { Invoke-ReleaseFixture 1 } | Should -Throw '*Injected interrupted publication*'
        $script:fixture.FailPublishing = $false
        Remove-Item -LiteralPath $script:fixture.Archive

        Invoke-ReleaseFixture 2
        Invoke-ReleaseFixture 3

        $script:fixture.ArchiveDownloads | Should -Be 0
        $script:fixture.Uploads.Count | Should -Be ($script:expectedNames.Count + 1)
        $script:fixture.Publications | Should -Be 1
        foreach ($name in $script:expectedNames | Where-Object { $_ -match '\.s?nupkg$' })
        {
            (Get-FileHash -LiteralPath (Join-Path $script:fixture.Root "output-3/$name")).Hash |
                Should -BeExactly (Get-FileHash -LiteralPath (Join-Path $script:fixture.Canonical $name)).Hash
        }
    }

    It 'fails on a changed <AssetKind> without deleting or uploading assets' -ForEach @(
        @{ AssetKind = 'canonical asset' }
        @{ AssetKind = 'manifest' }
        @{ AssetKind = 'unexpected asset' }
    ) {
        $script:fixture.FailPublishing = $true
        { Invoke-ReleaseFixture 1 } | Should -Throw '*Injected interrupted publication*'
        switch ($AssetKind)
        {
            'canonical asset' { $script:fixture.Assets[1].digest = 'sha256:' + ('0' * 64) }
            'manifest' { Add-Content -LiteralPath (Join-Path $script:fixture.Remote 'Fluence.ReleaseManifest.json') -Value 'tampered' }
            'unexpected asset' { $script:fixture.Assets.Add([pscustomobject]@{ name = 'unexpected.zip' }) }
        }

        { Invoke-ReleaseFixture 2 } | Should -Throw

        $script:fixture.Uploads.Count | Should -Be ($script:expectedNames.Count + 1)
        $script:fixture.Deleted.Count | Should -Be 0
        $script:fixture.Publications | Should -Be 0
    }

    It 'refuses to alter an existing release without recorded provenance' {
        $script:fixture.Release = [pscustomobject]@{ id = 15; draft = $false; body = 'Historical release' }

        { Invoke-ReleaseFixture 1 } | Should -Throw '*recorded artifact origin*'

        $script:fixture.Uploads.Count | Should -Be 0
        $script:fixture.Publications | Should -Be 0
    }
}

Describe 'Published package integrity' {
    BeforeEach {
        $root = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        $null = New-Item -ItemType Directory -Path $root
        $script:package = Join-Path $root 'original.nupkg'
        $script:feedPackage = Join-Path $root 'feed.nupkg'
        $script:feedUri = [uri]'https://fixture.invalid/package'
        New-PackageFixture $script:package @{ 'library.dll' = 'original payload'; 'metadata.nuspec' = 'original metadata' }

        Mock Invoke-WebRequest -ModuleName ReleaseAssets {
            if ($script:feedStatus -eq 200) { Copy-Item -LiteralPath $script:feedPackage -Destination $OutFile -Force }
            [pscustomobject]@{ StatusCode = $script:feedStatus }
        }
    }

    It 'accepts repository signing that preserves the package payload' {
        $script:feedStatus = 200
        New-PackageFixture $script:feedPackage @{
            '.signature.p7s' = 'repository signature'
            'library.dll' = 'original payload'
            'metadata.nuspec' = 'original metadata'
        }

        Test-FluencePublishedPackage -CanonicalPackage $script:package -FeedUri $script:feedUri | Should -BeTrue
    }

    It 'rejects a same-version package with different content' {
        $script:feedStatus = 200
        New-PackageFixture $script:feedPackage @{ 'library.dll' = 'changed payload'; 'metadata.nuspec' = 'original metadata' }

        { Test-FluencePublishedPackage -CanonicalPackage $script:package -FeedUri $script:feedUri } |
            Should -Throw '*differs from the recorded release*'
    }

    It 'treats a feed response for a different package version as unpublished' {
        $script:feedStatus = 200
        Remove-Item -LiteralPath $script:package, $script:feedPackage -Force -ErrorAction SilentlyContinue
        $canonicalNuspec = "<?xml version=`"1.0`" encoding=`"utf-8`"?><package><metadata><id>Fluence.Wpf.PowerShell</id><version>0.9.9</version></metadata></package>"
        $feedNuspec = "<?xml version=`"1.0`" encoding=`"utf-8`"?><package><metadata><id>Fluence.Wpf.PowerShell</id><version>0.9.7</version></metadata></package>"
        New-PackageFixture $script:package @{ 'Fluence.Wpf.PowerShell.nuspec' = $canonicalNuspec; 'library.dll' = 'payload' }
        New-PackageFixture $script:feedPackage @{ 'Fluence.Wpf.PowerShell.nuspec' = $feedNuspec; 'library.dll' = 'payload' }

        Test-FluencePublishedPackage -CanonicalPackage $script:package -FeedUri $script:feedUri | Should -BeFalse
    }

    It 'distinguishes a missing package from an unavailable feed' {
        $script:feedStatus = 404
        Test-FluencePublishedPackage -CanonicalPackage $script:package -FeedUri $script:feedUri | Should -BeFalse
        $script:feedStatus = 503
        { Test-FluencePublishedPackage -CanonicalPackage $script:package -FeedUri $script:feedUri } | Should -Throw '*503*'
    }
}
