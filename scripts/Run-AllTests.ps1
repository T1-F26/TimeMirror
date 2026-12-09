$ErrorActionPreference = "Stop"

Push-Location (Split-Path $PSScriptRoot -Parent)

try {
    $Suites = @(
        @{
            Name = "Business Service Unit Tests"
            Command = "test"
            Path = "tests/TimeMirror.UnitTests"
        },
        @{
            Name = "Agenda Export Tests"
            Command = "run"
            Path = "tests/AgendaExportTests"
        },
        @{
            Name = "Analytics Aggregation Tests"
            Command = "run"
            Path = "tests/AnalyticsAggregationTests"
        }
    )

    $Results = foreach ($Suite in $Suites) {
        Write-Host "`n========================================" -ForegroundColor Cyan
        Write-Host " $($Suite.Name)" -ForegroundColor Cyan
        Write-Host "========================================" -ForegroundColor Cyan

        if ($Suite.Command -eq "test") {
            dotnet test $Suite.Path | Out-Host
        }
        else {
            dotnet run --project $Suite.Path | Out-Host
        }

        [PSCustomObject]@{
            Suite = $Suite.Name
            Result = if ($LASTEXITCODE -eq 0) {
                "PASSED"
            } else {
                "FAILED"
            }
        }
    }

    Write-Host "`n========== TEST SUMMARY ==========" -ForegroundColor Cyan

    $Results | Format-Table -AutoSize

    if ($Results.Result -contains "FAILED") {
        throw "One or more test suites failed."
    }

    Write-Host "ALL TEST SUITES PASSED" -ForegroundColor Green
}
finally {
    Pop-Location
}
