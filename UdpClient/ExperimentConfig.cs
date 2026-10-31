using System;

public class ExperimentConfig
{
    public string ExperimentId { get; set; } = "baseline";

    public int SampleCount { get; set; } = 50;

    public int IntervalMs { get; set; } = 500;

    public static ExperimentConfig ReadFromConsole()
    {
        Console.WriteLine();
        Console.WriteLine("Выберите эксперимент:");
        Console.WriteLine("1 - baseline");
        Console.WriteLine("2 - delay_50");
        Console.WriteLine("3 - delay_100");
        Console.WriteLine("4 - jitter");
        Console.WriteLine("5 - loss_5");
        Console.WriteLine("6 - combined");

        Console.Write("Номер режима: ");

        string? choice = Console.ReadLine();

        string experimentId = choice switch
        {
            "1" => "baseline",
            "2" => "delay_50",
            "3" => "delay_100",
            "4" => "jitter",
            "5" => "loss_5",
            "6" => "combined",
            _ => throw new ArgumentException(
                "Неизвестный режим эксперимента."
            )
        };

        Console.Write("Количество PING (Enter = 50): ");
        string? countInput = Console.ReadLine();

        int count = 50;

        if (!string.IsNullOrWhiteSpace(countInput) &&
            (!int.TryParse(countInput, out count) ||
             count < 50 ||
             count > 1000))
        {
            throw new ArgumentException(
                "Количество PING должно быть от 50 до 1000."
            );
        }

        Console.Write("Интервал в мс (Enter = 500): ");
        string? intervalInput = Console.ReadLine();

        int interval = 500;

        if (!string.IsNullOrWhiteSpace(intervalInput) &&
            (!int.TryParse(intervalInput, out interval) ||
             interval < 200 ||
             interval > 1000))
        {
            throw new ArgumentException(
                "Интервал должен быть от 200 до 1000 мс."
            );
        }

        return new ExperimentConfig
        {
            ExperimentId = experimentId,
            SampleCount = count,
            IntervalMs = interval
        };
    }
}