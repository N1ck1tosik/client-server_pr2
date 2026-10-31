import csv
import os
import statistics
import matplotlib

matplotlib.use("Agg")

import matplotlib.pyplot as plt

SOURCE = "docs/latency_samples.csv"
OUTPUT = "docs/graphs"

os.makedirs(OUTPUT, exist_ok=True)

experiments = [
    "baseline",
    "delay_50",
    "delay_100",
    "jitter",
    "loss_5",
    "combined"
]

data = {name: [] for name in experiments}

with open(SOURCE, newline="", encoding="utf-8") as file:
    reader = csv.DictReader(file, delimiter=";")

    for row in reader:
        name = row["experiment_id"]

        if name in data:
            data[name].append(row)

for name in experiments:
    data[name].sort(key=lambda row: int(row["sample"]))

# График 1: RTT по времени для каждой серии
fig, axes = plt.subplots(
    3, 2, figsize=(12, 11), sharex=True
)

for ax, name in zip(axes.flat, experiments):
    rows = data[name]

    samples = []
    rtts = []
    timeout_samples = []

    for row in rows:
        sample = int(row["sample"])

        if row["status"] == "received" and row["rtt_ms"]:
            samples.append(sample)
            rtts.append(float(row["rtt_ms"]))
        elif row["status"] == "timeout":
            timeout_samples.append(sample)

    ax.plot(samples, rtts, marker=".", linewidth=1)

    # Тайм-ауты обозначаются крестиками у верхней границы
    if timeout_samples:
        upper = max(rtts) * 1.1 if rtts else 1
        ax.scatter(
            timeout_samples,
            [upper] * len(timeout_samples),
            marker="x",
            label="Timeout"
        )
        ax.legend()

    ax.set_title(name)
    ax.set_ylabel("RTT, ms")
    ax.grid(True, alpha=0.3)

for ax in axes[-1]:
    ax.set_xlabel("Sample")

fig.tight_layout()
fig.savefig(
    f"{OUTPUT}/rtt_series.png",
    dpi=160
)
plt.close(fig)

# График 2: сравнение среднего RTT
means = []

for name in experiments:
    values = [
        float(row["rtt_ms"])
        for row in data[name]
        if row["status"] == "received" and row["rtt_ms"]
    ]

    means.append(statistics.mean(values) if values else 0)

plt.figure(figsize=(10, 5))
plt.bar(experiments, means)
plt.ylabel("Mean RTT, ms")
plt.title("Mean RTT by experiment")
plt.xticks(rotation=20)
plt.tight_layout()
plt.savefig(f"{OUTPUT}/mean_rtt.png", dpi=160)
plt.close()

# График 3: распределение RTT
selected = ["baseline", "jitter", "combined"]

groups = []

for name in selected:
    values = [
        float(row["rtt_ms"])
        for row in data[name]
        if row["status"] == "received" and row["rtt_ms"]
    ]
    groups.append(values)

plt.figure(figsize=(9, 5))
plt.boxplot(groups, tick_labels=selected)
plt.ylabel("RTT, ms")
plt.title("RTT distribution")
plt.tight_layout()
plt.savefig(f"{OUTPUT}/rtt_boxplot.png", dpi=160)
plt.close()

print("Graphs saved to", OUTPUT)