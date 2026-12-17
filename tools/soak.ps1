param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$Data,
    [int]$Minutes = 30,
    [int]$Tabs = 20
)

# A long, quiet run: 20 tabs of local pages for 30 minutes. Fails if the
# process exits, if errors.log gets anything in it, or if the clean close hangs.
$ErrorActionPreference = "Stop"
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Data | Out-Null
$Data = (Resolve-Path $Data).Path

function Wait-Title($Process, [string]$Pattern, [int]$Seconds = 60)
{
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline)
    {
        Start-Sleep -Milliseconds 300
        $Process.Refresh()
        if ($Process.HasExited) { throw "browser exited early with code $($Process.ExitCode)" }
        if ($Process.MainWindowTitle -like $Pattern) { return $Process.MainWindowTitle }
    }
    throw "title '$($Process.MainWindowTitle)' did not match '$Pattern'"
}

function Assert-NoErrors([string]$Folder)
{
    $log = Join-Path $Folder "errors.log"
    if (Test-Path $log)
    {
        $text = Get-Content $log -Raw
        if ($text.Trim().Length -gt 0) { throw "errors.log is not empty:`n$text" }
    }
}

$tabList = 1..$Tabs | ForEach-Object {
    [ordered]@{
        url = "data:text/html,<title>Soak $_</title><p>$_</p>"
        title = "Soak $_"
        name = $null
        home = $null
    }
}
$session = [ordered]@{
    spaces = @(
        [ordered]@{ id = "soak0001"; name = "Home"; icon = ""; fresh = $false; pins = @(); tabs = $tabList; selected = $Tabs - 1 }
    )
    current = 0
}
$session | ConvertTo-Json -Depth 8 | Set-Content -Path (Join-Path $Data "session.json") -Encoding UTF8

$browser = $null
try
{
    Write-Host "soak: $Tabs tabs for $Minutes minutes"
    $browser = Start-Process -FilePath $Exe -ArgumentList @("--data=$Data", "--engine=webview2") -PassThru
    Wait-Title $browser "Soak $Tabs - AERIE" | Out-Null
    $start = Get-Date
    $end = $start.AddMinutes($Minutes)
    $nextReport = $start.AddMinutes(1)
    while ((Get-Date) -lt $end)
    {
        Start-Sleep -Seconds 15
        $browser.Refresh()
        if ($browser.HasExited) { throw "browser exited during the soak with code $($browser.ExitCode)" }
        Assert-NoErrors $Data
        if ((Get-Date) -ge $nextReport)
        {
            $elapsed = [int]((Get-Date) - $start).TotalMinutes
            Write-Host "  alive at $elapsed min"
            $nextReport = (Get-Date).AddMinutes(1)
        }
    }
    Assert-NoErrors $Data
    $null = $browser.CloseMainWindow()
    if (-not $browser.WaitForExit(20000))
    {
        Stop-Process -Id $browser.Id -Force -ErrorAction SilentlyContinue
        throw "the browser did not close cleanly after the soak"
    }
    $browser = $null
    Assert-NoErrors $Data
    "soak OK: $Tabs tabs for $Minutes minutes, no errors"
}
finally
{
    if ($null -ne $browser -and -not $browser.HasExited)
    {
        Stop-Process -Id $browser.Id -Force -ErrorAction SilentlyContinue
    }
}
