param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$Data,
    [string]$Engine = "webview2"
)

# A driven browser session: the one field, the main shortcuts, the tab
# switcher, find, session restore and private-tab isolation. It drives the
# same accessibility tree a screen reader sees, so a control that is missing
# from it fails the test.

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName Microsoft.VisualBasic

$Exe = (Resolve-Path $Exe).Path
New-Item -ItemType Directory -Force $Data | Out-Null
$Data = (Resolve-Path $Data).Path

function Start-Browser([string[]]$Arguments)
{
    return Start-Process -FilePath $Exe -ArgumentList (@("--data=$Data", "--engine=$Engine") + $Arguments) -PassThru
}

function Get-ProcessWindows($Process)
{
    $byPid = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $Process.Id)
    return [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
        [System.Windows.Automation.TreeScope]::Children, $byPid)
}

function Get-MainWindow($Process, [int]$Seconds = 45)
{
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline)
    {
        Start-Sleep -Milliseconds 300
        $Process.Refresh()
        if ($Process.HasExited) { throw "browser exited early with code $($Process.ExitCode)" }
        foreach ($window in Get-ProcessWindows $Process)
        {
            if ($window.Current.Name -like "*- AERIE") { return $window }
        }
    }
    throw "the browser window did not appear"
}

function Focus-Main($Process)
{
    $window = Get-MainWindow $Process
    $window.SetFocus()
    try { [Microsoft.VisualBasic.Interaction]::AppActivate($Process.Id) | Out-Null } catch { }
    Start-Sleep -Milliseconds 300
    # A shortcut sent while Windows is still moving activation can be lost.
    # Put keyboard focus on a known chrome control first; the WPF key handler
    # then sees the shortcut even when the page had focus a moment ago.
    $byName = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, "Address and search (Ctrl+L)")
    foreach ($w in Get-ProcessWindows $Process)
    {
        $address = $w.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $byName)
        if ($null -ne $address) { Focus-IfPossible $address; break }
    }
    Start-Sleep -Milliseconds 200
}

function Focus-IfPossible($Element)
{
    # A control can be briefly unreachable while its window is activating or
    # closing; the caller's Wait-Title is the real assertion.
    for ($i = 0; $i -lt 5; $i++)
    {
        try { $Element.SetFocus(); return } catch { Start-Sleep -Milliseconds 150 }
    }
}

function Wait-Title($Process, [string]$Pattern, [int]$Seconds = 30)
{
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline)
    {
        Start-Sleep -Milliseconds 250
        $Process.Refresh()
        if ($Process.HasExited) { throw "browser exited early with code $($Process.ExitCode)" }
        if ($Process.MainWindowTitle -like $Pattern) { return $Process.MainWindowTitle }
    }
    throw "title '$($Process.MainWindowTitle)' did not match '$Pattern'"
}

function Find-Element($Process, $ControlType, [string]$Name, [int]$Seconds = 15)
{
    $byName = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $Name)
    $byType = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty, $ControlType)
    $byBoth = [System.Windows.Automation.AndCondition]::new($byType, $byName)
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline)
    {
        foreach ($window in Get-ProcessWindows $Process)
        {
            $found = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $byBoth)
            if ($null -ne $found) { return $found }
        }
        Start-Sleep -Milliseconds 200
    }
    $editType = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
        [System.Windows.Automation.ControlType]::Edit)
    $seen = @()
    foreach ($window in Get-ProcessWindows $Process)
    {
        foreach ($edit in $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $editType))
        {
            $seen += "'" + $edit.Current.Name + "'"
        }
    }
    throw "no $($ControlType.ProgrammaticName) named '$Name' appeared; edits seen: $($seen -join ', ')"
}

function Set-Text($Element, [string]$Text)
{
    $value = [System.Windows.Automation.ValuePattern]$Element.GetCurrentPattern(
        [System.Windows.Automation.ValuePattern]::Pattern)
    $value.SetValue($Text)
    Start-Sleep -Milliseconds 150
}

function Get-ChildrenOfType($Root, $ControlType)
{
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty, $ControlType)
    return $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Invoke-Element($Element)
{
    $pattern = [System.Windows.Automation.InvokePattern]$Element.GetCurrentPattern(
        [System.Windows.Automation.InvokePattern]::Pattern)
    $pattern.Invoke()
    Start-Sleep -Milliseconds 250
}

