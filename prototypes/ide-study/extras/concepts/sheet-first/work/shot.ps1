# shot.ps1 <html> <png>: renders a page at 1440x900 with headless Edge, in a fresh profile, and waits for it.
param([string]$Html, [string]$Png)
$prof = Join-Path $PSScriptRoot "profiles\ps-$(Get-Random)"
$url = "file:///" + ($Html -replace '\\', '/')
$a = @('--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1', '--no-first-run',
       "--user-data-dir=$prof", "--screenshot=$Png", '--window-size=1440,900', $url)
$p = Start-Process -FilePath "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" -ArgumentList $a -Wait -PassThru -WindowStyle Hidden
"$Png exit $($p.ExitCode) $((Get-Item $Png).Length) bytes $((Get-Item $Png).LastWriteTime)"
