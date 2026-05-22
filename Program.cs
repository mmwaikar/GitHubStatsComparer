// See https://aka.ms/new-console-template for more information
using Spectre.Console;
using System.Globalization;
using System.Text.RegularExpressions;

var sampleRepoUrl = "https://github.com/rust-lang/rust";
var urlText = new TextPrompt<string>("Enter comma-separated GitHub repo URLs:")
    .DefaultValue(sampleRepoUrl)
    .Show(AnsiConsole.Console);

var urls = urlText.Split(',')
    .Select(u => u.Trim())
    .Where(u => !string.IsNullOrEmpty(u))
    .ToList();

if (urls.Count == 0)
{
    AnsiConsole.MarkupLine("[red]Please provide at least one URL.[/]");
    return;
}

var repoStats = FetchRepoStats(urls);
if (repoStats.Count == 0)
{
    AnsiConsole.MarkupLine("[red]No stats were fetched.[/]");
    return;
}

var colors = new[]
{
    Color.Aqua,
    Color.Chartreuse1,
    Color.Gold1,
    Color.HotPink,
    Color.DeepSkyBlue1,
    Color.Orange1,
    Color.SpringGreen2,
    Color.MediumPurple,
    Color.Yellow2,
    Color.LightCoral
};

RenderMetricChart("Stars", repoStats, r => r.Stars, colors);
RenderMetricChart("Forks", repoStats, r => r.Forks, colors);
RenderMetricChart("Watching", repoStats, r => r.Watching, colors);
RenderMetricChart("Releases", repoStats, r => r.Releases, colors);
RenderMetricChart("Used", repoStats, r => r.Used, colors);
RenderMetricChart("Contributors", repoStats, r => r.Contributors, colors);

static List<RepoStatRow> FetchRepoStats(List<string> urls)
{
    var repoStats = new List<RepoStatRow>();

    foreach (var url in urls)
    {
        var stats = Native.GetGitHubRepoStats(url);

        try
        {
            if (stats.success == 0)
            {
                AnsiConsole.MarkupLine($"[red]Failed for {url}:[/] {Native.PtrToStringUtf8OrEmpty(stats.error)}");
                continue;
            }

            repoStats.Add(new RepoStatRow(
                GetRepoName(url),
                ParseStatValue(Native.PtrToStringUtf8OrEmpty(stats.stars)),
                ParseStatValue(Native.PtrToStringUtf8OrEmpty(stats.forks)),
                ParseStatValue(Native.PtrToStringUtf8OrEmpty(stats.watching)),
                ParseStatValue(Native.PtrToStringUtf8OrEmpty(stats.releases)),
                ParseStatValue(Native.PtrToStringUtf8OrEmpty(stats.used)),
                ParseStatValue(Native.PtrToStringUtf8OrEmpty(stats.contributors))
            ));
        }
        finally
        {
            Native.FreeGitHubRepoStats(stats);
        }
    }

    return repoStats;
}

static void RenderMetricChart(string label, List<RepoStatRow> repoStats, Func<RepoStatRow, double> selector, Color[] colors)
{
    if (repoStats.All(r => selector(r) == 0))
    {
        return;
    }

    AnsiConsole.Write(new Rule($"[bold yellow]{label}[/]"));

    var chart = new BarChart()
        .Width(100)
        .Label($"[grey]{label} by repo[/]");

    for (var i = 0; i < repoStats.Count; i++)
    {
        chart = chart.AddItem(repoStats[i].Name, selector(repoStats[i]), colors[i % colors.Length]);
    }

    AnsiConsole.Write(chart);
    AnsiConsole.WriteLine();
}

static string GetRepoName(string url)
{
    var trimmed = url.TrimEnd('/');
    var segments = trimmed.Split('/');
    return segments.Length >= 2 ? $"{segments[^2]}/{segments[^1]}" : trimmed;
}

static double ParseStatValue(string raw)
{
    var text = raw.Trim();
    if (string.IsNullOrWhiteSpace(text))
    {
        return 0;
    }

    var match = Regex.Match(text, @"(?<value>\d{1,3}(?:,\d{3})*(?:\.\d+)?|\d+(?:\.\d+)?)(?<suffix>[kKmMbB]?)", RegexOptions.IgnoreCase);
    if (!match.Success)
    {
        return 0;
    }

    var numericPart = match.Groups["value"].Value.Replace(",", string.Empty);
    if (!double.TryParse(numericPart, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
    {
        return 0;
    }

    return match.Groups["suffix"].Value.ToLowerInvariant() switch
    {
        "k" => value * 1_000,
        "m" => value * 1_000_000,
        "b" => value * 1_000_000_000,
        _ => value
    };
}

internal sealed record RepoStatRow(
    string Name,
    double Stars,
    double Forks,
    double Watching,
    double Releases,
    double Used,
    double Contributors
);
