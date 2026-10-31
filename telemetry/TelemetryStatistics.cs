using System;
using System.Collections.Generic;
using System.Linq;

namespace Telemetry;

public class TelemetryStatistics
{
    private readonly List<double> rttSamples = new();

    private double srtt;
    private double jitterSum;

    public int Sent { get; private set; }
    public int Received { get; private set; }
    public int TimedOut { get; private set; }

    public double SrttMs => srtt;

    public double MinRttMs =>
        rttSamples.Count == 0 ? 0 : rttSamples.Min();

    public double MaxRttMs =>
        rttSamples.Count == 0 ? 0 : rttSamples.Max();

    public double MeanRttMs =>
        rttSamples.Count == 0 ? 0 : rttSamples.Average();

    public double MedianRttMs
    {
        get
        {
            if (rttSamples.Count == 0)
                return 0;

            double[] sorted = rttSamples.OrderBy(x => x).ToArray();
            int middle = sorted.Length / 2;

            return sorted.Length % 2 == 0
                ? (sorted[middle - 1] + sorted[middle]) / 2
                : sorted[middle];
        }
    }

    public double JitterMs =>
        rttSamples.Count < 2
            ? 0
            : jitterSum / (rttSamples.Count - 1);

    public double LossRate =>
        Sent == 0 ? 0 : (double)TimedOut / Sent * 100;

    public void OnSent()
    {
        Sent++;
    }

    public void OnTimeout()
    {
        TimedOut++;
    }

    public void OnReceived(double rttMs)
    {
        if (rttSamples.Count > 0)
        {
            double previous = rttSamples[^1];

            jitterSum += Math.Abs(rttMs - previous);

            srtt = 0.875 * srtt + 0.125 * rttMs;
        }
        else
        {
            srtt = rttMs;
        }

        rttSamples.Add(rttMs);
        Received++;
    }
}
