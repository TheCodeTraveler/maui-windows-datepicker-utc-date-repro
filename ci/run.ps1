# Runs each case in its own process and keeps its log and a picture of the screen.
# Usage: ci/run.ps1 -Exe <Repro.exe> -Output <folder>
param([Parameter(Mandatory)][string]$Exe, [Parameter(Mandatory)][string]$Output)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Output | Out-Null
$Output = (Resolve-Path $Output).Path
$Exe = (Resolve-Path $Exe).Path

Add-Type -AssemblyName System.Drawing, System.Windows.Forms

function Save-Screen($path) {
    try {
        $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
        $bitmap = [System.Drawing.Bitmap]::new($bounds.Width, $bounds.Height)
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        $graphics.CopyFromScreen(0, 0, 0, 0, $bitmap.Size)
        $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
        $graphics.Dispose()
        $bitmap.Dispose()
    }
    catch { Write-Host "No picture $path`: $_" }
}

function Invoke-Case($name, $case) {
    $log = "$Output/$name.log"
    Set-Content $log $null
    $env:REPRO_CASE = $case
    $env:REPRO_LOG = $log
    $process = Start-Process $Exe -PassThru
    $deadline = (Get-Date).AddSeconds(90)
    while (-not $process.HasExited -and (Get-Date) -lt $deadline -and -not (Select-String -Path $log -Pattern '^REPRO DONE$' -Quiet)) {
        Start-Sleep -Milliseconds 500
    }
    Start-Sleep 1
    Save-Screen "$Output/$name.png"
    if (-not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
        $process.WaitForExit()
    }
    Write-Host "--- $name"
    Get-Content $log | Write-Host
}

$originalTimeZone = tzutil /g
$originalCulture = (Get-Culture).Name
try {
    Set-Culture en-US

    tzutil /s 'Pacific Standard Time'
    Invoke-Case 'bug-utc-json-pacific' 'utc-json'
    Invoke-Case 'control-no-z-json-pacific' 'no-z-json'
    Invoke-Case 'fix-workaround-pacific' 'workaround'

    tzutil /s 'UTC'
    Invoke-Case 'control-utc-json-utc' 'utc-json'
}
finally {
    tzutil /s $originalTimeZone
    Set-Culture $originalCulture
}
