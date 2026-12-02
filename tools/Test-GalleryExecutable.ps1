[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string[]]$Executable,

    [ValidateRange(1, 600)]
    [int]$TimeoutSeconds = 120
)

$ErrorActionPreference = 'Stop'

foreach ($GalleryPath in $Executable)
{
    $ResolvedPath = (Resolve-Path -LiteralPath $GalleryPath).Path
    $StartInfo = [System.Diagnostics.ProcessStartInfo]::new()
    $StartInfo.FileName = $ResolvedPath
    $StartInfo.WorkingDirectory = Split-Path -Parent $ResolvedPath
    $StartInfo.ArgumentList.Add('--smoke-test')
    $StartInfo.UseShellExecute = $false
    $StartInfo.CreateNoWindow = $true
    $StartInfo.RedirectStandardOutput = $true
    $StartInfo.RedirectStandardError = $true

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

            throw "Gallery smoke timed out after $TimeoutSeconds seconds: $ResolvedPath"
        }

        $StandardOutput = $Output.GetAwaiter().GetResult()
        $StandardError = $Errors.GetAwaiter().GetResult()
        if ($Process.ExitCode -ne 0 -or $StandardOutput -notmatch '(?m)^Fluence Gallery smoke test passed\.\r?$')
        {
            throw "Gallery smoke did not complete for $ResolvedPath (exit $($Process.ExitCode)).`n$StandardOutput`n$StandardError"
        }

        Write-Host "$ResolvedPath passed the Gallery smoke test."
    }
    finally
    {
        $Process.Dispose()
    }
}
