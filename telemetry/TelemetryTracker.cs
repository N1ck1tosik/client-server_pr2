using System;
using System.Collections.Generic;

namespace Telemetry;

public class TelemetryTracker
{
    private readonly Dictionary<ushort, FlightRecord> inFlight = new();

    private readonly int maxRecords;
    private readonly ulong timeoutUs;

    public TelemetryStatistics Statistics { get; } = new();

    public TelemetryTracker(
        int maxRecords = 1024,
        ulong timeoutUs = 1_000_000)
    {
        if (maxRecords <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxRecords));

        if (timeoutUs == 0)
            throw new ArgumentOutOfRangeException(nameof(timeoutUs));

        this.maxRecords = maxRecords;
        this.timeoutUs = timeoutUs;
    }

    // Регистрация нового отправленного PING
    public void RegisterPing(
        ushort sequence,
        ulong sentTimeUs,
        string experimentId,
        int sample)
    {
        if (inFlight.Count >= maxRecords)
            throw new InvalidOperationException(
                "inFlight capacity exceeded"
            );

        if (inFlight.ContainsKey(sequence))
            throw new InvalidOperationException(
                "Sequence number already exists"
            );

        inFlight.Add(sequence, new FlightRecord
        {
            SequenceNumber = sequence,
            SentTimeUs = sentTimeUs,
            ExperimentId = experimentId,
            Sample = sample
        });

        Statistics.OnSent();
    }

    // Обработка полученного PONG
    public ResponseStatus OnPong(
        ushort sequence,
        ulong echoedSendTimeUs,
        ulong receiveTimeUs)
    {
        if (!inFlight.TryGetValue(sequence, out var record))
            return ResponseStatus.UnknownResponse;

        if (record.Status == ResponseStatus.Received ||
            record.Status == ResponseStatus.LateResponse)
            return ResponseStatus.DuplicateResponse;

        if (record.Status == ResponseStatus.Timeout)
        {
            if (record.SentTimeUs != echoedSendTimeUs)
                return ResponseStatus.InvalidResponse;

            record.Status = ResponseStatus.LateResponse;
            return ResponseStatus.LateResponse;
        }

        if (record.SentTimeUs != echoedSendTimeUs ||
            receiveTimeUs < record.SentTimeUs)
            return ResponseStatus.InvalidResponse;

        ulong elapsedUs = receiveTimeUs - record.SentTimeUs;

        if (elapsedUs > timeoutUs)
        {
            record.Status = ResponseStatus.LateResponse;
            Statistics.OnTimeout();
            return ResponseStatus.LateResponse;
        }

        double rttMs = elapsedUs / 1000.0;

        record.RttMs = rttMs;
        record.Status = ResponseStatus.Received;

        Statistics.OnReceived(rttMs);
        record.SrttMs = Statistics.SrttMs;

        return ResponseStatus.Received;
    }

    // Проверка истечения времени ожидания
    public List<FlightRecord> Expire(ulong nowUs)
    {
        List<FlightRecord> expired = new();

        foreach (var record in inFlight.Values)
        {
            if (record.Status != ResponseStatus.Pending)
                continue;

            if (nowUs < record.SentTimeUs)
                continue;

            if (nowUs - record.SentTimeUs > timeoutUs)
            {
                record.Status = ResponseStatus.Timeout;
                Statistics.OnTimeout();
                expired.Add(record);
            }
        }

        return expired;
    }

    // Получение информации о PING
    public FlightRecord? GetRecord(ushort sequence)
    {
        inFlight.TryGetValue(sequence, out var record);
        return record;
    }

    // Очистка записей после завершения серии
    public List<FlightRecord> GetAllRecords()
{
    return new List<FlightRecord>(inFlight.Values);
}
    public void ClearRecords()
    {
        inFlight.Clear();
    }
}