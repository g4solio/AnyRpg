# Renders out/*.html to out/*.png at 1440x900 with headless Edge, and out/NN-name-details.png scrolled to the cards.
# Usage: pwsh -File render.ps1 [out]
# Start-Process -Wait waits for Edge and every process it starts, so no Edge is left running.
param([string]$Out = 'out')
$ErrorActionPreference = 'Stop'
$edge = $env:EDGE ?? 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$profile = Join-Path ([IO.Path]::GetTempPath()) "partydiff-edge-$PID"

function Shot([string]$Page, [string]$Anchor, [string]$Png) {
    $url = ([Uri](Resolve-Path $Page).Path).AbsoluteUri + $Anchor
    Start-Process -FilePath $edge -Wait -WindowStyle Hidden -ArgumentList @(
        '--headless=new', '--disable-gpu', '--no-first-run', '--hide-scrollbars', "--user-data-dir=$profile",
        '--window-size=1440,900', "--screenshot=$([IO.Path]::GetFullPath($Png))", $url)
}

try {
    foreach ($page in Get-ChildItem (Join-Path $Out '*.html')) {
        $png = [IO.Path]::ChangeExtension($page.FullName, '.png')
        Shot $page.FullName '' $png
        if ((Get-Content $page.FullName -Raw) -match 'class="cards"><article') {
            Shot $page.FullName '#details' ($png -replace '\.png$', '-details.png')
        }
        Write-Output "rendered $($page.Name)"
    }
}
finally {
    Remove-Item $profile -Recurse -Force -ErrorAction SilentlyContinue
}
