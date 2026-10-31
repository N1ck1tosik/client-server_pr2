Измерение RTT и анализ качества UDP-соединения

Описание

Проект реализует UDP-клиент и сервер на C# с поддержкой бинарных сообщений PING/PONG и измерением качества соединения.

Исходные команды "MOVEMENT" и "SHOOT" сохранены.

Реализованные возможности

- Бинарный протокол с сетевым порядком байтов Big-Endian.
- Проверка версии, типа и длины пакетов.
- Измерение RTT с использованием "Stopwatch".
- Расчёт SRTT, джиттера и процента потерь.
- Обработка тайм-аутов, дубликатов и запоздалых ответов.
- Симуляция задержек и потерь UDP-пакетов.
- Сохранение результатов в CSV.
- Построение графиков.
- Автоматизированное тестирование xUnit.

Запуск

Сервер:

dotnet run --project UdpServererver/UdpServererver.csproj

Клиент:

dotnet run --project UdpClient/UdpClient.csproj

В клиенте доступны команды:

- "S" — отправить SHOOT.
- "M" — отправить MOVEMENT.
- "T" — запустить экспериментальную серию PING.
- "Q" — завершить работу.

Эксперименты

Предусмотрено шесть режимов:

1. baseline
2. delay_50
3. delay_100
4. jitter
5. loss_5
6. combined

Каждая серия содержит 50 PING с интервалом 500 мс.

Тестирование

dotnet test tests/Tests.csproj

Документация

- "docs/Experiment_Config.md" — конфигурация экспериментов.
- "docs/Latency_Report.md" — результаты измерений и графики.
- "docs/Testing_Report.md" — результаты тестирования.
- "docs/latency_samples.csv" — отдельные измерения.
- "docs/latency_summary.csv" — сводная статистика.

Технологии

C#, .NET 10, UDP Sockets, xUnit, Python, Matplotlib, GitHub Codespaces.
