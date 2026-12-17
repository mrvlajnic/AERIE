param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$Data
)

# Session robustness: restore a session with 100 tabs, a pin and two spaces,
# survive a forced kill, and leave the session file intact after a clean close.
$ErrorActionPreference = "Stop"
$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Data | Out-Null
$Data = (Resolve-Path $Data).Path

function Start-Browser
{
    return Start-Process -FilePath $Exe -ArgumentList @("--data=$Data", "--engine=webview2") -PassThru
}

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

function Stop-Clean($Process)
{
    if ($null -eq $Process) { return }
    $Process.Refresh()
    if ($Process.HasExited) { return }
    $null = $Process.CloseMainWindow()
    if (-not $Process.WaitForExit(20000))
    {
        Stop-Process -Id $Process.Id -Force -ErrorAction SilentlyContinue
        throw "the browser did not exit cleanly"
    }
}

$tabs = 1..100 | ForEach-Object {
    [ordered]@{
        url = "data:text/html,<title>Tab $_</title><p>$_</p>"
        title = "Tab $_"
        name = $null
        home = $null
    }
}
$pin = [ordered]@{
    url = "data:text/html,<title>PinnedHome</title>"
    title = "Pinned Home"
    name = $null
    home = "data:text/html,<title>PinnedHome</title>"
}
$session = [ordered]@{
    spaces = @(
        [ordered]@{
            id = "home0001"; name = "Home"; icon = ""; fresh = $false
            pins = @($pin); tabs = $tabs; selected = 50
        },
        [ordered]@{
            id = "work0001"; name = "Work"; icon = ""; fresh = $false
            pins = @(); tabs = @([ordered]@{
                url = "data:text/html,<title>WorkTab</title>"
                title = "Work Tab"
                name = $null
                home = $null
            }); selected = 0
        }
    )
    current = 0
}
$sessionPath = Join-Path $Data "session.json"
$session | ConvertTo-Json -Depth 8 | Set-Content -Path $sessionPath -Encoding UTF8

$browser = $null
try
{
    Write-Host "restoring 100 tabs, a pin and two spaces"
    $browser = Start-Browser
    Wait-Title $browser "Tab 50 - AERIE" | Out-Null
    Write-Host "  selected tab restored: Tab 50"
    Stop-Clean $browser
    $browser = $null

    $saved = Get-Content $sessionPath -Raw | ConvertFrom-Json
    if ($saved.spaces.Count -ne 2) { throw "expected 2 spaces, found $($saved.spaces.Count)" }
    if ($saved.spaces[0].pins.Count -ne 1) { throw "the pin was lost" }
    if ($saved.spaces[0].tabs.Count -ne 100) { throw "expected 100 tabs, found $($saved.spaces[0].tabs.Count)" }
    if ($saved.spaces[0].selected -ne 50) { throw "selected tab moved to $($saved.spaces[0].selected)" }
    if ($saved.spaces[1].name -ne "Work") { throw "the second space was lost" }
    Write-Host "  clean close kept 100 tabs, the pin and both spaces"

    Write-Host "forced kill and restore"
    $browser = Start-Browser
    Wait-Title $browser "Tab 50 - AERIE" | Out-Null
    Start-Sleep -Seconds 2
    Stop-Process -Id $browser.Id -Force -ErrorAction Stop
    $browser = $null
    Start-Sleep -Milliseconds 700

    $browser = Start-Browser
    Wait-Title $browser "Tab 50 - AERIE" | Out-Null
    Write-Host "  killed session restored Tab 50"
    $before = Get-Content $sessionPath -Raw | ConvertFrom-Json
    if ($before.spaces[0].tabs.Count -ne 100) { throw "the killed session lost tabs" }
    Stop-Clean $browser
    $browser = $null

    $log = Join-Path $Data "errors.log"
    if (Test-Path $log)
    {
        $text = Get-Content $log -Raw
        if ($text.Trim().Length -gt 0) { throw "errors.log is not empty:`n$text" }
    }
    "session OK: 100 tabs, pin, two spaces and crash restore"
}
finally
{
    if ($null -ne $browser -and -not $browser.HasExited)
    {
        Stop-Process -Id $browser.Id -Force -ErrorAction SilentlyContinue
    }
}
