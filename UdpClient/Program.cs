using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Program
{
    static void Main()
    {
    string serverIp = "127.0.0.1"; //куда кидать udp пакеты
    int serverPort = 5000;

        Socket socket = new Socket( //создание сокета
            AddressFamily.InterNetwork,
            SocketType.Dgram,
            ProtocolType.Udp
        );

        EndPoint serverEndPoint = new IPEndPoint( //создание адреса сервера
            IPAddress.Parse(serverIp),
            serverPort
        );

        Console.WriteLine("UDP-клиент запущен.");
        Console.WriteLine("S - выстрел");
        Console.WriteLine("Q - выход");

        double x = 0;
        double y = 0;
        double z = 0;

        while (true)
        {
            if (Console.KeyAvailable) //проверка клавиатуры
            {
                ConsoleKey key = Console.ReadKey(true).Key;

                if (key == ConsoleKey.Q)
                    break;

                if (key == ConsoleKey.S)
                {
                    SendCommand(
                        socket,
                        serverEndPoint,
                        "SHOOT"
                    );

                    ReceiveResponse(socket);
                }
            }

            x += 1.0;

            string movementCommand =
                $"MOVEMENT {x} {y} {z}";

            SendCommand(
                socket,
                serverEndPoint,
                movementCommand
            );

            ReceiveResponse(socket);

            Thread.Sleep(2000); // задержка в 2 секунду
        }

        socket.Close();

        Console.WriteLine("Клиент остановлен.");
    }

    static void SendCommand(
        Socket socket,
        EndPoint serverEndPoint,
        string command)
    {
        byte[] data = //комнда в байты
            Encoding.UTF8.GetBytes(command);

        socket.SendTo(
            data,
            serverEndPoint
        );

        Console.WriteLine(
            $"Отправлено: {command}"
        );
    }

    static void ReceiveResponse(Socket socket)
    {
        byte[] buffer = new byte[1024]; //буфер для ответа 

        EndPoint remoteEndPoint =
            new IPEndPoint(IPAddress.Any, 0);

        int received = socket.ReceiveFrom(
            buffer,
            ref remoteEndPoint
        );

        string response =
            Encoding.UTF8.GetString(
                buffer,
                0,
                received
            );

        Console.WriteLine(
            $"Ответ сервера: {response}"
        );
    }

}