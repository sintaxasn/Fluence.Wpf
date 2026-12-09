[CmdletBinding()]
param(
    [string]$ResultsDirectory = (Join-Path $PSScriptRoot '../artifacts/powershell-desktop'),

    [ValidateRange(30, 600)]
    [int]$TimeoutSeconds = 120
)

$ErrorActionPreference = 'Stop'
if (-not [System.Environment]::UserInteractive -or (Get-Process -Id $PID).SessionId -eq 0)
{
    throw 'Run the PowerShell window qualification in a signed-in, unlocked Windows desktop session.'
}

$Directory = New-Item -ItemType Directory -Path $ResultsDirectory -Force
$QualifiedPowerShell = & (Join-Path $PSScriptRoot 'Get-QualifiedPowerShell.ps1') -Destination (Join-Path $Directory.FullName 'host')
$DesktopPowerShell = (Get-Command powershell.exe -CommandType Application | Select-Object -First 1).Source
$SharedPester = Get-Module -ListAvailable -Name Pester | Where-Object Version -EQ ([version]'6.2.0') | Select-Object -First 1
$ModuleTest = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../Fluence.Wpf.PowerShell.Module/build/Test-Module.ps1')).Path
$Lanes = @(
    @{ Name = 'pwsh-sta'; Executable = $QualifiedPowerShell; Apartment = '-STA' }
    @{ Name = 'pwsh-mta'; Executable = $QualifiedPowerShell; Apartment = '-MTA' }
    @{ Name = 'desktop-sta'; Executable = $DesktopPowerShell; Apartment = '-STA' }
)

foreach ($Lane in $Lanes)
{
    $ResultPath = Join-Path $Directory.FullName "$($Lane.Name).xml"
    if (Test-Path -LiteralPath $ResultPath)
    {
        throw "Result already exists: $ResultPath. Select a new results directory for each qualification."
    }

    $StartInfo = [System.Diagnostics.ProcessStartInfo]::new()
    $StartInfo.FileName = $Lane.Executable
    $StartInfo.UseShellExecute = $false
    $StartInfo.CreateNoWindow = $true
    $StartInfo.RedirectStandardOutput = $true
    $StartInfo.RedirectStandardError = $true
    if ($Lane.Name -eq 'desktop-sta')
    {
        # Let Windows PowerShell rebuild its own module search path.
        [void]$StartInfo.Environment.Remove('PSModulePath')
        if ($null -ne $SharedPester)
        {
            # Discoverable tooling can be shared by the editions without inheriting Core's engine modules.
            $SharedModules = Split-Path -Parent (Split-Path -Parent $SharedPester.ModuleBase)
            $StartInfo.Environment['PSModulePath'] = @(
                (Join-Path ([System.Environment]::GetFolderPath('MyDocuments')) 'WindowsPowerShell/Modules')
                (Join-Path ([System.Environment]::GetFolderPath('ProgramFiles')) 'WindowsPowerShell/Modules')
                (Join-Path (Split-Path -Parent $DesktopPowerShell) 'Modules')
                $SharedModules
            ) -join [System.IO.Path]::PathSeparator
        }
    }

    foreach ($Argument in @('-NoProfile', '-NonInteractive', $Lane.Apartment, '-File', $ModuleTest, '-DesktopSmoke', '-SkipAnalyzer', '-TestResultPath', $ResultPath))
    {
        $StartInfo.ArgumentList.Add($Argument)
    }

    $Process = [System.Diagnostics.Process]::Start($StartInfo)
    try
    {
        $Output = $Process.StandardOutput.ReadToEndAsync()
        $Errors = $Process.StandardError.ReadToEndAsync()
        if (-not $Process.WaitForExit($TimeoutSeconds * 1000))
        {
            if (-not $Process.HasExited)
            {
                $Process.Kill($true)
            }

            throw "$($Lane.Name) did not exit within $TimeoutSeconds seconds."
        }

        $Log = $Output.GetAwaiter().GetResult() + $Errors.GetAwaiter().GetResult()
        $LogPath = Join-Path $Directory.FullName "$($Lane.Name).log"
        $Log + "`nProcess exit: $($Process.ExitCode)" | Set-Content -LiteralPath $LogPath
        if ($Process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $ResultPath -PathType Leaf))
        {
            throw "$($Lane.Name) qualification failed with exit $($Process.ExitCode). See $LogPath."
        }

        Write-Host "$($Lane.Name) passed and exited. See $LogPath and $ResultPath."
    }
    finally
    {
        $Process.Dispose()
    }
}
