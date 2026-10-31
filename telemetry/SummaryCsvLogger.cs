using System;
using System.Globalization;
using System.IO;

namespace Telemetry;

public class SummaryCsvLogger
{
    private readonly string filePath;

    public SummaryCsvLogger(string filePath)
    {
        this.filePath = filePath;

        string? directory =
            Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        if (!File.Exists(filePath) ||
            new FileInfo(filePath).Length == 0)
        {
            File.WriteAllText(
                filePath,
                "experiment_id;sent;received;timeout;" +
                "min_rtt_ms;max_rtt_ms;mean_rtt_ms;" +
                "median_rtt_ms;srtt_ms;jitter_ms;loss_percent" +
                Environment.NewLine
            );
        }
    }

    public void WriteSummary(
        string experimentId,
        TelemetryStatistics stats)
    {
        string F(double value) =>
            value.ToString(
                "F3",
                CultureInfo.InvariantCulture
            );

        string line = string.Join(";",
            experimentId,
            stats.Sent,
            stats.Received,
            stats.TimedOut,
            F(stats.MinRttMs),
            F(stats.MaxRttMs),
            F(stats.MeanRttMs),
            F(stats.MedianRttMs),
            F(stats.SrttMs),
            F(stats.JitterMs),
            F(stats.LossRate)
        );

        File.AppendAllText(
            filePath,
            line + Environment.NewLine
        );
    }
}
