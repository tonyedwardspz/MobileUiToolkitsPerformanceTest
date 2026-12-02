# UI Performance Test — .NET MAUI

Cross-platform MAUI app that measures UI rendering and layout performance for a location-schedule grid scenario. It is part of the broader [UiPerformanceTest](../) suite (MAUI, Avalonia, Flutter, native Android) used to compare frameworks under similar workloads.

## Purpose

The app presents a main menu of performance test pages. Each page implements the same schedule/grid scenario with a different rendering approach, then logs timed results that can be collected from device logcat and turned into CSV/XLSX reports.

Typical questions this project helps answer:

- How long does a dense grid take to build and appear?
- How do MAUI controls, SkiaSharp, DrawnUi, and WebView compare for the same layout?
- How does performance change across MAUI / .NET major versions (10, 11, …)?

## Supported platforms

| Platform | Target frameworks |
|----------|-------------------|
| Android | `net{N}.0-android` |
| iOS | `net{N}.0-ios` |
| Mac Catalyst | `net{N}.0-maccatalyst` |

`{N}` is the MAUI / .NET major version (currently **10** or **11**).

## Project layout

```
UiPerformanceTestMaui/
├── global.json                 # Pins the .NET SDK (drives default MAUI version)
├── set-dotnet                  # Switch SDK / MAUI version for IDE + CLI
├── build-android-apk.sh        # Build Release APK for a given MAUI major
├── UiPerformanceTestMaui.sln
└── UiPerformanceTestMaui/
    ├── UiPerformanceTestMaui.csproj
    ├── TestPages/              # Performance scenarios (UI pages + language/framework benches)
│   └── Benchmarks/         # C# / .NET microbenchmark implementations (MAUI only)
    ├── Utils/                  # Logging, Skia, WebView helpers
    └── Platforms/              # Android / iOS / Mac Catalyst / Windows entry points
```

### Test pages

Pages that subclass <c>PerformanceTestPage</c> (<c>UiBenchmarkBasePage</c> for UI scenarios,
<c>BenchmarkBasePage</c> for language/framework benches) are discovered automatically
and shown on the main menu:

| Page | Approach |
|------|----------|
| Location grid (MAUI) | MAUI controls built in code. Cells are `TableCellLabel` (`Utils/`), a `Label` with a slimmer Android handler (`Platforms/Android/TableCellLabelHandler.cs`). Its **Generate CollectionView** test is virtualized (it builds only the visible stores), so it is not comparable with the full-table tests or the other apps |
| Location grid (XAML) | XAML-defined layout |
| Location grid (Skia) | SkiaSharp drawing |
| Location grid (DrawnUi) | DrawnUi.Maui |
| Location grid (Web) | WebView |
| Language Benchmarks | C# / CLR microbenchmarks (MAUI only) |
| Framework Benchmarks | .NET BCL microbenchmarks (MAUI only) |

Language and framework CPU/IO benchmarks live only in the MAUI app: Avalonia targets the same C# / .NET runtime, so duplicating them would not add a cross-framework comparison.

| Benchmark page | What it measures |
|----------------|------------------|
| Language | Integer loops, floating-point math, direct/virtual call overhead, heap arrays, `stackalloc`/`Span<T>`, unsafe pointer fill/copy (no `List<>`). Sizes from repo-root [`LanguageBenchmarks.json`](../LanguageBenchmarks.json). Same suite is also in Avalonia / Flutter / Android apps for cross-runtime comparison. |
| Framework | `List<>`, array resize/copy, `Dictionary<>`, string concat vs `StringBuilder`, managed allocation volume (`GC.GetTotalMemory`), cache-directory file write/read, load + deserialize `LocationSchedules.json` |

Memory and file results are useful for relative comparisons on the same device; GC timing and absolute byte deltas are less stable than pure CPU loops. JSON timing splits asset load from Newtonsoft deserialization.

