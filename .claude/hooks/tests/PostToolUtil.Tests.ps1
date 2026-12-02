<#
Text-policy CLI regression fixture. Run with pwsh -File .claude/hooks/tests/PostToolUtil.Tests.ps1.
The fixture and its Git index live only under the system temporary directory.
#>

param([string]$PowerShellExecutable = 'pwsh')

$ErrorActionPreference = 'Stop'
$hook = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\post-tool-util.ps1'))
$fixture = Join-Path ([System.IO.Path]::GetTempPath()) ('fluence-text-policy-' + [guid]::NewGuid().ToString('N'))
$oldProjectRoot = $env:CLAUDE_PROJECT_DIR
$utf8Bom = [System.Text.UTF8Encoding]::new($true)

function Invoke-Policy {
    param([string[]]$Arguments, [int]$ExpectedExit)

    $output = & $PowerShellExecutable -NoProfile -File $hook @Arguments 2>&1
    if ($LASTEXITCODE -ne $ExpectedExit) {
        throw "Expected exit $ExpectedExit, got $LASTEXITCODE for $($Arguments -join ' '): $($output -join '; ')"
    }
    return $output
}

try {
    [void](New-Item -ItemType Directory -Path $fixture)
    $env:CLAUDE_PROJECT_DIR = $fixture
    & git -C $fixture init -q
    if ($LASTEXITCODE -ne 0) { throw 'git init failed.' }
    [System.IO.File]::WriteAllText((Join-Path $fixture 'tracked original.md'), "# Valid`n", $utf8Bom)
    [System.IO.File]::WriteAllText((Join-Path $fixture '.gitignore'), "ignored.md`n")
    & git -C $fixture add -- 'tracked original.md' '.gitignore'
    if ($LASTEXITCODE -ne 0) { throw 'git add failed.' }
    & git -C $fixture mv -- 'tracked original.md' 'tracked renamed with spaces.md'
    if ($LASTEXITCODE -ne 0) { throw 'git mv failed.' }
    [System.IO.File]::WriteAllText((Join-Path $fixture 'new with spaces.md'), "# Missing BOM`n", [System.Text.UTF8Encoding]::new($false))
    [System.IO.File]::WriteAllText((Join-Path $fixture 'ignored.md'), "# Missing BOM`n", [System.Text.UTF8Encoding]::new($false))

    $tracked = Invoke-Policy -Arguments @('-CheckAll') -ExpectedExit 0
    $untracked = Invoke-Policy -Arguments @('-CheckAll', '-IncludeUntracked') -ExpectedExit 1
    if (($untracked -join "`n") -notmatch 'new with spaces[.]md must be UTF-8 with BOM') {
        throw 'Untracked invalid file was not reported.'
    }
    if (($untracked -join "`n") -match 'ignored[.]md') {
        throw 'Ignored invalid file was inspected.'
    }
    [System.IO.File]::WriteAllText((Join-Path $fixture 'new with spaces.md'), "# Valid`n", $utf8Bom)
    $clean = Invoke-Policy -Arguments @('-CheckAll', '-IncludeUntracked') -ExpectedExit 0
    if (($clean -join "`n") -notmatch '2 tracked and nonignored untracked file') {
        throw "Unexpected file count or missing renamed path: $($clean -join '; ')"
    }

    $utf8NoBom = [System.Text.UTF8Encoding]::new($false)
    $bomFreeSamples = @(
        'settings.json', 'workflow.yml', 'workflow.yaml', 'build.cmd', 'build.bat',
        'skills/exported/SKILL.md', '.claude/skills/internal/SKILL.md', '.github/instructions/csharp.md'
    )
    foreach ($sample in $bomFreeSamples) {
        $destination = Join-Path $fixture $sample
        [void][System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($destination))
        [System.IO.File]::WriteAllText($destination, "---`nname: example`ndescription: fixture`n---`n", $utf8Bom)
    }
    $scriptSamples = @('command.ps1', 'module.psm1', 'settings.psd1', 'formats.ps1xml')
    foreach ($sample in $scriptSamples) {
        [System.IO.File]::WriteAllText((Join-Path $fixture $sample), "`n", $utf8NoBom)
    }
    $badEncodingPath = Join-Path $fixture 'invalid.json'
    [System.IO.File]::WriteAllBytes($badEncodingPath, [byte[]](0x22, 0xff, 0x22))
    $errors = (Invoke-Policy -Arguments @('-CheckAll', '-IncludeUntracked') -ExpectedExit 1) -join "`n"
    foreach ($sample in $bomFreeSamples) {
        if (-not $errors.Contains("$sample must be UTF-8 without BOM.")) { throw "Missed BOM in $sample." }
        $destination = Join-Path $fixture $sample
        [System.IO.File]::WriteAllText($destination, [System.IO.File]::ReadAllText($destination), $utf8NoBom)
    }
    foreach ($sample in $scriptSamples) {
        if (-not $errors.Contains("$sample must be UTF-8 with BOM.")) { throw "Missed absent BOM in $sample." }
        [System.IO.File]::WriteAllText((Join-Path $fixture $sample), "`n", $utf8Bom)
    }
    if (-not $errors.Contains('invalid.json contains invalid UTF-8 bytes.')) { throw 'Missed invalid UTF-8.' }
    [System.IO.File]::WriteAllText($badEncodingPath, "{}`n", $utf8NoBom)
    $null = Invoke-Policy -Arguments @('-CheckAll', '-IncludeUntracked') -ExpectedExit 0
    [Console]::Out.WriteLine('Text-policy fixture passed: file selection, staged rename, byte encodings, and clean retry.')
}
finally {
    $env:CLAUDE_PROJECT_DIR = $oldProjectRoot
    $temporaryRoot = [System.IO.Path]::GetFullPath([System.IO.Path]::GetTempPath()).TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar
    $resolvedFixture = [System.IO.Path]::GetFullPath($fixture)
    if (-not $resolvedFixture.StartsWith($temporaryRoot, [System.StringComparison]::OrdinalIgnoreCase) -or
        (Split-Path -Leaf $resolvedFixture) -notmatch '^fluence-text-policy-[0-9a-f]{32}$') {
        throw "Refusing to remove unexpected fixture path: $resolvedFixture"
    }
    if (Test-Path -LiteralPath $resolvedFixture) { Remove-Item -LiteralPath $resolvedFixture -Recurse -Force }
}
