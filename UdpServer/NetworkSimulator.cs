using System;
using System.Threading.Tasks;

public class NetworkSimulator
{
    private readonly Random random = new();

    public string Mode { get; private set; } = "baseline";

    public void SetMode(string mode)
    {
        string[] supportedModes =
        {
            "baseline",
            "delay_50",
            "delay_100",
            "jitter",
            "loss_5",
            "combined"
        };

        if (Array.IndexOf(supportedModes, mode) == -1)
            throw new ArgumentException(
                $"Неизвестный режим: {mode}"
            );

        Mode = mode;
    }

    // Решение, нужно ли потерять пакет
    public bool ShouldDrop()
    {
        double lossProbability = Mode switch
        {
            "loss_5" => 0.05,
            "combined" => 0.05,
            _ => 0.0
        };

        return random.NextDouble() < lossProbability;
    }

    // Искусственная задержка ответа
    public int GetDelayMs()
    {
        return Mode switch
        {
            "delay_50" => 50,
            "delay_100" => 100,
            "jitter" => random.Next(50, 151),
            "combined" => random.Next(50, 151),
            _ => 0
        };
    }

    public async Task ApplyDelayAsync()
    {
        int delayMs = GetDelayMs();

        if (delayMs > 0)
            await Task.Delay(delayMs);
    }
}