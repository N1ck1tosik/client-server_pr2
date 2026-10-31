using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Diagnostics;
using Protocol;
using System.Threading.Tasks;
class Program
{
    static readonly NetworkSimulator simulator = new();
    static void Main()
    {
        Console.WriteLine("Выберите режим симуляции:");
        Console.WriteLine("1 - baseline");
        Console.WriteLine("2 - delay_50");
        Console.WriteLine("3 - delay_100");
        Console.WriteLine("4 - jitter");
        Console.WriteLine("5 - loss_5");
        Console.WriteLine("6 - combined");

        Console.Write("Режим: ");

        string? choice = Console.ReadLine();

        string mode = choice switch
        {
            "1" => "baseline",
            "2" => "delay_50",
            "3" => "delay_100",
            "4" => "jitter",
            "5" => "loss_5",
            "6" => "combined",
            _ => "baseline"
        };

        simulator.SetMode(mode);

        Console.WriteLine($"Активный режим: {simulator.Mode}");

        // Создание UDP-сокета
        using Socket socket = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Dgram,
            ProtocolType.Udp
        );

        // Привязка к порту 5000
        socket.Bind(
            new IPEndPoint(IPAddress.Any, 5000)
        );

        Log("UDP-сервер запущен.");
        Log("Сервер ожидает сообщения на порту 5000.");

        byte[] buffer = new byte[1024];

        while (true)
        {
            EndPoint clientEndPoint = new IPEndPoint(
                IPAddress.Any, 0
            );

            // Получение UDP-пакета
            int received = socket.ReceiveFrom(
                buffer,
                ref clientEndPoint
            );

            // Проверка пустого пакета
            if (received == 0)
            {
                Log("Получен пустой пакет.");
                continue;
            }

            // Копируем только полученные байты
            byte[] receivedBytes = new byte[received];
            Array.Copy(buffer, receivedBytes, received);

            // =====================================
            // НОВОЕ: ОБРАБОТКА БИНАРНОГО PING
            // =====================================

            if (receivedBytes[0] == (byte)PacketType.Ping)
            {
                ulong receiveTimeUs = GetTimeUs();

                if (PacketSerializer.TryDeserializePing(
                    receivedBytes,
                    out PingPacket? ping))
                {
                    // Создаём независимую задачу обработки PING.
                    // Сервер продолжает принимать следующие пакеты.
                    _ = ProcessPingAsync(
                        socket,
                        clientEndPoint,
                        ping!,
                        receiveTimeUs
                    );
                }
                else
                {
                    Log("Получен некорректный PING.");
                }

                continue;
            }

            // =====================================
            // СТАРАЯ ОБРАБОТКА MOVEMENT / SHOOT
            // =====================================

            string message = Encoding.UTF8.GetString(
                receivedBytes
            ).Trim();

            Log($"Получено от {clientEndPoint}: {message}");

            string response = ProcessCommand(message);

            byte[] responseBytes =
                Encoding.UTF8.GetBytes(response);

            socket.SendTo(
                responseBytes,
                clientEndPoint
            );

            Log($"Ответ клиенту: {response}");
        }
    }

    // =====================================
    // НОВОЕ: МОНОТОННОЕ ВРЕМЯ
    // =====================================

    static ulong GetTimeUs()
    {
        // Stopwatch не зависит от изменения системных часов
        long ticks = Stopwatch.GetTimestamp();

        return (ulong)(
            ticks / Stopwatch.Frequency * 1_000_000L +
            ticks % Stopwatch.Frequency * 1_000_000L
                / Stopwatch.Frequency
        );
    }

    // =====================================
    // ОБРАБОТКА СТАРЫХ КОМАНД
    // =====================================

    static string ProcessCommand(string message)
    {
        string[] parts = message.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries
        );

        if (parts.Length == 0)
        {
            return "ERROR Empty command";
        }

        string command = parts[0].ToUpperInvariant();

        if (command == "MOVEMENT")
        {
            if (parts.Length != 4)
            {
                return "ERROR MOVEMENT requires X Y Z";
            }

            if (!double.TryParse(
                    parts[1],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double x) ||

                !double.TryParse(
                    parts[2],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double y) ||

                !double.TryParse(
                    parts[3],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double z))
            {
                return "ERROR Invalid coordinates";
            }

            Log($"Координаты объекта: X={x}, Y={y}, Z={z}");

            return $"MOVEMENT_OK X={x} Y={y} Z={z}";
        }

        if (command == "SHOOT")
        {
            Log("Получена команда SHOOT.");

            return "SHOOT_OK Shot simulated";
        }

        return "ERROR Unknown command";
    }

    // Логирование с отметкой времени
    static void Log(string message)
    {
        Console.WriteLine(
            $"[{DateTime.Now:HH:mm:ss}] {message}"
        );
    }

    static async Task ProcessPingAsync(
        Socket socket,
        EndPoint clientEndPoint,
        PingPacket ping,
        ulong receiveTimeUs)
    {
        try
        {
            // Проверяем вероятность потери пакета
            if (simulator.ShouldDrop())
            {
                Log($"PING #{ping.SequenceNumber} потерян (симуляция).");
                return;
            }

            // Применяем искусственную задержку
            int delayMs = simulator.GetDelayMs();

            if (delayMs > 0)
            {
                Log(
                    $"PING #{ping.SequenceNumber}: " +
                    $"задержка {delayMs} мс."
                );

                await Task.Delay(delayMs);
            }

            // Фиксируем время непосредственно перед отправкой
            ulong sendTimeUs = GetTimeUs();

            byte[] pong = PacketSerializer.SerializePong(
                ping.SequenceNumber,
                ping.ClientSendTimeUs,
                receiveTimeUs,
                sendTimeUs
            );

            socket.SendTo(pong, clientEndPoint);

            Log(
                $"PING #{ping.SequenceNumber} обработан. " +
                $"PONG отправлен."
            );
        }
        catch (Exception ex)
        {
            Log(
                $"Ошибка обработки PING #{ping.SequenceNumber}: " +
                ex.Message
            );
        }
    }

}