Each test logs events such as page open, test start, and completion time (milliseconds). Sub-step timings use `"…" execution completed in N ms` and appear as attempt notes in the logcat parser.

## Prerequisites

- Matching **.NET SDK** major for the MAUI version you want (10 and/or 11)
- **.NET MAUI workload** for that SDK (`dotnet workload install maui`)
- For Android APKs: Android SDK, JDK, and a configured emulator or device
- Optional (results): Python 3 + `openpyxl` for XLSX export

```bash
dotnet --list-sdks
dotnet workload list
```

## How version selection works

MAUI major version is tied to the **.NET SDK major**:

1. `global.json` selects the SDK (via `set-dotnet` or manual edit).
2. The project reads `$(NETCoreSdkVersion)` and sets `UseMauiVersion` to that major when not overridden.
3. `UseMauiVersion` drives target frameworks (`net10.0-*` / `net11.0-*`), package versions, and app id/title.
4. If no `MauiVersion` package mapping exists for that major, the build fails early with a clear error.

| Property | Role |
|----------|------|
| `UseMaui` | Always `true` — enables the MAUI SDK |
| `UseMauiVersion` | Major version: `10`, `11`, … |
| `MauiVersion` | `Microsoft.Maui.Controls` package version for that major |
| `MauiEnableFullReadyToRun` | Set to `true` for MAUI 11: Android Release builds precompile all code instead of only the methods in MAUI's startup profiles (larger APK, slower build) |
| `Profiling` | When `true`, enables diagnostic ports (`DiagnosticPort` / `DiagnosticAddress` / …) for tracing |

## Developing in the IDE

### Switch MAUI / .NET version

From `UiPerformanceTestMaui/`:

```bash
./set-dotnet 10   # develop against MAUI 10 / .NET 10
./set-dotnet 11   # develop against MAUI 11 / .NET 11
```

This updates `global.json`. Afterward:

1. Restart or reload the solution in Rider / Visual Studio / VS Code.
2. Confirm the active SDK: `dotnet --version` (run from this folder).

### Optional csproj override

To force a version without changing `global.json`, uncomment in `UiPerformanceTestMaui.csproj`:

```xml
<UseMauiVersion>11</UseMauiVersion>
```

Or pass it on the command line:

```bash
dotnet build -p:UseMauiVersion=11
```

### Run / debug

Open `UiPerformanceTestMaui.sln`, select an Android / iOS / Mac Catalyst target matching the active SDK, and run as usual.

App display name includes the major version (e.g. **UI Perf Test MAUI 10**), so side-by-side installs of different majors are distinguishable. The home-screen icon also shows the major (`appiconfg10.svg` / `appiconfg11.svg`, selected via `UseMauiVersion`). Digit path outlines for composing new version icons are in `Resources/AppIcon/ArialDigits.svg` (`pathN` = digit N).

## Build Android APK

From `UiPerformanceTestMaui/`:

```bash
./build-android-apk.sh 10
./build-android-apk.sh 11
./build-android-apk.sh 11 --dry-run   # print plan only
./build-android-apk.sh 10 -p:Profiling=true
```

Any `-p:` / `/p:` arguments are forwarded to `dotnet publish` as MSBuild properties (in addition to the script’s own `-p:UseMauiVersion` / packaging flags).

The script:

1. Picks the highest installed SDK for that major
2. Uses a temporary `global.json` so the build does not depend on the repo’s current IDE setting
3. Publishes a Release APK with `-p:UseMauiVersion=<N>`
4. Moves the APK to:

```text
../binaries/UI_perf_test-Maui<N>.apk
```

Examples: `UI_perf_test-Maui10.apk`, `UI_perf_test-Maui11.apk`.

### Profiling builds

Pass `-p:Profiling=true` (via the script or `dotnet build` / IDE) to enable diagnostic ports for `dotnet-trace` / `dotnet-dsrouter`:

