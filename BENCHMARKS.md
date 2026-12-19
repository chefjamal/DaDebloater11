# Gaming and measurement guide

## A repeatable comparison

1. Choose a repeatable scene or built-in benchmark. Record build, GPU driver, resolution, quality, frame cap, frame generation, power, thermals and background workload. Confirm pending restarts. Let shader precompilation finish. Separate first-pass and warmed captures. Never delete caches just to create a cold run.
2. Open Gaming to inspect the primary display, drivers, power, processor efficiency classes, boot records and visible cache files. The buttons use [Windows Settings URIs](https://learn.microsoft.com/windows/apps/develop/launch/launch-settings). Record original settings. Change only one variable and restore it manually if appropriate.
3. Use Performance for a 10, 30 or 60 second system sample. For an idle baseline, close the game and let activity settle. For a play sample repeat the same route. Allow for the measurement tool's overhead. Compare frame captures separately.
4. Use Benchmarks to select an existing local [PresentMon CSV](https://github.com/GameTechDev/PresentMon/blob/main/README-ConsoleApplication.md). Pick the game process and swap chain. A compositor or launcher stream can give misleading results. DaDebloater11 never injects code or starts a capture tool.
5. Label the same workload consistently and set Before or After for each run. Alternate conditions where possible. Use three or more independent runs per condition and similar capture lengths. Undo removes the newest run on the current page. Clear set removes both conditions on that page. Keep different experiments separate.
6. Export a local JSON report before closing. Reports include both pages, UTC export time, run or import times, workload and app labels, environment readings if available, per-second samples, interval summaries, chart peaks, worst intervals and comparison results. Local diagnostics describe the reviewing PC. Imported CSVs may have been recorded elsewhere. Review user-entered labels before sharing. Reports omit paths and the process, startup and overlay lists.

## Frame calculations

Use UTF-8 comma-separated files with one record per line and invariant decimal milliseconds. Quoted fields and doubled quotes are supported. Each file is limited to 32 MiB, 500,000 rows, 128 columns, 8,192 characters per line and 256 streams. For the selected stream, prefer MsBetweenPresents. Otherwise use FrameTime. These can measure different intervals. A missing, NA or zero initial interval is ignored. Reject invalid later timings, mixed frame types, malformed fields and ranges outside 0.001 to 600,000 ms. Two intervals are the minimum. Identical file bytes and stream selections cannot be added twice in one set.

- Mean FPS equals 1,000 times interval count divided by total milliseconds. This is the rate of the selected interval series. It may include dropped presents. It does not imply screen refresh or input latency.
- A low equals 1,000 divided by the mean duration of the slowest ceiling of 1% or 0.1% of intervals. Require 100 or 1,000 samples respectively. The minimum may still represent only one interval. Compare only tools with matching formulas.
- P50, P95, P99 and P99.9 use nearest rank. Spikes are intervals longer than both 33⅓ ms and twice P50. This is a review heuristic. Each chart bar shows the maximum duration of a consecutive group of intervals, up to 120 bars. Spike times use summed intervals relative to the selected series.
- GPU busy time is the mean of MsGPUBusy or GPUBusy if complete. Expert guidance suggests a resolution test when it approaches the frame interval. Work overlaps across frames and engines. No definitive CPU, GPU or thermal limitation is assigned.

## Windows measurements

CPU uses [GetSystemTimes](https://learn.microsoft.com/windows/win32/api/processthreadsapi/nf-processthreadsapi-getsystemtimes) deltas including idle inside kernel time. CPU is unavailable across multiple processor groups. Each approximate second records elapsed time, OS-visible used and available physical RAM, process count and [PDH](https://learn.microsoft.com/windows/win32/api/pdh/nf-pdh-pdhaddenglishcounterw) commit percentage, total physical disk bytes per second and average disk queue. CPU and queue readings include all workloads. Missing counters stay unavailable. Startup counts use the same two Run keys as Overview.

Process rankings use CPU time deltas for readable PID and start-time pairs present at both endpoints. 100% is one logical CPU. Short-lived processes may be missed. Windows diagnostics event 100 provides last recorded boot data when readable. Up to 64 event 101 records from seven days are grouped by executable, showing the five largest reported delays. They can overlap. They do not predict time saved by disabling an app.

The comparison uses medians of run metrics, with arithmetic means within a system run. Change is after minus before, in the displayed units. Percentages use percentage points. At three or more runs per group, compare absolute change to the sum of both median absolute deviations. This gives a descriptive spread only. It is not a significance test. Missing values suppress a metric. Different workload or cache labels, incompatible application or frame columns, different source power, duration or unstable power during sampling suppress deltas for the affected page. Keep other conditions constant manually. See [benchmark variability](https://gamersnexus.net/guides/3240-bench-theory-reliability-standard-deviation-game-benchmarks).

## Reference test

Local acceptance used the [upstream PresentMon fixtures](https://github.com/GameTechDev/PresentMon/tree/02aa0982242107ff8241bf05e814ffea397663be/Tests/Gold). For optional offline reproduction place test_case_0.csv, test_case_0_v1.csv and test_case_0_v2.csv under artifacts as pm0.csv, pm0_v1.csv and pm0_v2.csv respectively. Run `dotnet run --project Tests -- --presentmon-fixtures` from the repository root. Process 1268 is a reference stream only. Counts and mean rates were calculated independently with PowerShell Import-Csv and Measure-Object. No upstream capture data is distributed.
