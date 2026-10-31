using System;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Protocol;
using Telemetry;
using System.IO;

class Program
{
    static readonly object socketLock = new();

    static async Task Main()
    {
        string serverIp = "127.0.0.1";
        int serverPort = 5000;

        using Socket socket = new(
            AddressFamily.InterNetwork,
            SocketType.Dgram,
            ProtocolType.Udp
        );

        EndPoint serverEndPoint = new IPEndPoint(
            IPAddress.Parse(serverIp),
            serverPort
        );

        // Подключаем UDP-сокет к конкретному серверу.
        // Это позволяет принимать ответы только от него.
        socket.Connect(serverEndPoint);

        using CancellationTokenSource cancellation = new();

        Console.WriteLine("UDP-клиент запущен.");
        Console.WriteLine("S - выстрел");
        Console.WriteLine("M - отправить MOVEMENT");
        Console.WriteLine("T - серия из 50 PING");
        Console.WriteLine("Q - выход");

        // Один общий цикл получения сообщений.
        Task receiver = ReceiveLoop(socket, cancellation.Token);

        // В текущей версии только одна серия одновременно.
        Task? experimentTask = null;

        double x = 0;

        while (!cancellation.IsCancellationRequested)
        {
            if (!Console.KeyAvailable)
            {
                await Task.Delay(50);
                continue;
            }

            ConsoleKey key = Console.ReadKey(true).Key;

            if (key == ConsoleKey.Q)
                break;

            if (key == ConsoleKey.S)
            {
                SendText(socket, "SHOOT");
            }

            if (key == ConsoleKey.M)
            {
                x += 1.0;

                string movement = string.Format(
                    CultureInfo.InvariantCulture,
                    "MOVEMENT {0} 0 0",
                    x
                );

                SendText(socket, movement);
            }

            if (key == ConsoleKey.T)
            {
                if (experimentTask != null &&
                    !experimentTask.IsCompleted)
                {
                    Console.WriteLine(
                        "Эксперимент уже выполняется."
                    );
                    continue;
                }

                try
                {
                    ExperimentConfig config =
                        ExperimentConfig.ReadFromConsole();

                    experimentTask = RunExperiment(
                        socket,
                        config
                    );
                }
                catch (ArgumentException ex)
                {
                    Console.WriteLine(
                        $"Ошибка конфигурации: {ex.Message}"
                    );
                }
            }
        }

        // Дожидаемся завершения начатого эксперимента.
        if (experimentTask != null)
            await experimentTask;

        cancellation.Cancel();
        socket.Close();

        try
        {
            await receiver;
        }
        catch (OperationCanceledException)
        {
        }

        Console.WriteLine("Клиент остановлен.");
    }

    // Активный трекер серии
    static TelemetryTracker? activeTracker;

    // Защита трекера от одновременного доступа
    static readonly object trackerLock = new();

    // Последовательность PING не сбрасываем между сериями
    static ushort nextSequence = 0;

static async Task RunExperiment(
    Socket socket,
    ExperimentConfig config)
{
    int sampleCount = config.SampleCount;
    int intervalMs = config.IntervalMs;
    string experimentId = config.ExperimentId;

    TelemetryTracker tracker = new();

    // Файл в каталоге docs репозитория
    string csvPath = Path.Combine(
        "docs",
        "latency_samples.csv"
    );

    CsvLogger logger = new(csvPath);

    lock (trackerLock)
    {
        activeTracker = tracker;
    }

    Console.WriteLine(
        $"Начата серия {experimentId}: " +
        $"{sampleCount} PING, интервал {intervalMs} мс."
    );

    for (int i = 0; i < sampleCount; i++)
    {
        ushort sequence = nextSequence++;

        ulong sentUs = GetTimeUs();

        byte[] ping = PacketSerializer.SerializePing(
            sequence,
            sentUs
        );

        lock (trackerLock)
        {
            tracker.RegisterPing(
                sequence,
                sentUs,
                experimentId,
                i + 1
            );
        }

        lock (socketLock)
        {
            socket.Send(ping);
        }

        Console.WriteLine(
            $"PING #{sequence} отправлен."
        );

        await Task.Delay(intervalMs);

        lock (trackerLock)
        {
            tracker.Expire(GetTimeUs());
        }
    }

    // Ожидаем последние PONG
    await Task.Delay(1100);

    lock (trackerLock)
    {
        tracker.Expire(GetTimeUs());

        // Сохраняем все измерения
        var records = tracker.GetAllRecords();

        records.Sort(
            (a, b) => a.Sample.CompareTo(b.Sample)
        );

        foreach (var record in records)
        {
            string status = record.Status switch
            {
                ResponseStatus.Received => "received",
                ResponseStatus.Timeout => "timeout",
                ResponseStatus.LateResponse => "late_response",
                ResponseStatus.DuplicateResponse => "duplicate_response",
                ResponseStatus.UnknownResponse => "unknown_response",
                ResponseStatus.InvalidResponse => "invalid_response",
                _ => "pending"
            };

            logger.WriteSample(
                record.ExperimentId,
                record.Sample,
                record.SequenceNumber,
                record.SentTimeUs / 1000.0,
                record.RttMs,
                record.SrttMs,
                status
            );
        }

        PrintStatistics(tracker.Statistics, experimentId);

    SummaryCsvLogger summaryLogger = new(
        Path.Combine("docs", "latency_summary.csv")
    );

    summaryLogger.WriteSummary(
        experimentId,
        tracker.Statistics
    );

        activeTracker = null;
    }

    Console.WriteLine(
        $"Результаты сохранены в {csvPath}"
    );
}


