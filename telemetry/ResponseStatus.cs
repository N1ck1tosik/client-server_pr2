namespace Telemetry;

public enum ResponseStatus
{
    Pending,
    Received,
    Timeout,
    LateResponse,
    DuplicateResponse,
    UnknownResponse,
    InvalidResponse
}