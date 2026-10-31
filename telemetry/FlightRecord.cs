namespace Telemetry;

public class FlightRecord
{
    public ushort SequenceNumber { get; init; }

    public ulong SentTimeUs { get; init; }

    public string ExperimentId { get; init; } = "";

    // Номер измерения внутри серии
    public int Sample { get; init; }

    public ResponseStatus Status { get; set; }
        = ResponseStatus.Pending;

    public int Attempts { get; set; } = 1;

    public double? RttMs { get; set; }

    // SRTT после обработки данного ответа
    public double? SrttMs { get; set; }
}