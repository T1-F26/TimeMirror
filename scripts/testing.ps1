function Switch-ConnectionString {

    $variableName = "TIMEMIRROR_CONNECTION_STRING"

    # Initialize the process variable if missing
    if (-not $env:TIMEMIRROR_CONNECTION_STRING) {
        $env:TIMEMIRROR_CONNECTION_STRING = 
            [Environment]::GetEnvironmentVariable(
                $variableName, "User"
            )
    }

    if (-not $env:TIMEMIRROR_CONNECTION_STRING) {
        throw "Connection string not configured."
    }

    if ($env:TIMEMIRROR_CONNECTION_STRING -match "TimeMirrorTestDB") {

        $env:TIMEMIRROR_CONNECTION_STRING = 
            [Environment]::GetEnvironmentVariable(
                $variableName, "User"
            )

        Write-Host "Switched to Development DB." -ForegroundColor Green
    }
    elseif ($env:TIMEMIRROR_CONNECTION_STRING -match "TimeMirrorDB") {

        $env:TIMEMIRROR_CONNECTION_STRING = 
            $env:TIMEMIRROR_CONNECTION_STRING.Replace(
                "TimeMirrorDB", "TimeMirrorTestDB"
            )

        Write-Host "Switched to Test DB." -ForegroundColor Yellow
    }
    else {
        throw "Unrecognized database configuration."
    }
}


function Start-TestBed {

    # Save original process connection string
    $originalConnection = $env:TIMEMIRROR_CONNECTION_STRING

    # Resolve solution directory relative to this script
    $solutionPath = Split-Path -Parent $PSScriptRoot

    Push-Location $solutionPath

    try {

        # Ensure TestDB is selected
        if ($env:TIMEMIRROR_CONNECTION_STRING -notmatch "TimeMirrorTestDB") {
            Switch-ConnectionString
        }

        if ($env:TIMEMIRROR_CONNECTION_STRING -notmatch "TimeMirrorTestDB") {
            throw "Test database could not be selected."
        }

        # Apply migrations
        Write-Host "Applying migrations..." -ForegroundColor Cyan

        dotnet ef database update `
            --project TimeMirror.Infrastructure `
            --startup-project TimeMirror.App

        if ($LASTEXITCODE -ne 0) {
            throw "Database migration failed."
        }

        # Publish application
        Write-Host "Publishing test build..." -ForegroundColor Cyan

        dotnet publish TimeMirror.App `
            -c Release `
            -r win-x64 `
            --self-contained true `
            -o TestBed/PublishSelfContained

        if ($LASTEXITCODE -ne 0) {
            throw "Application publishing failed."
        }

        # Launch and wait until application closes
        Write-Host "Launching TestBed..." -ForegroundColor Green

        Start-Process `
            -FilePath ".\TestBed\PublishSelfContained\TimeMirror.App.exe" `
            -Wait

        Write-Host "Testing session ended."
    }
    finally {

        # Restore original environment
        $env:TIMEMIRROR_CONNECTION_STRING = $originalConnection

        Pop-Location

        Write-Host "Original environment restored." -ForegroundColor Green
    }
}