| Property | Value |
|----------|-------|
| `EnableDiagnostics` | `true` |
| `DiagnosticPort` | `9000` |
| `DiagnosticSuspend` | `false` |
| `DiagnosticListenMode` (Android) | `connect` |
| `DiagnosticListenMode` (iOS) | `listen` |
| `DiagnosticAddress` (Android) | `10.0.2.2` |
| `DiagnosticAddress` (iOS) | `127.0.0.1` |

## Collect and parse results

### Capture logcat

Run the app on a device or emulator, exercise the scenarios you care about (including repeated attempts), then dump logcat:

```bash
# Clear old logs, then run your tests on the device, then:
adb logcat -d > perf.log

# Optional: capture only while testing (Ctrl+C when done)
adb logcat > perf.log
```

The parser accepts unfiltered dumps and keeps only lines whose logcat tag is one of:

| Tag | Framework |
|-----|-----------|
| `DOTNET` | .NET MAUI, Avalonia (Console → logcat) |
| `flutter` | Flutter (`print`) |
| `Performance` | Native Android Kotlin / Java (`Log.d`) |
| `System.out` | Legacy `println` (still accepted) |

All frameworks emit the same human-readable event strings so one log file can mix MAUI, Avalonia, Flutter, and native Android runs.

### Parse with `parse-perf-logcat.py`

From the **repository root** (shared across all frameworks):

```bash
# Default: write both CSV and XLSX next to the input as <stem>-results.*
python3 parse-perf-logcat.py perf.log

# Explicit output (extension selects format; default --format is both)
python3 parse-perf-logcat.py perf.log -o binaries/Results.xlsx
python3 parse-perf-logcat.py perf.log -o binaries/Results.md
python3 parse-perf-logcat.py perf.log -o binaries/Results --format csv
python3 parse-perf-logcat.py perf.log -o binaries/Results --format both
python3 parse-perf-logcat.py perf.log -o binaries/Results --format all
# Pivoted averages: Scenario | Test | Description | <app> [ms] | …
python3 parse-perf-logcat.py perf.log -o binaries/Results --summary
python3 parse-perf-logcat.py perf.log -o binaries/Results-summary.xlsx --summary-only --format xlsx
```

Or from this folder:

```bash
python3 ../parse-perf-logcat.py perf.log -o ../binaries/Results.xlsx
```
XLSX output requires:

```bash
pip3 install openpyxl
```

#### Recognized log events

The app emits human-readable messages. Decorative block characters (`█` / `▬`) are ignored. The parser matches:

| Event | Example |
|-------|---------|
| App start | `Starting application: UI Perf Test MAUI 10` |
| Page open (scenario) | `Opening test page: Location Grid (Flutter)` |
| Test start | `Starting test Generate Single Grid: Generate Single Grid` |
| Test end | `Test completed in 1234ms` |

Optional notes (stored as XLSX cell comments on the attempt):

| Note | Example |
|------|---------|
| Sub-step timing | `"build grid" execution completed in 50 ms` |
| UI paint split | `UI rendering: 12ms` |
| Errors | `EXCEPTION: …` |

Legacy app start without the `application:` prefix (`Starting <app name>`) is still accepted.

#### How grouping works

- Results are keyed by **App Name + Scenario (page title) + Test name**.
- Later runs of the same key are appended as additional **attempts**, even if other tests run in between or order changes.
- State (current app, open page, in-flight test) is tracked **per logcat PID**, so concurrent app processes do not overwrite each other.
- Lines between a test start and its completion that look like execution notes are attached to that attempt (see below).

#### Output columns

| Column | Meaning |
|--------|---------|
| App Name | From `Starting application: …` |
| Scenario | From `Opening test page: …` |
| Test | Test title from `Starting test …` |
| Description | Rest of the start line after the title |
| Average Time [ms] | Mean of attempts **after** the first (empty if only one attempt) |
| First Attempt [ms] | Duration of the first completed run |
| Attempt1 [ms], … | Subsequent runs (2nd, 3rd, …) |

