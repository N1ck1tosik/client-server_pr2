using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

class Program
{
    static void Main()
    {
    Socket socket = new Socket( //создание сокета 
    AddressFamily.InterNetwork,
    SocketType.Dgram,
    ProtocolType.Udp
    );

        socket.Bind( //привязка сокета к порту
            new IPEndPoint(
                IPAddress.Any,
                5000
            )
        );

        Log("UDP-сервер запущен.");
        Log("Сервер ожидает сообщения на порту 5000.");

        byte[] buffer = new byte[1024]; //создание буфера

        while (true) //бесконечный цикл 
        {
            EndPoint clientEndPoint = new IPEndPoint( //создание точки клиента 
                IPAddress.Any,
                0
            );

            int received = socket.ReceiveFrom( //получение UPD-пакета
                buffer,
                ref clientEndPoint
            );

            string message = Encoding.UTF8.GetString( //байты в строку
                buffer,
                0,
                received
            ).Trim();//убрать лишние пробелы и символы переноса строки по краям

            Log($"Получено от {clientEndPoint}: {message}");

            string response = ProcessCommand(message); //обработка команды

            byte[] responseBytes =
                Encoding.UTF8.GetBytes(response); //ответ в байты

            socket.SendTo(
                responseBytes,
                clientEndPoint
            );

            Log($"Ответ клиенту: {response}");
        }
    }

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

        string command = parts[0].ToUpper(); //определение команды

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

    static void Log(string message)
    {
        Console.WriteLine(
            $"[{DateTime.Now:HH:mm:ss}] {message}"
        );
    }

}