function Wait-Gone($Process, [string]$Name, [int]$Seconds = 10)
{
    $byName = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $Name)
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline)
    {
        $found = $false
        foreach ($window in Get-ProcessWindows $Process)
        {
            if ($null -ne $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $byName))
            {
                $found = $true
                break
            }
        }
        if (-not $found) { return }
        Start-Sleep -Milliseconds 150
    }
    throw "the '$Name' control did not close"
}

function Find-NameLike($Process, $ControlType, [string]$Pattern, [int]$Seconds = 15)
{
    $byType = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty, $ControlType)
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline)
    {
        foreach ($window in Get-ProcessWindows $Process)
        {
            foreach ($element in $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $byType))
            {
                if ($element.Current.Name -like $Pattern) { return $element }
            }
        }
        Start-Sleep -Milliseconds 200
    }
    throw "no $($ControlType.ProgrammaticName) whose name matches '$Pattern' appeared"
}

function Press-Enter($Element)
{
    Focus-IfPossible $Element
    Start-Sleep -Milliseconds 150
    [System.Windows.Forms.SendKeys]::SendWait("{ENTER}")
    Start-Sleep -Milliseconds 300
}

function Send-Shortcut($Process, [string]$Keys)
{
    Focus-Main $Process
    [System.Windows.Forms.SendKeys]::SendWait($Keys)
    Start-Sleep -Milliseconds 300
}

