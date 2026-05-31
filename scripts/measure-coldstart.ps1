param(
    [switch]$ResetEnvironment = $false,
    [int]$Take = 100,
    [string]$BaseUrl = "http://localhost:5108",
    [string]$OutputPath = "./artifacts/coldstart-report.md"
)

$ErrorActionPreference = "Stop"

function Invoke-CheckedExternal {
    param(
        [Parameter(Mandatory = $true)]
        [string]$FilePath,
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    & $FilePath @Arguments | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "Command failed with exit code ${LASTEXITCODE}: $FilePath $($Arguments -join ' ')"
    }
}

function Invoke-TimedRequest {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Url
    )

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $response = Invoke-WebRequest -Uri $Url -Method Get -UseBasicParsing -TimeoutSec 120
    $sw.Stop()

    return [PSCustomObject]@{
        Url = $Url
        StatusCode = [int]$response.StatusCode
        DurationMs = [math]::Round($sw.Elapsed.TotalMilliseconds, 2)
        PayloadBytes = ($response.Content | Out-String).Length
    }
}

function Wait-ForApi {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Url,
        [int]$MaxAttempts = 90,
        [int]$DelaySeconds = 2
    )

    for ($attempt = 1; $attempt -le $MaxAttempts; $attempt++) {
        try {
            Invoke-WebRequest -Uri $Url -Method Get -UseBasicParsing -TimeoutSec 10 | Out-Null
            return
        }
        catch {
            if ($attempt -eq $MaxAttempts) {
                throw "API endpoint did not become ready: $Url"
            }
        }

        Start-Sleep -Seconds $DelaySeconds
    }
}

if ($ResetEnvironment) {
    Write-Host "Resetting environment with docker compose..."
    Invoke-CheckedExternal -FilePath "docker" -Arguments @("compose", "down", "--volumes")
    Invoke-CheckedExternal -FilePath "docker" -Arguments @("compose", "up", "-d", "--build")

    Write-Host "Restoring TechStack database backup..."
    $backupFilePath = Join-Path $PSScriptRoot "..\src\Startup.Assets\TechStackDatabase.bak"
    $restoreScriptPath = Join-Path $PSScriptRoot "..\src\Startup.Assets\restore-techstack.sql"
    if (-not (Test-Path -Path $backupFilePath -PathType Leaf)) {
        throw "Backup file not found at: $backupFilePath"
    }
    if (-not (Test-Path -Path $restoreScriptPath -PathType Leaf)) {
        throw "Restore script not found at: $restoreScriptPath"
    }

    Invoke-CheckedExternal -FilePath "docker" -Arguments @("cp", $backupFilePath, "startup-sql:/tmp/TechStackDatabase.bak")
    Invoke-CheckedExternal -FilePath "docker" -Arguments @("cp", $restoreScriptPath, "startup-sql:/tmp/restore-techstack.sql")
    Invoke-CheckedExternal -FilePath "docker" -Arguments @(
        "exec",
        "startup-sql",
        "/opt/mssql-tools18/bin/sqlcmd",
        "-S", "localhost",
        "-U", "sa",
        "-P", "Your_strong_Password123",
        "-C",
        "-i", "/tmp/restore-techstack.sql"
    )
}

$usersUrl = "$BaseUrl/users?take=$Take"
$usersBusUrl = "$BaseUrl/users/bus?take=$Take"

Write-Host "Waiting for API readiness at $usersUrl"
Wait-ForApi -Url $usersUrl

Write-Host "Measuring first requests..."
$firstUsers = Invoke-TimedRequest -Url $usersUrl
$firstBus = Invoke-TimedRequest -Url $usersBusUrl

Write-Host "Measuring warm requests..."
$warmUsers = Invoke-TimedRequest -Url $usersUrl
$warmBus = Invoke-TimedRequest -Url $usersBusUrl

$reportDir = Split-Path -Path $OutputPath -Parent
if (![string]::IsNullOrWhiteSpace($reportDir)) {
    New-Item -ItemType Directory -Path $reportDir -Force | Out-Null
}

$lines = @(
    "# Cold Start Report",
    "",
    "Generated: $(Get-Date -Format s)",
    "BaseUrl: $BaseUrl",
    "Take: $Take",
    "ResetEnvironment: $ResetEnvironment",
    "",
    "| Endpoint | First (ms) | Warm (ms) | Delta (ms) | Warm-up Ratio |",
    "|---|---:|---:|---:|---:|",
    "| /users | $($firstUsers.DurationMs) | $($warmUsers.DurationMs) | $([math]::Round($firstUsers.DurationMs - $warmUsers.DurationMs, 2)) | $([math]::Round($firstUsers.DurationMs / [math]::Max($warmUsers.DurationMs, 1), 2))x |",
    "| /users/bus | $($firstBus.DurationMs) | $($warmBus.DurationMs) | $([math]::Round($firstBus.DurationMs - $warmBus.DurationMs, 2)) | $([math]::Round($firstBus.DurationMs / [math]::Max($warmBus.DurationMs, 1), 2))x |",
    "",
    "## Raw Results",
    "",
    "- First /users: status=$($firstUsers.StatusCode), bytes=$($firstUsers.PayloadBytes)",
    "- Warm /users: status=$($warmUsers.StatusCode), bytes=$($warmUsers.PayloadBytes)",
    "- First /users/bus: status=$($firstBus.StatusCode), bytes=$($firstBus.PayloadBytes)",
    "- Warm /users/bus: status=$($warmBus.StatusCode), bytes=$($warmBus.PayloadBytes)"
)

Set-Content -Path $OutputPath -Value $lines -Encoding UTF8

Write-Host "Benchmark complete."
Write-Host "Report written to: $OutputPath"
