# Passes only when the bug shows, the controls are clean and the workaround works.
# Usage: ci/check.ps1 -Output <folder with the logs of ci/run.ps1>
param([Parameter(Mandatory)][string]$Output)

$ErrorActionPreference = 'Stop'
$utc = '2026-01-02 00:00 Kind=Utc'
$sameDay = '2026-01-02 00:00 Kind=Unspecified'
$dayBefore = '2026-01-01 00:00 Kind=Unspecified'

$checks = @(
    @{ Name = 'bug-utc-json-pacific'; Meaning = 'BUG SHOWN: Kind=Utc behind UTC moves one day back'; Offset = '-08:00'; Read = $utc; Date = $dayBefore }
    @{ Name = 'control-no-z-json-pacific'; Meaning = 'CONTROL CLEAN: Kind=Unspecified in the same time zone'; Offset = '-08:00'; Read = $sameDay; Date = $sameDay }
    @{ Name = 'control-utc-json-utc'; Meaning = 'CONTROL CLEAN: Kind=Utc at UTC'; Offset = '+00:00'; Read = $utc; Date = $utc }
    @{ Name = 'fix-workaround-pacific'; Meaning = 'FIX WORKS: DateTime.SpecifyKind(date, DateTimeKind.Unspecified) in app code'; Offset = '-08:00'; Read = $utc; Date = $sameDay }
)

$failed = 0
foreach ($check in $checks) {
    $log = Get-Content "$Output/$($check.Name).log" -Raw
    $expectedLines = @(
        " offset=$($check.Offset) "
        " is read as $($check.Read)"
        "REPRO result viewModel=$($check.Date) control=$($check.Date) native="
    )
    $missing = @($expectedLines | Where-Object { -not ($log -and $log.Contains($_)) })
    if ($missing) {
        $failed++
        "FAILED  $($check.Name): expected '$($missing -join "', '")'"
    }
    else {
        "PASSED  $($check.Name): $($check.Meaning)"
    }
}

exit [int]($failed -gt 0)
