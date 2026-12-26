# .NET MAUI: on Windows, a `DatePicker` moves a UTC date one day back

In a time zone behind UTC (the Americas, for example), a `Date` with `Kind` = `Utc` becomes the day before as soon as the page opens. A two-way binding writes that day to the view model. Nobody touches the control.

```csharp
// {"date":"2026-01-02T00:00:00Z"}, read with System.Text.Json
viewModel.Date; // 2026-01-02, Kind = Utc
// ... the page with the bound DatePicker opens in Pacific Standard Time
viewModel.Date; // 2026-01-01, Kind = Unspecified
```

Issue: https://github.com/dotnet/maui/issues/42470

## Run it

On Windows, with the .NET 11.0.100 SDK. In PowerShell:

```powershell
dotnet workload install maui-windows --version 11.0.100.1

$timeZone = tzutil /g
tzutil /s "Pacific Standard Time"   # changes your PC's time zone
dotnet run
tzutil /s $timeZone                 # changes it back
```

The page shows the expected and the observed view model date. If your PC is already behind UTC, `dotnet run` is enough.

## What CI checks

The [workflow](.github/workflows/repro.yml) runs on `windows-latest`, on every push and by hand. It is green only when all four rows hold.

| Case | Time zone | JSON date | View model after the page opens |
| --- | --- | --- | --- |
| Bug | Pacific | `2026-01-02T00:00:00Z` | 2026-01-01, `Unspecified` |
| Control | Pacific | `2026-01-02T00:00:00` | 2026-01-02, `Unspecified` |
| Control | UTC | `2026-01-02T00:00:00Z` | 2026-01-02, `Utc` |
| Workaround | Pacific | `2026-01-02T00:00:00Z` | 2026-01-02, `Unspecified` |

The `results` artifact has the log and a screen picture of each case.

## Workaround

```csharp
var date = DateTime.SpecifyKind(trip.Date, DateTimeKind.Unspecified);
```

Do this before the value reaches the `DatePicker`. It keeps the day and drops the UTC mark, so JSON written from this value no longer ends in `Z`.

## Versions

.NET MAUI (`Microsoft.Maui.Controls`) 11.0.20, .NET SDK 11.0.100, workload set 11.0.100.1. The workflow run linked in the issue used SDK 11.0.101, because `global.json` accepts later patches.
