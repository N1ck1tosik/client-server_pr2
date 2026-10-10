using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Diagnostics;
using Protocol;

class Program
{
    static void Main()
    {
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
                // Фиксируем время получения пакета
                ulong serverReceiveTimeUs = GetTimeUs();

                if (PacketSerializer.TryDeserializePing(
                    receivedBytes,
                    out PingPacket? ping))
                {
                    // Время перед формированием ответа
                    ulong serverSendTimeUs = GetTimeUs();

                    // Сериализация PONG
                    byte[] pongBytes =
                        PacketSerializer.SerializePong(
                            ping!.SequenceNumber,
                            ping.ClientSendTimeUs,
                            serverReceiveTimeUs,
                            serverSendTimeUs
                        );

                    // Отправка PONG клиенту
                    socket.SendTo(
                        pongBytes,
                        clientEndPoint
                    );

                    Log(
                        $"PING #{ping.SequenceNumber} получен. " +
                        "PONG отправлен."
                    );
                }
                else
                {
                    Log("Ошибка: некорректный PING-пакет.");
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
}