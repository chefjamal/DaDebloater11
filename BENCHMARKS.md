# Gaming and measurement guide

## 0.38 local preview

Under Tools choose Gaming check for hardware, display, driver, overlay and preference observations. Background CPU samples for ten seconds on request. Compare frame times reads local PresentMon CSVs and asks you to choose a stream when needed. Use the same scene, graphics settings, workload label and cache state. Imports with different games, frame types, metrics or labels require a fresh set. The comparison engine suppresses mixed results. Use several repeats and treat differences as observations.

Overview saves optional package registration counts and the last available logged boot duration and startup count with each comparison. Two samples from the same boot may share the same event. Counts can change for unrelated reasons. Export totals creates a local JSON file without process names.

## 0.26 local preview

Enable Live tracking on Overview or Background. Every two seconds the app measures the system, excluding PID 0 from process counts. CPU comes from system time deltas. Unavailable CPU is shown when a valid delta cannot be computed. RAM is physical total minus available. Process groups show working sets, which may share memory. Trends display the last 30 readings. Individual CPU uses PID and start time to avoid comparing reused IDs.

Save Before and After manually or opt into comparison at preset confirmation. Each sample warms up, then averages five CPU and RAM readings two seconds apart. The process list comes from the final reading. Compare similar idle conditions. Launching the app, background updates, drivers and sign-in activity can all influence measurements. After reboot, reopen the app and use Save after to replace the second reading while keeping the baseline. A lower process count alone says nothing about FPS.


## 0.19 development

Gaming profiles and paired samples are no longer in the desktop navigation. Earlier backups can be undone from Overview. The sections below document previous versions and engine behavior.

In 0.18 use **Optimize → Gaming profiles** for profiles and opt-in paired activity samples. PC Info lists active and available power plans. Keep the same plan for both samples. Ultimate Performance can increase heat and power use and provides no guaranteed frame-rate benefit.

In 0.14 the desktop keeps paired activity samples in Gaming. Standalone Performance and Benchmark screens are retired. Earlier screen and export instructions below refer to older builds. Engine and fixture checks remain available.

## Compare a gaming profile
Choose a profile in Gaming, run **Sample before** on a repeatable scene, review and apply, then run **Sample after**. Repeat at least three times per side. Undo before switching profiles. Reset samples to start a new experiment. Trials hold up to 40 ten-second samples in memory, separate from Performance exports. Profile checks cover the endpoints. Keep scene, driver, cache and power conditions constant yourself. Changed plans or power sources suppress deltas. Unknown power readings cannot verify stability.

Possible background work groups CPU deltas across recognized processes present at both endpoints by PID and start time. A process seen in the foreground at any poll is excluded. Inaccessible processes and brief activity can be missed. Browser and launcher helpers may serve the foreground app. A total of 100% represents one logical CPU. No app is stopped.

Use Benchmarks for separate PresentMon comparisons. Gaming summarizes imported average FPS, 1% lows and P99 frame time. Relative change equals 100 × (after − before) / before when a comparable positive baseline exists. Lower P99 means shorter long frames. No automatic association with a profile or claim of causation.


## Can cleanup recover 1%?

Start with work that actually runs during play. Use Performance to identify busy processes, then test one change per experiment on a physical gaming PC. Never terminate a process that manages cooling, security, anti-cheat or unsaved work. The Hyper-V installer lab cannot establish a gaming gain.

|Experiment|Evidence and tradeoff|Return to baseline|
|---|---|---|
|Stop an active recording you do not need|[TechSpot's NVIDIA app test](https://www.techspot.com/review/3140-nvidia-app-performance/) measured about 2–3% lower FPS during active recording on an RTX 5060 Ti in three games. An idle overlay had little effect there. Saving gameplay is a real benefit to weigh.|Restart recording with the same encoder, resolution and bitrate.|
|Test without a visual filter|The same test measured an 8% reduction with Sharpen+ in Marvel Rivals. Filters can improve visibility. Keep render resolution and in-game settings fixed.|Screenshot the original filter and strength first, then restore both.|
|Pause a browser video or screen share|[TechSpot’s multitasking tests](https://www.techspot.com/article/2503-cpu-multitasking-benchmark/) found a 9–10% reduction in Halo Infinite 1% lows at 1080p with YouTube and Discord active on two Ryzen CPUs. The combined workload cannot identify either app's individual contribution.|Resume the same video at the same quality. Test sharing in a separate series.|
|Exit an unused launcher or sync client through its UI|Investigate only when CPU or disk activity coincides with stutter. A background download may be essential. An installed but idle app is a weak candidate.|Reopen the app and confirm sync resumes. Keep required launchers running.|

Use the same warmed game scene and the same PresentMon interval column for each run. Start with repeated unchanged runs to estimate noise. Alternate baseline and modified runs in balanced order, for example ABBA then BAAB, and repeat on another day. Use at least five runs per condition as a starting point. Record temperatures, clock speeds, power and any throttling. Avoid an FPS cap that hides the effect being tested.

For each metric, calculate `100 × (after median ÷ before median − 1)` with a positive baseline. A move from 120 to 121.2 FPS is 1%. A 1% low describes slow frames and is a separate metric. Report average FPS, 1% lows and p99 frame time together. Lower frame time is preferable. If the change is comparable to the unchanged spread, reverses direction across sessions or sacrifices smoothness, call it inconclusive. Collect more repetitions before keeping a marginal change. See [benchmark reliability](https://gamersnexus.net/guides/3240-bench-theory-reliability-standard-deviation-game-benchmarks).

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