function Open-In-Omnibox($Process, [string]$Keys, [string]$Url, [string]$Title,
    [string]$EditName = "Address and search")
{
    Send-Shortcut $Process $Keys
    $box = Find-Element $Process ([System.Windows.Automation.ControlType]::Edit) $EditName
    Set-Text $box $Url
    Press-Enter $box
    Wait-Title $Process "$Title*" | Out-Null
    # The sheet closes on the dispatcher; do not let the next shortcut race it.
    Wait-Gone $Process $EditName | Out-Null
    Start-Sleep -Milliseconds 300
    Write-Host "  $Keys -> $Title"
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

function Assert-FileHas([string]$Path, [string]$Needle, [bool]$Present)
{
    $text = if (Test-Path $Path) { Get-Content $Path -Raw } else { "" }
    $has = $text.Contains($Needle)
    if ($Present -and -not $has) { throw "$([IO.Path]::GetFileName($Path)) does not contain '$Needle'" }
    if (-not $Present -and $has) { throw "$([IO.Path]::GetFileName($Path)) contains '$Needle'" }
}

function Print-Title($Process)
{
    $Process.Refresh()
    Write-Host "  title: $($Process.MainWindowTitle)"
}

function Start-LocalServer([string]$Root)
{
    $port = Get-Random -Minimum 18000 -Maximum 28000
    $job = Start-Job -ArgumentList $port, $Root -ScriptBlock {
        param($Port, $Root)
        $listener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, $Port)
        $listener.Start()
        try
        {
            while ($true)
            {
                $client = $listener.AcceptTcpClient()
                try
                {
                    $stream = $client.GetStream()
                    $stream.ReadTimeout = 2000
                    $stream.WriteTimeout = 2000
                    $reader = New-Object System.IO.StreamReader($stream, [System.Text.Encoding]::ASCII)
                    $line = $reader.ReadLine()
                    while ($true) { $h = $reader.ReadLine(); if ([string]::IsNullOrEmpty($h)) { break } }
                    $path = "one.html"
                    if ($line -match '^\S+\s+(\S+)') { $path = $Matches[1].Split('?')[0].TrimStart('/') }
                    if ([string]::IsNullOrEmpty($path)) { $path = "one.html" }
                    $file = Join-Path $Root $path
                    if ($path -eq "download")
                    {
                        $body = [System.Text.Encoding]::UTF8.GetBytes("aerie download test`n")
                        $head = "HTTP/1.1 200 OK`r`nContent-Type: application/octet-stream`r`nContent-Disposition: attachment; filename=`"aerie-test.txt`"`r`nContent-Length: $($body.Length)`r`nConnection: close`r`n`r`n"
                    }
                    elseif (Test-Path $file -PathType Leaf)
                    {
                        $body = [System.IO.File]::ReadAllBytes($file)
                        $head = "HTTP/1.1 200 OK`r`nContent-Type: text/html; charset=utf-8`r`nContent-Length: $($body.Length)`r`nConnection: close`r`n`r`n"
                    }
                    else
                    {
                        $body = [System.Text.Encoding]::UTF8.GetBytes("not found")
                        $head = "HTTP/1.1 404 Not Found`r`nContent-Type: text/plain`r`nContent-Length: $($body.Length)`r`nConnection: close`r`n`r`n"
                    }
                    $bytes = [System.Text.Encoding]::ASCII.GetBytes($head)
                    $stream.Write($bytes, 0, $bytes.Length)
                    $stream.Write($body, 0, $body.Length)
                    $stream.Flush()
                }
                catch { }
                finally { $client.Close() }
            }
        }
        finally { $listener.Stop() }
    }
    $base = "http://127.0.0.1:$port/"
    $deadline = (Get-Date).AddSeconds(20)
    while ((Get-Date) -lt $deadline)
    {
        try
        {
            $response = Invoke-WebRequest -Uri ($base + "one.html") -UseBasicParsing -TimeoutSec 2
            if ($response.StatusCode -eq 200) { return @{ Job = $job; Port = $port; Base = $base } }
        }
        catch { }
        Start-Sleep -Milliseconds 200
    }
    Stop-Job $job -ErrorAction SilentlyContinue
    Remove-Job $job -Force -ErrorAction SilentlyContinue
    throw "the local test server did not start"
}

# A tiny local HTTP server: the pages are real http:// pages, so history is
# recorded and private-tab isolation can be checked against a real file.
# Three changes its title only when the navigation is a reload, which makes
# F5 observable.
$pages = Join-Path $Data "pages"
New-Item -ItemType Directory -Force $pages | Out-Null
Set-Content -Path (Join-Path $pages "one.html") -Value '<title>InteractionOne</title><p>one</p>' -Encoding UTF8
Set-Content -Path (Join-Path $pages "two.html") -Value '<title>InteractionTwo</title><p>two</p>' -Encoding UTF8
Set-Content -Path (Join-Path $pages "three.html") -Value @'
<title>InteractionThree</title>
<script>
if (performance.getEntriesByType('navigation')[0].type === 'reload') {
  document.title = 'InteractionThreeReloaded';
}
</script>
'@ -Encoding UTF8
Set-Content -Path (Join-Path $pages "four.html") -Value '<title>InteractionFour</title><p>four</p>' -Encoding UTF8
Set-Content -Path (Join-Path $pages "private.html") -Value '<title>InteractionPrivate</title><p>private</p>' -Encoding UTF8
Set-Content -Path (Join-Path $pages "notifications.html") -Value @'
<title>Permission</title>
<script>
Notification.requestPermission().then(function (state) {
  document.title = 'Permission' + state;
});
</script>
'@ -Encoding UTF8

$browser = $null
$restored = $null
$server = $null
try
{
    Write-Host "starting the local test server"
    $server = Start-LocalServer $pages
    $one = $server.Base + "one.html"
    $two = $server.Base + "two.html"
    $three = $server.Base + "three.html"
    $four = $server.Base + "four.html"
    $private = $server.Base + "private.html"

    Write-Host "starting the browser"
    $browser = Start-Browser @($one)
    Wait-Title $browser "InteractionOne*" 60 | Out-Null
    Print-Title $browser

    Write-Host "Ctrl+L and the address field"
    Open-In-Omnibox $browser "^l" $two "InteractionTwo"

    Write-Host "Ctrl+T opens a tab"
    Open-In-Omnibox $browser "^t" $three "InteractionThree"

    Write-Host "Ctrl+Tab switches tabs"
    Send-Shortcut $browser "^{TAB}"
    Wait-Title $browser "InteractionTwo*" | Out-Null
    Write-Host "  ^Tab -> InteractionTwo"

    Write-Host "Ctrl+W closes a tab"
    Send-Shortcut $browser "^w"
    Wait-Title $browser "InteractionThree*" | Out-Null
    Write-Host "  ^w -> InteractionThree"

    Write-Host "F5 reloads the page"
    Send-Shortcut $browser "{F5}"
    Wait-Title $browser "InteractionThreeReloaded*" | Out-Null
    Write-Host "  F5 -> InteractionThreeReloaded"

    Write-Host "Ctrl+T then Ctrl+K finds an open tab"
    Open-In-Omnibox $browser "^t" $four "InteractionFour"
    Send-Shortcut $browser "^k"
    $switcher = Find-Element $browser ([System.Windows.Automation.ControlType]::Edit) "Search open tabs"
    Set-Text $switcher "InteractionThree"
    Press-Enter $switcher
    Wait-Title $browser "InteractionThree*" | Out-Null
    Write-Host "  ^k -> InteractionThree"

    Write-Host "Ctrl+W leaves one tab"
    Send-Shortcut $browser "^w"
    Wait-Title $browser "InteractionFour*" | Out-Null
    Write-Host "  ^w -> InteractionFour"

    Write-Host "Ctrl+F asks for text"
    Send-Shortcut $browser "^f"
    $find = Find-Element $browser ([System.Windows.Automation.ControlType]::Edit) "Find on page"
    Set-Text $find "four"
    Press-Enter $find
    Wait-Gone $browser "Find on page" | Out-Null
    Write-Host "  ^f -> prompt closed"

    Write-Host "Ctrl+Shift+N is private"
    Open-In-Omnibox $browser "^+n" $private "InteractionPrivate" "Private address and search"
    Send-Shortcut $browser "^w"
    Wait-Title $browser "InteractionFour*" | Out-Null
    Write-Host "  ^w -> back to InteractionFour"

    Write-Host "downloads: Save dialog and the file on disk"
    $downloadPath = Join-Path $Data ("download-" + [guid]::NewGuid().ToString("N") + ".txt")
    Send-Shortcut $browser "^l"
    $box = Find-Element $browser ([System.Windows.Automation.ControlType]::Edit) "Address and search"
    Set-Text $box ($server.Base + "download")
    Press-Enter $box
    $dialog = Find-Element $browser ([System.Windows.Automation.ControlType]::Window) "Save download" 20
    $edits = @(Get-ChildrenOfType $dialog ([System.Windows.Automation.ControlType]::Edit))
    if ($edits.Count -eq 0) { throw "the Save dialog has no file name field" }
    Focus-IfPossible $edits[0]
    [System.Windows.Forms.SendKeys]::SendWait("^a")
    [System.Windows.Forms.SendKeys]::SendWait($downloadPath)
    Start-Sleep -Milliseconds 250
    [System.Windows.Forms.SendKeys]::SendWait("{ENTER}")
    Start-Sleep -Milliseconds 750
    $save = $null
    try {
        foreach ($button in Get-ChildrenOfType $dialog ([System.Windows.Automation.ControlType]::Button))
        {
            if ($button.Current.Name -match "Save") { $save = $button; break }
        }
    } catch { }
    if ($null -ne $save) { try { Invoke-Element $save } catch { } }
    $deadline = (Get-Date).AddSeconds(20)
    while ((Get-Date) -lt $deadline -and -not (Test-Path $downloadPath)) { Start-Sleep -Milliseconds 200 }
    if (-not (Test-Path $downloadPath)) { throw "the download was not saved to $downloadPath" }
    $content = Get-Content $downloadPath -Raw
    if ($content -notmatch "aerie download test") { throw "the downloaded file has the wrong content" }
    Write-Host "  download saved to $(Split-Path $downloadPath -Leaf)"

    Write-Host "permission prompt: Notifications"
    Send-Shortcut $browser "^t"
    $box = Find-Element $browser ([System.Windows.Automation.ControlType]::Edit) "Address and search"
    Set-Text $box ($server.Base + "notifications.html")
    Press-Enter $box
    $prompt = Find-Element $browser ([System.Windows.Automation.ControlType]::Window) "AERIE" 20
    $yes = $null
    foreach ($button in Get-ChildrenOfType $prompt ([System.Windows.Automation.ControlType]::Button))
    {
        if ($button.Current.Name -match "Yes") { $yes = $button; break }
    }
    if ($null -eq $yes) { throw "the permission prompt has no Yes button" }
    Invoke-Element $yes
    Wait-Title $browser "Permissiongranted*" 20 | Out-Null
    Write-Host "  notifications allowed"
    $settings = Join-Path $Data "settings.json"
    Assert-FileHas $settings "Notifications" $true
    Send-Shortcut $browser "^w"
    Wait-Title $browser "InteractionFour*" | Out-Null
    Write-Host "  ^w -> back to InteractionFour"

    Write-Host "bookmarks: star, bar, manager, persistence"
    Send-Shortcut $browser "^+d"
    $bookmarksFile = Join-Path $Data "bookmarks.json"
    Assert-FileHas $bookmarksFile "InteractionFour" $true
    Send-Shortcut $browser "^+b"
    $search = Find-Element $browser ([System.Windows.Automation.ControlType]::Edit) "Search bookmarks"
    Set-Text $search "InteractionFour"
    $row = Find-Element $browser ([System.Windows.Automation.ControlType]::Button) "InteractionFour"
    Focus-IfPossible $search
    [System.Windows.Forms.SendKeys]::SendWait("{ESC}")
    Wait-Gone $browser "Search bookmarks" | Out-Null
    Start-Sleep -Milliseconds 300
    Find-NameLike $browser ([System.Windows.Automation.ControlType]::Button) "InteractionFour*" | Out-Null
    Write-Host "  bookmark saved, managed and shown in the bar"

    Write-Host "accessibility: every button has a name"
    $bad = @()
    foreach ($window in Get-ProcessWindows $browser)
    {
        foreach ($button in Get-ChildrenOfType $window ([System.Windows.Automation.ControlType]::Button))
        {
            $name = $button.Current.Name
            if ([string]::IsNullOrWhiteSpace($name) -or $name -eq "Button")
            {
                $bad += "'" + $name + "' (" + $button.Current.ClassName + ")"
            }
        }
    }
    if ($bad.Count -gt 0) { throw "buttons without an accessible name: $($bad -join ', ')" }
    Write-Host "  all buttons named"

    Write-Host "settings opens and closes"
    Send-Shortcut $browser "^,"
    Find-Element $browser ([System.Windows.Automation.ControlType]::Window) "Settings" 15 | Out-Null
    Start-Sleep -Milliseconds 400
    [System.Windows.Forms.SendKeys]::SendWait("{ESC}")
    Wait-Gone $browser "Settings" | Out-Null
    Start-Sleep -Milliseconds 300
    Write-Host "  settings drew"

    Write-Host "closing and checking what was saved"
    Stop-Clean $browser
    $browser = $null
    $session = Join-Path $Data "session.json"
    $history = Join-Path $Data "history.json"
    Assert-FileHas $session "InteractionFour" $true
    Assert-FileHas $session "InteractionPrivate" $false
    Assert-FileHas $history "InteractionFour" $true
    Assert-FileHas $history "InteractionPrivate" $false
    Write-Host "  session restored Four; private tab left no trace"

    Write-Host "restarting with the saved session"
    $restored = Start-Browser @()
    Wait-Title $restored "InteractionFour*" 45 | Out-Null
    Print-Title $restored
    Send-Shortcut $restored "^+b"
    $search = Find-Element $restored ([System.Windows.Automation.ControlType]::Edit) "Search bookmarks"
    Set-Text $search "InteractionFour"
    Find-Element $restored ([System.Windows.Automation.ControlType]::Button) "InteractionFour" | Out-Null
    Focus-IfPossible $search
    [System.Windows.Forms.SendKeys]::SendWait("{ESC}")
    Wait-Gone $restored "Search bookmarks" | Out-Null
    Start-Sleep -Milliseconds 300
    $star = Find-Element $restored ([System.Windows.Automation.ControlType]::Button) "Remove bookmark (Ctrl+Shift+D)"
    Invoke-Element $star
    Start-Sleep -Milliseconds 500
    Assert-FileHas $bookmarksFile "InteractionFour" $false
    Write-Host "  bookmark survived the restart, then was removed with the star"
    Stop-Clean $restored
    $restored = $null

    $log = Join-Path $Data "errors.log"
    if (Test-Path $log)
    {
        $text = Get-Content $log -Raw
        if ($text.Trim().Length -gt 0) { throw "errors.log is not empty:`n$text" }
    }

    "interaction OK: shortcuts, tabs, find, downloads, permissions, bookmarks, settings, accessibility, private isolation, restore"
}
finally
{
    if ($null -ne $browser -and -not $browser.HasExited) { Stop-Process -Id $browser.Id -Force -ErrorAction SilentlyContinue }
    if ($null -ne $restored -and -not $restored.HasExited) { Stop-Process -Id $restored.Id -Force -ErrorAction SilentlyContinue }
    if ($null -ne $server)
    {
        Stop-Job $server.Job -ErrorAction SilentlyContinue
        Remove-Job $server.Job -Force -ErrorAction SilentlyContinue
    }
}
