using Telemetry;
using Xunit;

namespace Tests;

public class TelemetryTests
{
    [Fact]
    public void Tracker_ShouldCalculateRtt()
    {
        TelemetryTracker tracker = new();

        tracker.RegisterPing(
            1,
            1_000_000,
            "test",
            1
        );

        ResponseStatus status = tracker.OnPong(
            1,
            1_000_000,
            1_050_000
        );

        Assert.Equal(
            ResponseStatus.Received,
            status
        );

        FlightRecord? record = tracker.GetRecord(1);

        Assert.NotNull(record);
        Assert.Equal(50.0, record.RttMs);
    }

    [Fact]
    public void Tracker_ShouldDetectTimeout()
    {
        TelemetryTracker tracker = new(
            timeoutUs: 1_000_000
        );

        tracker.RegisterPing(
            1,
            1_000_000,
            "test",
            1
        );

        var expired = tracker.Expire(
            2_100_000
        );

        Assert.Single(expired);

        Assert.Equal(
            ResponseStatus.Timeout,
            expired[0].Status
        );

        Assert.Equal(1, tracker.Statistics.TimedOut);
    }

    [Fact]
    public void Tracker_ShouldDetectDuplicate()
    {
        TelemetryTracker tracker = new();

        tracker.RegisterPing(
            1,
            1_000_000,
            "test",
            1
        );

        tracker.OnPong(
            1,
            1_000_000,
            1_010_000
        );

        ResponseStatus second = tracker.OnPong(
            1,
            1_000_000,
            1_020_000
        );

        Assert.Equal(
            ResponseStatus.DuplicateResponse,
            second
        );
    }

    [Fact]
    public void Tracker_ShouldDetectUnknownResponse()
    {
        TelemetryTracker tracker = new();

        ResponseStatus status = tracker.OnPong(
            999,
            1000,
            2000
        );

        Assert.Equal(
            ResponseStatus.UnknownResponse,
            status
        );
    }

    [Fact]
    public void Statistics_ShouldCalculateSrtt()
    {
        TelemetryStatistics stats = new();

        stats.OnReceived(100.0);
        stats.OnReceived(200.0);

        // SRTT = 0.875 * 100 + 0.125 * 200
        Assert.Equal(112.5, stats.SrttMs, 3);
    }

    [Fact]
    public void Statistics_ShouldCalculateLoss()
    {
        TelemetryStatistics stats = new();

        for (int i = 0; i < 10; i++)
            stats.OnSent();

        for (int i = 0; i < 8; i++)
            stats.OnReceived(10.0);

        stats.OnTimeout();
        stats.OnTimeout();

        Assert.Equal(20.0, stats.LossRate, 3);
    }

    [Fact]
    public void Statistics_ShouldCalculateJitter()
    {
        TelemetryStatistics stats = new();

        stats.OnReceived(10.0);
        stats.OnReceived(20.0);
        stats.OnReceived(15.0);

        // |20-10| = 10
        // |15-20| = 5
        // Среднее = 7.5
        Assert.Equal(7.5, stats.JitterMs, 3);
    }

    [Fact]
    public void Tracker_ShouldDetectLateResponse()
    {
        TelemetryTracker tracker = new(
            timeoutUs: 1_000_000
        );

        tracker.RegisterPing(
            1,
            1_000_000,
            "test",
            1
        );

        tracker.Expire(2_100_000);

        ResponseStatus status = tracker.OnPong(
            1,
            1_000_000,
            2_200_000
        );

        Assert.Equal(
            ResponseStatus.LateResponse,
            status
        );

        Assert.Equal(1, tracker.Statistics.TimedOut);
        Assert.Equal(0, tracker.Statistics.Received);
    }
}