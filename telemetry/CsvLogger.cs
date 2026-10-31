using System;
using System.Globalization;
using System.IO;

namespace Telemetry;

public class CsvLogger
{
    private readonly string filePath;

    public CsvLogger(string filePath)
    {
        this.filePath = filePath;

        string? directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        // Заголовок записывается только при создании файла
        if (!File.Exists(filePath) ||
            new FileInfo(filePath).Length == 0)
        {
            File.WriteAllText(
                filePath,
                "experiment_id;sample;sequence;" +
                "sent_at_ms;rtt_ms;srtt_ms;status" +
                Environment.NewLine
            );
        }
    }

    public void WriteSample(
        string experimentId,
        int sample,
        ushort sequence,
        double sentAtMs,
        double? rttMs,
        double? srttMs,
        string status)
    {
        string Format(double? value)
        {
            return value.HasValue
                ? value.Value.ToString(
                    "F3",
                    CultureInfo.InvariantCulture
                )
                : "";
        }

        string line = string.Join(";",
            experimentId,
            sample.ToString(CultureInfo.InvariantCulture),
            sequence.ToString(CultureInfo.InvariantCulture),
            sentAtMs.ToString(
                "F3",
                CultureInfo.InvariantCulture
            ),
            Format(rttMs),
            Format(srttMs),
            status
        );

        File.AppendAllText(
            filePath,
            line + Environment.NewLine
        );
    }
}