The first attempt is kept separate from the average so cold-start / first-layout cost can be compared against steady-state repeats.

#### CSV vs XLSX

- **CSV** — flat table with the columns above.
- **XLSX** — same data, plus:
  - bold header row, frozen header, auto-filter
  - merged **App Name** / **Scenario** cells for consecutive duplicates
  - Excel **cell comments** on attempt cells for in-test notes

Notes attached to an attempt include lines matching patterns such as:

- `… execution completed in N ms`
- `UI rendering: Nms`
- lines containing `EXCEPTION`

#### CLI options

```text
python3 parse-perf-logcat.py <input> [-o OUTPUT] [--format {csv,xlsx,md,both,all}]
                     [--summary] [--summary-only]
```

(Run from the repository root, or use `python3 ../parse-perf-logcat.py` from this folder.)
| Argument | Description |
|----------|-------------|
| `input` | Path to an adb logcat dump |
| `-o` / `--output` | Output path. If it ends with `.csv` / `.xlsx` / `.md`, that format is preferred; otherwise the path is treated as a stem and extensions are added. Default: `<input-stem>-results` beside the input |
| `--format` | `csv`, `xlsx`, `md`, `both` (csv+xlsx, default), or `all` (csv+xlsx+md) |
| `--summary` | Also write a pivoted summary (`*-summary.csv` / `.xlsx` / `.md`) with columns Scenario, Test, Description, and one `<app> [ms]` column per app (XLSX wraps `[ms]` onto a second header line) |
| `--summary-only` | Write only the pivoted summary (no detail tables) |

On success the script prints how many test rows, attempts, and note-bearing attempts were written.

#### Tips

- Prefer a fresh `adb logcat -c` before a measurement session so old runs do not mix into the dump.
- Run each test at least **twice** if you want a meaningful **Average Time** (average excludes the first attempt).
- Keep the app name distinct per MAUI major (the build already sets titles like `UI Perf Test MAUI 10`) so multi-version sessions stay separable in one spreadsheet.
- Open the input with a normal UTF-8 dump; embedded `\r` progress rewrites inside a single DOTNET line are handled by the parser.
## Adding support for a new MAUI major (e.g. 12)

1. Install the .NET 12 SDK and MAUI workload.
2. In `UiPerformanceTestMaui.csproj`, add a version block (same pattern as 10 / 11):

```xml
<PropertyGroup Condition="'$(UseMauiVersion)' == '12'">
    <MauiVersion><!-- NuGet version --></MauiVersion>
    <ExtensionsLoggingVersion><!-- matching Extensions version --></ExtensionsLoggingVersion>
</PropertyGroup>
```

3. Target frameworks, application id, and title are already derived from `UseMauiVersion` — no other csproj changes are required for that.
4. Add a matching app-icon foreground SVG: `Resources/AppIcon/appiconfg12.svg`.
   Digit outlines live in `Resources/AppIcon/ArialDigits.svg` (`pathN` = digit **N**).
   Compose the new icon the same way as `appiconfg10.svg` / `appiconfg11.svg`: place the needed `pathN` glyphs (white fill) centered on the purple `MauiIcon` background. The project selects `appiconfg$(UseMauiVersion).svg` automatically.
5. Use the existing scripts:

```bash
./set-dotnet 12
./build-android-apk.sh 12
```

If `MauiVersion` is missing for the selected major, `ValidateMauiVersion` fails the build until the mapping is added.

## Quick reference

| Goal | Command |
|------|---------|
| Develop with MAUI 10 | `./set-dotnet 10` then open the solution |
| Develop with MAUI 11 | `./set-dotnet 11` then open the solution |
| Build MAUI 10 APK | `./build-android-apk.sh 10` |
| Build MAUI 11 APK | `./build-android-apk.sh 11` |
| Override for one build | `dotnet build -p:UseMauiVersion=11` |
| Parse logcat | `python3 ../parse-perf-logcat.py <logfile>` (from this folder) |
