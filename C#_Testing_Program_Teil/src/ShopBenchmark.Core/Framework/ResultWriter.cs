using System.Globalization;
using System.Text;

namespace ShopBenchmark.Core.Framework;

/// <summary>Formats a report as console table, Markdown (for the write-up) and CSV (for Excel charts).</summary>
public static class ResultWriter
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string ToConsoleTable(BenchmarkReport report)
    {
        var sb = new StringBuilder();
        foreach (int scale in report.Scales)
        {
            sb.AppendLine();
            sb.AppendLine($"Scale: {scale:N0} orders   (median ms; read tests: {Runs(report, scale)} measured runs)");
            sb.Append($"{"Category",-12} {"Test",-28}");
            foreach (var t in report.Targets) sb.Append($" {t,12}");
            sb.AppendLine($" {"Count",10}  Check");
            sb.AppendLine(new string('-', 42 + 13 * report.Targets.Count + 18));

            foreach (var group in TestsOf(report, scale))
            {
                sb.Append($"{group.First().Category,-12} {group.Key,-28}");
                foreach (var t in report.Targets)
                {
                    var m = group.FirstOrDefault(x => x.Target == t);
                    sb.Append(m is null ? $" {"-",12}" : m.Success ? $" {m.MedianMs,12:N1}" : $" {"ERROR",12}");
                }
                sb.AppendLine($" {CountText(group),10}  {CheckText(report.IsConsistent(scale, group.Key))}");
            }

            sb.Append("Orders left after all tests:");
            foreach (var t in report.Targets)
                if (report.FinalOrderCounts.TryGetValue((scale, t), out var c)) sb.Append($"  {t}={c:N0}");
            sb.AppendLine();
        }

        foreach (var m in report.Measurements.Where(m => !m.Success))
            sb.AppendLine($"ERROR [{m.Scale}] {m.TestName} on {m.Target}: {m.Error}");
        return sb.ToString();
    }

    public static string ToMarkdown(BenchmarkReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Benchmark results ({report.StartedAt:yyyy-MM-dd HH:mm})");
        sb.AppendLine();
        sb.AppendLine("Times are medians in milliseconds. Check: OK = all databases returned the same count/checksum, " +
                      "n/a = not comparable by design.");

        foreach (int scale in report.Scales)
        {
            sb.AppendLine();
            sb.AppendLine($"## {scale:N0} orders");
            sb.AppendLine();
            sb.Append("| Category | Test |");
            foreach (var t in report.Targets) sb.Append($" {t} (ms) |");
            sb.AppendLine(" Count | Check | Description |");
            sb.Append("|---|---|");
            foreach (var _ in report.Targets) sb.Append("---:|");
            sb.AppendLine("---:|---|---|");

            foreach (var group in TestsOf(report, scale))
            {
                var first = group.First();
                sb.Append($"| {first.Category} | {group.Key} |");
                foreach (var t in report.Targets)
                {
                    var m = group.FirstOrDefault(x => x.Target == t);
                    sb.Append(m is null ? " - |" : m.Success ? $" {m.MedianMs.ToString("N1", Inv)} |" : " ERROR |");
                }
                sb.AppendLine($" {CountText(group)} | {CheckText(report.IsConsistent(scale, group.Key))} | {first.Description} |");
            }
        }

        var errors = report.Measurements.Where(m => !m.Success).ToList();
        if (errors.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Errors");
            foreach (var m in errors) sb.AppendLine($"- [{m.Scale}] {m.TestName} on {m.Target}: {m.Error}");
        }
        return sb.ToString();
    }

    public static string ToCsv(BenchmarkReport report)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Scale;Category;Test;Target;MedianMs;MinMs;AvgMs;Runs;Count;Checksum;Note;Error");
        foreach (var m in report.Measurements)
        {
            sb.AppendLine(string.Join(";",
                m.Scale, m.Category, m.TestName, m.Target,
                F(m.MedianMs), F(m.MinMs), F(m.AvgMs), m.RunsMs.Count,
                m.Result?.Count, Q(m.Result?.Checksum), Q(m.Result?.Note), Q(m.Error)));
        }
        return sb.ToString();

        static string F(double v) => double.IsNaN(v) ? "" : v.ToString("0.###", Inv);
        static string Q(string? s) => s is null ? "" : "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>Writes results_&lt;timestamp&gt;.md and .csv; returns the two paths.</summary>
    public static (string Markdown, string Csv) Save(BenchmarkReport report, string directory)
    {
        Directory.CreateDirectory(directory);
        string stamp = report.StartedAt.ToString("yyyyMMdd_HHmmss");
        string md = Path.Combine(directory, $"results_{stamp}.md");
        string csv = Path.Combine(directory, $"results_{stamp}.csv");
        File.WriteAllText(md, ToMarkdown(report));
        File.WriteAllText(csv, ToCsv(report));
        return (md, csv);
    }

    private static IEnumerable<IGrouping<string, Measurement>> TestsOf(BenchmarkReport report, int scale) =>
        report.Measurements.Where(m => m.Scale == scale).GroupBy(m => m.TestName);

    private static int Runs(BenchmarkReport report, int scale) =>
        report.Measurements.Where(m => m.Scale == scale).Select(m => m.RunsMs.Count).DefaultIfEmpty(0).Max();

    private static string CountText(IEnumerable<Measurement> group)
    {
        var counts = group.Where(m => m.Success).Select(m => m.Result!.Count).Distinct().ToList();
        return counts.Count switch
        {
            0 => "-",
            1 => counts[0].ToString("N0", Inv),
            _ => string.Join("/", group.Where(m => m.Success).Select(m => m.Result!.Count.ToString("N0", Inv)))
        };
    }

    private static string CheckText(bool? consistent) => consistent switch
    {
        true => "OK",
        false => "DIFF",
        null => "n/a"
    };
}