    static async Task ReceiveLoop(
        Socket socket,
        CancellationToken cancellation)
    {
        byte[] buffer = new byte[1024];

        while (!cancellation.IsCancellationRequested)
        {
            int received;

            try
            {
                received = await socket.ReceiveAsync(
                    buffer.AsMemory(),
                    SocketFlags.None,
                    cancellation
                );
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException ex)
            {
                if (cancellation.IsCancellationRequested)
                    break;

                Console.WriteLine(
                    $"Ошибка UDP: {ex.SocketErrorCode}"
                );
                continue;
            }

            if (received == 0)
                continue;

            ulong receivedUs = GetTimeUs();

            byte[] response = new byte[received];
            Array.Copy(buffer, response, received);

            // Проверяем бинарный PONG
            if (response[0] == (byte)PacketType.Pong)
            {
                if (!PacketSerializer.TryDeserializePong(
                    response,
                    out PongPacket? pong))
                {
                    Console.WriteLine("Некорректный PONG.");
                    continue;
                }

                lock (trackerLock)
                {
                    if (activeTracker == null)
                    {
                        Console.WriteLine(
                            "PONG вне активной серии."
                        );
                        continue;
                    }

                    ResponseStatus status =
                        activeTracker.OnPong(
                            pong!.SequenceNumber,
                            pong.ClientSendTimeUs,
                            receivedUs
                        );

                    FlightRecord? record =
                        activeTracker.GetRecord(
                            pong.SequenceNumber
                        );

                    if (status == ResponseStatus.Received)
                    {
                        Console.WriteLine(
                            $"PONG #{pong.SequenceNumber}: " +
                            $"RTT={record!.RttMs:F3} ms, " +
                            $"SRTT={activeTracker.Statistics.SrttMs:F3} ms"
                        );
                    }
                    else
                    {
                        Console.WriteLine(
                            $"PONG #{pong.SequenceNumber}: {status}"
                        );
                    }
                }

                continue;
            }

            // Ответы старых текстовых команд
            string text = Encoding.UTF8.GetString(response);
            Console.WriteLine($"Ответ сервера: {text}");
        }
    }

    static void SendText(Socket socket, string command)
    {
        byte[] data = Encoding.UTF8.GetBytes(command);

        lock (socketLock)
        {
            socket.Send(data);
        }

        Console.WriteLine($"Отправлено: {command}");
    }

    static ulong GetTimeUs()
    {
        long ticks = Stopwatch.GetTimestamp();

        return (ulong)(
            ticks / Stopwatch.Frequency * 1_000_000L +
            ticks % Stopwatch.Frequency * 1_000_000L
                / Stopwatch.Frequency
        );
    }

    static void PrintStatistics(TelemetryStatistics stats, string experimentId)
    {
        Console.WriteLine();
        Console.WriteLine($"===== РЕЗУЛЬТАТЫ {experimentId.ToUpperInvariant()} =====");
        Console.WriteLine($"Отправлено: {stats.Sent}");
        Console.WriteLine($"Получено: {stats.Received}");
        Console.WriteLine($"Тайм-ауты: {stats.TimedOut}");
        Console.WriteLine($"Min RTT: {stats.MinRttMs:F3} ms");
        Console.WriteLine($"Max RTT: {stats.MaxRttMs:F3} ms");
        Console.WriteLine($"Mean RTT: {stats.MeanRttMs:F3} ms");
        Console.WriteLine($"Median RTT: {stats.MedianRttMs:F3} ms");
        Console.WriteLine($"SRTT: {stats.SrttMs:F3} ms");
        Console.WriteLine($"Jitter: {stats.JitterMs:F3} ms");
        Console.WriteLine($"Loss: {stats.LossRate:F2}%");
        Console.WriteLine("===============================");
    }
}