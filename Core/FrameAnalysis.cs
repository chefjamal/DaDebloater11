using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace DaDebloater11;

public sealed record Spike(int Interval, double EndSeconds, double Milliseconds);
public sealed record FrameStream(string App, string Pid, string Chain);
public sealed record StreamOption(FrameStream Stream, int Rows)
{
    public string Label => $"{Stream.App}   ·   PID {Stream.Pid}   ·   {Stream.Chain}   ·   {Rows:N0} rows";
}
public sealed record FrameRun(string CaptureId, string Application, string Metric, string FrameType, int Count, double Seconds,
    double AverageFps, double? Low1, double? Low01, double P50, double P95, double P99, double P999,
    double Worst, double Threshold, int Spikes, double? GpuBusyMs, ImmutableArray<Spike> WorstIntervals,
    ImmutableArray<double> Peaks);

public static class FrameAnalysis
{
    public const int Limit = 32 * 1024 * 1024;
    const int MaxRows = 500000;

    static string[] Fields(string line)
    {
        if (line.Length > 8192 || line.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format))
            throw new InvalidDataException("Invalid or oversized CSV row.");
        var result = new List<string>();
        var field = new StringBuilder();
        bool quoted = false, closed = false;
        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { field.Append('"'); i++; continue; }
                if (quoted) { quoted = false; closed = true; }
                else if (field.Length == 0 && !closed) quoted = true;
                else throw new InvalidDataException("Unexpected quote.");
            }
            else if (!quoted && c == ',')
            {
                if (result.Count >= 127) throw new InvalidDataException("Too many CSV fields.");
                result.Add(field.ToString().Trim());
                field.Clear();
                closed = false;
            }
            else if (closed) throw new InvalidDataException("Unexpected text following a quoted field.");
            else field.Append(c);
        }
        if (quoted) throw new InvalidDataException("Unclosed CSV field.");
        result.Add(field.ToString().Trim());
        return result.ToArray();
    }

    static double Number(string value)
    {
        if (!double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double ms) ||
            !double.IsFinite(ms) || ms > 600000) throw new InvalidDataException("Invalid timing. Use milliseconds with a decimal point.");
        return ms;
    }

    static IEnumerable<(FrameStream Key, string Type, string Metric, string Interval, string? Gpu)> Rows(byte[] data, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        if (data.Length is 0 or > Limit) throw new InvalidDataException("Select a CSV up to 32 MiB.");
        using var stream = new MemoryStream(data, false);
        using var input = new StreamReader(stream, new UTF8Encoding(false, true), false);
        var headers = Fields((input.ReadLine() ?? "").TrimStart('\uFEFF'));
        if (headers.Any(string.IsNullOrEmpty) || headers.Distinct(StringComparer.OrdinalIgnoreCase).Count() != headers.Length)
            throw new InvalidDataException("Missing or repeated column name.");
        int Index(string name) => Array.FindIndex(headers, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
        int metric = Index("MsBetweenPresents");
        if (metric < 0) metric = Index("FrameTime");
        if (metric < 0) throw new InvalidDataException("Expected MsBetweenPresents or FrameTime in milliseconds.");
        int app = Index("Application"), gpu = Index("MsGPUBusy"), pid = Index("ProcessID"), chain = Index("SwapChainAddress"), type = Index("FrameType");
        if (gpu < 0) gpu = Index("GPUBusy");
        int count = 0;
        while (input.ReadLine() is { } line)
        {
            stop.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line)) continue;
            var row = Fields(line);
            if (row.Length != headers.Length) throw new InvalidDataException("Row width differs from header.");
            if (++count > MaxRows) throw new InvalidDataException("Limit the file to 500,000 rows.");
            string Part(int i) => i < 0 ? "Unspecified" : row[i].Length is > 0 and <= 256 ? row[i] :
                throw new InvalidDataException("Invalid stream identity.");
            yield return (new(Part(app), Part(pid), Part(chain)), Part(type), headers[metric], row[metric], gpu < 0 ? null : row[gpu]);
        }
    }

    public static StreamOption[] Streams(byte[] data, CancellationToken stop = default)
    {
        var counts = new Dictionary<FrameStream, int>();
        foreach (var row in Rows(data, stop))
        {
            counts[row.Key] = counts.GetValueOrDefault(row.Key) + 1;
            if (counts.Count > 256) throw new InvalidDataException("Limit the capture to 256 streams.");
        }
        return counts.Select(pair => new StreamOption(pair.Key, pair.Value)).OrderByDescending(x => x.Rows).ToArray();
    }

    public static FrameRun Import(byte[] data, CancellationToken stop = default, FrameStream? selected = null)
    {
        List<double> samples = [];
        double gpuSum = 0;
        bool gpuAvailable = true;
        string? frameType = null;
        string metric = "";
        FrameStream? first = null;
        foreach (var row in Rows(data, stop))
        {
            if (selected != null && row.Key != selected) continue;
            if (first != null && (first != row.Key || frameType != row.Type))
                throw new InvalidDataException("Mixed stream or frame types. Use one swap chain with a consistent frame type.");
            if (first == null)
            {
                first = row.Key;
                frameType = row.Type;
                metric = row.Metric;
                if (row.Interval is "NA" or "" || Number(row.Interval) == 0) continue;
            }
            var value = Number(row.Interval);
            if (value < 0.001 || samples.Count >= MaxRows) throw new InvalidDataException("Invalid interval or more than 500,000 samples.");
            samples.Add(value);
            if (gpuAvailable)
            {
                if (row.Gpu is null or "NA" or "") gpuAvailable = false;
                else gpuSum += Number(row.Gpu);
            }
        }
        int n = samples.Count;
        if (n < 2) throw new InvalidDataException("At least two valid frame intervals are needed.");
        var sorted = samples.ToArray();
        Array.Sort(sorted);
        stop.ThrowIfCancellationRequested();
        double Percentile(int perMille) => sorted[(perMille * n + 999) / 1000 - 1];
        double? Low(int divisor) => n < divisor ? null : 1000 / sorted.TakeLast((n + divisor - 1) / divisor).Average();
        var threshold = Math.Max(33.3333333333, 2 * Percentile(500));
        int spikes = 0;
        double total = 0;
        var peaks = new double[Math.Min(n, 120)];
        var slow = new PriorityQueue<Spike, double>();
        for (int i = 0; i < n; i++)
        {
            if (i % 1024 == 0) stop.ThrowIfCancellationRequested();
            var ms = samples[i];
            total += ms;
            if (ms > threshold) spikes++;
            int bin = i * peaks.Length / n;
            peaks[bin] = Math.Max(peaks[bin], ms);
            if (slow.Count < 5 || slow.Peek().Milliseconds < ms)
            {
                slow.Enqueue(new(i + 1, total / 1000, ms), ms);
                if (slow.Count > 5) slow.Dequeue();
            }
        }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(SHA256.HashData(data));
        hash.AppendData(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(first));
        return new(Convert.ToHexString(hash.GetHashAndReset()), first!.App,
            metric, frameType!, n, total / 1000, n * 1000d / total, Low(100), Low(1000), Percentile(500), Percentile(950),
            Percentile(990), Percentile(999), sorted[^1], threshold, spikes, gpuAvailable ? gpuSum / n : null,
            [.. slow.UnorderedItems.Select(x => x.Element).OrderByDescending(x => x.Milliseconds)], [.. peaks]);
    }
}
