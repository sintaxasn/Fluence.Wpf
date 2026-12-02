[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
$RequiredVersion = '7.6.10'
$Current = Get-Command pwsh.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($null -ne $Current -and (& $Current.Source --version) -eq "PowerShell $RequiredVersion")
{
    $Current.Source
    return
}

$Directory = New-Item -ItemType Directory -Path $Destination -Force
$Executable = Join-Path $Directory.FullName 'pwsh.exe'
if ((Test-Path -LiteralPath $Executable) -and (& $Executable --version) -eq "PowerShell $RequiredVersion")
{
    $Executable
    return
}

# SHA-256 from the PowerShell team's v7.6.10 release notes.
$ExpectedHash = '7D871531806EB1646264E4BBABD9F0C30C23355591BC756BB9909448C29AE166'
$ArchiveName = "PowerShell-$RequiredVersion-win-x64.zip"
$Archive = Join-Path $Directory.FullName $ArchiveName
$Uri = "https://github.com/PowerShell/PowerShell/releases/download/v$RequiredVersion/$ArchiveName"
Invoke-WebRequest -Uri $Uri -OutFile $Archive
if ((Get-FileHash -LiteralPath $Archive -Algorithm SHA256).Hash -cne $ExpectedHash)
{
    throw "PowerShell archive SHA-256 mismatch: $Archive"
}

Expand-Archive -LiteralPath $Archive -DestinationPath $Directory.FullName -Force
if ((& $Executable --version) -ne "PowerShell $RequiredVersion")
{
    throw "Expected PowerShell $RequiredVersion from $Executable."
}

$Executable
