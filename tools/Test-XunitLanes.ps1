[CmdletBinding(DefaultParameterSetName = 'Verify')]
param(
    [Parameter(Mandatory)]
    [ValidateSet('net472', 'net10')]
    [string]$Framework,

    [Parameter(Mandatory, ParameterSetName = 'Run')]
    [ValidateSet('A', 'B')]
    [string]$Lane,

    [Parameter(Mandatory, ParameterSetName = 'Run')]
    [string]$Executable,

    [Parameter(Mandatory)]
    [string]$ResultsDirectory,

    [Parameter(ParameterSetName = 'Verify')]
    [switch]$RecordInventory,

    [string]$InventoryDirectory = (Join-Path $PSScriptRoot '../Fluence.Wpf.Tests/Baselines')
)

$ErrorActionPreference = 'Stop'
$LaneAClasses = @(
    'Fluence.Wpf.Tests.Gallery.DemoShellTests'
    'Fluence.Wpf.Tests.Gallery.DemoSampleContractTests'
    'Fluence.Wpf.Tests.Control.NavigationViewTests'
    'Fluence.Wpf.Tests.Control.ProgressBarTests'
    'Fluence.Wpf.Tests.Control.ContentDialogTests'
    'Fluence.Wpf.Tests.Control.ColorPickerTests'
    'Fluence.Wpf.Tests.Control.TimePickerTests'
)

if ($PSCmdlet.ParameterSetName -eq 'Run')
{
    $ExecutablePath = (Resolve-Path -LiteralPath $Executable).Path
    $Directory = New-Item -ItemType Directory -Path $ResultsDirectory -Force
    $Filter = if ($Lane -eq 'A') { '--filter-class' } else { '--filter-not-class' }
    & $ExecutablePath $Filter @LaneAClasses --filter-not-trait 'Category=Screenshots' --report-xunit-trx `
        --report-xunit-trx-filename "$Framework.lane$Lane.trx" --results-directory $Directory.FullName --no-ansi --progress off
    if ($LASTEXITCODE -ne 0)
    {
        throw "$Framework lane $Lane failed with exit code $LASTEXITCODE."
    }

    return
}

$AllowedSkipFile = Join-Path $InventoryDirectory 'ordinary.allowed-skips.txt'
$AllowedSkips = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
foreach ($Line in (Get-Content -LiteralPath $AllowedSkipFile))
{
    if (-not [string]::IsNullOrWhiteSpace($Line) -and -not $Line.StartsWith('#', [System.StringComparison]::Ordinal))
    {
        [void]$AllowedSkips.Add($Line.Trim())
    }
}

$Observed = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
foreach ($ReportLane in 'A', 'B')
{
    $ReportPath = Join-Path $ResultsDirectory "$Framework.lane$ReportLane.trx"
    [xml]$Report = Get-Content -LiteralPath $ReportPath -Raw
    $Definitions = @{}
    foreach ($Definition in $Report.TestRun.TestDefinitions.UnitTest)
    {
        $Definitions.Add([string]$Definition.id, $Definition)
    }

    $Results = @($Report.TestRun.Results.UnitTestResult)
    if ($Results.Count -eq 0 -or $Results.Count -ne [int]$Report.TestRun.ResultSummary.Counters.total)
    {
        throw "$ReportPath did not produce a complete, nonempty set of test results."
    }

    foreach ($Result in $Results)
    {
        $Definition = $Definitions[[string]$Result.testId]
        $Case = [string]$Result.testName
        if ($null -eq $Definition -or [string]::IsNullOrWhiteSpace($Case) -or $Case -cne [string]$Definition.name)
        {
            throw "$ReportPath has an unidentified test result: $Case"
        }

        $CaseClass = [string]$Definition.TestMethod.className
        if (($CaseClass -cin $LaneAClasses) -ne ($ReportLane -eq 'A'))
        {
            throw "$Case ran in the wrong lane ($ReportLane)."
        }

        if (-not $Observed.Add($Case))
        {
            throw "$Case appeared more than once across the test lanes."
        }

        switch ([string]$Result.outcome)
        {
            'Passed' {}
            'NotRunnable'
            {
                if (-not $AllowedSkips.Contains($Case))
                {
                    throw "Unexpected skipped case: $Case"
                }
            }
            default { throw "Unexpected outcome '$($Result.outcome)' for $Case." }
        }
    }
}

$InventoryPath = Join-Path $InventoryDirectory "ordinary.$Framework.cases.txt"
if ($RecordInventory)
{
    $SortedCases = [string[]]@($Observed)
    [array]::Sort($SortedCases, [System.StringComparer]::Ordinal)
    [System.IO.File]::WriteAllText($InventoryPath, ($SortedCases -join "`n") + "`n", [System.Text.UTF8Encoding]::new($false))
    Write-Host "Recorded $($Observed.Count) ordinary $Framework cases for review."
    return
}

$Expected = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
foreach ($Case in (Get-Content -LiteralPath $InventoryPath))
{
    if ([string]::IsNullOrWhiteSpace($Case) -or -not $Expected.Add($Case))
    {
        throw "The $Framework inventory contains an empty or duplicated case: $Case"
    }
}

if (-not $Expected.SetEquals($Observed))
{
    $Missing = @($Expected | Where-Object { -not $Observed.Contains($_) })
    $Added = @($Observed | Where-Object { -not $Expected.Contains($_) })
    throw "$Framework case inventory differed. Missing ($($Missing.Count)): $($Missing -join ', '). Added ($($Added.Count)): $($Added -join ', ')."
}

Write-Host "$Framework ran all $($Observed.Count) expected cases in their assigned lanes."
