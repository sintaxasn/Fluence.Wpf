BeforeAll {
    $Verifier = Join-Path $PSScriptRoot 'Test-XunitLanes.ps1'
    $ClassA = 'Fluence.Wpf.Tests.Gallery.DemoShellTests'
    $ClassB = 'Fluence.Wpf.Tests.Control.ExampleTests'

    function Write-CaseReport {
        param([string]$Path, [string]$Class, [string[]]$Methods, [string]$Outcome = 'Passed')
        $Definitions = [System.Collections.Generic.List[string]]::new()
        $Results = [System.Collections.Generic.List[string]]::new()
        foreach ($Method in $Methods)
        {
            $Id = [guid]::NewGuid().ToString()
            $Case = "$Class.$Method"
            $Definitions.Add("<UnitTest id='$Id' name='$Case'><TestMethod className='$Class' name='$Method' /></UnitTest>")
            $Results.Add("<UnitTestResult testId='$Id' testName='$Case' outcome='$Outcome' />")
        }

        "<TestRun><TestDefinitions>$($Definitions -join '')</TestDefinitions><Results>$($Results -join '')</Results><ResultSummary><Counters total='$($Methods.Count)' /></ResultSummary></TestRun>" |
            Set-Content -LiteralPath $Path
    }
}

Describe 'xUnit lane verification' {
    BeforeEach {
        $LaneA = Join-Path $TestDrive 'net472.laneA.trx'
        $LaneB = Join-Path $TestDrive 'net472.laneB.trx'
        $Cases = Join-Path $TestDrive 'ordinary.net472.cases.txt'
        $AllowedSkips = Join-Path $TestDrive 'ordinary.allowed-skips.txt'
        Set-Content -LiteralPath $Cases -Value @("$ClassA.First", "$ClassB.Second")
        Set-Content -LiteralPath $AllowedSkips -Value '# No allowed skips'
        Write-CaseReport -Path $LaneA -Class $ClassA -Methods First
        Write-CaseReport -Path $LaneB -Class $ClassB -Methods Second
    }

    It 'accepts the exact complement' {
        { & $Verifier -Framework net472 -ResultsDirectory $TestDrive -InventoryDirectory $TestDrive } | Should -Not -Throw
    }

    It 'rejects a dropped case even with the same aggregate count' {
        Write-CaseReport -Path $LaneB -Class $ClassB -Methods Third
        { & $Verifier -Framework net472 -ResultsDirectory $TestDrive -InventoryDirectory $TestDrive } |
            Should -Throw '*Missing (1)*Second*Added (1)*Third*'
    }

    It 'rejects a duplicated case identity' {
        Write-CaseReport -Path $LaneB -Class $ClassB -Methods Second, Second
        { & $Verifier -Framework net472 -ResultsDirectory $TestDrive -InventoryDirectory $TestDrive } |
            Should -Throw '*appeared more than once*'
    }

    It 'rejects a case that ran in the wrong lane' {
        Write-CaseReport -Path $LaneB -Class $ClassA -Methods First
        { & $Verifier -Framework net472 -ResultsDirectory $TestDrive -InventoryDirectory $TestDrive } |
            Should -Throw '*ran in the wrong lane*'
    }

    It 'checks skips against an explicit allowlist' {
        Write-CaseReport -Path $LaneB -Class $ClassB -Methods Second -Outcome NotRunnable
        { & $Verifier -Framework net472 -ResultsDirectory $TestDrive -InventoryDirectory $TestDrive } |
            Should -Throw '*Unexpected skipped case*'
        Set-Content -LiteralPath $AllowedSkips -Value "$ClassB.Second"
        { & $Verifier -Framework net472 -ResultsDirectory $TestDrive -InventoryDirectory $TestDrive } | Should -Not -Throw
    }
}
