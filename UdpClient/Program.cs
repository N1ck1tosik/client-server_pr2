using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Globalization;
using Protocol;

class Program
{
    static void Main()
    {
        string serverIp = "127.0.0.1";
        int serverPort = 5000;

        // Создание UDP-сокета
        using Socket socket = new Socket(
            AddressFamily.InterNetwork,
            SocketType.Dgram,
            ProtocolType.Udp
        );

        // Адрес сервера
        EndPoint serverEndPoint = new IPEndPoint(
            IPAddress.Parse(serverIp),
            serverPort
        );

        // Ограничиваем ожидание ответа одной секундой
        socket.ReceiveTimeout = 1000;

        Console.WriteLine("UDP-клиент запущен.");
        Console.WriteLine("S - выстрел");
        Console.WriteLine("P - отправить PING");
        Console.WriteLine("Q - выход");

        double x = 0;
        double y = 0;
        double z = 0;

        // Порядковый номер PING
        ushort sequenceNumber = 0;

        while (true)
        {
            if (Console.KeyAvailable)
            {
                ConsoleKey key = Console.ReadKey(true).Key;

                if (key == ConsoleKey.Q)
                    break;

                // Старая команда SHOOT
                if (key == ConsoleKey.S)
                {
                    SendCommand(
                        socket,
                        serverEndPoint,
                        "SHOOT"
                    );

                    ReceiveTextResponse(socket);
                }

                // Новая команда PING
                if (key == ConsoleKey.P)
                {
                    SendPing(
                        socket,
                        serverEndPoint,
                        sequenceNumber
                    );

                    sequenceNumber++;
                }
            }

            // Старая команда MOVEMENT
            x += 1.0;

            string movementCommand =
                string.Format(
                    CultureInfo.InvariantCulture,
                    "MOVEMENT {0} {1} {2}",
                    x, y, z
                );

            SendCommand(
                socket,
                serverEndPoint,
                movementCommand
            );

            ReceiveTextResponse(socket);

            Thread.Sleep(2000);
        }

        Console.WriteLine("Клиент остановлен.");
    }

    // =====================================
    // ОТПРАВКА СТАРЫХ ТЕКСТОВЫХ КОМАНД
    // =====================================

    static void SendCommand(
        Socket socket,
        EndPoint serverEndPoint,
        string command)
    {
        byte[] data = Encoding.UTF8.GetBytes(command);

        socket.SendTo(data, serverEndPoint);

        Console.WriteLine($"Отправлено: {command}");
    }

    // =====================================
    // ПОЛУЧЕНИЕ ТЕКСТОВОГО ОТВЕТА
    // =====================================

    static void ReceiveTextResponse(Socket socket)
    {
        byte[] buffer = new byte[1024];

        EndPoint remoteEndPoint =
            new IPEndPoint(IPAddress.Any, 0);

        try
        {
            int received = socket.ReceiveFrom(
                buffer,
                ref remoteEndPoint
            );

            string response = Encoding.UTF8.GetString(
                buffer, 0, received
            );

            Console.WriteLine(
                $"Ответ сервера: {response}"
            );
        }
        catch (SocketException ex)
            when (ex.SocketErrorCode ==
                  SocketError.TimedOut)
        {
            Console.WriteLine(
                "Тайм-аут ожидания ответа сервера."
            );
        }
    }

    // =====================================
    // НОВОЕ: МОНОТОННОЕ ВРЕМЯ
    // =====================================

    static ulong GetTimeUs()
    {
        long ticks = Stopwatch.GetTimestamp();

        return (ulong)(
            ticks / Stopwatch.Frequency * 1_000_000L +
            ticks % Stopwatch.Frequency * 1_000_000L
                / Stopwatch.Frequency
        );
    }

    // =====================================
    // НОВОЕ: ОТПРАВКА PING И ПРИЁМ PONG
    // =====================================

    static void SendPing(
        Socket socket,
        EndPoint serverEndPoint,
        ushort sequenceNumber)
    {
        // Время отправки по монотонным часам
        ulong sendTimeUs = GetTimeUs();

        // Сериализация бинарного PING
        byte[] pingBytes =
            PacketSerializer.SerializePing(
                sequenceNumber,
                sendTimeUs
            );

        socket.SendTo(pingBytes, serverEndPoint);

        Console.WriteLine(
            $"PING #{sequenceNumber} отправлен."
        );

        byte[] buffer = new byte[1024];

        EndPoint remoteEndPoint =
            new IPEndPoint(IPAddress.Any, 0);

        try
        {
            int received = socket.ReceiveFrom(
                buffer,
                ref remoteEndPoint
            );

            // Время получения ответа
            ulong receiveTimeUs = GetTimeUs();

            byte[] response = new byte[received];
            Array.Copy(buffer, response, received);

            if (PacketSerializer.TryDeserializePong(
                response,
                out PongPacket? pong))
            {
                // Проверяем, что PONG соответствует PING
                if (pong!.SequenceNumber != sequenceNumber ||
                    pong.ClientSendTimeUs != sendTimeUs)
                {
                    Console.WriteLine(
                        "Получен PONG с неверным номером " +
                        "или временной меткой."
                    );

                    return;
                }

                if (receiveTimeUs < sendTimeUs)
                {
                    Console.WriteLine(
                        "Ошибка временных меток."
                    );

                    return;
                }

                // RTT = время получения - время отправки
                double rttMs =
                    (receiveTimeUs - sendTimeUs) / 1000.0;

                Console.WriteLine(
                    $"PONG #{pong.SequenceNumber} получен. " +
                    $"RTT = {rttMs:F3} ms"
                );
            }
            else
            {
                Console.WriteLine(
                    "Получен некорректный PONG."
                );
            }
        }
        catch (SocketException ex)
            when (ex.SocketErrorCode ==
                  SocketError.TimedOut)
        {
            Console.WriteLine(
                $"PING #{sequenceNumber}: timeout"
            );
        }
    }
}